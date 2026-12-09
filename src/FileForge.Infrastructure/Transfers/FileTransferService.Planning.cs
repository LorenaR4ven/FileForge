using System.Runtime.CompilerServices;
using FileForge.Core.Models;
using FileForge.Core.Transfers;

namespace FileForge.Infrastructure.Transfers;

public sealed partial class FileTransferService : ITransferPlanner, ITransferExecutor
{
    public IReadOnlyDictionary<string,double> LastPlanningTimings {get;private set;}=new Dictionary<string,double>();
    public IReadOnlyDictionary<string,double> LastExecutionTimings {get;private set;}=new Dictionary<string,double>();
    private sealed class PlanState { internal int Consumed; }
    private readonly ConditionalWeakTable<TransferPlan, PlanState> issuedPlans = new();
    private static readonly SemaphoreSlim ExecutionGate = new(1, 1);
    public Task<TransferPlan> PlanAsync(TransferRequest request, CancellationToken cancellationToken = default)
    {
        // Snapshot caller collections before crossing the worker boundary.
        var snapshot = request with { Selection = request.Selection.Select(x => x with { MatchedTerms = Array.AsReadOnly(x.MatchedTerms.ToArray()) }).ToArray(), OrderedTerms = request.OrderedTerms.ToArray() };
        return Task.Run(() => Plan(snapshot, cancellationToken), cancellationToken);
    }
    private TransferPlan Plan(TransferRequest request, CancellationToken token)
    {
        var timings=new TransferTimings();var totalStart=timings.Start();
        var rows = new List<TransferItem>(); var warnings = new List<string>();
        var reserved = new Dictionary<string, EntryType>(TransferPaths.Comparer);
        var visited = new HashSet<string>(TransferPaths.Comparer);
        var sourceRoot = request.SourceRoot; var destination = request.Destination;
        var validDestination = true;
        try
        {
            sourceRoot = TransferPaths.Full(sourceRoot); destination = TransferPaths.Full(destination);
            TransferPaths.CheckAncestors(sourceRoot, false); TransferPaths.CheckAncestors(destination, true);
            if (TransferPaths.Attributes(destination) is { } attr && !attr.HasFlag(FileAttributes.Directory)) throw new IOException("Destination is an existing file.");
            if (!Enum.IsDefined(request.Organization) || !Enum.IsDefined(request.ConflictPolicy)) throw new IOException("Unsupported copy configuration.");
            if (request.Organization == FolderOrganization.Extension && request.Selection.Any(x => x.Type == EntryType.Directory)) throw new IOException("Group by extension is unavailable when directories are selected.");
            foreach (var selected in request.Selection.Where(x => x.Type == EntryType.Directory))
                if (TransferPaths.Inside(destination, TransferPaths.Full(selected.AbsolutePath))) throw new IOException("Destination is inside a selected directory (or the directory itself).");
        }
        catch (Exception ex) when (Recoverable(ex)) { validDestination = false; warnings.Add(ex.Message); }
        var selectionStart=timings.Start();
        var normalizedSelection = new List<SearchResult>();
        foreach (var selected in request.Selection)
        {
            token.ThrowIfCancellationRequested();
            try { normalizedSelection.Add(selected with { AbsolutePath = TransferPaths.Full(selected.AbsolutePath) }); }
            catch (Exception ex) when (Recoverable(ex)) { Add(selected.AbsolutePath, destination, selected.Type, null, null, PlannedAction.Unavailable, ex.Message, null); }
        }
        timings.End("Selection normalization",selectionStart);
        var roots = normalizedSelection.DistinctBy(x => x.AbsolutePath, TransferPaths.Comparer).OrderBy(x => x.AbsolutePath.Length).ToArray();
        if (roots.Length != normalizedSelection.Count) warnings.Add($"{normalizedSelection.Count - roots.Length} duplicate selection(s) removed by canonical path identity.");
        var retained = new List<string>(); var termFolders = new Dictionary<string, string>(TransferPaths.Comparer);
        foreach (var selected in roots)
        {
            token.ThrowIfCancellationRequested();
            var source = selected.AbsolutePath;
            if (!validDestination) { Add(source, destination, selected.Type, null, null, PlannedAction.InvalidDestination, string.Join(" ", warnings), null); continue; }
            try
            {
                source = TransferPaths.Full(source);
                if (!TransferPaths.Inside(source, sourceRoot)) throw new IOException("Selection is outside the executed search source.");
                var owner = retained.FirstOrDefault(x => TransferPaths.Inside(source, x));
                if (owner is not null) { Add(source, destination, selected.Type, selected.Size, null, PlannedAction.Skip, $"Selection overlap: covered by selected directory {owner}. No second transfer is planned.", null); continue; }
                // AddEntry validates the complete ancestry; do not repeat it for each selected file here.
                var attributes = File.GetAttributes(source); FileForge.Infrastructure.IO.ProviderEntries.RequireSafe(source,attributes,true);
                var directory = attributes.HasFlag(FileAttributes.Directory);
                if (directory != (selected.Type == EntryType.Directory)) throw new IOException("Source type changed since search.");
                if (!directory)
                {
                    var stamp = TransferPaths.Stamp(source);
                    if ((selected.Size is { } size && stamp.Length != size) || (selected.LastModifiedUtc is { } modified && stamp.LastWriteUtc != modified.UtcDateTime))
                        throw new IOException("Source metadata changed since search; run the search again.");
                }
                var term = request.OrderedTerms.FirstOrDefault(x => selected.MatchedTerms.Contains(x, StringComparer.Ordinal));
                var relative = Path.GetFileName(source);
                var note = selected.MatchedTerms.Count > 1 ? "Multiple terms: " + string.Join(", ", selected.MatchedTerms) + ". First term in search order is used; one copy only." : "";
                switch (request.Organization)
                {
                    case FolderOrganization.SearchTerm:
                        if (term is null) throw new IOException("No matching term in the executed search order.");
                        TransferPaths.Component(term);
                        if (termFolders.TryGetValue(term, out var prior) && !StringComparer.Ordinal.Equals(term, prior)) throw new IOException("Search-term folders collide after Windows case normalization.");
                        termFolders[term] = term; relative = Path.Combine(term, relative); break;
                    case FolderOrganization.Extension:
                        var extension = Path.GetExtension(source).TrimStart('.');
                        var folder = extension.Length == 0 ? "No extension" : extension.ToUpperInvariant();
                        TransferPaths.Component(folder); relative = Path.Combine(folder, relative); break;
                    case FolderOrganization.OriginalStructure: relative = Path.GetRelativePath(sourceRoot, source); break;
                }
                var target = TransferPaths.Contained(destination, relative);
                if (directory) { retained.Add(source); WalkDirectory(source, target, term, note); }
                else AddEntry(source, target, EntryType.File, term, note);
            }
            catch (Exception ex) when (Recoverable(ex)) { Add(source, destination, selected.Type, selected.Size, null, PlannedAction.Unavailable, ex.Message, null); }
        }
        try
        {
            var estimate = rows.Where(x => x.Type == EntryType.File && x.Action is not (PlannedAction.Skip or PlannedAction.Unavailable or PlannedAction.InvalidDestination)).Sum(x => x.Size ?? 0);
            var drive = new DriveInfo(Path.GetPathRoot(destination)!);
            if (drive.IsReady && drive.AvailableFreeSpace < estimate) { validDestination = false; warnings.Add("Estimated transfer exceeds available free space. No execution is allowed."); }
        }
        catch (Exception ex) when (Recoverable(ex)) { warnings.Add("Available free space could not be established: " + ex.Message); }
        warnings.Add("Preview uses metadata only; permissions and provider availability are finally checked during execution. No files or directories were created by preview.");
        var plan = new TransferPlan(sourceRoot, destination, request.Organization, request.ConflictPolicy, rows, warnings,
            validDestination && rows.Any(x => x.Action is PlannedAction.ReadyToCopy or PlannedAction.Rename or PlannedAction.Replace || x.Action == PlannedAction.Conflict && request.ConflictPolicy == ConflictPolicy.Ask));
        issuedPlans.Add(plan, new());timings.End("Plan total",totalStart);LastPlanningTimings=timings.Snapshot(); return plan;

        void Add(string source, string target, EntryType type, long? size, DateTime? modified, PlannedAction action, string message, string? term, FileStamp? existing = null)
            => rows.Add(new(rows.Count, source, target, type, size, modified, action, message, term, existing));
        void AddEntry(string source, string target, EntryType type, string? term, string note)
        {
            using var stage=timings.Measure("Entry metadata and conflicts");
            token.ThrowIfCancellationRequested();
            try
            {
                TransferPaths.CheckAncestors(source, false); TransferPaths.CheckAncestors(target, true);
                var attr = File.GetAttributes(source); FileForge.Infrastructure.IO.ProviderEntries.RequireSafe(source,attr,true);
                var metadataStart=timings.Start();
                var stamp = type == EntryType.File ? TransferPaths.Stamp(source) : null;
                timings.End("Metadata stamps",metadataStart);using var conflictStage=timings.Measure("Conflict resolution");
                if (TransferPaths.Same(source, target) || type == EntryType.File && File.Exists(target) && TransferPaths.SamePhysicalFile(source, target))
                    throw new IOException("Source and destination identify the same file or directory.");
                var existingAttr = TransferPaths.Attributes(target);
                var duplicate = reserved.TryGetValue(target, out var reservedType);
                var existingDirectory = existingAttr?.HasFlag(FileAttributes.Directory) == true;
                var action = PlannedAction.ReadyToCopy;
                FileStamp? existing = null;
                if ((existingAttr is not null && existingDirectory != (type == EntryType.Directory)) || duplicate && reservedType != type)
                { action = PlannedAction.Conflict; note += " File/directory type conflict: cannot replace or delete directories."; }
                else if (type == EntryType.File && (existingAttr is not null || duplicate))
                {
                    if (existingAttr is not null) existing = TransferPaths.Stamp(target);
                    action = request.ConflictPolicy switch { ConflictPolicy.Skip => PlannedAction.Skip, ConflictPolicy.KeepBoth => PlannedAction.Rename, ConflictPolicy.Replace => PlannedAction.Replace, _ => PlannedAction.Conflict };
                    note += duplicate ? " Two planned sources map to this destination." : " Destination already exists.";
                    if (action == PlannedAction.Rename) target = TransferPaths.Unique(target, reserved.Keys.ToHashSet(TransferPaths.Comparer));
                }
                reserved[target] = type;
                Add(source, target, type, stamp?.Length, (type == EntryType.Directory ? Directory.GetLastWriteTimeUtc(source) : stamp?.LastWriteUtc), action, note.Trim(), term, existing);
            }
            catch (Exception ex) when (Recoverable(ex)) { Add(source, target, type, null, null, PlannedAction.Unavailable, ex.Message, term); }
        }
        void WalkDirectory(string source, string target, string? term, string note)
        {
            using var stage=timings.Measure("Directory expansion inclusive");
            var pending = new Stack<(string Source, string Target)>(); pending.Push((source, target));
            while (pending.Count > 0)
            {
                token.ThrowIfCancellationRequested(); var next = pending.Pop();
                if (!visited.Add(next.Source)) { Add(next.Source, next.Target, EntryType.Directory, null, null, PlannedAction.Skip, "Directory already planned; cycle/overlap excluded.", term); continue; }
                var before = rows.Count; AddEntry(next.Source, next.Target, EntryType.Directory, term, note);
                if (rows[before].Action is PlannedAction.Unavailable or PlannedAction.Conflict) continue;
                try
                {
                    using var entries=Directory.EnumerateFileSystemEntries(next.Source).GetEnumerator();
                    while(true)
                    {
                        var enumerationStart=timings.Start();bool moved;
                        try{moved=entries.MoveNext();}finally{timings.End("Directory enumeration",enumerationStart);}
                        if(!moved)break;var entry=entries.Current;
                        token.ThrowIfCancellationRequested(); var attr = File.GetAttributes(entry);
                        var path = TransferPaths.Contained(next.Target, Path.GetFileName(entry));
                        if (attr.HasFlag(FileAttributes.Directory)) pending.Push((entry, path));
                        else AddEntry(entry, path, EntryType.File, term, "");
                    }
                }
                catch (Exception ex) when (Recoverable(ex)) { Add(next.Source, next.Target, EntryType.Directory, null, null, PlannedAction.Unavailable, "Directory could not be fully enumerated: " + ex.Message, term); }
            }
        }
    }
    private static bool Recoverable(Exception ex) => ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Security.SecurityException;
}
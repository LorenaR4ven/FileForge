using FileForge.Core.Models;

namespace FileForge.Core.Transfers;

public enum FolderOrganization { SingleFolder, SearchTerm, Extension, OriginalStructure }
public enum ConflictPolicy { Skip, KeepBoth, Ask, Replace }
public enum PlannedAction { ReadyToCopy, Skip, Rename, Replace, Conflict, Unavailable, InvalidDestination }
public enum ConflictChoice { Skip, KeepBoth, Replace, Cancel }
public enum TransferOutcome { Copied, DirectoryCreated, DirectoryUsed, Skipped, Renamed, Replaced, Failed, NotProcessed }
public enum TransferStatus { Completed, CompletedWithWarnings, Cancelled, Failed }
public sealed record TransferRequest(string SourceRoot, IReadOnlyList<SearchResult> Selection,
    IReadOnlyList<string> OrderedTerms, string Destination, FolderOrganization Organization = FolderOrganization.SingleFolder,
    ConflictPolicy ConflictPolicy = ConflictPolicy.Skip);
public sealed record FileStamp(long Length, DateTime LastWriteUtc);
public sealed record TransferItem(int Index, string Source, string Destination, EntryType Type, long? Size,
    DateTime? LastWriteUtc, PlannedAction Action, string Message, string? SearchTerm,
    FileStamp? ExistingDestination = null)
{
    public string Name => Path.GetFileName(Source);
    public string ActionText => Action switch { PlannedAction.ReadyToCopy => "Ready to copy", PlannedAction.InvalidDestination => "Invalid destination", _ => Action.ToString() };
}
public sealed class TransferPlan
{
    public Guid Id { get; } = Guid.NewGuid();
    public string SourceRoot { get; }
    public string Destination { get; }
    public FolderOrganization Organization { get; }
    public ConflictPolicy ConflictPolicy { get; }
    public IReadOnlyList<TransferItem> Items { get; }
    public IReadOnlyList<string> Warnings { get; }
    public bool CanExecute { get; }
    public long EstimatedBytes => Items.Where(x => x.Type == EntryType.File && x.Action is not (PlannedAction.Skip or PlannedAction.Unavailable or PlannedAction.InvalidDestination)).Sum(x => x.Size ?? 0);
    public int PotentialReplacements => Items.Count(x => x.Action == PlannedAction.Replace);
    public TransferPlan(string sourceRoot, string destination, FolderOrganization organization, ConflictPolicy conflictPolicy,
        IEnumerable<TransferItem> items, IEnumerable<string> warnings, bool canExecute)
    {
        SourceRoot = sourceRoot; Destination = destination; Organization = organization; ConflictPolicy = conflictPolicy;
        Items = Array.AsReadOnly(items.ToArray()); Warnings = Array.AsReadOnly(warnings.ToArray()); CanExecute = canExecute;
    }
}
public sealed record TransferConflict(TransferItem Item, string Destination, string Reason, bool CanReplace);
public sealed record ConflictDecision(ConflictChoice Choice, bool ApplyToRemaining = false);
public delegate Task<ConflictDecision> ConflictResolver(TransferConflict conflict, CancellationToken cancellationToken);
public sealed record TransferProgress(int Processed, int Total, string CurrentFile, long CurrentBytes, long? CurrentTotal,
    long BytesWritten, long EstimatedBytes, int SuccessfulFiles, int Failed, int Skipped, TimeSpan Elapsed)
{
    public double? BytesPerSecond => Elapsed.TotalSeconds > 0.1 && BytesWritten > 0 ? BytesWritten / Elapsed.TotalSeconds : null;
}
public sealed record TransferItemResult(TransferItem Item, string Destination, TransferOutcome Outcome, long BytesWritten, string Message);
public sealed record TransferReport(string Destination, TransferStatus Status, IReadOnlyList<TransferItemResult> Items, long BytesWritten, TimeSpan Elapsed, int CreatedDirectoryCount = 0)
{
    public int TotalPlanned => Items.Count;
    public int FilesCopied => Items.Count(x => x.Outcome is TransferOutcome.Copied or TransferOutcome.Renamed or TransferOutcome.Replaced);
    public int DirectoriesCreated => CreatedDirectoryCount;
    public int Skipped => Items.Count(x => x.Outcome == TransferOutcome.Skipped);
    public int Renamed => Items.Count(x => x.Outcome == TransferOutcome.Renamed);
    public int Replaced => Items.Count(x => x.Outcome == TransferOutcome.Replaced);
    public int Failures => Items.Count(x => x.Outcome == TransferOutcome.Failed);
    public int NotProcessed => Items.Count(x => x.Outcome == TransferOutcome.NotProcessed);
    public string ToText() => $"FileForge copy report\nStatus: {Status}\nDestination: {Destination}\nPlanned: {TotalPlanned}\nFiles copied: {FilesCopied}\nDirectories created: {DirectoriesCreated}\nSkipped: {Skipped}\nRenamed: {Renamed}\nReplaced: {Replaced}\nFailures: {Failures}\nNot processed: {NotProcessed}\nBytes written (including incomplete temporary writes): {BytesWritten}\nElapsed: {Elapsed}\n\n" +
        string.Join("\n", Items.Select(x => $"{x.Outcome}: {x.Item.Source} -> {x.Destination} | {x.Message}"));
}
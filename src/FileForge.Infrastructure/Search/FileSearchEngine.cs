using System.Diagnostics;
using FileForge.Infrastructure.IO;
using System.Security;
using System.Text.RegularExpressions;
using FileForge.Core.Contracts;
using FileForge.Core.Matching;
using FileForge.Core.Models;
using FileForge.Core.Validation;

namespace FileForge.Infrastructure.Search;

public sealed class FileSearchEngine : IFileSearchEngine
{
    private readonly IDirectorySource source;
    public FileSearchEngine() : this(new DirectorySource()) { }
    internal FileSearchEngine(IDirectorySource source) => this.source = source;

    public Task<SearchReport> SearchAsync(SearchRequest request, IProgress<SearchProgress>? progress = null,
        Action<SearchResult>? onResult = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(request.Terms);
        ArgumentNullException.ThrowIfNull(request.Options);
        // Freeze caller-owned collections before entering the worker thread.
        var snapshot = request with
        {
            Terms = request.Terms.ToArray(),
            Options = request.Options with { Extensions = request.Options.Extensions?.ToArray()!, ExcludedExtensions=request.Options.ExcludedExtensions?.ToArray()!, NameExcludes=request.Options.NameExcludes?.ToArray()!, ExcludePatterns=request.Options.ExcludePatterns?.ToArray()! }
        };
        // Do not pass the token to Task.Run: even pre-cancellation must return a diagnostic report.
        return Task.Run(() => Search(snapshot, progress, onResult, cancellationToken), CancellationToken.None);
    }

    private SearchReport Search(SearchRequest request, IProgress<SearchProgress>? progress,
        Action<SearchResult>? onResult, CancellationToken cancellationToken)
    {
        var watch = Stopwatch.StartNew();
        var options = request.Options;
        var inputs = TermInput.Prepare(request.Terms, options).ToArray();
        var matchers = new List<NameMatcher>();
        var errors = new List<SearchError>();
        var results = new List<SearchResult>();
        var counts = inputs.Where(x => x.Status == InputStatus.Valid)
            .ToDictionary(x => x.Value, _ => 0, StringComparer.Ordinal);
        var disabled = new HashSet<string>(StringComparer.Ordinal);
        var paths = new HashSet<string>(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);
        long inspected = 0; var filteredCount=0;
        var exclusions=new List<SearchExclusion>();
        var filteredTerms=new Dictionary<string,int>(StringComparer.Ordinal);
        NameFilter? nameFilter=null;
        var status = SearchStatus.Completed;
        var lastProgress = TimeSpan.Zero;

        void Notify(bool force = false)
        {
            var elapsed = watch.Elapsed;
            if (progress is not null && (force || elapsed - lastProgress >= options.ProgressInterval))
            {
                progress.Report(new(inspected, results.Count, errors.Count, elapsed));
                lastProgress = elapsed;
            }
        }

        SearchReport Finish(SearchStatus finalStatus)
        {
            if (finalStatus == SearchStatus.Completed && errors.Count > 0)
                finalStatus = SearchStatus.CompletedWithErrors;
            watch.Stop();
            var terms = counts.Select(x => new TermOutcome(x.Key, x.Value, x.Value switch
            {
                > 1 => TermStatus.MultipleMatches,
                1 => TermStatus.SingleMatch,
                _ => finalStatus != SearchStatus.Completed ? TermStatus.Unresolved : filteredTerms.ContainsKey(x.Key) ? TermStatus.FilteredOut : TermStatus.NotFound
            })).ToArray();
            var summary = new SearchSummary(inputs.Length, counts.Count,
                inputs.Count(x => x.Status == InputStatus.Duplicate), inputs.Count(x => x.Status == InputStatus.Empty),
                inputs.Count(x => x.Status == InputStatus.Invalid), terms.Count(x => x.MatchCount > 0),
                terms.Count(x => x.Status == TermStatus.NotFound), terms.Count(x => x.Status == TermStatus.Unresolved),
                terms.Count(x => x.MatchCount > 1), results.Count(x => x.Type == EntryType.File),
                results.Count(x => x.Type == EntryType.Directory), inspected, errors.Count, watch.Elapsed, finalStatus);
            Notify(true);
            return new(summary, Array.AsReadOnly(inputs), Array.AsReadOnly(terms), results.AsReadOnly(), errors.AsReadOnly()) { Exclusions=exclusions.AsReadOnly(), FilteredOutCount=filteredCount, FilteredTerms=filteredTerms.Select(x=>new TermOutcome(x.Key,x.Value,TermStatus.FilteredOut)).ToArray() };
        }

        var validation = TermInput.ValidateOptions(options);
        if (validation is not null) errors.Add(new(request.SourcePath, "InvalidOptions", validation));
        else
        {
            for (var i = 0; i < inputs.Length; i++)
            {
                if (inputs[i].Status != InputStatus.Valid) continue;
                try
                {
                    matchers.Add(new(inputs[i].Value, options));
                }
                catch (Exception ex) when(ex is ArgumentException or RegexMatchTimeoutException)
                {
                    inputs[i] = inputs[i] with { Status = InputStatus.Invalid };
                    counts.Remove(inputs[i].Value);
                    errors.Add(new(request.SourcePath, "InvalidPattern", ex.Message, inputs[i].Value));
                }
            }
        }
        if(validation is null) nameFilter=new NameFilter(options);
        if (counts.Count == 0 && errors.Count == 0)
            errors.Add(new(request.SourcePath, "NoTerms", "At least one nonempty search term is required."));
        if (errors.Count > 0) return Finish(SearchStatus.InvalidRequest);
        if (cancellationToken.IsCancellationRequested) return Finish(SearchStatus.Cancelled);

        string root;
        try
        {
            if (string.IsNullOrWhiteSpace(request.SourcePath)) throw new ArgumentException("Source path is required.");
            root = Path.GetFullPath(request.SourcePath);
            var attributes = source.GetRootAttributes(root);
            if (!attributes.HasFlag(FileAttributes.Directory)) throw new ArgumentException("Source must be a directory.");
            ProviderEntries.RequireSafe(root,attributes,true);
        }
        catch (Exception ex) when (IsFileSystemFailure(ex) || ex is ArgumentException or NotSupportedException)
        {
            errors.Add(new(request.SourcePath, "InvalidSource", ex.Message));
            return Finish(SearchStatus.InvalidRequest);
        }

        var pending = new Stack<string>();
        pending.Push(root);
        Notify(true);
        try
        {
            while (pending.TryPop(out var directory))
            {
                cancellationToken.ThrowIfCancellationRequested();
                IEnumerator<FileSystemInfo> iterator;
                try { iterator = source.Enumerate(directory).GetEnumerator(); }
                catch (Exception ex) when (IsFileSystemFailure(ex))
                {
                    errors.Add(new(directory, ex is UnauthorizedAccessException ? "AccessDenied" : "EnumerationFailed", ex.Message));
                    Notify();
                    continue;
                }
                using (iterator)
                {
                    while (true)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        FileSystemInfo entry;
                        try
                        {
                            if (!iterator.MoveNext()) break;
                            entry = iterator.Current;
                        }
                        catch (Exception ex) when (IsFileSystemFailure(ex))
                        {
                            errors.Add(new(directory, "EnumerationFailed", ex.Message));
                            break;
                        }
                        inspected++;
                        FileAttributes attributes;
                        try
                        {
                            attributes = entry.Attributes;
                            if ((int)attributes == -1) throw new FileNotFoundException("Entry disappeared during enumeration.", entry.FullName);
                        }
                        catch (Exception ex) when (IsFileSystemFailure(ex))
                        {
                            errors.Add(new(entry.FullName, "MetadataFailed", ex.Message));
                            Notify();
                            continue;
                        }
                        if (!options.IncludeHidden && attributes.HasFlag(FileAttributes.Hidden)) { Notify(); continue; }
                        var isDirectory = attributes.HasFlag(FileAttributes.Directory);
                        var isReparse = attributes.HasFlag(FileAttributes.ReparsePoint);
                        var traversable=!isReparse;
                        if(isReparse)
                        {
                            try { traversable=ProviderEntries.Inspect(entry.FullName,attributes) is EntryAvailability.Local or EntryAvailability.OnDemand or EntryAvailability.CloudDirectory; }
                            catch(Exception ex) when(IsFileSystemFailure(ex)) { errors.Add(new(entry.FullName,"Unavailable",ex.Message)); }
                            if(isDirectory&&!traversable)errors.Add(new(entry.FullName,"Skipped","Unsafe or unknown directory reparse point was not traversed."));
                        }
                        if (isDirectory && options.Recursive && traversable) pending.Push(entry.FullName);
                        var type = isDirectory ? EntryType.Directory : EntryType.File;
                        var selected = isDirectory ? options.ResultTypes.HasFlag(ResultTypes.Directories)
                            : options.ResultTypes.HasFlag(ResultTypes.Files);
                        if (!selected)
                        { Notify(); continue; }

                        var name = TextNormalizer.Normalize(entry.Name, options.NormalizeAccents);
                        var matched = new List<string>();
                        for (var i = 0; i < matchers.Count; i++)
                        {
                            if ((i & 31) == 0) cancellationToken.ThrowIfCancellationRequested();
                            var matcher = matchers[i];
                            if (disabled.Contains(matcher.Term)) continue;
                            try
                            {
                                if (matcher.IsMatchNormalized(name, type)) matched.Add(matcher.Term);
                            }
                            catch (RegexMatchTimeoutException ex)
                            {
                                // Disable this term to bound repeated timeouts over a large tree.
                                disabled.Add(matcher.Term);
                                errors.Add(new(entry.FullName, "RegexTimeout", ex.Message, matcher.Term));
                            }
                        }
                        string? exclusion;
                        try { exclusion=nameFilter!.ExclusionReason(entry.Name,entry.Extension,type); }
                        catch(RegexMatchTimeoutException ex) { errors.Add(new(entry.FullName,"NegativeRegexTimeout",ex.Message));return Finish(SearchStatus.CompletedWithErrors); }
                        if(exclusion is not null && matched.Count>0)
                        {
                            exclusions.Add(new(entry.FullName,exclusion,matched.AsReadOnly()));
                            filteredCount++;foreach(var term in matched)filteredTerms[term]=filteredTerms.GetValueOrDefault(term)+1;
                            Notify();continue;
                        }
                        if (matched.Count > 0 && paths.Add(entry.FullName))
                        {
                            long? size = null;
                            DateTimeOffset? modified = null;
                            try
                            {
                                // Enumeration already cached these attributes. Never open document contents.
                                if (!isReparse)
                                {
                                    modified = new DateTimeOffset(DateTime.SpecifyKind(entry.LastWriteTimeUtc, DateTimeKind.Utc));
                                    if (!isDirectory) size = ((FileInfo)entry).Length;
                                }
                            }
                            catch (Exception ex) when (IsFileSystemFailure(ex))
                            { errors.Add(new(entry.FullName, "MetadataFailed", ex.Message)); }
                            var result = new SearchResult(entry.Name, entry.FullName, Path.GetRelativePath(root, entry.FullName),
                                isDirectory ? "" : entry.Extension, type, size, modified, matched.AsReadOnly());
                            foreach (var term in matched) counts[term]++;
                            results.Add(result);
                            onResult?.Invoke(result);
                        }
                        Notify();
                    }
                }
            }
            if (cancellationToken.IsCancellationRequested) status = SearchStatus.Cancelled;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        { status = SearchStatus.Cancelled; }
        return Finish(status);
    }

    private static bool IsFileSystemFailure(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or SecurityException;
}

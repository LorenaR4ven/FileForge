using System.Diagnostics;
using FileForge.Core.Models;
using FileForge.Core.Transfers;

namespace FileForge.Infrastructure.Transfers;

public sealed partial class FileTransferService
{
    public Task<TransferReport> ExecuteAsync(TransferPlan plan, bool replacementConfirmed = false,
        ConflictResolver? resolveConflict = null, IProgress<TransferProgress>? progress = null, CancellationToken cancellationToken = default)
        => Task.Run(() => ExecuteCoreAsync(plan, replacementConfirmed, resolveConflict, progress, cancellationToken));

    private async Task<TransferReport> ExecuteCoreAsync(TransferPlan plan, bool replacementConfirmed, ConflictResolver? resolve,
        IProgress<TransferProgress>? progress, CancellationToken token)
    {
        if (!issuedPlans.TryGetValue(plan, out var ticket)) throw new InvalidOperationException("Plan was not issued by this service. Generate a fresh preview.");
        if (!plan.CanExecute) throw new InvalidOperationException("Preview has no executable items or an invalid destination.");
        if (plan.ConflictPolicy == ConflictPolicy.Replace && !replacementConfirmed) throw new InvalidOperationException("Explicit replacement confirmation is required.");
        if (!ExecutionGate.Wait(0)) throw new InvalidOperationException("Another FileForge copy is in progress. Wait for its report before starting a new operation.");
        Semaphore? sessionGate = null; var sessionAcquired = false;
        try
        {
            if (OperatingSystem.IsWindows())
            {
                sessionGate = new Semaphore(1, 1, @"Local\FileForge.CopyTransfers.v0.3");
                sessionAcquired = sessionGate.WaitOne(0);
                if (!sessionAcquired) throw new InvalidOperationException("Another FileForge instance is copying. Wait for its report.");
            }
            if (Interlocked.Exchange(ref ticket.Consumed, 1) != 0) throw new InvalidOperationException("Plan already executed. Generate a fresh preview.");
            var clock = Stopwatch.StartNew(); var results = new List<TransferItemResult>();
            var created = new HashSet<string>(TransferPaths.Comparer);
            var reserved = plan.Items.Select(x => x.Destination).ToHashSet(TransferPaths.Comparer);
            var blockedDirectories = new HashSet<string>(TransferPaths.Comparer);
            var expectedDestinations = new Dictionary<string, FileStamp>(TransferPaths.Comparer);
            ConflictDecision? remainingDecision = null;
            var estimatedBytes = plan.EstimatedBytes;
            long written = 0; var success = 0; var failures = 0; var skips = 0; var cancelled = false;
            foreach (var item in plan.Items)
            {
                if (token.IsCancellationRequested || cancelled) { cancelled = true; results.Add(new(item, item.Destination, TransferOutcome.NotProcessed, 0, "Cancelled before this item; completed copies are retained.")); continue; }
                string? temporary = null; var ownsTemporary = false; var target = item.Destination; long itemBytes = 0;
                FileStream CreateTemporary(string name) { var stream = new FileStream(name, FileMode.CreateNew, FileAccess.Write, FileShare.None, 131072, FileOptions.Asynchronous | FileOptions.SequentialScan); ownsTemporary = true; return stream; }
                try
                {
                    if (item.Action is PlannedAction.Skip or PlannedAction.Unavailable or PlannedAction.InvalidDestination)
                    {
                        var unavailable = item.Action != PlannedAction.Skip;
                        results.Add(new(item, target, unavailable ? TransferOutcome.NotProcessed : TransferOutcome.Skipped, 0, item.Message)); skips += unavailable ? 0 : 1;
                        continue;
                    }
                    if (blockedDirectories.Any(x => TransferPaths.Inside(target, x))) throw new IOException("A parent directory was unavailable; its subtree cannot be copied.");
                    CheckSource(item);
                    CheckTarget(target);
                    if (item.Type == EntryType.Directory)
                    {
                        if (TransferPaths.Attributes(target) is { } attr && !attr.HasFlag(FileAttributes.Directory)) throw new IOException("File/directory conflict: directories are never replaced or deleted.");
                        var existed = Directory.Exists(target); EnsureDirectory(target);
                        results.Add(new(item, target, existed ? TransferOutcome.DirectoryUsed : TransferOutcome.DirectoryCreated, 0, item.Message));
                        continue;
                    }
                    var resolution = await ResolveTarget(item, target, false);
                    if (resolution.Cancel) throw new OperationCanceledException(token);
                    if (resolution.Skip) { skips++; results.Add(new(item, target, TransferOutcome.Skipped, 0, resolution.Message)); continue; }
                    target = resolution.Target;
                    EnsureDirectory(Path.GetDirectoryName(target)!);
                    CheckTarget(target); CheckSource(item); token.ThrowIfCancellationRequested();
                    temporary = Path.Combine(Path.GetDirectoryName(target)!, ".fileforge-" + Guid.NewGuid().ToString("N") + ".tmp");
                    // CreateNew plus an exclusive handle owns exactly this temporary file.
                    await using (var output = CreateTemporary(temporary))
                    await using (var input = new FileStream(item.Source, FileMode.Open, FileAccess.Read, FileShare.Read, 131072, FileOptions.Asynchronous | FileOptions.SequentialScan))
                    {
                        var buffer = new byte[131072]; var lastUpdate = TimeSpan.FromMilliseconds(-100);
                        while (true)
                        {
                            var read = await input.ReadAsync(buffer.AsMemory(), token).ConfigureAwait(false);
                            if (read == 0) break;
                            await output.WriteAsync(buffer.AsMemory(0, read), token).ConfigureAwait(false);
                            itemBytes += read; written += read;
                            if (clock.Elapsed - lastUpdate >= TimeSpan.FromMilliseconds(100)) { Publish(item.Source, itemBytes, item.Size); lastUpdate = clock.Elapsed; }
                        }
                        await output.FlushAsync(token).ConfigureAwait(false);
                        output.Flush(true);
                        CheckSource(item);
                        if (item.Size != itemBytes) throw new IOException("Source length changed during copy; definitive destination was not modified.");
                    }
                    File.SetLastWriteTimeUtc(temporary, item.LastWriteUtc!.Value);
                    token.ThrowIfCancellationRequested(); CheckTarget(target);
                    // Recheck after streaming: a conflict may have appeared while the temporary was written.
                    var final = await ResolveTarget(item, target, true, resolution.ReplaceStamp);
                    if (final.Cancel) throw new OperationCanceledException(token);
                    if (final.Skip) { skips++; results.Add(new(item, target, TransferOutcome.Skipped, itemBytes, final.Message)); continue; }
                    target = final.Target;
                    token.ThrowIfCancellationRequested(); CheckTarget(target); CheckSource(item);
                    if (File.Exists(target) && TransferPaths.SamePhysicalFile(item.Source, target)) throw new IOException("Source/destination identify the same file.");
                    var replaced = final.ReplaceStamp is not null;
                    if (replaced)
                    {
                        if (TransferPaths.Stamp(target) != final.ReplaceStamp) throw new IOException("Destination changed immediately before replacement. Generate another preview.");
                        // No delete-then-copy fallback. Unsupported providers fail while retaining the old file.
                        File.Replace(temporary, target, null);
                    }
                    else File.Move(temporary, target, false);
                    temporary = null; success++;
                    expectedDestinations[target] = TransferPaths.Stamp(target);
                    var renamed = !TransferPaths.Same(target, item.Destination) || item.Action == PlannedAction.Rename;
                    results.Add(new(item, target, replaced ? TransferOutcome.Replaced : renamed ? TransferOutcome.Renamed : TransferOutcome.Copied, itemBytes, item.Message));
                }
                catch (OperationCanceledException)
                {
                    cancelled = true;
                    results.Add(new(item, target, TransferOutcome.NotProcessed, itemBytes, "Cancelled; incomplete temporary copy removed where possible. Earlier successful copies/replacements are retained; no rollback."));
                }
                catch (Exception ex) when (Recoverable(ex))
                {
                    failures++;
                    if (item.Type == EntryType.Directory) blockedDirectories.Add(target);
                    results.Add(new(item, target, TransferOutcome.Failed, itemBytes, ex.Message));
                }
                finally
                {
                    if (temporary is not null && ownsTemporary)
                    {
                        try
                        {
                            // Only the unique temporary name generated/created by this iteration is eligible for cleanup.
                            CheckTarget(temporary);
                            if (File.Exists(temporary)) File.Delete(temporary);
                        }
                        catch (Exception ex) when (Recoverable(ex))
                        {
                            failures++;
                            var last = results[^1]; results[^1] = last with { Outcome = TransferOutcome.Failed, Message = last.Message + " Temporary cleanup failed: " + temporary + " | " + ex.Message };
                        }
                    }
                    Publish(item.Source, itemBytes, item.Size);
                }
            }
            var status = cancelled ? TransferStatus.Cancelled : failures == results.Count && failures > 0 ? TransferStatus.Failed
                : results.Any(x => x.Outcome is TransferOutcome.Failed or TransferOutcome.Skipped or TransferOutcome.NotProcessed) ? TransferStatus.CompletedWithWarnings : TransferStatus.Completed;
            return new(plan.Destination, status, results.AsReadOnly(), written, clock.Elapsed, created.Count);

            void Publish(string current, long bytes, long? size) => progress?.Report(new(results.Count, plan.Items.Count, current, bytes, size,
                written, estimatedBytes, success, failures, skips, clock.Elapsed));
            void CheckTarget(string path)
            {
                if (!TransferPaths.Inside(TransferPaths.Full(path), plan.Destination)) throw new IOException("Target escapes the authorized destination.");
                TransferPaths.CheckAncestors(path, true);
            }
            void EnsureDirectory(string path)
            {
                CheckTarget(path);
                var absent = new Stack<string>(); string? current = path;
                while (current is not null && !Directory.Exists(current))
                {
                    TransferPaths.CheckAncestors(current, true);
                    absent.Push(current); current = Path.GetDirectoryName(current);
                }
                if (current is null) throw new IOException("Destination volume/share is unavailable.");
                while (absent.Count > 0)
                {
                    token.ThrowIfCancellationRequested(); var directory = absent.Pop();
                    if (!TransferPaths.Inside(directory, plan.Destination) && !TransferPaths.Inside(plan.Destination, directory)) throw new IOException("Directory creation escaped authorized destination ancestry.");
                    TransferPaths.CheckAncestors(directory, true);
                    Directory.CreateDirectory(directory); created.Add(directory);
                }
            }
            async Task<Resolution> ResolveTarget(TransferItem item, string desired, bool afterCopy, FileStamp? alreadyAuthorized = null)
            {
                CheckTarget(desired);
                var attr = TransferPaths.Attributes(desired);
                if (attr is null) return new(desired, false, false, null, "");
                if (attr.Value.HasFlag(FileAttributes.Directory)) return new(desired, true, false, null, "File/directory conflict; directory retained.");
                if (TransferPaths.SamePhysicalFile(item.Source, desired)) throw new IOException("Source and destination identify the same file (including hard links).");
                var stamp = TransferPaths.Stamp(desired);
                if (afterCopy && alreadyAuthorized is not null && stamp == alreadyAuthorized) return new(desired, false, false, stamp, "");
                if (plan.ConflictPolicy == ConflictPolicy.Skip) return new(desired, true, false, null, "Existing file retained (including conflicts appearing after preview).");
                if (plan.ConflictPolicy == ConflictPolicy.KeepBoth) return new(TransferPaths.Unique(desired, reserved), false, false, null, "New copy renamed.");
                // An expected destination produced earlier by this operation is also a documented intra-plan collision.
                var known = item.ExistingDestination == stamp || expectedDestinations.TryGetValue(desired, out var expected) && expected == stamp;
                if (plan.ConflictPolicy == ConflictPolicy.Replace && replacementConfirmed && known && !afterCopy) return new(desired, false, false, stamp, "Confirmed replacement.");
                var canReplace = true;
                var decision = remainingDecision;
                if (decision is null)
                {
                    if (resolve is null) return new(desired, true, false, null, "Conflict requires a decision; no resolver provided, so existing file is retained.");
                    decision = await resolve(new(item, desired, known ? "Existing destination or planned name collision." : "Destination appeared or changed after preview; renewed confirmation is required.", canReplace), token).ConfigureAwait(false);
                    if (decision.ApplyToRemaining && decision.Choice != ConflictChoice.Cancel) remainingDecision = decision;
                }
                return decision.Choice switch
                {
                    ConflictChoice.Cancel => new(desired, false, true, null, "Cancelled by conflict decision."),
                    ConflictChoice.Replace => new(desired, false, false, stamp, "Explicit conflict replacement."),
                    ConflictChoice.KeepBoth => new(TransferPaths.Unique(desired, reserved), false, false, null, "New copy renamed."),
                    _ => new(desired, true, false, null, "Conflict skipped by decision.")
                };
            }
        }
        finally { if (sessionAcquired) sessionGate!.Release(); sessionGate?.Dispose(); ExecutionGate.Release(); }
    }
    private sealed record Resolution(string Target, bool Skip, bool Cancel, FileStamp? ReplaceStamp, string Message);
    private static void CheckSource(TransferItem item)
    {
        TransferPaths.CheckAncestors(item.Source, false);
        var attributes = File.GetAttributes(item.Source); TransferPaths.SafeAttributes(attributes);
        if (attributes.HasFlag(FileAttributes.Directory) != (item.Type == EntryType.Directory)) throw new IOException("Source type changed after preview.");
        if (item.Type == EntryType.Directory && Directory.GetLastWriteTimeUtc(item.Source) != item.LastWriteUtc) throw new IOException("Directory changed after preview. Generate a fresh preview.");
        if (item.Type == EntryType.File && TransferPaths.Stamp(item.Source) != new FileStamp(item.Size!.Value, item.LastWriteUtc!.Value))
            throw new IOException("Source size or last-write time changed after preview. Generate a fresh search/preview.");
    }
}
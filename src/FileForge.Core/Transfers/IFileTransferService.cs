namespace FileForge.Core.Transfers;

public interface ITransferPlanner
{
    Task<TransferPlan> PlanAsync(TransferRequest request, CancellationToken cancellationToken = default);
}
public interface ITransferExecutor
{
    Task<TransferReport> ExecuteAsync(TransferPlan plan, bool replacementConfirmed = false,
        ConflictResolver? resolveConflict = null, IProgress<TransferProgress>? progress = null, CancellationToken cancellationToken = default);
}
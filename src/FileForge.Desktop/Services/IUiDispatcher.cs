namespace FileForge.Desktop.Services;

public interface IUiDispatcher
{
    Task InvokeAsync(Action action);
}

public sealed class WpfUiDispatcher(System.Windows.Threading.Dispatcher dispatcher) : IUiDispatcher
{
    public Task InvokeAsync(Action action) => dispatcher.CheckAccess()
        ? RunHere(action) : dispatcher.InvokeAsync(action, System.Windows.Threading.DispatcherPriority.Background).Task;
    private static Task RunHere(Action action) { action(); return Task.CompletedTask; }
}

public interface ISourceValidator
{
    Task<string?> ValidateAsync(string path, CancellationToken cancellationToken);
}

public sealed class SourceValidator : ISourceValidator
{
    public Task<string?> ValidateAsync(string path, CancellationToken cancellationToken) => Task.Run(() =>
    {
        cancellationToken.ThrowIfCancellationRequested();
        try
        {
            var attributes = File.GetAttributes(Path.GetFullPath(path));
            if (!attributes.HasFlag(FileAttributes.Directory)) return "Search location must be a folder.";
            if (attributes.HasFlag(FileAttributes.ReparsePoint)) return "This folder is a reparse point. Choose its physical target; virtualized provider compatibility requires validation.";
            return null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException or System.Security.SecurityException)
        { return "Cannot access the search location: " + ex.Message; }
    }, cancellationToken);
}

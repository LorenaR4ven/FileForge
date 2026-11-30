using System.ComponentModel;
using System.Windows;
using FileForge.Core.Transfers;
using FileForge.Desktop.ViewModels;
using Microsoft.Win32;

namespace FileForge.Desktop.Views;

public partial class TransferWindow : Window
{
    private TransferViewModel Model => (TransferViewModel)DataContext;
    public TransferWindow() { InitializeComponent(); FileForge.Desktop.Services.WindowsWindowStyle.UseDarkCaption(this); }
    private void Browse(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose copy destination", Multiselect = false };
        if (dialog.ShowDialog(this) == true) Model.Destination = dialog.FolderName;
    }
    public bool ConfirmReplace(int count) => MessageBox.Show(this,
        $"Preview identifies {count:N0} file(s) that may be replaced. Existing files remain until the new copy is complete. Conflicts appearing or changing after preview require another decision.\n\nCompleted replacements/copies are retained after cancellation. There is no automatic rollback.\n\nAllow these replacements?", "Confirm file replacement", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
    public async Task<ConflictDecision> ResolveAsync(TransferConflict conflict, CancellationToken token)
    {
        return await Dispatcher.InvokeAsync(() =>
        {
            token.ThrowIfCancellationRequested();
            var dialog = new ConflictWindow(conflict) { Owner = this };
            using var registration = token.Register(() => Dispatcher.BeginInvoke(() => { if (dialog.IsVisible) dialog.Close(); }));
            dialog.ShowDialog(); return dialog.Decision;
        });
    }
    private void CloseWindow(object sender, RoutedEventArgs e) => Close();
    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (!Model.IsBusy) return;
        e.Cancel = true;
        if (Model.CancelCommand.CanExecute(null)) Model.CancelCommand.Execute(null);
    }
}
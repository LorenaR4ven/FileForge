using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using FileForge.Desktop.ViewModels;
using Microsoft.Win32;

namespace FileForge.Desktop;
public partial class MainWindow : Window
{
    private bool closeWhenFinished;
    private readonly FileForge.Infrastructure.Transfers.FileTransferService transfers = new();
    public MainWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) =>
        {
            var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            var dark = 1;
            _ = DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int));
        };
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is MainViewModel old) { old.Finished -= OnFinished; old.Workspace.PropertyChanged -= WorkspaceChanged; old.Results.CopyToFolderRequested -= OpenTransfer; }
            if (e.NewValue is MainViewModel next) { next.Finished += OnFinished; next.Workspace.PropertyChanged += WorkspaceChanged; next.Results.CopyToFolderRequested += OpenTransfer; ApplySidebarLayout(next); }
        };
    }
    public void FocusSearchInput() => SearchInputs.FocusSearchInput();
    private void OpenTransfer()
    {
        if (DataContext is not MainViewModel { IsBusy: false, ExecutedRequest: not null } main) return;
        var dialog = new Views.TransferWindow { Owner = this };
        var terms = main.Report?.Terms.Select(x => x.Term) ?? FileForge.Core.Validation.TermInput.Prepare(main.ExecutedRequest.Terms, main.ExecutedRequest.Options).Where(x => x.Status == FileForge.Core.Models.InputStatus.Valid).Select(x => x.Value);
        using var model = new TransferViewModel(transfers, transfers, main.Results, main.ExecutedRequest.SourcePath, terms,
            new Services.WindowsResultActions(), dialog.ConfirmReplace, dialog.ResolveAsync);
        model.QuickCopy=true;
        dialog.DataContext = model; dialog.ShowDialog();
    }
    private void WorkspaceChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(WorkspaceViewModel.IsSidebarOpen) && DataContext is MainViewModel main) ApplySidebarLayout(main);
    }
    private void ApplySidebarLayout(MainViewModel main)
    {
        if (main.Workspace.IsSidebarOpen)
        {
            SidebarColumn.MinWidth = 240;
            SidebarColumn.Width = new GridLength(main.Workspace.SidebarWidth);
            SplitterColumn.Width = new GridLength(5);
            SidebarHost.Visibility = SidebarSplitter.Visibility = Visibility.Visible;
            CollapsedRail.Visibility = Visibility.Collapsed;
        }
        else
        {
            if (SidebarColumn.ActualWidth >= 240) main.Workspace.SidebarWidth = SidebarColumn.ActualWidth;
            SidebarColumn.MinWidth = 0; SidebarColumn.Width = new GridLength(48);
            SplitterColumn.Width = new GridLength(0);
            SidebarHost.Visibility = SidebarSplitter.Visibility = Visibility.Collapsed;
            CollapsedRail.Visibility = Visibility.Visible;
        }
    }
    private void SidebarResizeCompleted(object sender, System.Windows.Controls.Primitives.DragCompletedEventArgs e)
    {
        if (DataContext is MainViewModel main && main.Workspace.IsSidebarOpen) main.Workspace.SidebarWidth = SidebarColumn.ActualWidth;
    }
    private void BrowseFolder(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose search location", Multiselect = false };
        if (dialog.ShowDialog(this) == true && DataContext is MainViewModel main) main.Configuration.SourcePath = dialog.FolderName;
    }
    private void WindowClosing(object? sender, CancelEventArgs e)
    {
        if (DataContext is not MainViewModel { IsBusy: true } main) return;
        e.Cancel = true; closeWhenFinished = true;
        if (main.CancelCommand.CanExecute(null)) main.CancelCommand.Execute(null);
    }
    private void OnFinished() { if (closeWhenFinished) Close(); }
    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);
}

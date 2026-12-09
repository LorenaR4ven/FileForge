using System.ComponentModel;
using System.Windows;
using FileForge.Core.Transfers;
using FileForge.Desktop.ViewModels;
using Microsoft.Win32;

namespace FileForge.Desktop.Views;

public partial class TransferWindow : Window
{
    private TransferViewModel Model => (TransferViewModel)DataContext;
    private bool? compact;
    public TransferWindow()
    {
        InitializeComponent();FileForge.Desktop.Services.WindowsWindowStyle.UseDarkCaption(this);
        DataContextChanged+=(_,args)=>
        {
            if(args.OldValue is TransferViewModel previous)previous.PropertyChanged-=ModeChanged;
            if(args.NewValue is TransferViewModel next){next.PropertyChanged+=ModeChanged;compact=null;ApplyMode();}
        };
        Closed+=(_,_)=>{if(DataContext is TransferViewModel model)model.PropertyChanged-=ModeChanged;};
    }
    private void ModeChanged(object? sender,PropertyChangedEventArgs args){if(args.PropertyName==nameof(TransferViewModel.ShowDetails))ApplyMode();}
    private void ApplyMode()
    {
        var desired=!Model.ShowDetails;if(compact==desired)return;compact=desired;
        // Update native minimum first; simultaneous bindings can coerce the height against the previous minimum.
        MinHeight=Model.PreferredMinimumHeight;Height=Model.PreferredWindowHeight;
    }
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
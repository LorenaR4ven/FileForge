using System.Windows;
using FileForge.Core.Transfers;
namespace FileForge.Desktop.Views;
public partial class ConflictWindow : Window
{
    public ConflictDecision Decision { get; private set; } = new(ConflictChoice.Cancel);
    public ConflictWindow(TransferConflict conflict)
    {
        InitializeComponent(); FileForge.Desktop.Services.WindowsWindowStyle.UseDarkCaption(this); Details.Text = $"{conflict.Reason}\n\nSource: {conflict.Item.Source}\nDestination: {conflict.Destination}";
        ReplaceButton.IsEnabled = conflict.CanReplace;
    }
    private void Choose(ConflictChoice choice) { Decision = new(choice, ApplyAll.IsChecked == true); DialogResult = true; }
    private void Skip(object sender, RoutedEventArgs e) => Choose(ConflictChoice.Skip);
    private void KeepBoth(object sender, RoutedEventArgs e) => Choose(ConflictChoice.KeepBoth);
    private void Replace(object sender, RoutedEventArgs e) => Choose(ConflictChoice.Replace);
    private void Cancel(object sender, RoutedEventArgs e) => Choose(ConflictChoice.Cancel);
}
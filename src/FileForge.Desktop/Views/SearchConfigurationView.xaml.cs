using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FileForge.Desktop.Views;
public partial class SearchConfigurationView : UserControl
{
    public SearchConfigurationView()
    {
        InitializeComponent();
        LostKeyboardFocus += (_, e) =>
        {
            if (e.OriginalSource is TextBox textBox) textBox.GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        };
    }
    public void FocusSearchInput()
    {
        var input = DataContext is ViewModels.SearchConfigurationViewModel { IsBulk: true } ? BulkTermsBox : SingleTermBox;
        input.Focus(); Keyboard.Focus(input);
    }
    private void ResizeBulkEditor(object sender, System.Windows.Controls.Primitives.DragDeltaEventArgs e)
    {
        if (Window.GetWindow(this)?.DataContext is ViewModels.MainViewModel main)
            main.Workspace.BulkEditorHeight += e.VerticalChange;
    }
    private void SearchInputKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        var bulk = ReferenceEquals(sender, BulkTermsBox);
        if (bulk && !Keyboard.Modifiers.HasFlag(ModifierKeys.Control)) return;
        ((TextBox)sender).GetBindingExpression(TextBox.TextProperty)?.UpdateSource();
        if (Window.GetWindow(this)?.DataContext is ViewModels.MainViewModel main && main.SearchCommand.CanExecute(null))
            main.SearchCommand.Execute(null);
        e.Handled = true;
    }
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using FileForge.Desktop.ViewModels;

namespace FileForge.Desktop.Views;
public partial class ResultsView : UserControl
{
    private bool syncing;
    private ResultsViewModel? Model => DataContext as ResultsViewModel;
    public ResultsView()
    {
        InitializeComponent();
        DataContextChanged += (_, e) =>
        {
            if (e.OldValue is ResultsViewModel old) old.SelectionChanged -= SyncTableSelection;
            if (e.NewValue is ResultsViewModel next) next.SelectionChanged += SyncTableSelection;
        };
        IsVisibleChanged += (_, _) => SyncTableSelection();
        ResultsGrid.IsVisibleChanged += (_, _) => SyncTableSelection();
    }
    private void ResultsKeyDown(object sender, KeyEventArgs e)
    {
        if (Keyboard.FocusedElement is TextBoxBase || Ancestor<TextBoxBase>(Keyboard.FocusedElement as DependencyObject) is not null) return;
        if (e.Key == Key.A && Keyboard.Modifiers.HasFlag(ModifierKeys.Control))
        { Model?.SelectVisibleCommand.Execute(null); e.Handled = true; }
        else if (e.Key == Key.C && Keyboard.Modifiers == ModifierKeys.Control && Model?.CopyFilesCommand.CanExecute(null) == true)
        { Model.CopyFilesCommand.Execute(null); e.Handled = true; }
        else if (e.Key == Key.Space && Model?.IsGrouped == true && GroupedList.SelectedItem is ResultItemViewModel item)
        { Model.ToggleRow(item); e.Handled = true; }
        else if (e.Key == Key.Enter && (Model?.IsGrouped == true ? GroupedList.SelectedItem : ResultsGrid.SelectedItem) is ResultItemViewModel open)
        { Model?.OpenCommand.Execute(open); e.Handled = true; }
    }
    private void OpenSelectionMenu(object sender, RoutedEventArgs e)
    {
        if (sender is Button { ContextMenu: not null } button)
        { button.ContextMenu.PlacementTarget = button; button.ContextMenu.IsOpen = true; }
    }
    private void GroupedRowMouseDown(object sender, MouseButtonEventArgs e)
    {
        var container = Ancestor<ListBoxItem>(e.OriginalSource as DependencyObject);
        if (Model is null || container?.DataContext is not ResultItemViewModel item) return;
        var checkBox = Ancestor<CheckBox>(e.OriginalSource as DependencyObject);
        var index = GroupedList.ItemContainerGenerator.IndexFromContainer(container);
        GroupedList.SelectedIndex = index;
        if (checkBox is not null)
        {
            checkBox.Focus(); Model.ToggleRow(item); e.Handled = true; return;
        }
        container.Focus();
        var fileRows = Model.GroupedRows.OfType<ResultItemViewModel>().ToArray();
        var fileIndex = Model.GroupedRows.Take(index).OfType<ResultItemViewModel>().Count();
        Model.SelectRow(item, fileRows, Keyboard.Modifiers.HasFlag(ModifierKeys.Control), Keyboard.Modifiers.HasFlag(ModifierKeys.Shift), fileIndex);
        e.Handled = true;
        if (e.ClickCount == 2) Model.OpenCommand.Execute(item);
    }
    private void TableSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (syncing || Model is null || Model.IsProjecting || !ResultsGrid.IsVisible) return;
        Model.SetRowSelection(e.AddedItems.OfType<ResultItemViewModel>(), e.RemovedItems.OfType<ResultItemViewModel>());
    }
    private void SyncTableSelection()
    {
        if (Model is null || syncing) return;
        syncing = true;
        try
        {
            var desired = Model.VisibleResults.Where(x => x.IsSelected).ToHashSet();
            if (desired.Count == ResultsGrid.Items.Count) { ResultsGrid.SelectAll(); return; }
            if (desired.Count == 0) { ResultsGrid.UnselectAll(); return; }
            var current = ResultsGrid.SelectedItems.OfType<ResultItemViewModel>().ToHashSet();
            foreach (var existing in current)
                if (!desired.Contains(existing)) ResultsGrid.SelectedItems.Remove(existing);
            foreach (var item in desired) if (!current.Contains(item)) ResultsGrid.SelectedItems.Add(item);
        }
        finally { syncing = false; }
    }
    private void SelectionCheckBoxClicked(object sender, RoutedEventArgs e) { SyncTableSelection(); e.Handled = true; }
    private void SelectionCheckBoxMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (sender is CheckBox { DataContext: ResultItemViewModel item } box)
        {
            e.Handled = true;
            box.Focus();
            Model?.ToggleRow(item);
            SyncTableSelection();
        }
    }
    private void OpenOnDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (Ancestor<ButtonBase>(e.OriginalSource as DependencyObject) is not null) return;
        var element = Ancestor<FrameworkElement>(e.OriginalSource as DependencyObject);
        if (element?.DataContext is ResultItemViewModel item) { Model?.OpenCommand.Execute(item); e.Handled = true; }
    }
    private static T? Ancestor<T>(DependencyObject? current) where T : DependencyObject
    {
        while (current is not null)
        {
            if (current is T match) return match;
            current = current is Visual || current is System.Windows.Media.Media3D.Visual3D
                ? VisualTreeHelper.GetParent(current) : LogicalTreeHelper.GetParent(current);
        }
        return null;
    }
}

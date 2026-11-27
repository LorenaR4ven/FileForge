using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using FileForge.Core.Models;
using FileForge.Desktop.ViewModels;
using FileForge.Desktop.Controls;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls.Primitives;

namespace FileForge.Desktop.Tests;

public sealed class WpfSmokeTests
{
    [Fact]
    public async Task NativeWindowLoadsAndVirtualizesBothViewsAtSyntheticScales()
    {
        var complete = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            app.InitializeComponent();
            Dispatcher.CurrentDispatcher.BeginInvoke(async () =>
            {
                MainWindow? window = null;
                var bindingErrors = new StringBuilder();
                using var listener = new TextWriterTraceListener(new StringWriter(bindingErrors));
                PresentationTraceSources.DataBindingSource.Listeners.Add(listener);
                PresentationTraceSources.DataBindingSource.Switch.Level = SourceLevels.Error;
                try
                {
                    var main = Data.CreateMain(new StubEngine());
                    window = new MainWindow { DataContext = main, Width = 1240, Height = 820 };
                    window.Show();
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    var extensionControl = Descendants<Views.ExtensionSelectorView>(window).Single();
                    main.Configuration.Target = ResultTypes.Directories;
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    Assert.False(extensionControl.IsEnabled);
                    main.Configuration.Target = ResultTypes.Files;
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    Assert.True(extensionControl.IsEnabled);
                    await VerifyRefinedControls(window, main, extensionControl);
                    var request = new SearchRequest(Data.Root, Enumerable.Range(0, 100).Select(x => (string?)x.ToString("D3")).ToArray(), new());
                    var measurements = new List<object>();
                    var views = Descendants<Views.ResultsView>(window).Single();
                    var grouped = (ListBox)views.FindName("GroupedList");
                    var table = (DataGrid)views.FindName("ResultsGrid");
                    foreach (var count in new[] { 100, 1000, 10000 })
                    {
                        main.Results.Begin(request, true);
                        var results = Enumerable.Range(0, count).Select(i => Data.File($"{i % 100:D3} - Product {i:D5}.png", (i % 100).ToString("D3"))).ToArray();
                        var watch = Stopwatch.StartNew();
                        main.Results.Complete(Data.Report(request, results));
                        window.UpdateLayout();
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        var groupedMs = watch.Elapsed.TotalMilliseconds;
                        var groupedContainers = Descendants<ListBoxItem>(grouped).Count();
                        Assert.InRange(groupedContainers, 1, Math.Min(99, grouped.Items.Count - 1));
                        grouped.ScrollIntoView(grouped.Items[^1]);
                        window.UpdateLayout();
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        Assert.NotNull(grouped.ItemContainerGenerator.ContainerFromIndex(grouped.Items.Count - 1));
                        Assert.True(Descendants<ListBoxItem>(grouped).Count() < grouped.Items.Count);
                        main.Results.SelectAllCommand.Execute(null);
                        watch.Restart(); main.Results.IsGrouped = false;
                        window.UpdateLayout(); await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        var listMs = watch.Elapsed.TotalMilliseconds;
                        var listContainers = Descendants<DataGridRow>(table).Count();
                        Assert.InRange(listContainers, 1, Math.Min(99, count - 1));
                        table.ScrollIntoView(table.Items[^1]); window.UpdateLayout();
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        Assert.NotNull(table.ItemContainerGenerator.ContainerFromIndex(table.Items.Count - 1));
                        Assert.Equal(count, main.Results.SelectedFiles);
                        main.Results.FilterName = "NO_MATCH"; window.UpdateLayout();
                        Assert.Equal(count, main.Results.HiddenSelected);
                        main.Results.ClearFiltersCommand.Execute(null);
                        Assert.Equal(count, main.Results.SelectedFiles);
                        measurements.Add(new { Results = count, GroupedRows = count + 100, GroupedContainers = groupedContainers,
                            ListContainers = listContainers, GroupedLoadMilliseconds = groupedMs, ListSwitchMilliseconds = listMs,
                            DpiScale = VisualTreeHelper.GetDpi(window).DpiScaleX });
                    }
                    window.Width = 900; window.Height = 620; window.UpdateLayout();
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    Assert.True(window.ActualWidth >= window.MinWidth);
                    listener.Flush();
                    Assert.True(bindingErrors.Length == 0, bindingErrors.ToString());
                    var output = Environment.GetEnvironmentVariable("FILEFORGE_UI_METRICS");
                    if (!string.IsNullOrWhiteSpace(output)) File.WriteAllText(output, JsonSerializer.Serialize(measurements, new JsonSerializerOptions { WriteIndented = true }));
                    complete.SetResult();
                }
                catch (Exception ex) { complete.TrySetException(ex); }
                finally
                {
                    PresentationTraceSources.DataBindingSource.Listeners.Remove(listener);
                    window?.Close(); app.Shutdown();
                }
            });
            Dispatcher.Run();
        }) { IsBackground = true, Name = "FileForge WPF smoke STA" };
        thread.SetApartmentState(ApartmentState.STA); thread.Start();
        await complete.Task.WaitAsync(TimeSpan.FromSeconds(90), TestContext.Current.CancellationToken);
    }

    private static async Task VerifyRefinedControls(MainWindow window, MainViewModel main, Views.ExtensionSelectorView extensions)
    {
        var fileTypes = (DisclosureExpander)extensions.FindName("FileTypesExpander");
        var fileHeader = Descendants<DisclosureHeader>(fileTypes).First();
        Assert.False(fileTypes.IsExpanded);
        ToggleExpansion(fileHeader);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Assert.True(fileTypes.IsExpanded);
        var category = Descendants<DisclosureExpander>(extensions).First(x => x.Header?.ToString() == "Images");
        var header = Descendants<DisclosureHeader>(category).First();
        var check = (CheckBox)header.Template.FindName("PART_Selection", header);
        Assert.InRange(header.ActualHeight, 36, 60); Assert.True(check.ActualWidth >= 32);
        ToggleCheck(check);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Assert.False(category.IsExpanded); Assert.Equal(8, main.Configuration.Extensions.Selected.Count);
        Assert.Equal("8/8", header.Detail);
        ToggleExpansion(header);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Assert.True(category.IsExpanded); Assert.Equal(8, main.Configuration.Extensions.Selected.Count);
        main.Configuration.Extensions.Categories[0].Options[0].IsSelected = false;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Assert.Null(check.IsChecked); Assert.Equal("7/8", header.Detail);
        ToggleCheck(check);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Assert.True(category.IsExpanded); Assert.Empty(main.Configuration.Extensions.Selected);
        fileTypes.IsExpanded = false;

        main.Configuration.ModeIndex = 1; main.Configuration.BulkText = "044\n1294";
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var configView = Descendants<Views.SearchConfigurationView>(window).Single();
        var grip = (Thumb)configView.FindName("BulkResizeThumb");
        grip.RaiseEvent(new DragDeltaEventArgs(0, 60) { RoutedEvent = Thumb.DragDeltaEvent });
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Assert.Equal(210, main.Workspace.BulkEditorHeight);
        var column = (ColumnDefinition)window.FindName("SidebarColumn");
        column.Width = new GridLength(330); window.UpdateLayout();
        main.Workspace.ToggleSidebarCommand.Execute(null); window.UpdateLayout();
        Assert.Equal(48, column.ActualWidth, 0); Assert.Equal(330, main.Workspace.SidebarWidth, 0);
        main.Workspace.ToggleSidebarCommand.Execute(null); window.UpdateLayout();
        Assert.Equal(330, column.ActualWidth, 0); Assert.Equal("044\n1294", main.Configuration.BulkText);
        column.Width = new GridLength(285); main.Workspace.SidebarWidth = 285;
        main.Configuration.ModeIndex = 0;

        main.Workspace.IsAboutOpen = true;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Assert.StartsWith("FileForge 0.2.0", main.VersionText, StringComparison.Ordinal);
        main.Workspace.IsAboutOpen = false;

        var request = new SearchRequest(Data.Root, ["044", "Product", "missing"], new());
        main.Results.Begin(request, true);
        main.Results.Complete(Data.Report(request, [Data.File("044 Product.png", "044", "Product"), Data.File("044.ai", "044")]));
        window.UpdateLayout(); await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var resultsView = Descendants<Views.ResultsView>(window).Single();
        var list = (ListBox)resultsView.FindName("GroupedList");
        var groupHeader = Descendants<DisclosureHeader>(list).First(x => x.Title?.ToString() == "044");
        var groupCheck = (CheckBox)groupHeader.Template.FindName("PART_Selection", groupHeader);
        ToggleCheck(groupCheck);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Assert.Equal(2, main.Results.SelectedFiles); Assert.True(main.Results.Groups.First().IsExpanded);
        ToggleExpansion(groupHeader);
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Assert.False(main.Results.Groups.First().IsExpanded); Assert.Equal(2, main.Results.SelectedFiles);
        main.Results.IsFilterPanelOpen = true; main.Results.FilterTerm = "Product";
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Assert.True(main.Results.HasAdvancedFilters); Assert.Equal(1, main.Results.HiddenSelected);
        main.Results.IsFilterPanelOpen = false;
        Assert.Equal(2, main.Results.SelectedFiles);
        main.Results.ClearFiltersCommand.Execute(null);
        main.Results.ClearSelectionCommand.Execute(null);
        main.Results.IsGrouped = false;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        main.Results.IsGrouped = true;
    }

    private static void ToggleExpansion(DisclosureHeader header)
    {
        header.ApplyTemplate();
        var button = (ToggleButton)header.Template.FindName("PART_Expansion", header);
        var peer = new ToggleButtonAutomationPeer(button);
        ((IToggleProvider)peer.GetPattern(PatternInterface.Toggle)).Toggle();
    }
    private static void ToggleCheck(CheckBox check)
    {
        var peer = new CheckBoxAutomationPeer(check);
        ((IToggleProvider)peer.GetPattern(PatternInterface.Toggle)).Toggle();
    }

    private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match) yield return match;
            foreach (var nested in Descendants<T>(child)) yield return nested;
        }
    }
}

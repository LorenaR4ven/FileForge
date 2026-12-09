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
                    await main.ApplyStartupAsync(Services.StartupArguments.Parse(["--source",@"C:\Synthetic folder\Árvore 日本語"]));
                    window.FocusSearchInput();
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    var searchInputs=Descendants<Views.SearchConfigurationView>(window).Single();
                    Assert.True(((TextBox)searchInputs.FindName("SingleTermBox")).IsKeyboardFocused);
                    Assert.Equal(@"C:\Synthetic folder\Árvore 日本語",main.Configuration.SourcePath);
                    Assert.Null(main.ExecutedRequest);
                    main.Configuration.SourcePath=Data.Root;
                    var extensionFilters=Descendants<Views.ExtensionFiltersView>(searchInputs).Single();
                    var extensionControl=(Views.ExtensionSelectorView)extensionFilters.FindName("IncludeSelector");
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
                    main.Results.ShowThumbnails=true;main.Results.IsGrouped=true;window.UpdateLayout();await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    Assert.InRange(Descendants<ThumbnailGlyph>(grouped).Count(),1,99);
                    Assert.All(Descendants<ThumbnailGlyph>(grouped).Where(x=>x.IsVisible),x=>Assert.True(x.Width==64,$"Thumbnail context={x.DataContext?.GetType().Name} value={x.DataContext} loaded={x.IsLoaded} mode={x.UseThumbnail}" ));
                    Assert.Equal(10000,main.Results.SelectedFiles);
                    main.Results.IsGrouped=false;window.UpdateLayout();await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    Assert.InRange(Descendants<DataGridRow>(table).Count(),1,99);
                    Assert.All(Descendants<ThumbnailGlyph>(table).Where(x=>x.IsVisible),x=>Assert.True(x.UseThumbnail));
                    main.Results.ShowThumbnails=false;
                    await VerifyTransferWindow();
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
        var filters=main.Configuration.ExtensionFilters;
        filters.Include.CustomText="png jpg";filters.Include.AddCustomCommand.Execute(null);
        filters.Exclude.CustomText="png jpg psd";filters.Exclude.AddCustomCommand.Execute(null);
        var filterView=Descendants<Views.ExtensionFiltersView>(window).First(x=>ReferenceEquals(x.DataContext,filters));
        var ignoredView=(Views.ExtensionSelectorView)filterView.FindName("ExcludeSelector");
        var ignoredEditor=(DisclosureExpander)ignoredView.FindName("FileTypesExpander");
        Assert.Equal("Search these formats",fileTypes.Header);Assert.Equal("Ignore these formats",ignoredEditor.Header);
        fileTypes.IsExpanded=true;await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        ignoredEditor.IsExpanded=true;await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);Assert.False(fileTypes.IsExpanded);
        ignoredEditor.IsExpanded=false;window.UpdateLayout();await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        var notice=(Border)filterView.FindName("ConflictNotice");Assert.True(notice.IsVisible);
        var imageDirectory=Environment.GetEnvironmentVariable("FILEFORGE_EXTENSION_UI_PREVIEW");
        if(!string.IsNullOrWhiteSpace(imageDirectory))CaptureFilterPreview(filterView,Path.Combine(imageDirectory,"extension-conflict.png"));
        var resolve=(Button)filterView.FindName("ResolveConflictButton");var peer=new ButtonAutomationPeer(resolve);
        ((IInvokeProvider)peer.GetPattern(PatternInterface.Invoke)).Invoke();await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        Assert.False(filters.HasConflicts);Assert.False(notice.IsVisible);Assert.Equal(new[]{"psd"},filters.Exclude.GetExtensions());
        if(!string.IsNullOrWhiteSpace(imageDirectory))CaptureFilterPreview(filterView,Path.Combine(imageDirectory,"extension-resolved.png"));
        filters.Include.ClearCommand.Execute(null);filters.Exclude.ClearCommand.Execute(null);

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
        Assert.StartsWith("FileForge 1.0.0", main.VersionText, StringComparison.Ordinal);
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

    private static async Task VerifyTransferWindow()
    {
        var root=Path.Combine(Path.GetTempPath(),"FileForge-native-copy-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root); var source=Path.Combine(root,"source"); Directory.CreateDirectory(source);
        Views.TransferWindow? window=null;
        try
        {
            var files=Enumerable.Range(0,100).Select(i=>
            {
                var path=Path.Combine(source,$"001 - {i:D3}.txt"); File.WriteAllText(path,$"Synthetic native copy {i}"); var info=new FileInfo(path);
                return new SearchResult(info.Name,path,info.Name,".txt",EntryType.File,info.Length,new DateTimeOffset(info.LastWriteTimeUtc),["001"]);
            }).ToArray();
            var selection=new ResultsViewModel(new TestActions()); var request=new SearchRequest(source,["001"],new()); selection.Begin(request,true); selection.Complete(Data.Report(request,files)); selection.SelectAllCommand.Execute(null);
            var service=new FileForge.Infrastructure.Transfers.FileTransferService();
            window=new Views.TransferWindow();
            using var model=new TransferViewModel(service,service,selection,source,["001"],new TestActions(),_=>true,(c,t)=>Task.FromResult(new FileForge.Core.Transfers.ConflictDecision(FileForge.Core.Transfers.ConflictChoice.Skip)));
            window.DataContext=model; window.Show(); await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            model.Destination=Path.Combine(root,"destination"); await model.PreviewAsync();
            Assert.NotNull(model.Plan); Assert.False(Directory.Exists(model.Destination)); Assert.True(model.ExecuteCommand.CanExecute(null));
            var heartbeats=0; var timer=new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(10) }; timer.Tick+=(_,_)=>heartbeats++; timer.Start();
            try { await model.ExecuteAsync(); } finally { timer.Stop(); }
            Assert.Equal(100,model.Report!.FilesCopied); Assert.Equal(0,model.Report.Failures); Assert.True(heartbeats>0,"UI dispatcher did not tick during transfer.");
            Assert.True(model.HasReport); Assert.Equal(100,selection.SelectedFiles);
            window.Close(); window=null;
            // Structural preview scale: synthetic rows only, with no extra disk operations.
            window=new Views.TransferWindow(); var preview=new SmokeTransferPreview();
            using var scaled=new TransferViewModel(preview,service,selection,source,["001"],new TestActions(),_=>true,(c,t)=>Task.FromResult(new FileForge.Core.Transfers.ConflictDecision(FileForge.Core.Transfers.ConflictChoice.Skip)));
            window.DataContext=scaled; scaled.Destination=Path.Combine(root,"preview-only"); window.Show(); var previewClock=Stopwatch.StartNew();await scaled.PreviewAsync(); window.UpdateLayout(); await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var detailedPreviewMs=previewClock.Elapsed.TotalMilliseconds;
            var grid=Descendants<DataGrid>(window).Single(); Assert.Equal(10000,grid.Items.Count); var containers=Descendants<DataGridRow>(grid).Count(); Assert.InRange(containers,1,99);
            grid.ScrollIntoView(grid.Items[^1]); window.UpdateLayout(); await Dispatcher.Yield(DispatcherPriority.ApplicationIdle); Assert.NotNull(grid.ItemContainerGenerator.ContainerFromIndex(9999));
            Assert.False(Directory.Exists(scaled.Destination));
            scaled.QuickCopy=true;previewClock.Restart();await scaled.PreviewAsync();window.UpdateLayout();await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);var compactPreviewMs=previewClock.Elapsed.TotalMilliseconds;Assert.Empty(scaled.Rows);Assert.Equal(10000,scaled.Plan!.Items.Count);Assert.False(scaled.ShowDetails);Assert.InRange(window.ActualHeight,420,520);
            var output=Environment.GetEnvironmentVariable("FILEFORGE_TRANSFER_UI_METRICS");
            if(!string.IsNullOrWhiteSpace(output)) File.WriteAllText(output,JsonSerializer.Serialize(new { RealFilesCopied=100, DispatcherHeartbeats=heartbeats, PreviewRows=10000, RealizedPreviewRows=containers,DetailedPreviewMs=detailedPreviewMs,CompactPreparationMs=compactPreviewMs,DpiScale=VisualTreeHelper.GetDpi(window).DpiScaleX },new JsonSerializerOptions { WriteIndented=true }));
        }
        finally
        {
            window?.Close(); Assert.Equal(Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath())),Path.GetDirectoryName(Path.GetFullPath(root)));
            Assert.StartsWith("FileForge-native-copy-",Path.GetFileName(root),StringComparison.Ordinal); Directory.Delete(root,true);
        }
    }
    private sealed class SmokeTransferPreview : FileForge.Core.Transfers.ITransferPlanner
    {
        public Task<FileForge.Core.Transfers.TransferPlan> PlanAsync(FileForge.Core.Transfers.TransferRequest request,CancellationToken cancellationToken=default)
        {
            var rows=Enumerable.Range(0,10000).Select(i=>new FileForge.Core.Transfers.TransferItem(i,Path.Combine(request.SourceRoot,$"synthetic-{i}.txt"),Path.Combine(request.Destination,$"synthetic-{i}.txt"),EntryType.File,10,DateTime.UnixEpoch,FileForge.Core.Transfers.PlannedAction.ReadyToCopy,"Structural virtualization fixture only","001"));
            return Task.FromResult(new FileForge.Core.Transfers.TransferPlan(request.SourceRoot,request.Destination,request.Organization,request.ConflictPolicy,rows,[],true));
        }
    }
    private static void CaptureFilterPreview(FrameworkElement view,string path)
    {
        // Detached layout avoids the main sidebar ScrollViewer clipping a review image.
        var preview=new Views.ExtensionFiltersView{DataContext=view.DataContext,Width=300,Background=(Brush)Application.Current.FindResource("BackgroundBrush")};
        preview.Measure(new Size(300,double.PositiveInfinity));preview.Arrange(new Rect(new Point(0,0),preview.DesiredSize));preview.UpdateLayout();
        view=preview;var dpi=VisualTreeHelper.GetDpi(view);
        var bitmap=new System.Windows.Media.Imaging.RenderTargetBitmap((int)Math.Ceiling(view.ActualWidth*dpi.DpiScaleX),(int)Math.Ceiling(view.ActualHeight*dpi.DpiScaleY),96*dpi.DpiScaleX,96*dpi.DpiScaleY,PixelFormats.Pbgra32);
        bitmap.Render(view);var encoder=new System.Windows.Media.Imaging.PngBitmapEncoder();encoder.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bitmap));using var output=File.Create(path);encoder.Save(output);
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

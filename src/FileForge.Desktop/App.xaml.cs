using System.Windows;
using FileForge.Desktop.Services;
using FileForge.Desktop.ViewModels;
using FileForge.Infrastructure.Search;

namespace FileForge.Desktop;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var viewModel = new MainViewModel(new FileSearchEngine(), new WpfUiDispatcher(Dispatcher), new SourceValidator(), new WindowsResultActions());
        var window = new MainWindow { DataContext = viewModel };
        MainWindow = window;
        window.Show();
        var launch = StartupArguments.Parse(e.Args);
        var validation = viewModel.ApplyStartupAsync(launch);
        if (launch.Source is not null) window.FocusSearchInput();
        await validation;
    }
}

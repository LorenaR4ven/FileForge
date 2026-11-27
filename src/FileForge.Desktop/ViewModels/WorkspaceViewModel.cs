using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace FileForge.Desktop.ViewModels;

/// <summary>Session-only layout state, separate from executed search configuration.</summary>
public sealed class WorkspaceViewModel : ObservableObject
{
    private bool sidebarOpen = true, aboutOpen;
    private double sidebarWidth = 285, bulkEditorHeight = 150;
    public bool IsSidebarOpen { get => sidebarOpen; set => SetProperty(ref sidebarOpen, value); }
    public bool IsAboutOpen { get => aboutOpen; set => SetProperty(ref aboutOpen, value); }
    public double SidebarWidth { get => sidebarWidth; set => SetProperty(ref sidebarWidth, Math.Clamp(value, 240, 520)); }
    public double BulkEditorHeight { get => bulkEditorHeight; set => SetProperty(ref bulkEditorHeight, Math.Clamp(value, 100, 600)); }
    public RelayCommand ToggleSidebarCommand { get; }
    public WorkspaceViewModel() => ToggleSidebarCommand = new(() => IsSidebarOpen = !IsSidebarOpen);
}

using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace FileForge.Desktop.Controls;

/// <summary>Expansion and selection occupy sibling hit targets; labels never toggle selection.</summary>
public sealed class DisclosureHeader : Control
{
    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(nameof(Title), typeof(object), typeof(DisclosureHeader));
    public static readonly DependencyProperty DetailProperty = DependencyProperty.Register(nameof(Detail), typeof(string), typeof(DisclosureHeader), new PropertyMetadata(""));
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(nameof(Icon), typeof(Geometry), typeof(DisclosureHeader));
    public static readonly DependencyProperty IsExpandedProperty = DependencyProperty.Register(nameof(IsExpanded), typeof(bool), typeof(DisclosureHeader), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));
    public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(nameof(IsChecked), typeof(bool?), typeof(DisclosureHeader), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));
    public static readonly DependencyProperty ShowSelectionProperty = DependencyProperty.Register(nameof(ShowSelection), typeof(bool), typeof(DisclosureHeader), new PropertyMetadata(false));
    public static readonly DependencyProperty SelectionEnabledProperty = DependencyProperty.Register(nameof(SelectionEnabled), typeof(bool), typeof(DisclosureHeader), new PropertyMetadata(true));
    public static readonly DependencyProperty IsActiveProperty = DependencyProperty.Register(nameof(IsActive), typeof(bool), typeof(DisclosureHeader), new PropertyMetadata(false));
    public object? Title { get => GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    public string Detail { get => (string)GetValue(DetailProperty); set => SetValue(DetailProperty, value); }
    public Geometry? Icon { get => (Geometry?)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public bool IsExpanded { get => (bool)GetValue(IsExpandedProperty); set => SetValue(IsExpandedProperty, value); }
    public bool? IsChecked { get => (bool?)GetValue(IsCheckedProperty); set => SetValue(IsCheckedProperty, value); }
    public bool ShowSelection { get => (bool)GetValue(ShowSelectionProperty); set => SetValue(ShowSelectionProperty, value); }
    public bool SelectionEnabled { get => (bool)GetValue(SelectionEnabledProperty); set => SetValue(SelectionEnabledProperty, value); }
    public bool IsActive { get => (bool)GetValue(IsActiveProperty); set => SetValue(IsActiveProperty, value); }
}

public sealed class DisclosureExpander : Expander
{
    public static readonly DependencyProperty HeaderDetailProperty = DependencyProperty.Register(nameof(HeaderDetail), typeof(string), typeof(DisclosureExpander), new PropertyMetadata(""));
    public static readonly DependencyProperty IconProperty = DependencyProperty.Register(nameof(Icon), typeof(Geometry), typeof(DisclosureExpander));
    public static readonly DependencyProperty ShowSelectionProperty = DependencyProperty.Register(nameof(ShowSelection), typeof(bool), typeof(DisclosureExpander), new PropertyMetadata(false));
    public static readonly DependencyProperty IsCheckedProperty = DependencyProperty.Register(nameof(IsChecked), typeof(bool?), typeof(DisclosureExpander), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));
    public string HeaderDetail { get => (string)GetValue(HeaderDetailProperty); set => SetValue(HeaderDetailProperty, value); }
    public Geometry? Icon { get => (Geometry?)GetValue(IconProperty); set => SetValue(IconProperty, value); }
    public bool ShowSelection { get => (bool)GetValue(ShowSelectionProperty); set => SetValue(ShowSelectionProperty, value); }
    public bool? IsChecked { get => (bool?)GetValue(IsCheckedProperty); set => SetValue(IsCheckedProperty, value); }
}

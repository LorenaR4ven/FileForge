using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace FileForge.Desktop.Converters;

public sealed class BooleanVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        (value is true) != (parameter is "Invert") ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        (value is Visibility.Visible) != (parameter is "Invert");
}

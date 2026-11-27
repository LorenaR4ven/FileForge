using System.Collections.Concurrent;
using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using FileForge.Desktop.Models;

namespace FileForge.Desktop.Converters;

public sealed class FileIconConverter : IValueConverter
{
    private static readonly ConcurrentDictionary<FileIconKind, DrawingImage> Cache = new();
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        GetIcon(value is FileIconKind kind ? kind : FileIconKind.Generic);
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
    public static DrawingImage GetIcon(FileIconKind kind) => Cache.GetOrAdd(kind, Create);
    private static DrawingImage Create(FileIconKind kind)
    {
        var (path, color) = kind switch
        {
            FileIconKind.Folder => ("M1,5 L8,5 L10,7 L19,7 L18,17 L2,17 Z M2,5 L2,3 L8,3 L10,5", "#D59A62"),
            FileIconKind.Image => ("M2,3 H18 V17 H2 Z M3,15 L7,10 L11,14 L14,10 L18,15 M7,7 A1,1 0 1 0 5,7 A1,1 0 1 0 7,7", "#83C6A1"),
            FileIconKind.Document => ("M4,2 H12 L16,6 V18 H4 Z M11,2 V7 H16 M7,10 H13 M7,13 H13 M7,16 H11", "#B7BEC8"),
            FileIconKind.Spreadsheet => ("M3,2 H17 V18 H3 Z M3,7 H17 M3,12 H17 M8,7 V18 M12,7 V18", "#83C6A1"),
            FileIconKind.Archive => ("M4,2 H16 V18 H4 Z M9,2 V5 H11 V8 H9 V11 H11 V14 H9 V17", "#D59A62"),
            FileIconKind.Video => ("M2,4 H14 V16 H2 Z M14,8 L19,5 V15 L14,12 M6,8 L10,10 L6,12 Z", "#BF9EC6"),
            FileIconKind.Audio => ("M8,14 V4 L17,2 V12 M8,7 L17,5 M8,14 A3,2 0 1 1 2,14 A3,2 0 1 1 8,14 M17,12 A3,2 0 1 1 11,12 A3,2 0 1 1 17,12", "#A6B2DA"),
            FileIconKind.Illustrator => ("M10,2 L17,12 L10,18 L3,12 Z M10,2 V10 M10,10 A1,1 0 1 1 8,10 A1,1 0 1 1 10,10 M6,15 H14", "#D59A62"),
            FileIconKind.Photoshop => ("M3,3 H17 V17 H3 Z M6,13 L10,9 L14,13 M6,7 H9 M12,3 V6 H17", "#94BFCC"),
            FileIconKind.InDesign => ("M3,2 H17 V18 H3 Z M6,5 H14 V9 H6 Z M6,12 H9 V15 H6 Z M11,12 H14 M11,15 H14", "#D99DBF"),
            FileIconKind.CorelDraw => ("M10,2 C1,2 2,11 10,15 C18,11 19,2 10,2 Z M6,4 C5,8 7,11 10,15 C13,11 15,8 14,4 M8,17 H12 M10,15 V17", "#9ABC81"),
            FileIconKind.Design => ("M3,16 L5,11 L14,2 L18,6 L9,15 Z M5,11 L9,15 M12,4 L16,8 M2,18 H18", "#D59A62"),
            FileIconKind.Presentation => ("M2,3 H18 V14 H2 Z M10,14 V18 M6,18 L10,15 L14,18 M6,10 V7 M10,10 V5 M14,10 V8", "#D59A62"),
            FileIconKind.Code => ("M7,4 L2,10 L7,16 M13,4 L18,10 L13,16 M11,3 L9,17", "#A6B2DA"),
            _ => ("M4,2 H12 L16,6 V18 H4 Z M11,2 V7 H16", "#A0A4AA")
        };
        var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color)); brush.Freeze();
        var geometry = Geometry.Parse(path); geometry.Freeze();
        var pen = new Pen(brush, 1.35) { LineJoin = PenLineJoin.Round, StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round }; pen.Freeze();
        var group = new DrawingGroup();
        // A fixed transparent 20×20 drawing keeps every cached icon's scale consistent.
        group.Children.Add(new GeometryDrawing(Brushes.Transparent, null, new RectangleGeometry(new System.Windows.Rect(0, 0, 20, 20))));
        group.Children.Add(new GeometryDrawing(null, pen, geometry));
        group.Freeze(); var image = new DrawingImage(group); image.Freeze(); return image;
    }
}

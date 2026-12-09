using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using FileForge.Desktop.Converters;
using FileForge.Desktop.Services;
using FileForge.Desktop.ViewModels;
namespace FileForge.Desktop.Controls;
/// <summary>Only realized containers request images; generation and cancellation protect recycled rows.</summary>
public sealed class ThumbnailGlyph:Grid
{
    public static readonly DependencyProperty UseThumbnailProperty=DependencyProperty.RegisterAttached(nameof(UseThumbnail),typeof(bool),typeof(ThumbnailGlyph),new FrameworkPropertyMetadata(false,FrameworkPropertyMetadataOptions.Inherits,Changed));
    public static bool GetUseThumbnail(DependencyObject value)=>(bool)value.GetValue(UseThumbnailProperty);
    public static void SetUseThumbnail(DependencyObject value,bool enabled)=>value.SetValue(UseThumbnailProperty,enabled);
    public bool UseThumbnail{get=>(bool)GetValue(UseThumbnailProperty);set=>SetValue(UseThumbnailProperty,value);}
    private readonly Image image=new(){Stretch=Stretch.Uniform};
    private CancellationTokenSource? cancellation;private int generation;
    public ThumbnailGlyph(){Children.Add(image);Margin=new Thickness(0,2,7,2);Loaded+=(_,_)=>Refresh();Unloaded+=(_,_)=>Cancel();DataContextChanged+=(_,_)=>Refresh();}
    private static void Changed(DependencyObject value,DependencyPropertyChangedEventArgs args){if(value is ThumbnailGlyph glyph)glyph.Refresh();}
    private void Cancel(){generation++;cancellation?.Cancel();cancellation?.Dispose();cancellation=null;}
    private async void Refresh()
    {
        Cancel();Width=UseThumbnail?64:19;Height=UseThumbnail?64:19;
        if(DataContext is not ResultItemViewModel item){image.Source=null;return;}
        image.Source=FileIconConverter.GetIcon(item.IconKind);
        if(!IsLoaded||!UseThumbnail)return;
        cancellation=new();var token=cancellation.Token;var current=generation;
        try{var thumbnail=await ThumbnailService.Shared.GetAsync(item.Result,token);if(current==generation&&!token.IsCancellationRequested&&ReferenceEquals(DataContext,item)&&thumbnail is not null)image.Source=thumbnail;}
        catch(OperationCanceledException){}catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or ArgumentException or InvalidOperationException or NotSupportedException or System.Runtime.InteropServices.COMException){/* keep format icon */}
    }
}

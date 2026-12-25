using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace BIOSMenuStudio.Gui;

internal static class TonePalette
{
    public static Color Foreground(string? tone) => tone switch
    {
        "green" => Color.FromArgb(255, 112, 235, 185),
        "amber" => Color.FromArgb(255, 255, 210, 122),
        "red" => Color.FromArgb(255, 255, 147, 155),
        "blue" => Color.FromArgb(255, 125, 210, 255),
        "violet" => Color.FromArgb(255, 202, 174, 255),
        "cyan" => Color.FromArgb(255, 83, 224, 246),
        "dim" => Color.FromArgb(255, 135, 157, 178),
        "primary" => Color.FromArgb(255, 242, 248, 255),
        _ => Color.FromArgb(255, 170, 185, 204)
    };
    public static Color Background(string? tone) => tone switch
    {
        "green" => Color.FromArgb(255, 22, 61, 52),
        "amber" => Color.FromArgb(255, 66, 52, 26),
        "red" => Color.FromArgb(255, 68, 34, 43),
        "blue" => Color.FromArgb(255, 22, 51, 75),
        "violet" => Color.FromArgb(255, 49, 37, 77),
        "cyan" => Color.FromArgb(255, 14, 54, 70),
        "dim" => Color.FromArgb(255, 34, 45, 59),
        "primary" => Color.FromArgb(0, 0, 0, 0),
        _ => Color.FromArgb(255, 33, 45, 61)
    };
}

public sealed class ToneBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) => new SolidColorBrush(TonePalette.Foreground(value as string));
    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}
public sealed class ToneBackgroundConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) => new SolidColorBrush(TonePalette.Background(value as string));
    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}
public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) => value is true ? Visibility.Visible : Visibility.Collapsed;
    public object ConvertBack(object value, Type targetType, object parameter, string language) => value is Visibility.Visible;
}
public sealed class InverseBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language) => value is true ? Visibility.Collapsed : Visibility.Visible;
    public object ConvertBack(object value, Type targetType, object parameter, string language) => throw new NotSupportedException();
}

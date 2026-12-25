using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Media;
using Windows.UI;

namespace HWBootMaker.Gui;

internal static class TonePalette
{
    public static Color Foreground(string? tone) => tone switch
    {
        "green" => Color.FromArgb(255, 112, 235, 185),
        "amber" => Color.FromArgb(255, 255, 210, 122),
        "red" => Color.FromArgb(255, 255, 147, 155),
        "blue" => Color.FromArgb(255, 125, 210, 255),
        "violet" => Color.FromArgb(255, 202, 174, 255),
        _ => Color.FromArgb(255, 170, 185, 204)
    };
    public static Color Background(string? tone) => tone switch
    {
        "green" => Color.FromArgb(255, 22, 61, 52),
        "amber" => Color.FromArgb(255, 66, 52, 26),
        "red" => Color.FromArgb(255, 68, 34, 43),
        "blue" => Color.FromArgb(255, 22, 51, 75),
        "violet" => Color.FromArgb(255, 49, 37, 77),
        _ => Color.FromArgb(255, 33, 45, 61)
    };
}

public sealed class ToneBrushConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
        => new SolidColorBrush(TonePalette.Foreground(value as string));
    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}

public sealed class ToneBackgroundConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, string language)
        => new SolidColorBrush(TonePalette.Background(value as string));
    public object ConvertBack(object value, Type targetType, object parameter, string language)
        => throw new NotSupportedException();
}

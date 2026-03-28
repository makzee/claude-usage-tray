using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ClaudeUsageTray.Converters;

/// <summary>
/// Converts a utilization percentage (0-100) to a color:
/// 0-60% green, 60-85% yellow, 85%+ red.
/// </summary>
public class UtilizationColorConverter : IValueConverter
{
    private static readonly SolidColorBrush Green = new(Color.FromRgb(0x4C, 0xAF, 0x50));
    private static readonly SolidColorBrush Yellow = new(Color.FromRgb(0xFF, 0xC1, 0x07));
    private static readonly SolidColorBrush Red = new(Color.FromRgb(0xF4, 0x43, 0x36));

    static UtilizationColorConverter()
    {
        Green.Freeze();
        Yellow.Freeze();
        Red.Freeze();
    }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is double utilization)
        {
            return utilization switch
            {
                < 60 => Green,
                < 85 => Yellow,
                _ => Red
            };
        }
        return Green;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace ClaudeUsageTray.Converters;

public class UtilizationColorConverter : IValueConverter
{
    private static readonly ISolidColorBrush Green = new SolidColorBrush(Color.Parse("#4CAF50"));
    private static readonly ISolidColorBrush Yellow = new SolidColorBrush(Color.Parse("#FFC107"));
    private static readonly ISolidColorBrush Red = new SolidColorBrush(Color.Parse("#F44336"));

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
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

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

using System.Globalization;
using Avalonia.Data.Converters;

namespace ClaudeUsageTray.Converters;

public class PercentToWidthConverter : IValueConverter
{
    private const double MaxWidth = 268;

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is double percent)
            return Math.Max(0, Math.Min(MaxWidth, MaxWidth * percent / 100.0));
        return 0.0;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

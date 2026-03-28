using System.Globalization;
using System.Windows.Data;

namespace ClaudeUsageTray.Converters;

/// <summary>
/// Converts (utilization%, containerWidth) -> pixel width for the progress bar fill.
/// </summary>
public class PercentToWidthConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length == 2 &&
            values[0] is double percent &&
            values[1] is double containerWidth)
        {
            return Math.Max(0, Math.Min(containerWidth, containerWidth * percent / 100.0));
        }
        return 0.0;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}

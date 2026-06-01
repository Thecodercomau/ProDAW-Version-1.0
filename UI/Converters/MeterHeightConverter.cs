using System.Globalization;
using System.Windows.Data;

namespace ProDAW.UI.Converters;

public sealed class MeterHeightConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var level = value is float f ? f : 0f;
        return Math.Clamp(level * 120, 2, 120);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

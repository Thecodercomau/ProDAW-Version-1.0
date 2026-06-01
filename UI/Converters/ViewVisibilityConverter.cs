using System.Globalization;
using System.Windows;
using System.Windows.Data;
using ProDAW.Core.Models;

namespace ProDAW.UI.Converters;

public sealed class ViewVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is null || parameter is null) return Visibility.Collapsed;
        var current = value.ToString();
        var target = parameter.ToString();
        return string.Equals(current, target, StringComparison.OrdinalIgnoreCase)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

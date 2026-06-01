using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace ProDAW.UI.Converters;

public sealed class StepBrushConverter : IValueConverter
{
    private static readonly SolidColorBrush On = new(Color.FromRgb(74, 144, 217));
    private static readonly SolidColorBrush Off = new(Color.FromRgb(46, 46, 52));

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is true ? On : Off;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

using System.Globalization;

namespace GeologyMappingLite.Converters;

public class NullToBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        bool result = value != null;
        
        if (parameter is string param && param.Equals("false", StringComparison.OrdinalIgnoreCase))
        {
            result = !result;
        }
        
        return result;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
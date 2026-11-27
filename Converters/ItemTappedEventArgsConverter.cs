using System.Globalization;

namespace GeologyMappingLite.Converters;

public class ItemTappedEventArgsConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is ItemTappedEventArgs args)
        {
            return args.Item;
        }
        return value;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
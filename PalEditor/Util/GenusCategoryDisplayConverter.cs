using System;
using System.Globalization;
using System.Windows.Data;

namespace PalEditor.Util
{
    public class GenusCategoryDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value switch
            {
                "Humanoid" => "人形",
                "Other" => "其它",
                _ => value?.ToString()
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

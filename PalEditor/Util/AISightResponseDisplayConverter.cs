using System;
using System.Globalization;
using System.Windows.Data;

namespace PalEditor.Util
{
    public class AISightResponseDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value switch
            {
                "Citizen" => "市民",
                "Police" => "警察",
                "Villain" => "恶徒",
                _ => value?.ToString()
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

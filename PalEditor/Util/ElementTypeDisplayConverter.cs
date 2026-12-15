using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;

namespace PalEditor.Util
{
    public class ElementTypeDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value switch
            {
                "全部" => "全部",
                "Dark" => "暗",
                "Earth" => "岩石",
                "Ice" => "冰",
                "Fire" => "火",
                "Electricity" => "电",
                "Dragon" => "龙",
                "Normal" => "普通",
                "Water" => "水",
                "Leaf" => "草",
                "None" => "无",
                _ => value.ToString()
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

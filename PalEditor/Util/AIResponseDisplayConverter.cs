using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;

namespace PalEditor.Util
{
    public class AIResponseDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value switch
            {
                "NotInterested" => "友好中立",
                "Escape_to_Battle" => "胆小怯战",
                "Warlike" => "侵略好斗",
                "Boss" => "首领守护者",
                "Friendly" => "友好好奇",
                "Kill_All" => "歼灭一切",
                "VillageNPC" => "村庄NPC",
                "Warlike_WithoutPlayer" => "好战(无视玩家)",
                _ => value.ToString()
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

}

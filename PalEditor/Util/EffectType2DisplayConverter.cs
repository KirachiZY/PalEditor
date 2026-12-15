using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;

namespace PalEditor.Util
{
    public class EffectType2DisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value switch
            {
                "Wetness" => "潮湿",
                "None" => "无效果",
                "Stun" => "击晕",
                "Burn" => "灼烧",
                "IvyCling" => "缠绕",
                "Freeze" => "冻结",
                "Electrical" => "触电",
                "Muddy" => "岩石附着",
                "Poison" => "中毒",
                "Darkness" => "致盲",
                _ => value.ToString()
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

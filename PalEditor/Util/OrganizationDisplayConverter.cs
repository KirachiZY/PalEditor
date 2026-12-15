using System;
using System.Globalization;
using System.Windows.Data;

namespace PalEditor.Util
{
    public class OrganizationDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value switch
            {
                "Ally" => "同盟",
                "Brigade" => "旅团",
                "City" => "城市",
                "None" => "无",
                "Police" => "警察",
                "TeamBlackHunter" => "黑猎人团",
                "TeamFireCult" => "火焰教团",
                "TeamWelfareGroup" => "福利团体",
                _ => value?.ToString()
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

using System;
using System.Globalization;
using System.Windows.Data;

namespace PalEditor.Util
{
    public class BestWorkSuitabilityDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value switch
            {
                "None" => "无",
                "EmitFlame" => "生火",
                "Watering" => "浇水",
                "Seeding" => "播种",
                "GenerateElectricity" => "发电",
                "Handcraft" => "手工",
                "Collection" => "采集",
                "Deforest" => "砍伐",
                "Mining" => "挖矿",
                "OilExtraction" => "炼油",
                "ProductMedicine" => "制药",
                "Cool" => "冷却",
                "Transport" => "运输",
                "MonsterFarm" => "牧场",
                "Lumbering" => "伐木",
                "Deprecated" => "已弃用",
                _ => value?.ToString()
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

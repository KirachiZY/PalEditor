using System;
using System.Globalization;
using System.Windows.Data;

namespace PalEditor.Util
{
    /// <summary>EPalOneDayTimeType 短值 → 中文（模型存储短值，写回时自动加前缀）。</summary>
    public class OnlyTimeDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null) return "";
            switch (value.ToString())
            {
                case "Undefined": return "全天(无限制)";
                case "Day": return "白天";
                case "Night": return "晚上";
                default: return value.ToString();
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => value;
    }
}

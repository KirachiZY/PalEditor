using System;
using System.Globalization;
using System.Windows.Data;

namespace PalEditor.Util
{
    /// <summary>
    /// TextBox ↔ float：用不变区域格式读写小数，避免中文环境下被当成整数；
    /// 对 "0." / "-" 等输入中间态返回 DoNothing，避免被绑回截断。
    /// </summary>
    public sealed class InvariantFloatConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null) return string.Empty;
            if (value is float f)
                return f.ToString("G9", CultureInfo.InvariantCulture);
            if (value is double d)
                return d.ToString("G15", CultureInfo.InvariantCulture);
            if (value is IFormattable fmt)
                return fmt.ToString(null, CultureInfo.InvariantCulture);
            return value.ToString();
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string s = (value as string)?.Trim() ?? string.Empty;
            if (s.Length == 0)
                return 0f;

            // 输入中间态：不回写模型，保留文本框内容
            if (s == "-" || s == "+" || s == "." || s == "-." || s == "+."
                || s.EndsWith(".", StringComparison.Ordinal)
                || s.EndsWith("e", StringComparison.OrdinalIgnoreCase)
                || s.EndsWith("e-", StringComparison.OrdinalIgnoreCase)
                || s.EndsWith("e+", StringComparison.OrdinalIgnoreCase))
                return Binding.DoNothing;

            if (float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out float inv))
                return inv;
            if (float.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out float cur))
                return cur;

            return Binding.DoNothing;
        }
    }
}

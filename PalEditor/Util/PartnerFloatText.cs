using System;
using System.Globalization;

namespace PalEditor.Util
{
    /// <summary>
    /// 伙伴技能浮点 ↔ 编辑器字符串：展示时去掉二进制噪声，写回时再解析。
    /// </summary>
    public static class PartnerFloatText
    {
        public static string Format(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                return value.ToString(CultureInfo.InvariantCulture);
            // 游戏数值通常无需超过 6 位小数；Round 可去掉 0.400000006 这类体感噪声
            decimal d = Math.Round(Convert.ToDecimal(value), 6, MidpointRounding.AwayFromZero);
            return d.ToString(CultureInfo.InvariantCulture);
        }

        public static bool TryParse(string text, out float value)
        {
            value = 0f;
            if (string.IsNullOrWhiteSpace(text))
                return false;
            if (float.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return true;
            return float.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.CurrentCulture, out value);
        }

        public static float ParseOrDefault(string text, float fallback = 0f)
            => TryParse(text, out float v) ? v : fallback;
    }
}

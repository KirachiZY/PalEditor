using System;
using System.Globalization;
using System.Windows.Data;

namespace PalEditor.Util
{
    /// <summary>EPalSpawnedCharacterType 短值 → 中文（模型存储短值，写回时自动加前缀）。</summary>
    public class SpawnerTypeDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value == null) return "";
            switch (value.ToString())
            {
                case "Common": return "野怪区域";
                case "FieldBoss": return "野外Boss";
                case "ImprisonmentBoss": return "囚禁Boss";
                case "RandomDungeonBoss": return "随机地牢Boss";
                default: return value.ToString();
            }
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
            => value;
    }
}

using System.Globalization;
using PalEditor.Util;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI;

namespace PalEditor
{
    /// <summary>
    /// UE 属性值与编辑模型的转换。数值使用固定区域格式，枚举只保留最后一个作用域后的名称。
    /// </summary>
    internal static class PropertyValues
    {
        /// <summary>EPalXxx::Token → Token，便于 ComboBox SelectedValue 匹配。</summary>
        internal static string NormalizeEnumToken(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            int idx = value.LastIndexOf("::", StringComparison.Ordinal);
            return idx >= 0 ? value[(idx + 2)..] : value;
        }

        internal static string GetPropStringValue(PropertyData prop)
        {
            object rawValue = prop.RawValue;
            string value = rawValue?.ToString() ?? string.Empty;
            switch (prop)
            {
                case FloatPropertyData floatProp:
                    value = floatProp.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    break;
                case DoublePropertyData doubleProp:
                    value = doubleProp.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                    break;
                case IntPropertyData intProp:
                    value = intProp.Value.ToString();
                    break;
                case BoolPropertyData boolProp:
                    value = boolProp.Value.ToString();
                    break;
                case EnumPropertyData enumProp:
                    value = NormalizeEnumToken(enumProp.Value?.ToString() ?? value);
                    break;
            }
            return value;
        }

        internal static void UpdateInt(PropertyData prop, string v, UAsset asset)
        {
            if (int.TryParse(v, NumberStyles.Integer, CultureInfo.InvariantCulture, out int i))
                KlctManageHelp.UpdatePropertyValue(prop, i, asset);
        }

        internal static void UpdateDbl(PropertyData prop, string v, UAsset asset)
        {
            if (double.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out double d))
                KlctManageHelp.UpdatePropertyValue(prop, d, asset);
        }
    }
}

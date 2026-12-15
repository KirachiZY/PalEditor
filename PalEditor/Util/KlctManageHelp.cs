using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI.UnrealTypes;
using UAssetAPI;

namespace PalEditor.Util
{
    public class KlctManageHelp
    {
        /// <summary>
        /// 强制写入 NameProperty（含 "None"）。
        /// UpdatePropertyValue 对非 Enum 的 "None" 会直接 return，无法用来设置 OverrideNameTextID=None。
        /// </summary>
        public static void ForceSetNameProperty(PropertyData prop, string value, UAsset asset)
        {
            if (prop == null) return;
            string perops = value ?? "None";
            if (perops.Contains("::"))
                perops = perops.Split(new[] { "::" }, StringSplitOptions.None).Last();
            if (prop.RawValue is FName originalName && originalName.ToString() == perops)
                return;
            prop.RawValue = FName.FromString(asset, perops);
        }

        //更新参数值，基于prop的Type，详见UassetApi内部的prop父类，注意rowValue与Value的更新域
        //添加prop的新代码请用这个
        //您可以直接填写 带有枚举前缀的或不带有枚举前缀的字符串
        //如"ESkillType::Active"或"Active"
        public static void UpdatePropertyValue(PropertyData prop, object value, UAsset asset)
        {
            // Name 等引用字段里 "None" 常表示「不要改动原位」；
            // 但 EnumProperty 的 None 是合法枚举值（如 TargetType4），必须允许写入。
            if (value != null && value.ToString() == "None"
                && prop.PropertyType.ToString() != "EnumProperty")
            {
                return;
            }
            if (value == null || string.IsNullOrEmpty(value.ToString()))
            {
                value = "None";
            }
            switch (prop.PropertyType.ToString())
            {
                case "IntProperty":
                    if (!int.TryParse(value?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out int intValue))
                        throw new InvalidOperationException($"字段「{prop.Name}」必须是整数，但输入值为“{value}”，无法保存。");
                    prop.RawValue = intValue;
                    break;
                case "NameProperty":
                    {
                        string perops = value?.ToString();
                        if (perops != null && perops.Contains("::"))
                            perops = perops.Split(new[] { "::" }, StringSplitOptions.None).Last();
                        // 若原位值已是一个 FName，且文本与要写入的值一致，
                        // 则保留原位 FName 对象（含其 Number 分量，如 "GYM_Horus_2" 实为
                        // "GYM_Horus" Number=3），避免回写时被重建为 Number=0。
                        if (prop.RawValue is FName originalName && originalName.ToString() == perops)
                        {
                            // 文本未变化，保留原始 FName（含 Number），不重建。
                        }
                        else
                        {
                            prop.RawValue = FName.FromString(asset, perops);
                        }
                    }
                    break;
                case "EnumProperty":
                    // 项目原约定：剥 EPalXxx:: 后只写短名；uasset 从不带类型前缀。
                    UpdateEnumProperty(prop, value?.ToString(), asset);
                    break;
                case "TextProperty":
                    prop.RawValue = new FString(value?.ToString());
                    break;
                case "FloatProperty":
                    {
                        string fs = value?.ToString();
                        if (string.IsNullOrWhiteSpace(fs)
                            || fs.Equals("None", StringComparison.OrdinalIgnoreCase))
                            fs = "0";
                        if (!float.TryParse(fs, NumberStyles.Float, CultureInfo.InvariantCulture, out float floatValue)
                            && !float.TryParse(fs, NumberStyles.Float, CultureInfo.CurrentCulture, out floatValue))
                            throw new InvalidOperationException($"字段「{prop.Name}」必须是数字，但输入值为“{value}”，无法保存。");
                        if (prop is FloatPropertyData floatProp)
                            floatProp.Value = floatValue;
                        else
                            prop.RawValue = floatValue;
                    }
                    break;
                case "DoubleProperty":
                    {
                        string ds = value?.ToString();
                        if (string.IsNullOrWhiteSpace(ds)
                            || ds.Equals("None", StringComparison.OrdinalIgnoreCase))
                            ds = "0";
                        if (!double.TryParse(ds, NumberStyles.Float, CultureInfo.InvariantCulture, out double doubleValue)
                            && !double.TryParse(ds, NumberStyles.Float, CultureInfo.CurrentCulture, out doubleValue))
                            throw new InvalidOperationException($"字段「{prop.Name}」必须是数字，但输入值为“{value}”，无法保存。");
                        if (prop is DoublePropertyData doubleProperty)
                            doubleProperty.Value = doubleValue;
                        else
                            prop.RawValue = doubleValue;
                    }
                    break;
                case "BoolProperty":
                    if (bool.TryParse(value?.ToString(), out bool boolValue))
                        prop.RawValue = boolValue;
                    else if (value is int intBool)
                        prop.RawValue = intBool != 0;
                    else if (value is string strBool)
                        prop.RawValue = strBool.Equals("1", StringComparison.OrdinalIgnoreCase) ||
                                       strBool.Equals("true", StringComparison.OrdinalIgnoreCase);
                    break;
                default:
                    prop.RawValue = value;
                    break;
            }
        }

        private static string StripEnumPrefix(string token)
        {
            if (string.IsNullOrEmpty(token)) return token;
            int sep = token.LastIndexOf("::", StringComparison.Ordinal);
            return sep >= 0 ? token.Substring(sep + 2) : token;
        }

        /// <summary>
        /// 与历史 Name/Enum 共用逻辑一致：输入可带前缀，写入只有短名。
        /// 额外写 EnumPropertyData.Value（仅写 RawValue 时部分枚举改动不落盘）。
        /// </summary>
        private static void UpdateEnumProperty(PropertyData prop, string value, UAsset asset)
        {
            string shortName = StripEnumPrefix(value ?? "None");
            if (string.IsNullOrEmpty(shortName))
                shortName = "None";

            if (prop is EnumPropertyData enumProp)
            {
                string cur = enumProp.Value?.ToString()
                             ?? enumProp.RawValue?.ToString()
                             ?? string.Empty;
                string curShort = StripEnumPrefix(cur);
                // 已是正确短名则保留原 FName；若误带了类型前缀则纠正
                if (enumProp.Value != null
                    && !cur.Contains("::", StringComparison.Ordinal)
                    && string.Equals(curShort, shortName, StringComparison.OrdinalIgnoreCase))
                {
                    return;
                }

                var fname = FName.FromString(asset, shortName);
                enumProp.Value = fname;
                enumProp.RawValue = fname;
                return;
            }

            if (prop.RawValue is FName originalName && originalName.ToString() == shortName)
                return;
            prop.RawValue = FName.FromString(asset, shortName);
        }

        /// <summary>
        /// 创建属性的深拷贝（用于克隆整行时复制字段）
        /// </summary>
        public static PropertyData CreatePropertyCopy(PropertyData source, UAsset asset)
        {
            if (source == null) return null;

            // 使用反射创建同类型实例
            var newProp = (PropertyData)Activator.CreateInstance(source.GetType());

            // 复制名称
            newProp.Name = FName.FromString(asset, source.Name.ToString());

            // 根据类型复制值
            switch (source)
            {
                case IntPropertyData intProp:
                    ((IntPropertyData)newProp).Value = intProp.Value;
                    break;
                case FloatPropertyData floatProp:
                    ((FloatPropertyData)newProp).Value = floatProp.Value;
                    break;
                case DoublePropertyData doubleProp:
                    ((DoublePropertyData)newProp).Value = doubleProp.Value;
                    break;
                case BoolPropertyData boolProp:
                    ((BoolPropertyData)newProp).Value = boolProp.Value;
                    break;
                case NamePropertyData nameProp:
                    ((NamePropertyData)newProp).Value = FName.FromString(asset, nameProp.Value?.ToString() ?? "None");
                    break;
                case StrPropertyData strProp:
                    ((StrPropertyData)newProp).Value = new FString(strProp.Value?.ToString() ?? "");
                    break;
                case EnumPropertyData enumProp:
                    var newEnum = (EnumPropertyData)newProp;
                    newEnum.EnumType = enumProp.EnumType;
                    newEnum.InnerType = enumProp.InnerType;
                    newEnum.Value = enumProp.Value;
                    break;
                case TextPropertyData textProp:
                    // TextProperty 比较复杂，简单复制
                    ((TextPropertyData)newProp).Value = textProp.Value;
                    break;
                case ArrayPropertyData arrayProp:
                    var newArray = (ArrayPropertyData)newProp;
                    newArray.ArrayType = arrayProp.ArrayType;
                    if (arrayProp.Value != null)
                    {
                        newArray.Value = new PropertyData[arrayProp.Value.Length];
                        for (int i = 0; i < arrayProp.Value.Length; i++)
                        {
                            newArray.Value[i] = CreatePropertyCopy(arrayProp.Value[i], asset);
                        }
                    }
                    break;
                case StructPropertyData structProp:
                    var newStruct = (StructPropertyData)newProp;
                    newStruct.StructType = structProp.StructType;
                    if (structProp.Value != null)
                    {
                        newStruct.Value = new List<PropertyData>();
                        foreach (var child in structProp.Value)
                        {
                            newStruct.Value.Add(CreatePropertyCopy(child, asset));
                        }
                    }
                    break;
                default:
                    // Map/Object/SoftObject/Byte 等：走原生深拷贝，避免只留下空 Name 骨架
                    return (PropertyData)source.Clone();
            }

            return newProp;
        }

        /// <summary>
        /// 创建新的数据行（克隆现有行并修改名称）
        /// </summary>
        public static StructPropertyData CreateNewRow(StructPropertyData template, string newRowName, UAsset asset)
        {
            var newRow = new StructPropertyData(FName.FromString(asset, newRowName));
            newRow.StructType = template.StructType;
            newRow.Value = new List<PropertyData>();

            foreach (var prop in template.Value)
            {
                var newProp = CreatePropertyCopy(prop, asset);
                if (newProp != null)
                {
                    newRow.Value.Add(newProp);
                }
            }

            return newRow;
        }

        /// <summary>
        /// 深拷贝 StructPropertyData 行（用于克隆新词条）。
        /// 使用逐字段克隆，避免 PropertyData.Clone() 后 NameMap 不一致导致导出崩溃。
        /// </summary>
        public static StructPropertyData CloneStructRow(StructPropertyData template, string newName, UAsset asset)
        {
            var newRow = new StructPropertyData(FName.FromString(asset, newName));
            newRow.StructType = template.StructType;
            newRow.Value = new List<PropertyData>();
            foreach (var prop in template.Value)
            {
                PropertyData clonedProp = CloneProperty(prop, asset);
                if (clonedProp != null)
                    newRow.Value.Add(clonedProp);
            }
            return newRow;
        }

        public static PropertyData CloneProperty(PropertyData source, UAsset asset)
        {
            switch (source)
            {
                case IntPropertyData intProp:
                    return new IntPropertyData(intProp.Name) { Value = intProp.Value };

                case FloatPropertyData floatProp:
                    return new FloatPropertyData(floatProp.Name) { Value = floatProp.Value };

                case DoublePropertyData doubleProp:
                    return new DoublePropertyData(doubleProp.Name) { Value = doubleProp.Value };

                case BoolPropertyData boolProp:
                    return new BoolPropertyData(boolProp.Name) { Value = boolProp.Value };

                case NamePropertyData nameProp:
                    return new NamePropertyData(nameProp.Name) { Value = nameProp.Value };

                case TextPropertyData textProp:
                    return new TextPropertyData(textProp.Name) { Value = textProp.Value };

                case EnumPropertyData enumProp:
                    // 必须保留 EnumType + InnerType；Value 保持原 FName（含 Dummy）
                    return new EnumPropertyData(enumProp.Name)
                    {
                        EnumType = enumProp.EnumType,
                        InnerType = enumProp.InnerType,
                        Value = enumProp.Value
                    };

                case StructPropertyData structProp:
                {
                    var newStruct = new StructPropertyData(structProp.Name)
                    {
                        StructType = structProp.StructType
                    };
                    var newProps = new List<PropertyData>();
                    foreach (var innerProp in structProp.Value)
                        newProps.Add(CloneProperty(innerProp, asset));
                    newStruct.Value = newProps;
                    return newStruct;
                }

                default:
                    // 其他类型（Str/Array/Map/Object/SoftObject/Byte 等）使用 UAssetAPI 原生深拷贝。
                    return (PropertyData)source.Clone();
            }
        }
    }
}

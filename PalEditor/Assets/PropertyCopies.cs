using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;

namespace PalEditor
{
    /// <summary>
    /// 同一资源内的模板复制，保留 FName 原有编号。跨资源写入需使用目标资产的名称表。
    /// </summary>
    internal static class PropertyCopies
    {
        //Uasset类型拷贝
        internal static PropertyData CreatePropertyCopy(PropertyData original)
        {
            switch (original)
            {
                case IntPropertyData intProp:
                    return new IntPropertyData(intProp.Name)
                    {
                        Value = intProp.Value
                    };

                case FloatPropertyData floatProp:
                    return new FloatPropertyData(floatProp.Name)
                    {
                        Value = floatProp.Value
                    };

                case DoublePropertyData doubleProp:
                    return new DoublePropertyData(doubleProp.Name)
                    {
                        Value = doubleProp.Value
                    };

                case BoolPropertyData boolProp:
                    return new BoolPropertyData(boolProp.Name)
                    {
                        Value = boolProp.Value
                    };

                case NamePropertyData nameProp:
                    return new NamePropertyData(nameProp.Name)
                    {
                        Value = nameProp.Value
                    };

                case TextPropertyData textProp:
                    return new TextPropertyData(textProp.Name)
                    {
                        Value = textProp.Value
                    };

                case StrPropertyData strProp:
                    return new StrPropertyData(strProp.Name)
                    {
                        Value = strProp.Value
                    };

                case EnumPropertyData enumProp:
                    return new EnumPropertyData(enumProp.Name)
                    {
                        EnumType = enumProp.EnumType,
                        InnerType = enumProp.InnerType,
                        Value = enumProp.Value
                    };

                case StructPropertyData structProp:
                    var newStruct = new StructPropertyData(structProp.Name)
                    {
                        StructType = structProp.StructType
                    };

                    var newProps = new List<PropertyData>();
                    foreach (var innerProp in structProp.Value)
                    {
                        newProps.Add(CreatePropertyCopy(innerProp));
                    }

                    newStruct.Value = newProps;
                    return newStruct;

                default:
                    return (PropertyData)original.Clone();
            }
        }
    }
}

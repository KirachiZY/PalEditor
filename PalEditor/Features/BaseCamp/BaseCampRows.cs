using System.Globalization;
using PalEditor.Util;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI;
using UAssetAPI.UnrealTypes;

namespace PalEditor
{
    /// <summary>
    /// 基地等级和任务行转换。行名表示等级，两个表的行号可能不同。
    /// </summary>
    internal static class BaseCampRows
    {
        internal static int ParseLevel(string name)
            => int.TryParse(name, NumberStyles.Integer, CultureInfo.InvariantCulture, out int lv) ? lv : 0;

        internal static BaseCampItem ConvertBaseCampLevelRow(StructPropertyData row)
        {
            int level = ParseLevel(row.Name.ToString());
            var item = new BaseCampItem { Level = level };
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                if (prop is IntPropertyData intProp)
                {
                    if (propName == "WorkerMaxNum") item.WorkerMaxNum = intProp.Value.ToString();
                    else if (propName == "BaseCampMaxNumInGuild") item.BaseCampMaxNumInGuild = intProp.Value.ToString();
                }
            }
            return item;
        }

        internal static void FillBaseCampTaskRow(BaseCampItem item, StructPropertyData row)
        {
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                if (prop is IntPropertyData intProp)
                {
                    if (propName == "BuildObjectNum1") item.BuildObjectNum1 = intProp.Value.ToString();
                    else if (propName == "BuildObjectNum2") item.BuildObjectNum2 = intProp.Value.ToString();
                    else if (propName == "BuildObjectNum3") item.BuildObjectNum3 = intProp.Value.ToString();
                }
                else if (propName is "BuildObject1" or "BuildObject2" or "BuildObject3")
                {
                    // 新版是可选建筑的 Name 数组。现有选择器只显示第一项，其余选项保留原样。
                    var first = prop is ArrayPropertyData arr ? arr.Value?.FirstOrDefault() : prop;
                    string name = (first as NamePropertyData)?.Value?.ToString() ?? "None";
                    if (propName == "BuildObject1") item.BuildObject1 = name;
                    else if (propName == "BuildObject2") item.BuildObject2 = name;
                    else item.BuildObject3 = name;
                }
            }
        }

        internal static void UpdateBaseCampLevelRow(UAsset asset, StructPropertyData row, BaseCampItem bc)
        {
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "WorkerMaxNum": PropertyValues.UpdateInt(prop, bc.WorkerMaxNum, asset); break;
                    case "BaseCampMaxNumInGuild": PropertyValues.UpdateInt(prop, bc.BaseCampMaxNumInGuild, asset); break;
                }
            }
        }

        private static void UpdateBuilding(UAsset asset, PropertyData property, string id)
        {
            if (property is not ArrayPropertyData array)
            {
                KlctManageHelp.UpdatePropertyValue(property, id, asset);
                return;
            }
            var first = array.Value?.FirstOrDefault() as NamePropertyData;
            if ((first?.Value?.ToString() ?? "None") == id) return;
            if (string.IsNullOrWhiteSpace(id) || id == "None")
            {
                array.Value = array.Value?.Skip(1).ToArray() ?? [];
                return;
            }
            if (first == null) array.Value = [first = new NamePropertyData(array.Name)];
            first.Value = FName.FromString(asset, id);
        }

        internal static void UpdateBaseCampTaskRow(UAsset asset, StructPropertyData row, BaseCampItem bc)
        {
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "BuildObject1": UpdateBuilding(asset, prop, bc.BuildObject1); break;
                    case "BuildObjectNum1": PropertyValues.UpdateInt(prop, bc.BuildObjectNum1, asset); break;
                    case "BuildObject2": UpdateBuilding(asset, prop, bc.BuildObject2); break;
                    case "BuildObjectNum2": PropertyValues.UpdateInt(prop, bc.BuildObjectNum2, asset); break;
                    case "BuildObject3": UpdateBuilding(asset, prop, bc.BuildObject3); break;
                    case "BuildObjectNum3": PropertyValues.UpdateInt(prop, bc.BuildObjectNum3, asset); break;
                }
            }
        }
    }
}

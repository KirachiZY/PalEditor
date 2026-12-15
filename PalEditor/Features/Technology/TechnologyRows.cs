using PalEditor.Util;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI.UnrealTypes;
using UAssetAPI;

namespace PalEditor
{
    /// <summary>
    /// 科技解锁引用以数组保存，新增元素必须保留属性和名称表的归属。
    /// </summary>
    internal static class TechnologyRows
    {
        internal static TechItem ConvertTechRow(StructPropertyData row)
        {
            var item = new TechItem { RowName = row.Name.ToString() };
            foreach (var prop in row.Value)
            {
                switch (prop.Name.ToString())
                {
                    case "Cost":
                        if (prop is IntPropertyData ipCost) item.Cost = ipCost.Value.ToString();
                        break;
                    case "LevelCap":
                        if (prop is IntPropertyData ipLevel) item.LevelCap = ipLevel.Value.ToString();
                        break;
                    case "RequireTechnology":
                        item.RequireTechnology = prop.RawValue?.ToString() ?? "None";
                        break;
                    case "IsBossTechnology":
                        if (prop is BoolPropertyData bp) item.IsBossTechnology = bp.Value;
                        break;
                    case "UnlockBuildObjects":
                        if (prop is ArrayPropertyData baArr)
                        {
                            foreach (var elem in baArr.Value)
                            {
                                var id = elem.RawValue?.ToString();
                                if (!string.IsNullOrEmpty(id))
                                    item.UnlockBuildObjects.Add(new TechRefEntry { Id = id });
                            }
                        }
                        break;
                    case "UnlockItemRecipes":
                        if (prop is ArrayPropertyData irArr)
                        {
                            foreach (var elem in irArr.Value)
                            {
                                var id = elem.RawValue?.ToString();
                                if (!string.IsNullOrEmpty(id))
                                    item.UnlockItemRecipes.Add(new TechRefEntry { Id = id });
                            }
                        }
                        break;
                }
            }
            return item;
        }

        /// <summary>在数据表中查找指定名称的非空数组，返回其首个元素作为克隆模板（可能为 null）。</summary>
        internal static PropertyData FindTechArrayTemplate(IList<StructPropertyData> data, string arrayName)
        {
            foreach (var row in data)
            {
                foreach (var prop in row.Value)
                {
                    if (prop.Name.ToString() == arrayName && prop is ArrayPropertyData arr
                        && arr.Value != null && arr.Value.Length > 0 && arr.Value[0] != null)
                        return arr.Value[0];
                }
            }
            return null;
        }

        internal static void UpdateTechRow(UAsset asset, StructPropertyData row, TechItem item, PropertyData buildTpl, PropertyData itemTpl)
        {
            foreach (var prop in row.Value)
            {
                switch (prop.Name.ToString())
                {
                    case "Cost":
                        KlctManageHelp.UpdatePropertyValue(prop, item.Cost, asset);
                        break;
                    case "LevelCap":
                        KlctManageHelp.UpdatePropertyValue(prop, item.LevelCap, asset);
                        break;
                    case "IsBossTechnology":
                        KlctManageHelp.UpdatePropertyValue(prop, item.IsBossTechnology, asset);
                        break;
                    case "RequireTechnology":
                        // 需要的科技可被清空为 None；UpdatePropertyValue 对 "None" 会早返回（保持不变），
                        // 故清空场景直接把 NameProperty 置为 None，其余情况走通用逻辑。
                        if (string.IsNullOrWhiteSpace(item.RequireTechnology) || item.RequireTechnology == "None")
                            prop.RawValue = new FName(asset, "None");
                        else
                            KlctManageHelp.UpdatePropertyValue(prop, item.RequireTechnology, asset);
                        break;
                    case "UnlockBuildObjects":
                        if (prop is ArrayPropertyData baArr)
                            RebuildTechRefArray(asset, baArr, item.UnlockBuildObjects, buildTpl);
                        break;
                    case "UnlockItemRecipes":
                        if (prop is ArrayPropertyData irArr)
                            RebuildTechRefArray(asset, irArr, item.UnlockItemRecipes, itemTpl);
                        break;
                }
            }
        }

        /// <summary>
        /// 用模型中的引用列表重建 Name 数组：空/None 条目跳过（等价于“移除子项”），
        /// 整列清空则数组变为空。元素克隆自当前资产模板以保持类型/FName 归属正确。
        /// </summary>
        private static void RebuildTechRefArray(UAsset asset, ArrayPropertyData arr, IEnumerable<TechRefEntry> entries, PropertyData template)
        {
            var list = new List<PropertyData>();
            foreach (var e in entries)
            {
                var id = (e?.Id ?? "").Trim();
                if (string.IsNullOrEmpty(id) || id == "None") continue;
                PropertyData elem = template != null
                    ? KlctManageHelp.CloneProperty(template, asset)
                    : new NamePropertyData(arr.Name);
                KlctManageHelp.UpdatePropertyValue(elem, id, asset);
                list.Add(elem);
            }
            arr.Value = list.ToArray();
        }
    }
}

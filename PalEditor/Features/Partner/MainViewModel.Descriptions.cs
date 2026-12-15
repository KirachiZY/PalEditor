using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI.UnrealTypes;

namespace PalEditor
{
    /// <summary>
    /// 维护首次激活介绍文本。词条和帕鲁页面共用同一组文本行。
    /// </summary>
    public partial class MainViewModel
    {
        /// <summary>写回被动介绍文本表（DT_PalFirstActivatedInfoText）到 uasset。</summary>
        private void UpdatePalFirstActivatedInfoAsset()
        {
            if (_palFirstActivatedInfoAsset.Exports[0] is not DataTableExport dataTableExport) return;
            for (int i = 0; i < _palFirstActivatedInfoList.Count; i++)
            {
                var row = dataTableExport.Table.Data.FirstOrDefault(x => x.Name.ToString() == _palFirstActivatedInfoList[i].__rowName);
                if (row != null)
                {
                    UpdatePalFirstActivatedInfoRow(row, _palFirstActivatedInfoList[i]);
                }
                else
                {
                    var newRow = CreatePalFirstActivatedInfoRow(_palFirstActivatedInfoList[i], dataTableExport.Table.Data[0]);
                    dataTableExport.Table.Data.Add(newRow);
                }
            }
        }

        private void UpdatePalFirstActivatedInfoRow(StructPropertyData row, TextDataItem item)
        {
            // 伙伴技能介绍原文多为本地化形式（CultureInvariantString 为 null），
            // 不可只在 CultureInvariant 存在时才写回，否则更新会被静默跳过。
            // 统一以 CultureInvariant 形式写入（与新建行一致），游戏读取时优先级最高。
            foreach (var prop in row.Value)
            {
                if (prop.Name.ToString() == "TextData" && prop is TextPropertyData textProp)
                {
                    textProp.CultureInvariantString = new FString(item.Text);
                }
            }
        }

        private StructPropertyData CreatePalFirstActivatedInfoRow(TextDataItem item, StructPropertyData template)
        {
            var newRow = new StructPropertyData(FName.FromString(_palFirstActivatedInfoAsset, item.__rowName));
            newRow.StructType = template.StructType;
            newRow.Value = new List<PropertyData>();
            foreach (var prop in template.Value)
            {
                var newProp = PropertyCopies.CreatePropertyCopy(prop);
                if (newProp.Name.ToString() == "TextData" && newProp is TextPropertyData textProp)
                {
                    textProp.CultureInvariantString = new FString(item.Text);
                    textProp.Value = new FString(item.__rowName + "_TextData");
                    textProp.Namespace = new FString("DT_PalFirstActivatedInfoText");
                }
                newRow.Value.Add(newProp);
            }
            return newRow;
        }
    }
}

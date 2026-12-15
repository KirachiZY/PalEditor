using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI.UnrealTypes;
using UAssetAPI;

namespace PalEditor
{
    /// <summary>
    /// 本地化行的读写。文本内容、命名空间、键必须一起维护。
    /// </summary>
    internal static class TextRows
    {
        // 从 TextPropertyData 读取显示文本：优先使用 CultureInvariantString，
        // 当其因文本以本地化形式存储而为 null 时，回退到 ToString() 解析，避免 NullReferenceException。
        internal static string ReadTextFromTextProperty(TextPropertyData textProp)
        {
            if (textProp.CultureInvariantString != null)
            {
                return textProp.CultureInvariantString.ToString();
            }

            string textValue = textProp.ToString();
            string[] parts = textValue.Split(',');
            return parts.Length >= 4 ? string.Join(",", parts.Skip(3)).Trim() : textValue;
        }

        // 构造一个以 "Base/Invariant" 形式存储的 FText 属性。
        // 关键：名称表(PAL_NAME_*)等行的原始文本常以「本地化文本」形式存储，
        // 仅原地修改 CultureInvariantString 无法让其以 Invariant 形式写回（新值被丢弃）。
        // 这里用全新 TextPropertyData 并同时设置 CultureInvariantString/Value/Namespace，
        // 与被动技能文本(UpdateDescTextRow/CreateDescTextDataRow)已验证可用的写法一致。
        private static TextPropertyData MakeBaseTextProperty(FName name, string text, string rowName, string namespaceStr)
        {
            return new TextPropertyData(name)
            {
                CultureInvariantString = new FString(text),
                Value = new FString(rowName + "_TextData"),
                Namespace = new FString(namespaceStr)
            };
        }

        internal static void UpdateTextRow(StructPropertyData row, TextDataItem item, string namespaceStr)
        {
            for (int i = 0; i < row.Value.Count; i++)
            {
                if (row.Value[i].Name.ToString() == "TextData" && row.Value[i] is TextPropertyData)
                {
                    // 用全新 Base 文本属性替换，确保本地化文本也能正确写回
                    row.Value[i] = MakeBaseTextProperty(row.Value[i].Name, item.Text, item.__rowName, namespaceStr);
                    break;
                }
            }
        }

        internal static StructPropertyData CreateTextDataRow(TextDataItem item, StructPropertyData template, UAsset asset, string namespaceStr)
        {
            var newRow = new StructPropertyData(FName.FromString(asset, item.__rowName));
            newRow.StructType = template.StructType;
            newRow.Value = new List<PropertyData>();

            foreach (var prop in template.Value)
            {
                var newProp = PropertyCopies.CreatePropertyCopy(prop);
                if (newProp.Name.ToString() == "TextData" && newProp is TextPropertyData textProp)
                {
                    // 用全新 Base 文本属性替换，确保本地化文本也能正确写回
                    newRow.Value.Add(MakeBaseTextProperty(newProp.Name, item.Text, item.__rowName, namespaceStr));
                }
                else
                {
                    newRow.Value.Add(newProp);
                }
            }
            return newRow;
        }
    }
}

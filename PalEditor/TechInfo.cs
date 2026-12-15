using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Text.RegularExpressions;
using UAssetAPI;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;

namespace PalEditor
{
    /// <summary>科技下拉可选项（TechId 即科技配方行名，名称取自科技名文本表/物品名）。</summary>
    public class TechOption
    {
        public string TechId { get; set; }
        public string DisplayName { get; set; }
        public string DisplayText => TechId == "None" ? "(无)" : $"{DisplayName} ({TechId})";
    }

    /// <summary>
    /// 科技静态信息：从 DT_TechnologyRecipeUnlock_Common（科技配方行）与
    /// DT_TechnologyNameText_Common（zh-Hans 本地化名称）构建。
    /// 科技行的 Name 字段（如 NAME_RECIPE_WORKBENCH）指向名称文本表，
    /// 文本可能是纯中文，也可能是 &lt;itemName id=|XXX|/&gt; 标签（需用物品名解析）。
    /// 供“需求科技”下拉与卡片中文名展示使用。
    /// </summary>
    public static class TechInfo
    {
        public static ObservableCollection<TechOption> AllTechs { get; } = new ObservableCollection<TechOption>();
        // RowName -> 展示中文名
        private static readonly Dictionary<string, string> NameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private static readonly Regex ItemTagRegex = new Regex(@"<itemName\s+id=\|(.+?)\|\s*/>", RegexOptions.IgnoreCase);

        public static void Build(UAsset techAsset, UAsset techNameTextAsset)
        {
            AllTechs.Clear();
            NameMap.Clear();

            // 允许“需求科技”置空
            AllTechs.Add(new TechOption { TechId = "None", DisplayName = "(无)" });

            // 1) 科技名文本表：行名 = NAME_RECIPE_XXX -> 本地化文本
            var nameKeyToText = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (techNameTextAsset?.Exports != null)
            {
                foreach (var export in techNameTextAsset.Exports)
                {
                    if (export is DataTableExport dte)
                    {
                        foreach (var row in dte.Table.Data)
                        {
                            string key = row.Name.ToString();
                            string text = null;
                            foreach (var prop in row.Value)
                            {
                                if (prop.Name.ToString() == "TextData" && prop is TextPropertyData tp)
                                {
                                    text = tp.CultureInvariantString?.Value;
                                    if (string.IsNullOrEmpty(text)) text = tp.Value?.Value;
                                }
                            }
                            if (!string.IsNullOrEmpty(text))
                                nameKeyToText[key] = text;
                        }
                    }
                }
            }

            // 2) 科技配方表：行名即 TechId，Name 字段指向文本表 key
            if (techAsset?.Exports != null)
            {
                foreach (var export in techAsset.Exports)
                {
                    if (export is DataTableExport dte)
                    {
                        foreach (var row in dte.Table.Data)
                        {
                            string techId = row.Name.ToString();
                            string nameKey = null;
                            foreach (var prop in row.Value)
                            {
                                if (prop.Name.ToString() == "Name")
                                    nameKey = prop.RawValue?.ToString();
                            }

                            string display = ResolveDisplay(techId, nameKey, nameKeyToText);
                            NameMap[techId] = display;
                            AllTechs.Add(new TechOption { TechId = techId, DisplayName = display });
                        }
                    }
                }
            }
        }

        private static string ResolveDisplay(string techId, string nameKey, Dictionary<string, string> nameKeyToText)
        {
            string text = null;
            if (!string.IsNullOrEmpty(nameKey) && nameKey != "None")
                nameKeyToText.TryGetValue(nameKey, out text);

            if (string.IsNullOrWhiteSpace(text) || IsPlaceholder(text))
                return techId;

            // 解析 <itemName id=|XXX|/> 标签为物品中文名
            if (text.Contains("<itemName", StringComparison.OrdinalIgnoreCase))
            {
                string replaced = ItemTagRegex.Replace(text, m =>
                {
                    string itemId = m.Groups[1].Value;
                    return ItemInfo.GetDisplayName(itemId);
                });
                if (string.IsNullOrWhiteSpace(replaced) || replaced.Contains("<itemName", StringComparison.OrdinalIgnoreCase))
                    return techId;
                return replaced;
            }

            return text;
        }

        private static bool IsPlaceholder(string text)
        {
            var t = text.Trim();
            if (t.StartsWith("zh-hans text", StringComparison.OrdinalIgnoreCase)) return true;
            if (t.StartsWith("en text", StringComparison.OrdinalIgnoreCase)) return true;
            if (t.Equals("en Text", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static string GetDisplayName(string techId)
        {
            if (string.IsNullOrWhiteSpace(techId) || techId == "None")
                return "(无)";
            return NameMap.TryGetValue(techId, out var n) ? n : techId;
        }
    }
}

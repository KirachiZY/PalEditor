using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.RegularExpressions;
using UAssetAPI;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;

namespace PalEditor
{
    /// <summary>物品下拉可选项（物品表行名即 ItemId，名称取自物品名文本表）。</summary>
    public class ItemOption
    {
        public string ItemId { get; set; }
        public string DisplayName { get; set; }
        public string DisplayText => $"{DisplayName} ({ItemId})";
    }

    /// <summary>
    /// 物品静态信息：从 DT_ItemDataTable（物品 ID 列表）与
    /// DT_ItemNameText（zh-Hans 本地化名称）构建，供掉落物品下拉选择使用。
    /// </summary>
    public static class ItemInfo
    {
        public static ObservableCollection<ItemOption> AllItems { get; } = new ObservableCollection<ItemOption>();

        /// <summary>商店候选项：首项 (无) + 全部物品。</summary>
        public static ObservableCollection<ItemOption> ShopCandidates { get; } = new ObservableCollection<ItemOption>();

        private static readonly Dictionary<string, string> NameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, int> PriceMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public static void Build(UAsset itemTableAsset, UAsset itemNameTextAsset)
        {
            AllItems.Clear();
            NameMap.Clear();
            ShopCandidates.Clear();

            // 1) 物品名文本表：行名 = ITEM_NAME_{ItemId}
            if (itemNameTextAsset?.Exports != null)
            {
                foreach (var export in itemNameTextAsset.Exports)
                {
                    if (export is DataTableExport dte)
                    {
                        foreach (var row in dte.Table.Data)
                        {
                            string rowName = row.Name.ToString();
                            if (!rowName.StartsWith("ITEM_NAME_", StringComparison.OrdinalIgnoreCase))
                                continue;

                            string itemId = rowName.Substring("ITEM_NAME_".Length);
                            string name = itemId;
                            foreach (var prop in row.Value)
                            {
                                if (prop.Name.ToString() == "TextData" && prop is TextPropertyData tp)
                                {
                                    string src = tp.CultureInvariantString?.Value;
                                    if (string.IsNullOrEmpty(src)) src = tp.Value?.Value;
                                    if (!string.IsNullOrEmpty(src)) name = src;
                                }
                            }
                            NameMap[itemId] = name;
                        }
                    }
                }
            }

            // 2) 物品表：行名即 ItemId，构造可选项
            if (itemTableAsset?.Exports != null)
            {
                foreach (var export in itemTableAsset.Exports)
                {
                    if (export is DataTableExport dte)
                    {
                        foreach (var row in dte.Table.Data)
                        {
                            string itemId = row.Name.ToString();
                            string display = NameMap.TryGetValue(itemId, out var n) ? n : itemId;
                            AllItems.Add(new ItemOption { ItemId = itemId, DisplayName = display });
                        }
                    }
                }
            }

            RebuildShopCandidates();
        }

        /// <summary>
        /// 从 DA_StaticItemDataAsset 构建物品默认价格表（PalStaticItemDataBase.Price）。
        /// 商店 OverridePrice=0 时游戏会回落到此默认价。
        /// </summary>
        public static void BuildPrices(UAsset staticItemDataAsset)
        {
            PriceMap.Clear();
            if (staticItemDataAsset?.Exports == null) return;

            foreach (var export in staticItemDataAsset.Exports)
            {
                if (export is not NormalExport ne || ne.Data == null || ne.Data.Count == 0)
                    continue;

                string id = null;
                int? price = null;
                foreach (var p in ne.Data)
                {
                    string n = p.Name.ToString();
                    if (n == "ID")
                    {
                        if (p is NamePropertyData np) id = np.Value?.ToString();
                        else if (p is StrPropertyData sp) id = sp.Value?.Value;
                        else id = p.RawValue?.ToString();
                    }
                    else if (n == "Price" && p is IntPropertyData ip)
                        price = ip.Value;
                }

                if (!string.IsNullOrWhiteSpace(id) && price.HasValue)
                    PriceMap[id] = price.Value;
            }
        }

        public static void RebuildShopCandidates()
        {
            ShopCandidates.Clear();
            ShopCandidates.Add(new ItemOption { ItemId = "None", DisplayName = "(无)" });
            foreach (var item in AllItems)
                ShopCandidates.Add(item);
        }

        public static string GetDisplayName(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId) || itemId == "None")
                return "(无)";
            return NameMap.TryGetValue(itemId, out var n) ? n : itemId;
        }

        /// <summary>写入物品中文名（内存 NameMap + 下拉选项）；不写盘。</summary>
        public static void SetName(string itemId, string name)
        {
            if (string.IsNullOrWhiteSpace(itemId) || itemId.Equals("None", StringComparison.OrdinalIgnoreCase))
                return;
            string text = name ?? string.Empty;
            NameMap[itemId] = text;
            var opt = AllItems.FirstOrDefault(i => i.ItemId.Equals(itemId, StringComparison.OrdinalIgnoreCase));
            if (opt != null)
                opt.DisplayName = string.IsNullOrEmpty(text) ? itemId : text;
            var shop = ShopCandidates.FirstOrDefault(i => i.ItemId.Equals(itemId, StringComparison.OrdinalIgnoreCase));
            if (shop != null && !shop.ItemId.Equals("None", StringComparison.OrdinalIgnoreCase))
                shop.DisplayName = string.IsNullOrEmpty(text) ? itemId : text;
        }

        /// <summary>
        /// 解析变体族：成功时返回基础行名与等级（1-based）。
        /// 规则同 <see cref="GetWeaponDisplayName"/>。
        /// </summary>
        public static bool TryGetVariant(string rowName, out string baseRow, out int tier)
            => TryParseVariant(rowName, out baseRow, out tier);

        /// <summary>
        /// 同族键：有后缀的变体（SemiAutoRifle_2 / AssaultRifle_Default3）归到基础行；
        /// 无后缀的 1 品（SemiAutoRifle）自身即为族键。
        /// </summary>
        public static string GetFamilyKey(string rowName)
        {
            if (string.IsNullOrEmpty(rowName)) return string.Empty;
            if (TryParseVariant(rowName, out string baseRow, out _))
                return baseRow ?? rowName;
            return rowName;
        }

        /// <summary>同族各品级共用同一显示名（游戏内 1~5 品名称相同）。</summary>
        public static string FormatVariantDisplayName(string baseName, int tier)
        {
            return baseName ?? string.Empty;
        }

        /// <summary>
        /// 从当前编辑文本还原「共享名」：若编辑的是 LvN 且文本以品级数字结尾（旧 UI 曾显示「名2」），则剥掉后缀。
        /// </summary>
        public static string ExtractFamilyBaseName(string rowName, string editedDisplayName)
        {
            string text = (editedDisplayName ?? string.Empty).Trim();
            if (!TryParseVariant(rowName, out _, out int tier) || tier <= 1)
                return text;
            string suffix = tier.ToString();
            if (text.EndsWith(suffix, StringComparison.Ordinal) && text.Length > suffix.Length)
                return text.Substring(0, text.Length - suffix.Length);
            return text;
        }

        /// <summary>物品静态默认价格；未知物品返回 null。</summary>
        public static int? GetDefaultPrice(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId) || itemId.Equals("None", StringComparison.OrdinalIgnoreCase))
                return null;
            return PriceMap.TryGetValue(itemId, out var p) ? p : (int?)null;
        }

        /// <summary>
        /// 判断本地化名称是否有效。物品名文本表里高等级武器变体的名称常为占位符
        /// （源串写死 "zh-hans text"）或直接缺失，此时视为无效，需要另行推导。
        /// </summary>
        private static bool IsValidName(string id, string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return false;
            if (string.Equals(name, id, StringComparison.OrdinalIgnoreCase)) return false;
            var t = name.Trim();
            // 未完成本地化时源串常为 "zh-hans text" / "en text" 之类占位符
            if (t.StartsWith("zh-hans text", StringComparison.OrdinalIgnoreCase)) return false;
            if (t.StartsWith("en text", StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        /// <summary>
        /// 武器显示名称解析：
        /// 1) 若该武器自身有有效本地化名称，原样返回；
        /// 2) 否则（占位符或缺失，如突击步枪 Default2~5），回退到基础武器（品级1）的真实名称——
        ///    同族各品级在游戏中显示同一名称；
        /// 3) 若仍无法推导，则回退为行名。
        /// </summary>
        public static string GetWeaponDisplayName(string rowName)
        {
            if (string.IsNullOrWhiteSpace(rowName) || rowName == "None")
                return "(无)";

            NameMap.TryGetValue(rowName, out var raw);
            if (IsValidName(rowName, raw)) return raw;

            if (TryParseVariant(rowName, out string baseRow, out _))
            {
                NameMap.TryGetValue(baseRow, out var baseName);
                if (IsValidName(baseRow, baseName))
                    return baseName;
            }

            return rowName;
        }

        /// <summary>
        /// 从武器行名中解析出“基础武器行名”与“等级序号”。支持三种后缀规律：
        /// P1: X_Default1..N（数字紧跟 Default，基础行为 X_Default1，如 AssaultRifle_Default2 → 突击步枪2）；
        /// P2: X_2 / X_Default_2 / Bat3_2（下划线 + 数字，基础行为 X）；
        /// P3: X2（无下划线的尾随数字，基础行为 X，如 GrapplingGun2）。
        /// </summary>
        private static bool TryParseVariant(string rowName, out string baseRow, out int tier)
        {
            baseRow = null;
            tier = 1;

            var m = Regex.Match(rowName, @"^(.+_Default)(\d+)$");
            if (m.Success)
            {
                baseRow = m.Groups[1].Value + "1";
                tier = int.Parse(m.Groups[2].Value);
                return true;
            }

            m = Regex.Match(rowName, @"^(.+)_(\d+)$");
            if (m.Success)
            {
                baseRow = m.Groups[1].Value;
                tier = int.Parse(m.Groups[2].Value);
                return true;
            }

            m = Regex.Match(rowName, @"^(.+?)(\d+)$");
            if (m.Success)
            {
                baseRow = m.Groups[1].Value;
                tier = int.Parse(m.Groups[2].Value);
                return true;
            }

            return false;
        }
    }
}

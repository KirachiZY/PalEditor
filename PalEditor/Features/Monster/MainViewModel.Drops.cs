using System.Collections.ObjectModel;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI.UnrealTypes;
using UAssetAPI;

namespace PalEditor
{
    /// <summary>
    /// 按帕鲁行名与等级对应普通和稀有掉落。保留原始行名以便回写同一行。
    /// </summary>
    public partial class MainViewModel
    {
        private UAsset _palDropItemAsset;

        private void LoadPalDropItemData()
        {
            // 先为每个帕鲁准备 10 个普通掉落槽位（默认 None）。
            // 传说掉落行不预填：仅当数据表确实存在对应行时才填充，
            // 以严格遵循数据表原始结果（同一 CharacterID 的普通/传说行不可合并）。
            foreach (var monster in MonsterItems)
            {
                if (monster.NormalDropItems.Count == 0)
                {
                    for (int i = 1; i <= 10; i++)
                        monster.NormalDropItems.Add(new PalDropItemEntry { Index = i });
                }
                // 重新加载时清空旧的传说掉落状态，避免残留。
                monster.LegendaryDropItems.Clear();
                monster.HasLegendaryDrop = false;
                monster.NormalDropRowName = null;
                monster.LegendaryDropRowName = null;
                monster.NormalDropLevel = 0;
                monster.LegendaryDropLevel = 80;
            }

            if (_palDropItemAsset?.Exports == null) return;

            foreach (var exportItem in _palDropItemAsset.Exports)
            {
                if (exportItem is not DataTableExport dataTableExport) continue;

                foreach (var row in dataTableExport.Table.Data)
                {
                    string characterId = null;
                    string levelStr = "0";
                    var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    foreach (var prop in row.Value)
                    {
                        string pname = prop.Name.ToString();
                        string val = PropertyValues.GetPropStringValue(prop);
                        if (pname == "CharacterID") characterId = val;
                        else if (pname == "Level") levelStr = val;
                        else fields[pname] = val;
                    }
                    if (string.IsNullOrEmpty(characterId)) continue;

                    var monster = MonsterItems.FirstOrDefault(m => m.RowName == characterId);
                    if (monster == null) continue;

                    // Level 0 = 普通掉落；非 0（通常 80）= 传说掉落。严格按数据表区分，不合并。
                    bool isLegendary = !string.IsNullOrWhiteSpace(levelStr) && levelStr != "0";

                    ObservableCollection<PalDropItemEntry> target;
                    if (isLegendary)
                    {
                        if (monster.LegendaryDropItems.Count == 0)
                            for (int i = 1; i <= 10; i++)
                                monster.LegendaryDropItems.Add(new PalDropItemEntry { Index = i });
                        monster.HasLegendaryDrop = true;
                        monster.LegendaryDropRowName = row.Name.ToString();
                        if (int.TryParse(levelStr, out var lv)) monster.LegendaryDropLevel = lv;
                        target = monster.LegendaryDropItems;
                    }
                    else
                    {
                        monster.NormalDropRowName = row.Name.ToString();
                        if (int.TryParse(levelStr, out var lv)) monster.NormalDropLevel = lv;
                        target = monster.NormalDropItems;
                    }

                    for (int i = 1; i <= 10; i++)
                    {
                        var entry = target.FirstOrDefault(e => e.Index == i)
                                  ?? new PalDropItemEntry { Index = i };
                        fields.TryGetValue($"ItemId{i}", out var itemId);
                        fields.TryGetValue($"Rate{i}", out var rate);
                        fields.TryGetValue($"min{i}", out var min);
                        fields.TryGetValue($"Max{i}", out var max);
                        entry.ItemId = string.IsNullOrWhiteSpace(itemId) ? "None" : itemId;
                        entry.Rate = string.IsNullOrEmpty(rate) ? "0" : rate;
                        entry.Min = string.IsNullOrEmpty(min) ? "0" : min;
                        entry.Max = string.IsNullOrEmpty(max) ? "0" : max;
                        if (target.FirstOrDefault(e => e.Index == i) == null)
                            target.Add(entry);
                    }
                }
            }
        }

        private void UpdatePalDropItemAsset()
        {
            if (_palDropItemAsset?.Exports == null) return;

            foreach (var exportItem in _palDropItemAsset.Exports)
            {
                if (exportItem is not DataTableExport dataTableExport) continue;

                var rowDict = new Dictionary<string, StructPropertyData>(StringComparer.OrdinalIgnoreCase);
                foreach (var r in dataTableExport.Table.Data)
                    rowDict[r.Name.ToString()] = r;

                StructPropertyData templateRow = dataTableExport.Table.Data.FirstOrDefault();

                foreach (var monster in MonsterItems)
                {
                    // 普通掉落（Level 0）：每个帕鲁都应有此行
                    ApplyDropRow(dataTableExport, rowDict, templateRow, monster,
                        monster.NormalDropItems, monster.NormalDropRowName,
                        monster.RowName + "000", monster.NormalDropLevel);

                    // 传说掉落（Level 80 等）：仅当数据表原有此行时才写回，
                    // 严格遵循原表，不擅自为没有传说掉落的帕鲁创建行。
                    if (monster.HasLegendaryDrop)
                    {
                        ApplyDropRow(dataTableExport, rowDict, templateRow, monster,
                            monster.LegendaryDropItems, monster.LegendaryDropRowName,
                            monster.RowName + monster.LegendaryDropLevel.ToString("D3"),
                            monster.LegendaryDropLevel);
                    }
                }
            }
        }

        // 将一组掉落数据应用到 uasset 中对应的那一行（普通或传说），
        // 按加载时记录的真实行名严格对应，避免把同一 CharacterID 的多行误合并。
        private void ApplyDropRow(DataTableExport dte,
            Dictionary<string, StructPropertyData> rowDict,
            StructPropertyData template,
            MonsterItem monster,
            ObservableCollection<PalDropItemEntry> items,
            string storedRowName, string fallbackRowName, int level)
        {
            string rowName = string.IsNullOrEmpty(storedRowName) ? fallbackRowName : storedRowName;
            rowDict.TryGetValue(rowName, out var row);

            if (row == null)
            {
                // 兼容：行名不一致时按 CharacterID + Level 匹配
                row = dte.Table.Data.FirstOrDefault(r =>
                {
                    string cid = null, lv = null;
                    foreach (var p in r.Value)
                    {
                        string pn = p.Name.ToString();
                        if (pn == "CharacterID") cid = p.RawValue?.ToString();
                        else if (pn == "Level") lv = PropertyValues.GetPropStringValue(p);
                    }
                    return cid == monster.RowName && lv == level.ToString();
                });
                if (row != null) rowDict[rowName] = row;
            }

            if (row == null)
            {
                if (template == null) return;
                row = CreatePalDropItemRow(monster, template, level, rowName, items);
                if (row == null) return;
                dte.Table.Data.Add(row);
                rowDict[rowName] = row;
            }
            else
            {
                UpdatePalDropItemRow(row, monster, items, level);
            }
        }

        private StructPropertyData CreatePalDropItemRow(MonsterItem monster, StructPropertyData template, int level, string rowName, ObservableCollection<PalDropItemEntry> items)
        {
            var newRow = new StructPropertyData(FName.FromString(_palDropItemAsset, rowName));
            newRow.StructType = template.StructType;
            newRow.Value = new List<PropertyData>();

            foreach (var prop in template.Value)
            {
                var newProp = PropertyCopies.CreatePropertyCopy(prop);
                UpdatePalDropItemRowProperty(newProp, monster, items, level);
                newRow.Value.Add(newProp);
            }
            return newRow;
        }

        private void UpdatePalDropItemRow(StructPropertyData row, MonsterItem monster, ObservableCollection<PalDropItemEntry> items, int level)
        {
            foreach (var prop in row.Value)
                UpdatePalDropItemRowProperty(prop, monster, items, level);
        }

        private void UpdatePalDropItemRowProperty(PropertyData prop, MonsterItem monster, ObservableCollection<PalDropItemEntry> items, int level)
        {
            string pname = prop.Name.ToString();
            if (pname == "CharacterID")
            {
                KlctManageHelp.UpdatePropertyValue(prop, monster.RowName, _palDropItemAsset);
                return;
            }
            if (pname == "Level")
            {
                KlctManageHelp.UpdatePropertyValue(prop, level, _palDropItemAsset);
                return;
            }
            foreach (var entry in items)
            {
                int i = entry.Index;
                if (pname == $"ItemId{i}") { KlctManageHelp.UpdatePropertyValue(prop, entry.ItemId, _palDropItemAsset); return; }
                if (pname == $"Rate{i}") { KlctManageHelp.UpdatePropertyValue(prop, entry.Rate, _palDropItemAsset); return; }
                if (pname == $"min{i}") { KlctManageHelp.UpdatePropertyValue(prop, entry.Min, _palDropItemAsset); return; }
                if (pname == $"Max{i}") { KlctManageHelp.UpdatePropertyValue(prop, entry.Max, _palDropItemAsset); return; }
            }
        }
    }
}

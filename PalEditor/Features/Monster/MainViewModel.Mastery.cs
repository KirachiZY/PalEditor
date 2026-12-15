using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI;

namespace PalEditor
{
    /// <summary>
    /// 帕鲁的技能掌握等级。保存时只维护掌握关系，技能基础数值由技能模块管理。
    /// </summary>
    public partial class MainViewModel
    {
        private UAsset _wazaMasterLevelAsset;

        private void LoadWazaMasterLevelData()
        {
            // 先清空所有帕鲁的掌握技能
            foreach (var monster in MonsterItems)
            {
                monster.WazaMasterLevels.Clear();
            }

            if (_wazaMasterLevelAsset?.Exports == null) return;

            foreach (var exportItem in _wazaMasterLevelAsset.Exports)
            {
                if (exportItem is DataTableExport dataTableExport)
                {
                    foreach (var row in dataTableExport.Table.Data)
                    {
                        var item = new WazaMasterLevelItem { RowName = row.Name.ToString() };

                        foreach (var prop in row.Value)
                        {
                            string propName = prop.Name.ToString();
                            object rawValue = prop.RawValue;
                            string value = rawValue?.ToString() ?? string.Empty;

                            switch (propName)
                            {
                                case "PalId": item.PalId = value; break;
                                case "WazaID": item.WazaID = StripEnumPrefix(value); break;
                                case "Level": item.Level = value; break;
                            }
                        }

                        // 将掌握技能关联到对应的帕鲁
                        var monster = MonsterItems.FirstOrDefault(m => m.RowName == item.PalId);
                        if (monster != null)
                        {
                            monster.WazaMasterLevels.Add(item);
                        }
                    }
                }
            }
        }

        private void AddWazaMasterLevel()
        {
            if (SelectedMonsterItem == null) return;

            // 生成新的RowName: 帕鲁名+三位数字序号
            int maxNum = 0;
            foreach (var existing in SelectedMonsterItem.WazaMasterLevels)
            {
                string numPart = new string(existing.RowName.SkipWhile(c => !char.IsDigit(c)).TakeWhile(char.IsDigit).ToArray());
                if (int.TryParse(numPart, out int n))
                    maxNum = Math.Max(maxNum, n);
            }
            string newRowName = $"{SelectedMonsterItem.RowName}{(maxNum + 1):D3}";

            var newItem = new WazaMasterLevelItem
            {
                RowName = newRowName,
                PalId = SelectedMonsterItem.RowName,
                WazaID = "",
                Level = "1"
            };

            SelectedMonsterItem.WazaMasterLevels.Add(newItem);

            // 注意：不再在这里立即创建uasset行
            // 新行会在保存时由 UpdateWazaMasterLevelAsset 统一创建
            // 这样可以确保使用用户编辑后的最新值，而不是默认值
        }

        private void RemoveWazaMasterLevel(WazaMasterLevelItem targetItem)
        {
            if (SelectedMonsterItem == null || targetItem == null) return;

            SelectedMonsterItem.WazaMasterLevels.Remove(targetItem);

            // 从uasset中移除对应行
            if (_wazaMasterLevelAsset?.Exports != null)
            {
                foreach (var exportItem in _wazaMasterLevelAsset.Exports)
                {
                    if (exportItem is DataTableExport dataTableExport)
                    {
                        var row = dataTableExport.Table.Data.FirstOrDefault(x => x.Name.ToString() == targetItem.RowName);
                        if (row != null)
                        {
                            dataTableExport.Table.Data.Remove(row);
                        }
                        break;
                    }
                }
            }
        }

        /// <summary>去除枚举前缀（如 EPalWazaID::）</summary>
        private string StripEnumPrefix(string value)
        {
            if (string.IsNullOrEmpty(value)) return value;
            const string prefix = "EPalWazaID::";
            if (value.StartsWith(prefix, StringComparison.Ordinal))
                return value.Substring(prefix.Length);
            return value;
        }

        /// <summary>确保枚举前缀存在（如 EPalWazaID::）</summary>
        private string EnsureEnumPrefix(string value)
        {
            if (string.IsNullOrEmpty(value)) return "EPalWazaID::";
            const string prefix = "EPalWazaID::";
            if (value.StartsWith(prefix, StringComparison.Ordinal))
                return value;
            return prefix + value;
        }

        private void UpdateWazaMasterLevelAsset()
        {
            if (_wazaMasterLevelAsset?.Exports == null)
            {
                return;
            }

            foreach (var exportItem in _wazaMasterLevelAsset.Exports)
            {
                if (exportItem is not DataTableExport dataTableExport) continue;

                // 构建行名→行的字典
                var rowDict = new Dictionary<string, StructPropertyData>();
                foreach (var existingRow in dataTableExport.Table.Data)
                    rowDict[existingRow.Name.ToString()] = existingRow;

                // 取第一行作为模板
                StructPropertyData templateRow = dataTableExport.Table.Data.FirstOrDefault();

                foreach (var monster in MonsterItems)
                {
                    foreach (var wazaItem in monster.WazaMasterLevels)
                    {
                        if (rowDict.TryGetValue(wazaItem.RowName, out var row))
                        {
                            // 更新已有行
                            UpdateWazaMasterLevelRow(row, wazaItem);
                        }
                        else if (templateRow != null)
                        {
                            // 创建新行
                            var newRow = CreateWzaMasterLevelRow(wazaItem, templateRow);
                            if (newRow != null)
                            {
                                rowDict[wazaItem.RowName] = newRow;
                                dataTableExport.Table.Data.Add(newRow);
                            }
                        }
                    }
                }
            }
        }

        /// <summary>
        /// 创建新的WazaMasterLevel行 - 直接使用已验证工作的 KlctManageHelp.CloneStructRow
        /// </summary>
        private StructPropertyData CreateWzaMasterLevelRow(WazaMasterLevelItem item, StructPropertyData template)
        {
            // ★ 使用 CloneStructRow（与 RemoveWzaMasterLevel 等功能使用相同方法）
            var newRow = KlctManageHelp.CloneStructRow(template, item.RowName, _wazaMasterLevelAsset);

            if (newRow == null)
            {
                return null;
            }

            // 填充用户编辑的值
            FillWzaMasterLevelRowValues(newRow, item);

            return newRow;
        }

        /// <summary>
        /// 填充WazaMasterLevel行的属性值（更新已有行时调用）
        /// </summary>
        private void FillWzaMasterLevelRowValues(StructPropertyData row, WazaMasterLevelItem item)
        {
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "PalId":
                        KlctManageHelp.UpdatePropertyValue(prop, !string.IsNullOrEmpty(item.PalId) ? item.PalId : "None", _wazaMasterLevelAsset);
                        break;
                    case "WazaID":
                        if (!string.IsNullOrEmpty(item.WazaID))
                        {
                            string wzaValue = EnsureEnumPrefix(StripEnumPrefix(item.WazaID));
                            KlctManageHelp.UpdatePropertyValue(prop, wzaValue, _wazaMasterLevelAsset);
                        }
                        else
                        {
                            KlctManageHelp.UpdatePropertyValue(prop, "None", _wazaMasterLevelAsset);
                        }
                        break;
                    case "Level":
                        int lvl = 1;
                        if (!string.IsNullOrEmpty(item.Level))
                            int.TryParse(item.Level, out lvl);
                        KlctManageHelp.UpdatePropertyValue(prop, lvl, _wazaMasterLevelAsset);
                        break;
                }
            }
        }

        private void UpdateWazaMasterLevelRow(StructPropertyData row, WazaMasterLevelItem item)
        {
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "PalId":
                        KlctManageHelp.UpdatePropertyValue(prop, item.PalId, _wazaMasterLevelAsset);
                        break;
                    case "WazaID":
                        // 先strip再ensure，确保只有一层前缀
                        string wazaValue = EnsureEnumPrefix(StripEnumPrefix(item.WazaID));
                        KlctManageHelp.UpdatePropertyValue(prop, wazaValue, _wazaMasterLevelAsset);
                        break;
                    case "Level":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(item.Level), _wazaMasterLevelAsset);
                        break;
                }
            }
        }
    }
}

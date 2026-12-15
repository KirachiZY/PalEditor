using System.Collections.ObjectModel;
using System.ComponentModel;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.UnrealTypes;

namespace PalEditor
{
    /// <summary>
    /// 帕鲁名称、称号和长描述。多个形态可能引用同一文本键，修改时需防止递归通知。
    /// </summary>
    public partial class MainViewModel
    {
        private void LoadMonsterNameData()
        {
            _monsterNameList.Clear();

            if (_monsterNameAsset?.Exports == null) return;

            foreach (var exportItem in _monsterNameAsset.Exports)
            {
                if (exportItem is DataTableExport dataTableExport)
                {
                    foreach (var row in dataTableExport.Table.Data)
                    {
                        var item = new TextDataItem { __rowName = row.Name.ToString() };
                        foreach (var prop in row.Value)
                        {
                            if (prop.Name.ToString() == "TextData" && prop is TextPropertyData textProp)
                            {
                                item.Text = TextRows.ReadTextFromTextProperty(textProp);
                            }
                        }
                        _monsterNameList.Add(item);
                    }
                }
            }
        }

        private void LoadMonsterTitleData()
        {
            _monsterTitleList.Clear();

            if (_monsterTitleAsset?.Exports == null) return;

            foreach (var exportItem in _monsterTitleAsset.Exports)
            {
                if (exportItem is DataTableExport dataTableExport)
                {
                    foreach (var row in dataTableExport.Table.Data)
                    {
                        var item = new TextDataItem { __rowName = row.Name.ToString() };
                        foreach (var prop in row.Value)
                        {
                            if (prop.Name.ToString() == "TextData" && prop is TextPropertyData textProp)
                            {
                                item.Text = TextRows.ReadTextFromTextProperty(textProp);
                            }
                        }
                        _monsterTitleList.Add(item);
                    }
                }
            }
        }

        private void LinkMonsterData()
        {
            var titleByRow = IndexTextRows(_monsterTitleList);
            if (_monsterNameByRow == null || _monsterNameByRow.Count == 0)
                RebuildMonsterNameIndex();
            if (_palLongDescTextByKey == null)
                RebuildPalLongDescIndex();

            foreach (var monster in MonsterItems)
            {
                monster.PropertyChanged -= MonsterItem_OnPropertyChanged;

                string nameKey = ResolveMonsterNameKey(monster);
                var nameItem = FindMonsterNameRow(nameKey);
                if (nameItem != null)
                    monster.NameText = nameItem.Text;

                // 获取称谓（BOSS_NAME_* 等；大小写不敏感）
                string titleKey = IsUsableTextId(monster.NamePrefixID)
                    ? monster.NamePrefixID
                    : "PAL_NAME_" + monster.RowName;

                if (titleByRow.TryGetValue(titleKey ?? "", out var titleItem))
                    monster.TitleText = titleItem.Text;

                // 帕鲁介绍（长描述）
                monster.LongDescriptionText = GetPalLongDesc(monster.RowName);

                monster.PropertyChanged += MonsterItem_OnPropertyChanged;
            }

            MonsterItems = new ObservableCollection<MonsterItem>(
                DisplaySort.ByDisplayName(MonsterItems, x => x.DisplayText));
            // 排序后集合已换新，需重新挂接事件
            foreach (var monster in MonsterItems)
            {
                monster.PropertyChanged -= MonsterItem_OnPropertyChanged;
                monster.PropertyChanged += MonsterItem_OnPropertyChanged;
            }
        }

        private void MonsterItem_OnPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName != nameof(MonsterItem.NameText)) return;
            if (_syncingSharedMonsterName) return;
            if (sender is not MonsterItem source) return;
            PropagateSharedMonsterName(source);
        }

        /// <summary>
        /// OverrideNameTextID / 行名 → 实际名称表键。
        /// Boss/亚种等变体常共用基础帕鲁条目；游戏数据里 Override 偶有大小写笔误
        ///（如 BOSS_PinkCat → PAL_NAME_PInkCat），需大小写不敏感匹配，并在 Override 无效时按身份候选回退。
        /// </summary>
        private string ResolveMonsterNameKey(MonsterItem monster)
        {
            if (monster == null || string.IsNullOrEmpty(monster.RowName))
                return null;

            // Override 仅在名称表真实存在时采用（返回表内规范行名，便于与基础种共用写回）。
            if (IsUsableTextId(monster.OverrideNameTextID))
            {
                var overrideHit = FindMonsterNameRow(monster.OverrideNameTextID);
                if (overrideHit != null)
                    return overrideHit.__rowName;
            }

            foreach (var id in PalInfo.GetIdentityCandidates(monster.RowName))
            {
                var hit = FindMonsterNameRow("PAL_NAME_" + id);
                if (hit != null)
                    return hit.__rowName;
            }

            // 表中尚无条目：保留 Override（便于新建）或精确键。
            if (IsUsableTextId(monster.OverrideNameTextID))
                return monster.OverrideNameTextID;
            return "PAL_NAME_" + monster.RowName;
        }

        private Dictionary<string, TextDataItem> _monsterNameByRow;

        private Dictionary<string, string> _palLongDescTextByKey;

        private void RebuildMonsterNameIndex()
        {
            _monsterNameByRow = IndexTextRows(_monsterNameList);
        }

        private void RebuildPalLongDescIndex()
        {
            _palLongDescTextByKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (_palLongDescAsset?.Exports == null || _palLongDescAsset.Exports.Count == 0) return;
            if (_palLongDescAsset.Exports[0] is not DataTableExport dt) return;
            foreach (var row in dt.Table.Data)
            {
                string key = row.Name.ToString();
                string text = "";
                foreach (var prop in row.Value)
                {
                    if (prop.Name.ToString() == "TextData" && prop is TextPropertyData tp)
                    {
                        text = TextRows.ReadTextFromTextProperty(tp);
                        break;
                    }
                }
                _palLongDescTextByKey[key] = text;
            }
        }

        private TextDataItem FindMonsterNameRow(string key)
        {
            if (string.IsNullOrEmpty(key)) return null;
            if (_monsterNameByRow == null || _monsterNameByRow.Count == 0)
                RebuildMonsterNameIndex();
            return _monsterNameByRow != null && _monsterNameByRow.TryGetValue(key, out var hit) ? hit : null;
        }

        private static bool IsUsableTextId(string id)
            => !string.IsNullOrEmpty(id) && !id.Equals("None", StringComparison.OrdinalIgnoreCase);

        /// <summary>将名称同步到共用同一名称表键的其它个体，并刷新分布等下拉。</summary>
        private void PropagateSharedMonsterName(MonsterItem source)
        {
            string key = ResolveMonsterNameKey(source);
            if (string.IsNullOrEmpty(key)) return;

            _syncingSharedMonsterName = true;
            try
            {
                string newName = source.NameText ?? string.Empty;
                foreach (var m in MonsterItems)
                {
                    if (ReferenceEquals(m, source)) continue;
                    if (ResolveMonsterNameKey(m) == key && m.NameText != newName)
                        m.NameText = newName;
                }
                PalInfo.RefreshDisplayNames(MonsterItems);
            }
            finally
            {
                _syncingSharedMonsterName = false;
            }
        }

        // 根据帕鲁行名取长描述文本：键为 PAL_LONG_DESC_<RowName>；
        // Boss/亚种常无独立行，按身份候选回退到基础帕鲁长描述（与名称解析一致）。
        private string GetPalLongDesc(string rowName)
        {
            if (_palLongDescTextByKey == null)
                RebuildPalLongDescIndex();
            if (_palLongDescTextByKey == null || _palLongDescTextByKey.Count == 0)
                return "";

            foreach (var id in PalInfo.GetIdentityCandidates(rowName))
            {
                string key = "PAL_LONG_DESC_" + id;
                if (_palLongDescTextByKey.TryGetValue(key, out var text))
                    return text ?? "";
            }
            return "";
        }

        // 将帕鲁编辑后的长描述写回 DT_PalLongDescriptionText.uasset。
        // 每个帕鲁写入自己对应的键 PAL_LONG_DESC_<RowName>：
        //   - 普通个体：精确行存在则更新；
        //   - Boss 个体若无独立行，则基于首行克隆新建（二者在工具内各自可编辑、互不覆盖）。
        private void UpdatePalLongDescAsset()
        {
            if (_palLongDescAsset?.Exports[0] is not DataTableExport dataTableExport) return;
            if (dataTableExport.Table.Data.Count == 0) return;

            foreach (var monster in MonsterItems)
            {
                string descKey = "PAL_LONG_DESC_" + monster.RowName;
                var row = dataTableExport.Table.Data.FirstOrDefault(x => x.Name.ToString() == descKey);
                if (row == null)
                {
                    // 克隆首行作为模板，新建独立长描述行（避免 Boss 回退覆盖基础帕鲁）
                    row = KlctManageHelp.CloneStructRow(dataTableExport.Table.Data[0], descKey, _palLongDescAsset);
                    dataTableExport.Table.Data.Add(row);
                }

                foreach (var prop in row.Value)
                {
                    if (prop.Name.ToString() == "TextData" && prop is TextPropertyData textProp)
                    {
                        if (textProp.CultureInvariantString != null)
                            textProp.CultureInvariantString = new FString(monster.LongDescriptionText ?? "");
                    }
                }
            }
        }

        private void UpdateMonsterTitleAsset()
        {
            if (_monsterTitleAsset.Exports[0] is not DataTableExport dataTableExport) return;
            if (dataTableExport.Table.Data.Count == 0) return;

            var template = dataTableExport.Table.Data[0];
            for (int i = 0; i < _monsterTitleList.Count; i++)
            {
                var row = dataTableExport.Table.Data.FirstOrDefault(x => x.Name.ToString() == _monsterTitleList[i].__rowName);
                if (row != null)
                {
                    TextRows.UpdateTextRow(row, _monsterTitleList[i], "DT_NamePrefixText_Common");
                }
                else
                {
                    // 称谓行不存在则新建并写入（原代码只更新不新建，导致普通/自定义称谓永远无法保存）
                    var newRow = TextRows.CreateTextDataRow(_monsterTitleList[i], template, _monsterTitleAsset, "DT_NamePrefixText_Common");
                    dataTableExport.Table.Data.Add(newRow);
                }
            }
        }

        /// <summary>将 _monsterNameList 写回 DT_PalNameText_Common（含新建缺失行）。</summary>
        private void UpdateMonsterNameAsset()
        {
            if (_monsterNameAsset?.Exports == null || _monsterNameAsset.Exports.Count == 0) return;
            if (_monsterNameAsset.Exports[0] is not DataTableExport dataTableExport) return;
            if (dataTableExport.Table.Data.Count == 0) return;

            var template = dataTableExport.Table.Data[0];
            for (int i = 0; i < _monsterNameList.Count; i++)
            {
                var row = dataTableExport.Table.Data.FirstOrDefault(x => x.Name.ToString() == _monsterNameList[i].__rowName);
                if (row != null)
                {
                    TextRows.UpdateTextRow(row, _monsterNameList[i], "DT_PalNameText_Common");
                }
                else
                {
                    var newRow = TextRows.CreateTextDataRow(_monsterNameList[i], template, _monsterNameAsset, "DT_PalNameText_Common");
                    dataTableExport.Table.Data.Add(newRow);
                }
            }
        }
    }
}

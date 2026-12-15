using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI.UnrealTypes;

namespace PalEditor
{
    /// <summary>
    /// 伙伴主动技能共用的基础消耗和冷却。数值出现差异时按编辑内容分组并重定向绑定。
    /// </summary>
    public partial class MainViewModel
    {
        /// <summary>
        /// 从 DT_PartnerSkill 挂接 DatabaseRow。
        /// 注意：该表行名是 ActiveSkill.SkillName（如 OnHeadShoot），不是帕鲁 FName。
        /// </summary>
        private void AttachPartnerDatabaseRows()
        {
            foreach (var g in _partnerGroups.Values)
                g.DatabaseRow = null;
            _partnerDbBySkill.Clear();

            if (_partnerSkillDatabaseAsset?.Exports == null) return;

            foreach (var exportItem in _partnerSkillDatabaseAsset.Exports)
            {
                if (exportItem is not DataTableExport dataTableExport || dataTableExport.Table?.Data == null)
                    continue;

                foreach (var row in dataTableExport.Table.Data)
                {
                    string skillName = row.Name.ToString();
                    if (string.IsNullOrEmpty(skillName)) continue;
                    var data = PartnerRows.ReadPartnerDatabaseRow(row);
                    if (data == null) continue;
                    _partnerDbBySkill[skillName] = data;
                }
            }

            foreach (var g in _partnerGroups.Values)
            {
                string skillName = g.ActiveSkill?.SkillName;
                if (string.IsNullOrWhiteSpace(skillName)
                    || skillName.Equals("None", StringComparison.OrdinalIgnoreCase)
                    || skillName.Equals("Unknown", StringComparison.OrdinalIgnoreCase))
                    continue;
                if (_partnerDbBySkill.TryGetValue(skillName, out var data))
                {
                    // 每帕鲁独立副本：否则改普通个体冷却会立刻改到 Boss（同 SkillName 共享引用）
                    g.DatabaseRow = PartnerRows.ClonePartnerDatabaseRowData(data);
                }
            }

            OnPropertyChanged(nameof(SelectedPartnerDatabase));
            OnPropertyChanged(nameof(HasSelectedPartnerDatabase));
            OnPropertyChanged(nameof(HasPartnerSkillDatabaseAsset));
            OnPropertyChanged(nameof(ShowMissingPartnerSkillDatabaseHint));
        }

        private void UpdatePartnerDatabaseAsset()
        {
            if (_partnerSkillDatabaseAsset?.Exports == null) return;

            DataTableExport dbTable = null;
            var rowsByName = new Dictionary<string, StructPropertyData>(StringComparer.OrdinalIgnoreCase);
            foreach (var exportItem in _partnerSkillDatabaseAsset.Exports)
            {
                if (exportItem is not DataTableExport dataTableExport || dataTableExport.Table?.Data == null)
                    continue;
                dbTable = dataTableExport;
                foreach (var row in dataTableExport.Table.Data)
                    rowsByName[row.Name.ToString()] = row;
            }
            if (dbTable == null) return;

            var groupsWithDb = _partnerGroups.Values
                .Where(g => g?.DatabaseRow != null && !string.IsNullOrEmpty(g.DatabaseRow.RowName))
                .ToList();

            bool parameterRetargeted = false;
            foreach (var shareGroup in groupsWithDb.GroupBy(
                         g => g.DatabaseRow.RowName, StringComparer.OrdinalIgnoreCase))
            {
                string sharedName = shareGroup.Key ?? "";
                if (string.IsNullOrEmpty(sharedName) || !rowsByName.TryGetValue(sharedName, out var row))
                    continue;

                var members = shareGroup.ToList();
                var baseline = PartnerRows.ReadPartnerDatabaseRow(row);
                var clusters = PartnerComparison.ClusterPartnerDatabaseCopies(members);
                if (clusters.Count == 0) continue;

                int keepIdx = 0;
                for (int i = 0; i < clusters.Count; i++)
                {
                    if (PartnerComparison.PartnerDatabaseFieldsEqual(baseline, clusters[i][0].DatabaseRow))
                    {
                        keepIdx = i;
                        break;
                    }
                }

                var keepCluster = clusters[keepIdx];
                PartnerRows.WritePartnerDatabaseRow(_partnerSkillDatabaseAsset, row, keepCluster[0].DatabaseRow);
                foreach (var g in keepCluster)
                    PartnerComparison.CopyPartnerDatabaseFields(keepCluster[0].DatabaseRow, g.DatabaseRow);

                if (clusters.Count == 1)
                {
                    _partnerDbBySkill[sharedName] = keepCluster[0].DatabaseRow;
                    continue;
                }

                for (int i = 0; i < clusters.Count; i++)
                {
                    if (i == keepIdx) continue;
                    var cluster = clusters[i];
                    string newName = AllocateForkedPartnerRowName(
                        sharedName, cluster[0].PalFName, rowsByName.Keys);

                    var newRow = KlctManageHelp.CloneStructRow(row, newName, _partnerSkillDatabaseAsset);
                    PartnerRows.WritePartnerDatabaseRow(_partnerSkillDatabaseAsset, newRow, cluster[0].DatabaseRow);
                    dbTable.Table.Data.Add(newRow);
                    rowsByName[newName] = newRow;

                    foreach (var g in cluster)
                    {
                        PartnerComparison.CopyPartnerDatabaseFields(cluster[0].DatabaseRow, g.DatabaseRow);
                        g.DatabaseRow.RowName = newName;
                        if (g.ActiveSkill != null)
                            g.ActiveSkill.SkillName = newName;
                        if (RetargetPartnerActiveSkillName(g.PalFName, sharedName, newName))
                            parameterRetargeted = true;
                    }
                    _partnerDbBySkill[newName] = cluster[0].DatabaseRow;
                }

                _partnerDbBySkill[sharedName] = keepCluster[0].DatabaseRow;
            }

            if (parameterRetargeted)
                MarkDirty(DirtyTables.PartnerParameter);
        }

        /// <summary>分叉 Database 行后，把 Parameter.ActiveSkill.SkillName 指到新行。</summary>
        private bool RetargetPartnerActiveSkillName(string palFName, string oldSkillName, string newSkillName)
        {
            if (string.IsNullOrEmpty(palFName)
                || string.IsNullOrEmpty(oldSkillName)
                || string.IsNullOrEmpty(newSkillName)
                || string.Equals(oldSkillName, newSkillName, StringComparison.OrdinalIgnoreCase))
                return false;
            if (_partnerSkillParameterAsset?.Exports == null) return false;

            bool changed = false;
            foreach (var exportItem in _partnerSkillParameterAsset.Exports)
            {
                if (exportItem is not DataTableExport dataTableExport || dataTableExport.Table?.Data == null)
                    continue;
                var paramRow = dataTableExport.Table.Data.FirstOrDefault(r =>
                    string.Equals(r.Name.ToString(), palFName, StringComparison.OrdinalIgnoreCase));
                if (paramRow?.Value == null) continue;

                var activeProp = paramRow.Value.FirstOrDefault(p => p.Name.ToString() == "ActiveSkill")
                    as StructPropertyData;
                if (activeProp?.Value == null) continue;

                var skillNameProp = activeProp.Value.FirstOrDefault(p => p.Name.ToString() == "SkillName");
                if (skillNameProp == null) continue;
                string cur = skillNameProp.RawValue?.ToString() ?? string.Empty;
                if (!string.Equals(cur, oldSkillName, StringComparison.OrdinalIgnoreCase))
                    continue;
                KlctManageHelp.UpdatePropertyValue(skillNameProp, newSkillName, _partnerSkillParameterAsset);
                changed = true;
            }
            return changed;
        }
    }
}

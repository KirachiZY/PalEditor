using System.IO;
using System.Windows;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using static PalEditor.AssetCatalog;

namespace PalEditor
{
    /// <summary>
    /// 保存伙伴主动技能。先处理数据库分叉，再将最终引用写回参数表。
    /// </summary>
    public partial class MainViewModel
    {
        /// <summary>静默保存：伙伴主动技能（DT_PartnerSkillParameter + DT_PartnerSkill）。
        /// 仅写脏表；未改名称则跳过名称表。导出「伙伴技能」pak 含 Parameter 与 Database。</summary>
        private bool SavePartnerActiveCore()
        {
            const DirtyTables partnerMask =
                DirtyTables.NameText | DirtyTables.PalFirstActivated |
                DirtyTables.PartnerParameter | DirtyTables.PartnerDatabase;
            var dirty = _dirtyTables & partnerMask;
            if (dirty == DirtyTables.None)
            {
                LastSaveTime = DateTime.Now;
                return true;
            }

            SyncRelatedData(dirty);

            if ((dirty & DirtyTables.NameText) != 0)
            {
                UpdateNameTextAsset();
                AssetVault.Save(_nameTextAsset, NameTextFile);
            }

            if ((dirty & DirtyTables.PalFirstActivated) != 0
                && _palFirstActivatedInfoAsset?.Exports != null)
            {
                UpdatePalFirstActivatedInfoAsset();
                AssetVault.Save(_palFirstActivatedInfoAsset, PalFirstActivatedInfoFile);
            }

            if ((dirty & DirtyTables.PartnerDatabase) != 0
                && _partnerSkillDatabaseAsset?.Exports != null)
            {
                UpdatePartnerDatabaseAsset();
                AssetVault.Save(_partnerSkillDatabaseAsset, PartnerSkillDatabaseFile);
            }

            // Database 分叉可能事后置脏 Parameter，必须在 Database 之后写回
            if (((dirty | _dirtyTables) & DirtyTables.PartnerParameter) != 0
                && _partnerSkillParameterAsset?.Exports != null)
            {
                // 仅导出/保存伙伴技能时也要落实冰→火等换绑（否则 Parameter 仍是旧行）
                EnsurePartnerEffectTypeRowBindings();
                UpdatePartnerActiveSkillAsset();
                AssetVault.Save(_partnerSkillParameterAsset, PartnerSkillParameterFile);
            }

            ClearDirty(partnerMask);
            LastSaveTime = DateTime.Now;
            return true;
        }

        private void RestorePartnerActive()
        {
            try
            {
                FileManage.RestoreModule(ModuleId.Partner);
                _partnerSkillParameterAsset = AssetVault.Load(PartnerSkillParameterFile, _map);
                _partnerSkillDatabaseAsset = AssetVault.Load(PartnerSkillDatabaseFile, _map);
                _suppressDirtyMarks = true;
                try
                {
                    LoadPartnerData();
                    AttachPartnerDatabaseRows();
                    AttachPassiveAndPartnerDirtyTracking();
                }
                finally
                {
                    _suppressDirtyMarks = false;
                    // 伙伴还原后清伙伴相关脏标记；词条侧脏标记保留
                    ClearDirty(DirtyTables.NameText | DirtyTables.PalFirstActivated |
                               DirtyTables.PartnerParameter | DirtyTables.PartnerDatabase);
                }
                MessageBox.Show("还原成功", "还原完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception)
            {
                MessageBox.Show("还原失败。", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        /// <summary>将内存中的 ActiveSkill 等级数组写回 DT_PartnerSkillParameter。</summary>
        private void UpdatePartnerActiveSkillAsset()
        {
            if (_partnerSkillParameterAsset?.Exports == null) return;

            foreach (var exportItem in _partnerSkillParameterAsset.Exports)
            {
                if (exportItem is not DataTableExport dataTableExport || dataTableExport.Table?.Data == null)
                    continue;

                foreach (var row in dataTableExport.Table.Data)
                {
                    string palFName = row.Name.ToString();
                    if (!_partnerGroups.TryGetValue(palFName, out var group) ||
                        group.ActiveSkill == null || !group.ActiveSkill.HasData)
                        continue;

                    var activeProp = row.Value?.FirstOrDefault(p => p.Name.ToString() == "ActiveSkill")
                        as StructPropertyData;
                    if (activeProp?.Value == null) continue;

                    PartnerRows.WritePartnerActiveSkill(_partnerSkillParameterAsset, activeProp, group.ActiveSkill);
                }
            }
        }
    }
}

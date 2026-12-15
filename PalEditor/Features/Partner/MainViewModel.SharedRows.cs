using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;

namespace PalEditor
{
    /// <summary>
    /// 在共享行的编辑副本发生冲突时分配新行，并同步修复参数表引用。
    /// </summary>
    public partial class MainViewModel
    {
        /// <summary>
        /// 保存前：若效果类型已改（ElementIce→ElementFire）但 RowName 仍为旧附魔行，补做 Parameter 换绑。
        /// </summary>
        private void EnsurePartnerEffectTypeRowBindings()
        {
            if (PartnerItems == null || PartnerItems.Count == 0) return;
            var doneSlots = new HashSet<PartnerSkillEntry>();
            foreach (var item in PartnerItems)
            {
                if (item == null || !item.IsPartnerSkill) continue;
                var slot = FindPartnerSlotForItem(item);
                if (slot == null || !doneSlots.Add(slot)) continue;
                var source = slot.Levels?.FirstOrDefault(l =>
                                 PassiveItem.HasMeaningfulEffectType(l.EffectType1))
                             ?? slot.Levels?.FirstOrDefault();
                if (source != null)
                    TryRetargetPartnerFamilyRowsByEffectType(source);
            }
        }

        /// <summary>
        /// 保存前：同一 RowName+帕鲁 的多等级占位必须字段一致（共享主表行），
        /// 避免按 EffectValue 误分簇导致 Parameter 只改到部分等级。
        /// </summary>
        private void SyncPartnerSharedRowClonesBeforeSave()
        {
            foreach (var group in PartnerItems
                .Where(i => i != null
                    && !string.IsNullOrEmpty(i.RowName)
                    && !string.IsNullOrEmpty(i.PalFName))
                .GroupBy(
                    i => i.RowName + "\n" + i.PalFName,
                    StringComparer.OrdinalIgnoreCase))
            {
                var list = group.OrderBy(i => i.PartnerLevel).ToList();
                if (list.Count <= 1) continue;
                var canonical = list[0];
                foreach (var other in list.Skip(1))
                {
                    if (!PartnerComparison.PartnerEditableFieldsEqual(canonical, other))
                        PartnerComparison.CopyPartnerEditableFields(canonical, other);
                }
            }
        }

        /// <summary>
        /// 为分歧的伙伴被动分配新主表行名：在末尾等级前插入帕鲁 ID
        ///（如 CraftSpeed_PartnerSkill_1 + Sekhmet → CraftSpeed_PartnerSkill_Sekhmet_1）。
        /// </summary>
        private static string AllocateForkedPartnerRowName(
            string original, string palFName, IEnumerable<string> existingNames)
        {
            var taken = new HashSet<string>(existingNames ?? Array.Empty<string>(), StringComparer.OrdinalIgnoreCase);
            string pal = string.IsNullOrWhiteSpace(palFName) ? "Fork" : palFName.Trim();
            string baseName = string.IsNullOrWhiteSpace(original) ? "PartnerPassive" : original.Trim();

            string candidate;
            int lastUnderscore = baseName.LastIndexOf('_');
            if (lastUnderscore > 0
                && int.TryParse(baseName.Substring(lastUnderscore + 1), out _))
            {
                candidate = baseName.Substring(0, lastUnderscore + 1) + pal + baseName.Substring(lastUnderscore);
            }
            else
            {
                candidate = baseName + "_" + pal;
            }

            if (!taken.Contains(candidate))
                return candidate;
            for (int n = 2; n < 10000; n++)
            {
                string alt = candidate + "_" + n;
                if (!taken.Contains(alt))
                    return alt;
            }
            return candidate + "_" + Guid.NewGuid().ToString("N").Substring(0, 8);
        }

        /// <summary>分叉后刷新 UI 技能族键（FamilyKey 由行名推导）。</summary>
        private void RefreshPartnerFamilyKeyAfterRename(PassiveItem item)
        {
            if (item == null || PartnerPassiveList == null) return;
            var pal = PartnerPassiveList.FirstOrDefault(p =>
                string.Equals(p.PalFName, item.PalFName, StringComparison.OrdinalIgnoreCase));
            if (pal?.Passives == null) return;
            foreach (var slot in pal.Passives)
            {
                if (slot.Levels == null || !slot.Levels.Contains(item)) continue;
                slot.FamilyKey = BuildPartnerFamilyKey(item.RowName, item.PalFName);
                slot.FamilyLabel = ResolveFamilyLabel(slot.FamilyKey, item.PalFName, item.EffectType1);
                break;
            }
        }

        /// <summary>
        /// 将某帕鲁 Parameter 里 PassiveSkills / TextReferencePassiveSkills 的主表 Key
        /// 从 oldRowName 改到 newRowName（仅该帕鲁行）。
        /// </summary>
        private bool RetargetPartnerParameterSkillKey(
            string palFName, string oldRowName, string newRowName, bool textReference)
        {
            if (string.IsNullOrEmpty(palFName)
                || string.IsNullOrEmpty(oldRowName)
                || string.IsNullOrEmpty(newRowName)
                || string.Equals(oldRowName, newRowName, StringComparison.OrdinalIgnoreCase))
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

                string arrayName = textReference ? "TextReferencePassiveSkills" : "PassiveSkills";
                if (paramRow.Value.FirstOrDefault(p => p.Name.ToString() == arrayName)
                    is not ArrayPropertyData outerArr || outerArr.Value == null)
                    continue;

                foreach (var rankEntry in outerArr.Value)
                {
                    if (rankEntry is not StructPropertyData rankStruct || rankStruct.Value == null)
                        continue;

                    if (textReference)
                    {
                        var idsProp = rankStruct.Value.FirstOrDefault(p => p.Name.ToString() == "PassiveSkillIds")
                            as ArrayPropertyData;
                        if (idsProp?.Value == null) continue;
                        foreach (var entry in idsProp.Value)
                        {
                            if (PartnerRows.TryWriteDataTableRowKey(entry, oldRowName, newRowName, _partnerSkillParameterAsset))
                                changed = true;
                        }
                    }
                    else
                    {
                        var arrProp = rankStruct.Value.FirstOrDefault(p => p.Name.ToString() == "SkillAndParametersArray")
                            as ArrayPropertyData;
                        if (arrProp?.Value == null) continue;
                        foreach (var entry in arrProp.Value)
                        {
                            if (entry is not StructPropertyData setStruct || setStruct.Value == null)
                                continue;
                            var skillNameProp = setStruct.Value.FirstOrDefault(p => p.Name.ToString() == "SkillName");
                            if (PartnerRows.TryWriteDataTableRowKey(skillNameProp, oldRowName, newRowName, _partnerSkillParameterAsset))
                                changed = true;
                        }
                    }
                }
            }
            return changed;
        }
    }
}

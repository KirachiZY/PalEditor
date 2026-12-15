using System.ComponentModel;

namespace PalEditor
{
    /// <summary>
    /// 记录哪些共享表需要写回。装载或刷新模型期间必须抑制脏标记。
    /// </summary>
    public partial class MainViewModel
    {
        /// <summary>词条/伙伴技能：用户编辑涉及的表；保存时只写脏表，加快保存。</summary>
        [Flags]
        private enum DirtyTables
        {
            None = 0,
            PassiveMain = 1,
            PassivePrice = 2,
            PassiveDesc = 4,
            NameText = 8,
            PalFirstActivated = 16,
            PartnerParameter = 32,
            PartnerDatabase = 64,
        }

        private DirtyTables _dirtyTables = DirtyTables.None;
        private bool _suppressDirtyMarks;

        private void MarkDirty(DirtyTables flags)
        {
            if (_suppressDirtyMarks || flags == DirtyTables.None) return;
            _dirtyTables |= flags;
        }

        private void ClearDirty(DirtyTables flags)
        {
            if (flags == DirtyTables.None)
                _dirtyTables = DirtyTables.None;
            else
                _dirtyTables &= ~flags;
        }

        /// <summary>加载/还原后挂接词条与伙伴编辑的脏表监听。</summary>
        private void AttachPassiveAndPartnerDirtyTracking()
        {
            foreach (var item in Items)
            {
                item.PropertyChanged -= PassiveItem_OnDirtyChanged;
                item.PropertyChanged += PassiveItem_OnDirtyChanged;
            }

            // 伙伴被动词条在 PartnerItems 中，改效果值/勾选也写回主表
            foreach (var item in PartnerItems)
            {
                item.PropertyChanged -= PassiveItem_OnDirtyChanged;
                item.PropertyChanged += PassiveItem_OnDirtyChanged;
            }

            foreach (var g in _partnerGroups.Values)
                HookPartnerGroupDirty(g);
        }

        private void HookPartnerGroupDirty(PartnerSkillGroup group)
        {
            if (group == null) return;
            group.PropertyChanged -= PartnerGroup_OnDirtyChanged;
            group.PropertyChanged += PartnerGroup_OnDirtyChanged;
            HookPartnerActiveSkillDirty(group.ActiveSkill);
            HookPartnerDatabaseDirty(group.DatabaseRow);
        }

        private void HookPartnerActiveSkillDirty(PartnerActiveSkillData skill)
        {
            if (skill == null) return;
            skill.PropertyChanged -= PartnerActiveSkill_OnDirtyChanged;
            skill.PropertyChanged += PartnerActiveSkill_OnDirtyChanged;
        }

        private void HookPartnerDatabaseDirty(PartnerDatabaseRowData row)
        {
            if (row == null) return;
            row.PropertyChanged -= PartnerDatabase_OnDirtyChanged;
            row.PropertyChanged += PartnerDatabase_OnDirtyChanged;
        }

        private void PassiveItem_OnDirtyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (sender is not PassiveItem item || e?.PropertyName == null) return;

            // 伙伴被动：效果类型/目标/时机在技能族内整级联动；
            // 效果值：仅当多等级共用同一主表行（如 GiveAIce_Ride×5）时同步，否则按 LV 独立。
            if (!_suppressPartnerFamilyPropagate && item.IsPartnerSkill)
            {
                if (IsPartnerFamilySharedField(e.PropertyName))
                {
                    PropagatePartnerFamilySharedFields(item);
                    if (e.PropertyName.StartsWith("EffectType", StringComparison.Ordinal))
                        TryRetargetPartnerFamilyRowsByEffectType(item);
                }
                else if (IsPartnerEffectValueField(e.PropertyName))
                {
                    PropagatePartnerSharedRowEffectValues(item);
                }
            }

            switch (e.PropertyName)
            {
                case nameof(PassiveItem.NameText):
                    MarkDirty(DirtyTables.NameText);
                    break;
                case nameof(PassiveItem.DescriptionText):
                    MarkDirty(item.IsPartnerSkill ? DirtyTables.PalFirstActivated : DirtyTables.PassiveDesc);
                    break;
                case nameof(PassiveItem.Price):
                case nameof(PassiveItem.InOperatingTable):
                    MarkDirty(DirtyTables.PassivePrice);
                    break;
                case nameof(PassiveItem.ShowEffectValue1):
                case nameof(PassiveItem.ShowEffectValue2):
                case nameof(PassiveItem.ShowEffectValue3):
                case nameof(PassiveItem.ShowEffectValue4):
                case nameof(PassiveItem.DisplayName):
                case nameof(PassiveItem.DisplayText):
                    break;
                default:
                    MarkDirty(DirtyTables.PassiveMain);
                    break;
            }
        }

        private void PartnerGroup_OnDirtyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (sender is not PartnerSkillGroup group || e?.PropertyName == null) return;
            switch (e.PropertyName)
            {
                case nameof(PartnerSkillGroup.NameText):
                    MarkDirty(DirtyTables.NameText);
                    break;
                case nameof(PartnerSkillGroup.DescriptionText):
                    MarkDirty(DirtyTables.PalFirstActivated);
                    break;
                case nameof(PartnerSkillGroup.ActiveSkill):
                    HookPartnerActiveSkillDirty(group.ActiveSkill);
                    break;
                case nameof(PartnerSkillGroup.DatabaseRow):
                    HookPartnerDatabaseDirty(group.DatabaseRow);
                    break;
            }
        }

        private void PartnerActiveSkill_OnDirtyChanged(object sender, PropertyChangedEventArgs e)
            => MarkDirty(DirtyTables.PartnerParameter);

        private void PartnerDatabase_OnDirtyChanged(object sender, PropertyChangedEventArgs e)
            => MarkDirty(DirtyTables.PartnerDatabase);
    }
}

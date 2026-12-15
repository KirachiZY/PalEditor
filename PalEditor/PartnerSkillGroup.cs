using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PalEditor
{
    /// <summary>
    /// 帕鲁固定被动（伙伴技能）分组：以帕鲁 FName 为键，承载该帕鲁被动的共享名称与描述。
    /// 同一帕鲁的多个等级（主表多行）都引用同一个 Group，
    /// 因此在任意一个等级上修改名称/描述，都会联动更新同组其它等级的显示。
    /// 名称写回 DT_SkillNameText_Common 的 PARTNERSKILL_&lt;PalFName&gt;，
    /// 描述写回 DT_PalFirstActivatedInfoText 的 PAL_FIRST_SPAWN_DESC_&lt;PalFName&gt;。
    /// </summary>
    public class PartnerSkillGroup : INotifyPropertyChanged
    {
        public string PalFName { get; set; }

        /// <summary>变体徽章：BOSS / RAID / GYM / PREDATOR / Legend；普通种为空。</summary>
        public string VariantBadge { get; set; } = string.Empty;

        public static string ResolveVariantBadge(string palFName)
        {
            if (string.IsNullOrEmpty(palFName)) return string.Empty;
            string[] prefixes =
            {
                "BOSS_", "RAID_", "GYM_", "PREDATOR_", "Predator_", "SUMMON_", "Legend_"
            };
            foreach (var prefix in prefixes)
            {
                if (palFName.StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
                    return prefix.TrimEnd('_').ToUpperInvariant();
            }
            // Boss_Anubis 等非全大写前缀
            if (palFName.StartsWith("Boss_", System.StringComparison.OrdinalIgnoreCase))
                return "BOSS";
            return string.Empty;
        }

        // 组内成员（各等级对应的主表词条）
        public readonly List<PassiveItem> Members = new List<PassiveItem>();

        /// <summary>该帕鲁在 DT_PartnerSkillParameter 中的主动技能参数（可空）。</summary>
        private PartnerActiveSkillData _activeSkill;
        public PartnerActiveSkillData ActiveSkill
        {
            get => _activeSkill;
            set
            {
                if (_activeSkill != value)
                {
                    _activeSkill = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasActiveSkill));
                }
            }
        }

        public bool HasActiveSkill => ActiveSkill != null && ActiveSkill.HasData;

        /// <summary>该帕鲁在 DT_PartnerSkill（Database）中的基础冷却/消耗行（可空）。</summary>
        private PartnerDatabaseRowData _databaseRow;
        public PartnerDatabaseRowData DatabaseRow
        {
            get => _databaseRow;
            set
            {
                if (_databaseRow != value)
                {
                    _databaseRow = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasDatabaseRow));
                }
            }
        }

        public bool HasDatabaseRow => DatabaseRow != null;

        private string _nameText;
        public string NameText
        {
            get => _nameText;
            set
            {
                if (_nameText != value)
                {
                    _nameText = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _descriptionText;
        public string DescriptionText
        {
            get => _descriptionText;
            set
            {
                if (_descriptionText != value)
                {
                    _descriptionText = value;
                    OnPropertyChanged();
                }
            }
        }

        public void SetNameText(string value)
        {
            NameText = value;
            foreach (var m in Members)
                m.NotifyPartnerTextChanged();
        }

        public void SetDescriptionText(string value)
        {
            DescriptionText = value;
            foreach (var m in Members)
                m.NotifyPartnerTextChanged();
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}

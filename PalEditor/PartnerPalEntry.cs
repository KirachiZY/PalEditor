using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PalEditor
{
    /// <summary>
    /// 按帕鲁聚合的伙伴技能列表项（一词条侧「伙伴被动」或主动栏目共用 Group）。
    /// 同一帕鲁的多条被动技能族放在 Passives 内同页编辑，列表不再按族拆行。
    /// </summary>
    public class PartnerPalEntry : INotifyPropertyChanged
    {
        private PartnerSkillGroup _group;
        public PartnerSkillGroup Group
        {
            get => _group;
            set
            {
                if (_group != null) _group.PropertyChanged -= OnGroupPropertyChanged;
                _group = value;
                if (_group != null) _group.PropertyChanged += OnGroupPropertyChanged;
                OnPropertyChanged(nameof(Group));
                OnPropertyChanged(nameof(NameText));
                OnPropertyChanged(nameof(DescriptionText));
                OnPropertyChanged(nameof(DisplayText));
                OnPropertyChanged(nameof(HasActiveSkill));
                OnPropertyChanged(nameof(ActiveSkill));
                OnPropertyChanged(nameof(DatabaseRow));
                OnPropertyChanged(nameof(HasDatabaseRow));
                OnPropertyChanged(nameof(HasVariantBadge));
            }
        }

        private void OnGroupPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.PropertyName)
                || e.PropertyName == nameof(PartnerSkillGroup.NameText)
                || e.PropertyName == nameof(PartnerSkillGroup.DescriptionText)
                || e.PropertyName == nameof(PartnerSkillGroup.ActiveSkill)
                || e.PropertyName == nameof(PartnerSkillGroup.HasActiveSkill)
                || e.PropertyName == nameof(PartnerSkillGroup.DatabaseRow)
                || e.PropertyName == nameof(PartnerSkillGroup.HasDatabaseRow)
                || e.PropertyName == nameof(PartnerSkillGroup.VariantBadge))
            {
                OnPropertyChanged(nameof(NameText));
                OnPropertyChanged(nameof(DescriptionText));
                OnPropertyChanged(nameof(DisplayText));
                OnPropertyChanged(nameof(HasActiveSkill));
                OnPropertyChanged(nameof(ActiveSkill));
                OnPropertyChanged(nameof(DatabaseRow));
                OnPropertyChanged(nameof(HasDatabaseRow));
                OnPropertyChanged(nameof(VariantBadge));
                OnPropertyChanged(nameof(HasVariantBadge));
            }
        }

        public string PalFName { get; set; }

        /// <summary>该帕鲁下的全部被动技能族（同页编辑，不拆列表）。</summary>
        public List<PartnerSkillEntry> Passives { get; set; } = new List<PartnerSkillEntry>();

        public string VariantBadge => Group?.VariantBadge ?? PartnerSkillGroup.ResolveVariantBadge(PalFName);
        public bool HasVariantBadge => !string.IsNullOrEmpty(VariantBadge);

        public string NameText
        {
            get => Group?.NameText ?? string.Empty;
            set => Group?.SetNameText(value);
        }

        public string DescriptionText
        {
            get => Group?.DescriptionText ?? string.Empty;
            set => Group?.SetDescriptionText(value);
        }

        public PartnerActiveSkillData ActiveSkill => Group?.ActiveSkill;
        public bool HasActiveSkill => Group?.HasActiveSkill == true;

        public PartnerDatabaseRowData DatabaseRow => Group?.DatabaseRow;
        public bool HasDatabaseRow => Group?.HasDatabaseRow == true;

        /// <summary>列表展示：技能名[帕鲁中文名]，Boss 加前缀。如 跟猫借手手[Boss捣蛋猫]。</summary>
        public string DisplayText
        {
            get
            {
                string skill = Group?.NameText;
                if (string.IsNullOrWhiteSpace(skill))
                    skill = PalFName ?? string.Empty;
                string id = PalFName ?? string.Empty;
                if (string.IsNullOrEmpty(id))
                    return skill;
                string bracket = PalInfo.GetPartnerBracketLabel(id);
                if (string.IsNullOrEmpty(bracket))
                    return skill;
                return $"{skill}[{bracket}]";
            }
        }

        /// <summary>副标题：帕鲁 ID，便于搜索 BOSS_WeaselDragon。</summary>
        public string SubDisplayText => PalFName ?? string.Empty;

        /// <summary>PalInfo 名称表重建后刷新列表绑定（DisplayText 依赖中文名）。</summary>
        public void NotifyDisplayChanged()
        {
            OnPropertyChanged(nameof(NameText));
            OnPropertyChanged(nameof(DescriptionText));
            OnPropertyChanged(nameof(DisplayText));
            OnPropertyChanged(nameof(SubDisplayText));
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

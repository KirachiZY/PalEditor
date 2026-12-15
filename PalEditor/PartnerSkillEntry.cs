using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PalEditor
{
    /// <summary>
    /// 帕鲁下的一条被动技能族（效果行族）：挂在 PartnerPalEntry.Passives 内同页编辑。
    /// </summary>
    public class PartnerSkillEntry : INotifyPropertyChanged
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
            }
        }

        private void OnGroupPropertyChanged(object sender, PropertyChangedEventArgs e) { }

        public string PalFName { get; set; }
        public string FamilyKey { get; set; }
        public string FamilyLabel { get; set; }

        /// <summary>
        /// 来自 Parameter.PassiveSkills（常驻/触发被动）或 TextReferencePassiveSkills（主动模块如 StatusUp 引用的五阶 buff）。
        /// </summary>
        public bool IsTextReference { get; set; }

        public List<PassiveItem> Levels { get; set; } = new List<PassiveItem>();

        /// <summary>同页多被动列表中是否为当前编辑槽（驱动淡黄高亮，不依赖 ListBoxItem.IsSelected）。</summary>
        private bool _isSelectedSlot;
        public bool IsSelectedSlot
        {
            get => _isSelectedSlot;
            set
            {
                if (_isSelectedSlot == value) return;
                _isSelectedSlot = value;
                OnPropertyChanged();
            }
        }

        /// <summary>被动技能列表中的展示名。</summary>
        public string DisplayText
        {
            get
            {
                string label = !string.IsNullOrEmpty(FamilyLabel)
                    ? FamilyLabel
                    : (!string.IsNullOrEmpty(FamilyKey) ? FamilyKey : "被动效果");
                return IsTextReference ? $"[主动引用] {label}" : label;
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>
    /// 合并编辑列表包装：通用词条 或 按帕鲁聚合的伙伴被动。
    /// </summary>
    public class EditListItem : INotifyPropertyChanged
    {
        private PassiveItem _generalItem;
        public PassiveItem GeneralItem
        {
            get => _generalItem;
            set
            {
                if (_generalItem != null) _generalItem.PropertyChanged -= OnGeneralItemPropertyChanged;
                _generalItem = value;
                if (_generalItem != null) _generalItem.PropertyChanged += OnGeneralItemPropertyChanged;
                OnPropertyChanged(nameof(GeneralItem));
                OnPropertyChanged(nameof(DisplayText));
            }
        }

        private PartnerPalEntry _partnerPal;
        public PartnerPalEntry PartnerPal
        {
            get => _partnerPal;
            set
            {
                if (_partnerPal != null) _partnerPal.PropertyChanged -= OnPartnerPalPropertyChanged;
                _partnerPal = value;
                if (_partnerPal != null) _partnerPal.PropertyChanged += OnPartnerPalPropertyChanged;
                OnPropertyChanged(nameof(PartnerPal));
                OnPropertyChanged(nameof(DisplayText));
            }
        }

        /// <summary>兼容旧绑定名；等同 PartnerPal。</summary>
        public PartnerPalEntry PartnerFamily
        {
            get => PartnerPal;
            set => PartnerPal = value;
        }

        private void OnGeneralItemPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.PropertyName)
                || e.PropertyName == nameof(PassiveItem.NameText)
                || e.PropertyName == nameof(PassiveItem.DisplayName)
                || e.PropertyName == nameof(PassiveItem.DisplayText))
            {
                OnPropertyChanged(nameof(DisplayText));
            }
        }

        private void OnPartnerPalPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (string.IsNullOrEmpty(e.PropertyName)
                || e.PropertyName == nameof(PartnerPalEntry.NameText)
                || e.PropertyName == nameof(PartnerPalEntry.DescriptionText)
                || e.PropertyName == nameof(PartnerPalEntry.DisplayText))
            {
                OnPropertyChanged(nameof(DisplayText));
            }
        }

        public bool IsPartner => PartnerPal != null;

        public string DisplayText => IsPartner
            ? PartnerPal.DisplayText
            : (GeneralItem?.DisplayText ?? string.Empty);

        public override bool Equals(object obj)
        {
            if (obj is EditListItem other)
                return ReferenceEquals(GeneralItem, other.GeneralItem)
                    && ReferenceEquals(PartnerPal, other.PartnerPal);
            return false;
        }

        public override int GetHashCode()
        {
            int h1 = GeneralItem?.GetHashCode() ?? 0;
            int h2 = PartnerPal?.GetHashCode() ?? 0;
            return h1 ^ h2;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

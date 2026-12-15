using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace PalEditor
{
    public class PassiveItem : INotifyPropertyChanged
    {
        public string RowName { get; set; }

        private string _rank;
        public string Rank { get => _rank; set => SetField(ref _rank, value); }

        private string _lotteryWeight;
        public string LotteryWeight { get => _lotteryWeight; set => SetField(ref _lotteryWeight, value); }

        public string OverrideDescMsgID { get; set; }
        public string TargetElementType { get; set; }

        private string _effectType1;
        public string EffectType1
        {
            get => _effectType1;
            set
            {
                if (SetField(ref _effectType1, value))
                    OnPropertyChanged(nameof(ShowEffectValue1));
            }
        }
        private string _effectValue1;
        public string EffectValue1 { get => _effectValue1; set => SetField(ref _effectValue1, value); }
        private string _targetType1;
        public string TargetType1
        {
            get => _targetType1;
            set
            {
                if (SetField(ref _targetType1, value))
                    OnPropertyChanged(nameof(ShowEffectValue1));
            }
        }

        private string _effectType2;
        public string EffectType2
        {
            get => _effectType2;
            set
            {
                if (SetField(ref _effectType2, value))
                    OnPropertyChanged(nameof(ShowEffectValue2));
            }
        }
        private string _effectValue2;
        public string EffectValue2 { get => _effectValue2; set => SetField(ref _effectValue2, value); }
        private string _targetType2;
        public string TargetType2
        {
            get => _targetType2;
            set
            {
                if (SetField(ref _targetType2, value))
                    OnPropertyChanged(nameof(ShowEffectValue2));
            }
        }

        private string _effectType3;
        public string EffectType3
        {
            get => _effectType3;
            set
            {
                if (SetField(ref _effectType3, value))
                    OnPropertyChanged(nameof(ShowEffectValue3));
            }
        }
        private string _effectValue3;
        public string EffectValue3 { get => _effectValue3; set => SetField(ref _effectValue3, value); }
        private string _targetType3;
        public string TargetType3
        {
            get => _targetType3;
            set
            {
                if (SetField(ref _targetType3, value))
                    OnPropertyChanged(nameof(ShowEffectValue3));
            }
        }

        // 第 4 组效果（参考表 DT_PassiveSkill_Main_Common 实测存在，编辑器此前仅支持 1~3）
        private string _effectType4;
        public string EffectType4
        {
            get => _effectType4;
            set
            {
                if (SetField(ref _effectType4, value))
                    OnPropertyChanged(nameof(ShowEffectValue4));
            }
        }
        private string _effectValue4;
        public string EffectValue4 { get => _effectValue4; set => SetField(ref _effectValue4, value); }
        private string _targetType4;
        public string TargetType4
        {
            get => _targetType4;
            set
            {
                if (SetField(ref _targetType4, value))
                    OnPropertyChanged(nameof(ShowEffectValue4));
            }
        }

        /// <summary>有目标且效果类型有效（非 no/None）时才展示效果值。</summary>
        [JsonIgnore]
        public bool ShowEffectValue1 => HasEffectTarget(TargetType1) && HasMeaningfulEffectType(EffectType1);
        [JsonIgnore]
        public bool ShowEffectValue2 => HasEffectTarget(TargetType2) && HasMeaningfulEffectType(EffectType2);
        [JsonIgnore]
        public bool ShowEffectValue3 => HasEffectTarget(TargetType3) && HasMeaningfulEffectType(EffectType3);
        [JsonIgnore]
        public bool ShowEffectValue4 => HasEffectTarget(TargetType4) && HasMeaningfulEffectType(EffectType4);

        public static bool HasEffectTarget(string targetType)
        {
            if (string.IsNullOrWhiteSpace(targetType)) return false;
            string key = targetType;
            int sep = key.LastIndexOf("::", StringComparison.Ordinal);
            if (sep >= 0) key = key[(sep + 2)..];
            return !key.Equals("None", StringComparison.OrdinalIgnoreCase);
        }

        public static bool HasMeaningfulEffectType(string effectType)
        {
            if (string.IsNullOrWhiteSpace(effectType)) return false;
            string key = effectType;
            int sep = key.LastIndexOf("::", StringComparison.Ordinal);
            if (sep >= 0) key = key[(sep + 2)..];
            return !key.Equals("None", StringComparison.OrdinalIgnoreCase)
                && !key.Equals("no", StringComparison.OrdinalIgnoreCase);
        }

        private bool _invokeActiveOtomo;
        public bool InvokeActiveOtomo { get => _invokeActiveOtomo; set => SetField(ref _invokeActiveOtomo, value); }
        private bool _invokeWorker;
        public bool InvokeWorker { get => _invokeWorker; set => SetField(ref _invokeWorker, value); }
        private bool _invokeRiding;
        public bool InvokeRiding { get => _invokeRiding; set => SetField(ref _invokeRiding, value); }
        private bool _invokeReserve;
        public bool InvokeReserve { get => _invokeReserve; set => SetField(ref _invokeReserve, value); }
        private bool _invokeInOtomo;
        public bool InvokeInOtomo { get => _invokeInOtomo; set => SetField(ref _invokeInOtomo, value); }
        private bool _invokeAlways;
        public bool InvokeAlways { get => _invokeAlways; set => SetField(ref _invokeAlways, value); }
        private bool _invokeInBaseCamp;
        public bool InvokeInBaseCamp { get => _invokeInBaseCamp; set => SetField(ref _invokeInBaseCamp, value); }
        private bool _addPal;
        public bool AddPal { get => _addPal; set => SetField(ref _addPal, value); }
        private bool _addRarePal;
        public bool AddRarePal { get => _addRarePal; set => SetField(ref _addRarePal, value); }
        // 拥有类型（参考表实测存在，此前缺失导致该勾选无法维护）
        private bool _addWorldTreePal;
        public bool AddWorldTreePal { get => _addWorldTreePal; set => SetField(ref _addWorldTreePal, value); }
        private bool _addMutationPal;
        public bool AddMutationPal { get => _addMutationPal; set => SetField(ref _addMutationPal, value); }
        private bool _addShotWeapon;
        public bool AddShotWeapon { get => _addShotWeapon; set => SetField(ref _addShotWeapon, value); }
        private bool _addMeleeWeapon;
        public bool AddMeleeWeapon { get => _addMeleeWeapon; set => SetField(ref _addMeleeWeapon, value); }
        private bool _addArmor;
        public bool AddArmor { get => _addArmor; set => SetField(ref _addArmor, value); }
        private bool _addAccessory;
        public bool AddAccessory { get => _addAccessory; set => SetField(ref _addAccessory, value); }
        public string OverrideNameTextID { get; set; }
        public string OverrideSummaryTextId { get; set; }
        public string Category { get; set; }

        // UI相关属性
        private string _price;
        public string Price { get => _price; set => SetField(ref _price, value); }

        /// <summary>
        /// 是否写入手术台表 DT_OperatingTablePassiveSkillDataTable。
        /// 与价格独立：勾选才会在手术台出现，价格只是改造消耗（可为 0）。
        /// </summary>
        private bool _inOperatingTable;
        public bool InOperatingTable { get => _inOperatingTable; set => SetField(ref _inOperatingTable, value); }

        // ========== 被动（帕鲁固定被动技能 / 伙伴技能）相关 ==========
        // IsPartnerSkill 为 true 时：
        //   - 该词条为帕鲁固定被动（主表 Category=SortNotDisplayable），按帕鲁检索；
        //   - 名称来自 DT_SkillNameText_Common 的 PARTNERSKILL_<PalFName>；
        //   - 描述来自 DT_PalFirstActivatedInfoText 的 PAL_FIRST_SPAWN_DESC_<PalFName>；
        //   - 同一帕鲁的多个等级共享同一名称/描述（通过 Group 联动），改其一即改全部。
        [JsonIgnore]
        public bool IsPartnerSkill { get; set; }
        /// <summary>是否来自 TextReferencePassiveSkills（StatusUp 等主动引用 buff）。</summary>
        [JsonIgnore]
        public bool IsPartnerTextReference { get; set; }
        [JsonIgnore]
        public string PalFName { get; set; }
        // 显示用等级（取主表行名末尾的 _N；若无则为组内序号）
        [JsonIgnore]
        public int PartnerLevel { get; set; }
        // 所属帕鲁被动分组（承载共享的名称/描述），仅被动词条有值
        [JsonIgnore]
        public PartnerSkillGroup Group { get; set; }

        private string _nameText;
        public string NameText
        {
            get => (IsPartnerSkill && Group != null) ? Group.NameText : _nameText;
            set
            {
                if (IsPartnerSkill && Group != null)
                {
                    if (Group.NameText != value)
                        Group.SetNameText(value); // 联动通知同组其它等级
                }
                else
                {
                    _nameText = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(DisplayName));
                }
            }
        }

        private string _descriptionText;
        public string DescriptionText
        {
            get => (IsPartnerSkill && Group != null) ? Group.DescriptionText : _descriptionText;
            set
            {
                if (IsPartnerSkill && Group != null)
                {
                    if (Group.DescriptionText != value)
                        Group.SetDescriptionText(value); // 联动通知同组其它等级
                }
                else
                {
                    _descriptionText = value;
                    OnPropertyChanged();
                }
            }
        }

        // 被动列表左侧显示：词条名 + 等级，例如 “沙漠女帝1”
        [JsonIgnore]
        public string DisplayName => IsPartnerSkill ? $"{NameText}{PartnerLevel}" : NameText;

        // 合并列表（词条/被动统一）显示文本：被动=词条名+等级，词条=词条名
        [JsonIgnore]
        public string DisplayText => IsPartnerSkill ? DisplayName : NameText;

        // 由 PartnerSkillGroup 在共享名称/描述变化时调用，刷新本行的绑定显示
        internal void NotifyPartnerTextChanged()
        {
            OnPropertyChanged(nameof(NameText));
            OnPropertyChanged(nameof(DescriptionText));
            OnPropertyChanged(nameof(DisplayName));
            OnPropertyChanged(nameof(DisplayText));
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }

        private bool SetField<T>(ref T field, T value, [CallerMemberName] string name = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(name);
            return true;
        }
    }
}

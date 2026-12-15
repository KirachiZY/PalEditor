using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;

namespace PalEditor
{
    /// <summary>
    /// 装备编辑模型。运行时数据来自 DA_StaticItemDataAsset；
    /// RowName 即 ItemId（物品 ID），为键（固定不可编辑）。
        /// 名称写回 DT_ItemNameText_Common；同族武器改名时各品级同步为相同名称。
    /// </summary>
    public class WeaponItem : INotifyPropertyChanged
    {
        // 键（固定不可编辑）
        public string RowName { get; set; }

        private string _nameText = string.Empty;
        /// <summary>可编辑物品中文名（持久化到 ItemName 文本表与 JSON）。</summary>
        public string NameText
        {
            get => _nameText;
            set
            {
                if (_nameText == value) return;
                _nameText = value ?? string.Empty;
                OnPropertyChanged(nameof(NameText));
                OnPropertyChanged(nameof(DisplayName));
                OnPropertyChanged(nameof(DisplayText));
            }
        }

        /// <summary>列表/检索用显示名，等同 <see cref="NameText"/>。</summary>
        [JsonIgnore]
        public string DisplayName => string.IsNullOrEmpty(NameText)
            ? ItemInfo.GetWeaponDisplayName(RowName)
            : NameText;

        [JsonIgnore]
        public string DisplayText => $"{DisplayName} ({RowName})";

        /// <summary>所属装备子栏目（武器/防具/护盾/配件/滑翔翼/特殊武器），仅用于界面分类筛选。</summary>
        public string Category { get; set; } = "武器";

        // 等级 / 稀有度 / 堆叠
        private string _rank = "0";
        public string Rank { get => _rank; set => Set(ref _rank, value); }
        private string _rarity = "0";
        public string Rarity { get => _rarity; set => Set(ref _rarity, value); }
        private string _maxStackCount = "0";
        public string MaxStackCount { get => _maxStackCount; set => Set(ref _maxStackCount, value); }

        // 重量 / 价格 / 排序 / 科技树锁
        private string _weight = "0";
        public string Weight { get => _weight; set => Set(ref _weight, value); }
        private string _price = "0";
        public string Price { get => _price; set => Set(ref _price, value); }
        private string _sortId = "0";
        public string SortId { get => _sortId; set => Set(ref _sortId, value); }
        private string _technologyTreeLock = "0";
        public string TechnologyTreeLock { get => _technologyTreeLock; set => Set(ref _technologyTreeLock, value); }

        // 耐久 / 弹匣容量
        private string _durability = "0";
        public string Durability { get => _durability; set => Set(ref _durability, value); }
        private string _magazineSize = "0";
        public string MagazineSize { get => _magazineSize; set => Set(ref _magazineSize, value); }

        // 偷袭倍率 / 腐化系数 / 浮点参数
        private string _sneakAttackRate = "0";
        public string SneakAttackRate { get => _sneakAttackRate; set => Set(ref _sneakAttackRate, value); }
        private string _corruptionFactor = "0";
        public string CorruptionFactor { get => _corruptionFactor; set => Set(ref _corruptionFactor, value); }
        private string _floatValue1 = "0";
        public string FloatValue1 { get => _floatValue1; set => Set(ref _floatValue1, value); }

        // 攻击 / 防御 / 生命 / 护盾
        private string _physicalAttackValue = "0";
        public string PhysicalAttackValue { get => _physicalAttackValue; set => Set(ref _physicalAttackValue, value); }
        private string _hpValue = "0";
        public string HPValue { get => _hpValue; set => Set(ref _hpValue, value); }
        private string _physicalDefenseValue = "0";
        public string PhysicalDefenseValue { get => _physicalDefenseValue; set => Set(ref _physicalDefenseValue, value); }
        private string _shieldValue = "0";
        public string ShieldValue { get => _shieldValue; set => Set(ref _shieldValue, value); }
        private string _magicDefenseValue = "0";
        public string MagicDefenseValue { get => _magicDefenseValue; set => Set(ref _magicDefenseValue, value); }

        // 食物 / 消耗品 恢复类字段
        private string _restoreSatiety = "0";
        public string RestoreSatiety { get => _restoreSatiety; set => Set(ref _restoreSatiety, value); }
        private string _restoreConcentration = "0";
        public string RestoreConcentration { get => _restoreConcentration; set => Set(ref _restoreConcentration, value); }
        private string _restoreSanity = "0";
        public string RestoreSanity { get => _restoreSanity; set => Set(ref _restoreSanity, value); }
        private string _restoreHealth = "0";
        public string RestoreHealth { get => _restoreHealth; set => Set(ref _restoreHealth, value); }
        private string _grantEffect1Id = "0";
        public string GrantEffect1Id { get => _grantEffect1Id; set => Set(ref _grantEffect1Id, value); }
        private string _grantEffect1Time = "0";
        public string GrantEffect1Time { get => _grantEffect1Time; set => Set(ref _grantEffect1Time, value); }
        private string _grantEffect2Id = "0";
        public string GrantEffect2Id { get => _grantEffect2Id; set => Set(ref _grantEffect2Id, value); }
        private string _grantEffect2Time = "0";
        public string GrantEffect2Time { get => _grantEffect2Time; set => Set(ref _grantEffect2Time, value); }
        private string _grantEffect3Id = "0";
        public string GrantEffect3Id { get => _grantEffect3Id; set => Set(ref _grantEffect3Id, value); }
        private string _grantEffect3Time = "0";
        public string GrantEffect3Time { get => _grantEffect3Time; set => Set(ref _grantEffect3Time, value); }

        // 配件效果（被动技能，最多 4 个），值为被动技能行名或 "None"
        private string _passiveSkillName1 = "None";
        public string PassiveSkillName1 { get => _passiveSkillName1; set => Set(ref _passiveSkillName1, value); }
        private string _passiveSkillName2 = "None";
        public string PassiveSkillName2 { get => _passiveSkillName2; set => Set(ref _passiveSkillName2, value); }
        private string _passiveSkillName3 = "None";
        public string PassiveSkillName3 { get => _passiveSkillName3; set => Set(ref _passiveSkillName3, value); }
        private string _passiveSkillName4 = "None";
        public string PassiveSkillName4 { get => _passiveSkillName4; set => Set(ref _passiveSkillName4, value); }

        protected bool Set<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

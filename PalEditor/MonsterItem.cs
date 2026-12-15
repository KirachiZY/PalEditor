using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace PalEditor
{
    public class MonsterItem : INotifyPropertyChanged
    {
        public string Tribe { get; set; }
        public string RowName { get; set; }

        // 掌握技能列表
        public ObservableCollection<WazaMasterLevelItem> WazaMasterLevels { get; set; } = new ObservableCollection<WazaMasterLevelItem>();

        // 掉落物品列表：按数据表原始结果拆分。
        // 普通掉落 = Level 0 行；传说掉落 = 非 0 Level 行（通常为 Level 80）。
        // 软件必须遵循数据表原始结果，二者不可合并；只有部分帕鲁存在传说掉落行。
        public ObservableCollection<PalDropItemEntry> NormalDropItems { get; set; } = new ObservableCollection<PalDropItemEntry>();
        public ObservableCollection<PalDropItemEntry> LegendaryDropItems { get; set; } = new ObservableCollection<PalDropItemEntry>();

        // 该帕鲁数据表中是否存在传说掉落行（仅当存在时才显示/保存传说掉落）。
        private bool _hasLegendaryDrop;
        public bool HasLegendaryDrop
        {
            get => _hasLegendaryDrop;
            set { _hasLegendaryDrop = value; OnPropertyChanged(); }
        }

        // 记录加载时各自行在 uasset 中的真实行名与 Level，写回时严格对应原行，
        // 避免把同一 CharacterID 的多行误合并。
        public string NormalDropRowName { get; set; }
        public string LegendaryDropRowName { get; set; }
        public int NormalDropLevel { get; set; } = 0;
        public int LegendaryDropLevel { get; set; } = 80;

        private string _nameText;
        public string NameText
        {
            get => _nameText;
            set
            {
                if (_nameText == value) return;
                _nameText = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DisplayText));
            }
        }

        private string _titleText;
        public string TitleText
        {
            get => _titleText;
            set { _titleText = value; OnPropertyChanged(); }
        }

        /// <summary>列表展示：中文名(内部ID)，如 捣蛋猫(BOSS_PinkCat)；不再加 Boss 文字前缀。</summary>
        public string DisplayText => PalInfo.FormatPalLabel(RowName, NameText);

        // 帕鲁介绍（长描述文本表 DT_PalLongDescriptionText，键为 PAL_LONG_DESC_<RowName>）
        private string _longDescriptionText;
        public string LongDescriptionText
        {
            get => _longDescriptionText;
            set { _longDescriptionText = value; OnPropertyChanged(); }
        }

        public string OverrideNameTextID { get; set; }
        public string NamePrefixID { get; set; }

        private string _size;
        public string Size
        {
            get => _size;
            set { _size = value; OnPropertyChanged(); }
        }

        private string _elementType1;
        public string ElementType1
        {
            get => _elementType1;
            set { _elementType1 = value; OnPropertyChanged(); }
        }

        private string _elementType2;
        public string ElementType2
        {
            get => _elementType2;
            set { _elementType2 = value; OnPropertyChanged(); }
        }

        private string _hp;
        public string Hp
        {
            get => _hp;
            set { _hp = value; OnPropertyChanged(); }
        }

        private string _meleeAttack;
        public string MeleeAttack
        {
            get => _meleeAttack;
            set { _meleeAttack = value; OnPropertyChanged(); }
        }

        private string _shotAttack;
        public string ShotAttack
        {
            get => _shotAttack;
            set { _shotAttack = value; OnPropertyChanged(); }
        }

        private string _defense;
        public string Defense
        {
            get => _defense;
            set { _defense = value; OnPropertyChanged(); }
        }

        private string _friendship_HP;
        public string Friendship_HP
        {
            get => _friendship_HP;
            set { _friendship_HP = value; OnPropertyChanged(); }
        }

        private string _friendship_ShotAttack;
        public string Friendship_ShotAttack
        {
            get => _friendship_ShotAttack;
            set { _friendship_ShotAttack = value; OnPropertyChanged(); }
        }

        private string _friendship_Defense;
        public string Friendship_Defense
        {
            get => _friendship_Defense;
            set { _friendship_Defense = value; OnPropertyChanged(); }
        }

        private string _enemyMaxHPRate;
        public string EnemyMaxHPRate
        {
            get => _enemyMaxHPRate;
            set { _enemyMaxHPRate = value; OnPropertyChanged(); }
        }

        private string _enemyReceiveDamageRate;
        public string EnemyReceiveDamageRate
        {
            get => _enemyReceiveDamageRate;
            set { _enemyReceiveDamageRate = value; OnPropertyChanged(); }
        }

        private string _enemyInflictDamageRate;
        public string EnemyInflictDamageRate
        {
            get => _enemyInflictDamageRate;
            set { _enemyInflictDamageRate = value; OnPropertyChanged(); }
        }

        private string _captureRateCorrect;
        public string CaptureRateCorrect
        {
            get => _captureRateCorrect;
            set { _captureRateCorrect = value; OnPropertyChanged(); }
        }

        // 是否无视击倒（Boss 等个体常用，对应数据表 IgnoreStun 布尔列）
        private string _ignoreStun;
        public string IgnoreStun
        {
            get => _ignoreStun;
            set { _ignoreStun = value; OnPropertyChanged(); }
        }

        // 供 UI 勾选框绑定：将 IgnoreStun 字符串("True"/"False")映射为 bool。
        public bool IgnoreStunBool
        {
            get => bool.TryParse(_ignoreStun, out var b) && b;
            set { IgnoreStun = value ? "True" : "False"; }
        }

        // 作为敌人时的技能冷却加成（对应数据表 EnemyWazaCoolTimeRate 浮点列）
        private string _enemyWazaCoolTimeRate;
        public string EnemyWazaCoolTimeRate
        {
            get => _enemyWazaCoolTimeRate;
            set { _enemyWazaCoolTimeRate = value; OnPropertyChanged(); }
        }

        private string _price;
        public string Price
        {
            get => _price;
            set { _price = value; OnPropertyChanged(); }
        }

        private string _aIResponse;
        public string AIResponse
        {
            get => _aIResponse;
            set { _aIResponse = value; OnPropertyChanged(); }
        }

        private string _slowWalkSpeed;
        public string SlowWalkSpeed
        {
            get => _slowWalkSpeed;
            set { _slowWalkSpeed = value; OnPropertyChanged(); }
        }

        private string _walkSpeed;
        public string WalkSpeed
        {
            get => _walkSpeed;
            set { _walkSpeed = value; OnPropertyChanged(); }
        }

        private string _runSpeed;
        public string RunSpeed
        {
            get => _runSpeed;
            set { _runSpeed = value; OnPropertyChanged(); }
        }

        private string _rideSprintSpeed;
        public string RideSprintSpeed
        {
            get => _rideSprintSpeed;
            set { _rideSprintSpeed = value; OnPropertyChanged(); }
        }

        private string _transportSpeed;
        public string TransportSpeed
        {
            get => _transportSpeed;
            set { _transportSpeed = value; OnPropertyChanged(); }
        }

        private string _swimSpeed;
        public string SwimSpeed
        {
            get => _swimSpeed;
            set { _swimSpeed = value; OnPropertyChanged(); }
        }

        private string _swimDashSpeed;
        public string SwimDashSpeed
        {
            get => _swimDashSpeed;
            set { _swimDashSpeed = value; OnPropertyChanged(); }
        }

        private string _foodAmount;
        public string FoodAmount
        {
            get => _foodAmount;
            set { _foodAmount = value; OnPropertyChanged(); }
        }

        private string _workSuitability_EmitFlame;
        public string WorkSuitability_EmitFlame
        {
            get => _workSuitability_EmitFlame;
            set { _workSuitability_EmitFlame = value; OnPropertyChanged(); }
        }

        private string _workSuitability_Watering;
        public string WorkSuitability_Watering
        {
            get => _workSuitability_Watering;
            set { _workSuitability_Watering = value; OnPropertyChanged(); }
        }

        private string _workSuitability_Seeding;
        public string WorkSuitability_Seeding
        {
            get => _workSuitability_Seeding;
            set { _workSuitability_Seeding = value; OnPropertyChanged(); }
        }

        private string _workSuitability_GenerateElectricity;
        public string WorkSuitability_GenerateElectricity
        {
            get => _workSuitability_GenerateElectricity;
            set { _workSuitability_GenerateElectricity = value; OnPropertyChanged(); }
        }

        private string _workSuitability_Handcraft;
        public string WorkSuitability_Handcraft
        {
            get => _workSuitability_Handcraft;
            set { _workSuitability_Handcraft = value; OnPropertyChanged(); }
        }

        private string _workSuitability_Collection;
        public string WorkSuitability_Collection
        {
            get => _workSuitability_Collection;
            set { _workSuitability_Collection = value; OnPropertyChanged(); }
        }

        private string _workSuitability_Deforest;
        public string WorkSuitability_Deforest
        {
            get => _workSuitability_Deforest;
            set { _workSuitability_Deforest = value; OnPropertyChanged(); }
        }

        private string _workSuitability_Mining;
        public string WorkSuitability_Mining
        {
            get => _workSuitability_Mining;
            set { _workSuitability_Mining = value; OnPropertyChanged(); }
        }

        private string _workSuitability_OilExtraction;
        public string WorkSuitability_OilExtraction
        {
            get => _workSuitability_OilExtraction;
            set { _workSuitability_OilExtraction = value; OnPropertyChanged(); }
        }

        private string _workSuitability_ProductMedicine;
        public string WorkSuitability_ProductMedicine
        {
            get => _workSuitability_ProductMedicine;
            set { _workSuitability_ProductMedicine = value; OnPropertyChanged(); }
        }

        private string _workSuitability_Cool;
        public string WorkSuitability_Cool
        {
            get => _workSuitability_Cool;
            set { _workSuitability_Cool = value; OnPropertyChanged(); }
        }

        private string _workSuitability_Transport;
        public string WorkSuitability_Transport
        {
            get => _workSuitability_Transport;
            set { _workSuitability_Transport = value; OnPropertyChanged(); }
        }

        private string _passiveSkill1;
        public string PassiveSkill1
        {
            get => _passiveSkill1;
            set { _passiveSkill1 = value; OnPropertyChanged(); }
        }

        private string _passiveSkill2;
        public string PassiveSkill2
        {
            get => _passiveSkill2;
            set { _passiveSkill2 = value; OnPropertyChanged(); }
        }

        private string _passiveSkill3;
        public string PassiveSkill3
        {
            get => _passiveSkill3;
            set { _passiveSkill3 = value; OnPropertyChanged(); }
        }

        private string _passiveSkill4;
        public string PassiveSkill4
        {
            get => _passiveSkill4;
            set { _passiveSkill4 = value; OnPropertyChanged(); }
        }

        private string _battleBGM;
        /// <summary>战斗时音乐（EPalBattleBGMType，存表值为枚举短名如 Cute / FieldBoss_Tier_5）。</summary>
        public string BattleBGM
        {
            get => _battleBGM;
            set { _battleBGM = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

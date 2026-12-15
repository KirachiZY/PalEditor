using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PalEditor
{
    /// <summary>
    /// NPC（人类参数）编辑模型，对应 DT_PalHumanParameter_Common。
    /// 与帕鲁模型平行，但不含掉落物品、等级掌握技能与称谓。
    /// </summary>
    public class NpcItem : INotifyPropertyChanged
    {
        public string RowName { get; set; }

        // 名称（来自 DT_UniqueNPCText_Common，只读显示）
        private string _nameText;
        public string NameText
        {
            get => _nameText;
            set { _nameText = value; OnPropertyChanged(); }
        }

        public string OverrideNameTextID { get; set; }
        public string NamePrefixID { get; set; }

        // 基础枚举
        private string _tribe;
        public string Tribe
        {
            get => _tribe;
            set { _tribe = value; OnPropertyChanged(); }
        }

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

        private string _genusCategory;
        public string GenusCategory
        {
            get => _genusCategory;
            set { _genusCategory = value; OnPropertyChanged(); }
        }

        private string _organization;
        public string Organization
        {
            get => _organization;
            set { _organization = value; OnPropertyChanged(); }
        }

        private string _weapon;
        public string Weapon
        {
            get => _weapon;
            set { _weapon = value; OnPropertyChanged(); }
        }

        private bool _weaponEquip;
        public bool WeaponEquip
        {
            get => _weaponEquip;
            set { _weaponEquip = value; OnPropertyChanged(); }
        }

        private string _aIResponse;
        public string AIResponse
        {
            get => _aIResponse;
            set { _aIResponse = value; OnPropertyChanged(); }
        }

        private string _aISightResponse;
        public string AISightResponse
        {
            get => _aISightResponse;
            set { _aISightResponse = value; OnPropertyChanged(); }
        }

        private string _battleBGM;
        public string BattleBGM
        {
            get => _battleBGM;
            set { _battleBGM = value; OnPropertyChanged(); }
        }

        // 战斗种族值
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

        private string _support;
        public string Support
        {
            get => _support;
            set { _support = value; OnPropertyChanged(); }
        }

        private string _craftSpeed;
        public string CraftSpeed
        {
            get => _craftSpeed;
            set { _craftSpeed = value; OnPropertyChanged(); }
        }

        // 亲密度加成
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

        private string _friendship_CraftSpeed;
        public string Friendship_CraftSpeed
        {
            get => _friendship_CraftSpeed;
            set { _friendship_CraftSpeed = value; OnPropertyChanged(); }
        }

        // 敌方相关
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

        private string _enemyWazaCoolTimeRate;
        public string EnemyWazaCoolTimeRate
        {
            get => _enemyWazaCoolTimeRate;
            set { _enemyWazaCoolTimeRate = value; OnPropertyChanged(); }
        }

        private string _captureRateCorrect;
        public string CaptureRateCorrect
        {
            get => _captureRateCorrect;
            set { _captureRateCorrect = value; OnPropertyChanged(); }
        }

        private string _price;
        public string Price
        {
            get => _price;
            set { _price = value; OnPropertyChanged(); }
        }

        private string _expRatio;
        public string ExpRatio
        {
            get => _expRatio;
            set { _expRatio = value; OnPropertyChanged(); }
        }

        private string _statusResistUpRate;
        public string StatusResistUpRate
        {
            get => _statusResistUpRate;
            set { _statusResistUpRate = value; OnPropertyChanged(); }
        }

        // 移动速度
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

        // Boss / 状态标记
        private bool _isBoss;
        public bool IsBoss
        {
            get => _isBoss;
            set { _isBoss = value; OnPropertyChanged(); }
        }

        private bool _isTowerBoss;
        public bool IsTowerBoss
        {
            get => _isTowerBoss;
            set { _isTowerBoss = value; OnPropertyChanged(); }
        }

        private bool _isRaidBoss;
        public bool IsRaidBoss
        {
            get => _isRaidBoss;
            set { _isRaidBoss = value; OnPropertyChanged(); }
        }

        private bool _useBossHPGauge;
        public bool UseBossHPGauge
        {
            get => _useBossHPGauge;
            set { _useBossHPGauge = value; OnPropertyChanged(); }
        }

        private bool _ignoreLeanBack;
        public bool IgnoreLeanBack
        {
            get => _ignoreLeanBack;
            set { _ignoreLeanBack = value; OnPropertyChanged(); }
        }

        private bool _ignoreBlowAway;
        public bool IgnoreBlowAway
        {
            get => _ignoreBlowAway;
            set { _ignoreBlowAway = value; OnPropertyChanged(); }
        }

        private bool _ignoreStun;
        public bool IgnoreStun
        {
            get => _ignoreStun;
            set { _ignoreStun = value; OnPropertyChanged(); }
        }

        private bool _nooseTrap;
        public bool NooseTrap
        {
            get => _nooseTrap;
            set { _nooseTrap = value; OnPropertyChanged(); }
        }

        private bool _nocturnal;
        public bool Nocturnal
        {
            get => _nocturnal;
            set { _nocturnal = value; OnPropertyChanged(); }
        }

        private bool _predator;
        public bool Predator
        {
            get => _predator;
            set { _predator = value; OnPropertyChanged(); }
        }

        private bool _edible;
        public bool Edible
        {
            get => _edible;
            set { _edible = value; OnPropertyChanged(); }
        }

        private bool _ignoreCombi;
        public bool IgnoreCombi
        {
            get => _ignoreCombi;
            set { _ignoreCombi = value; OnPropertyChanged(); }
        }

        // 饱食 / 视觉 / 生理
        private string _maxFullStomach;
        public string MaxFullStomach
        {
            get => _maxFullStomach;
            set { _maxFullStomach = value; OnPropertyChanged(); }
        }

        private string _fullStomachDecreaseRate;
        public string FullStomachDecreaseRate
        {
            get => _fullStomachDecreaseRate;
            set { _fullStomachDecreaseRate = value; OnPropertyChanged(); }
        }

        private string _viewingDistance;
        public string ViewingDistance
        {
            get => _viewingDistance;
            set { _viewingDistance = value; OnPropertyChanged(); }
        }

        private string _viewingAngle;
        public string ViewingAngle
        {
            get => _viewingAngle;
            set { _viewingAngle = value; OnPropertyChanged(); }
        }

        private string _hearingRate;
        public string HearingRate
        {
            get => _hearingRate;
            set { _hearingRate = value; OnPropertyChanged(); }
        }

        private string _biologicalGrade;
        public string BiologicalGrade
        {
            get => _biologicalGrade;
            set { _biologicalGrade = value; OnPropertyChanged(); }
        }

        private string _stamina;
        public string Stamina
        {
            get => _stamina;
            set { _stamina = value; OnPropertyChanged(); }
        }

        private string _maleProbability;
        public string MaleProbability
        {
            get => _maleProbability;
            set { _maleProbability = value; OnPropertyChanged(); }
        }

        // 合成
        private string _combiRank;
        public string CombiRank
        {
            get => _combiRank;
            set { _combiRank = value; OnPropertyChanged(); }
        }

        private string _combiDuplicatePriority;
        public string CombiDuplicatePriority
        {
            get => _combiDuplicatePriority;
            set { _combiDuplicatePriority = value; OnPropertyChanged(); }
        }

        // 图鉴 / BP / 稀有度
        private string _zukanIndex;
        public string ZukanIndex
        {
            get => _zukanIndex;
            set { _zukanIndex = value; OnPropertyChanged(); }
        }

        private string _zukanIndexSuffix;
        public string ZukanIndexSuffix
        {
            get => _zukanIndexSuffix;
            set { _zukanIndexSuffix = value; OnPropertyChanged(); }
        }

        private string _rarity;
        public string Rarity
        {
            get => _rarity;
            set { _rarity = value; OnPropertyChanged(); }
        }

        private string _bPClass;
        public string BPClass
        {
            get => _bPClass;
            set { _bPClass = value; OnPropertyChanged(); }
        }

        // 模型胶囊 / 相对位置
        private string _meshCapsuleHalfHeight;
        public string MeshCapsuleHalfHeight
        {
            get => _meshCapsuleHalfHeight;
            set { _meshCapsuleHalfHeight = value; OnPropertyChanged(); }
        }

        private string _meshCapsuleRadius;
        public string MeshCapsuleRadius
        {
            get => _meshCapsuleRadius;
            set { _meshCapsuleRadius = value; OnPropertyChanged(); }
        }

        private string _meshRelX;
        public string MeshRelX
        {
            get => _meshRelX;
            set { _meshRelX = value; OnPropertyChanged(); }
        }

        private string _meshRelY;
        public string MeshRelY
        {
            get => _meshRelY;
            set { _meshRelY = value; OnPropertyChanged(); }
        }

        private string _meshRelZ;
        public string MeshRelZ
        {
            get => _meshRelZ;
            set { _meshRelZ = value; OnPropertyChanged(); }
        }

        // 最佳工作适应性
        private string _bestWorkSuitability;
        public string BestWorkSuitability
        {
            get => _bestWorkSuitability;
            set { _bestWorkSuitability = value; OnPropertyChanged(); }
        }

        // 首次击败奖励物品
        private string _firstDefeatRewardItemID;
        public string FirstDefeatRewardItemID
        {
            get => _firstDefeatRewardItemID;
            set { _firstDefeatRewardItemID = value; OnPropertyChanged(); }
        }

        // 工作适应性（12 项）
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

        private string _workSuitability_MonsterFarm;
        public string WorkSuitability_MonsterFarm
        {
            get => _workSuitability_MonsterFarm;
            set { _workSuitability_MonsterFarm = value; OnPropertyChanged(); }
        }

        // 自带词条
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

        public string DisplayText => $"{NameText} ({RowName})";

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

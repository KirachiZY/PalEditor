using System;
using System.Globalization;
using System.Windows.Controls;
using System.Windows.Data;

namespace PalEditor.Util
{
    // 效果类型显示名称转换器
    public class EffectTypeDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return ToDisplayName(value?.ToString());
        }

        /// <summary>将 EPalPassiveSkillEffectType::Xxx 或 Xxx 转为中文展示名；无映射时返回去前缀后的枚举名。</summary>
        public static string ToDisplayName(string value)
        {
            string key = value ?? string.Empty;
            int sep = key.LastIndexOf("::", StringComparison.Ordinal);
            if (sep >= 0) key = key[(sep + 2)..];
            if (string.IsNullOrEmpty(key)) return string.Empty;

            return key switch
            {
                "SwimSpeed" => "游泳速度",
                "no" => "无效果",
                "CraftSpeed" => "工作速度",
                "Defense" => "防御",
                "ShotAttack" => "攻击",
                "MoveSpeed" => "移动速度",
                "MoveSpeed_Grass" => "草地移动速度",
                "MoveSpeed_Ground" => "地面移动速度",
                "MoveSpeed_Snow" => "雪地移动速度",
                "ElementBoost_Dark" => "暗属性伤害",
                "ElementBoost_Ice" => "冰属性伤害",
                "ElementBoost_Fire" => "火属性伤害",
                "ElementBoost_Electricity" => "雷属性伤害",
                "ElementBoost_Dragon" => "龙属性伤害",
                "ElementBoost_Normal" => "无属性伤害",
                "ElementBoost_Earth" => "地属性伤害",
                "ElementBoost_Water" => "水属性伤害",
                "ElementBoost_Leaf" => "草属性伤害",
                "ElementBoostWeakness_Dark" => "对暗弱点伤害",
                "ElementBoostWeakness_Dragon" => "对龙弱点伤害",
                "ElementBoostWeakness_Earth" => "对地弱点伤害",
                "ElementBoostWeakness_Electricity" => "对雷弱点伤害",
                "ElementBoostWeakness_Fire" => "对火弱点伤害",
                "ElementBoostWeakness_Ice" => "对冰弱点伤害",
                "ElementBoostWeakness_Leaf" => "对草弱点伤害",
                "ElementBoostWeakness_Water" => "对水弱点伤害",
                "Mining" => "挖掘速度[作用于人]",
                "Logging" => "采伐速度[作用于人]",
                "ElementResist_Normal" => "无属性伤害抗性",
                "ElementResist_Fire" => "火属性伤害抗性",
                "ElementResist_Water" => "水属性伤害抗性",
                "ElementResist_Electricity" => "雷属性伤害抗性",
                "ElementResist_Leaf" => "草属性伤害抗性",
                "ElementResist_Ice" => "冰属性伤害抗性",
                "ElementResist_Earth" => "地属性伤害抗性",
                "ElementResist_Dark" => "暗属性伤害抗性",
                "ElementResist_Dragon" => "龙属性伤害抗性",
                // 骑乘/伙伴属性附魔（GiveA* / Element*）
                "ElementDragon" => "龙属性附魔",
                "ElementFire" => "火属性附魔",
                "ElementWater" => "水属性附魔",
                "ElementLeaf" => "草属性附魔",
                "ElementElectricity" => "雷属性附魔",
                "ElementIce" => "冰属性附魔",
                "ElementEarth" => "地属性附魔",
                "ElementDark" => "暗属性附魔",
                "ElementNormal" => "无属性附魔",
                "FullStomatch_Decrease" => "饱腹下降速度",
                "Sanity_Decrease" => "SAN值下降速度",
                "NonKilling" => "无法杀死敌人[效果值必须填0]",
                "Nocturnal" => "不睡觉[效果值必须填0]",
                "BreedSpeed" => "下蛋速度",
                "ActiveSkillCoolTime_Decrease" => "冷却缩减",
                "PartnerSkillCoolTime_Decrease" => "伙伴技能冷却缩减",
                "PalSP_Increase" => "耐力",
                "ShopSellPrice_Money_Increase" => "交易价格",
                "ShopBuyPrice_Money_Increase" => "买入价格",
                "LifeSteal" => "吸血比例",
                "MaxHP" => "生命值上限",
                "JumpCount_Increase" => "主人跳跃次数[基础1]",
                "JumpPower_Increase" => "主人跳跃能力[基础25]",
                "AirDash" => "主人空中冲刺次数",
                "Regene_HP" => "生命回复加成",
                "Regene_HP_Rate" => "生命回复速率",
                "Regene_Stomatch_Hungriest" => "极度饥饿时饱腹回复",
                "GainItemDrop" => "增加物品掉落[基础100]",
                "SphereRecovery" => "帕鲁球返回概率",
                "TemperatureResist_Cold" => "防寒等级[基础1]",
                "TemperatureResist_Heat" => "防热等级[基础1]",
                "TemperatureInvalid_Cold" => "寒冷无效",
                "TemperatureInvalid_Heat" => "炎热无效",
                "MaxInventoryWeight" => "负重提升",
                "BodyPartsWeakDamage" => "弱点伤害加成",
                "PalExp_Increase" => "帕鲁经验值加成",
                "FarmCropGrowupSpeed" => "农作物生长速度",
                "FarmCropHarvestNumRate" => "农作物收获数量",
                "CollectItemDrop" => "收集物品掉落[基础100]",
                "CollectItem" => "自动收集物品",
                "Fishing_ItemAddDrop" => "钓鱼物品掉落[基础100]",
                "Fishing_SuccessAmountUp" => "钓鱼成功率提升",
                "Fishing_FailedAmountDown" => "钓鱼失败减值降低",
                "Fishing_StartProgressAdd" => "钓鱼起步进度增加",
                "Fishing_GoodTalentPalProbability" => "钓鱼优质帕鲁概率",
                "Fishing_EnemyAddDrop" => "钓鱼敌人额外掉落",
                "FishingSalvage_ItemDrop" => "打捞物品掉落",
                "AutoHPRegeneRate" => "生命自动回复速率",
                "BreedSpeed_InBaseCamp" => "基地内下蛋速度",
                "ExplosionResist" => "爆炸抗性",
                "KnockbackInvalid_ForPassiveSkill" => "免疫击退[被动技能]",
                "LeanBackInvalid_ForPassiveSkill" => "免疫后仰[被动技能]",
                "NightOwl" => "夜行性[不睡觉]",
                "PalEggHatchingSpeed" => "帕鲁蛋孵化速度",
                "PlayerSP_DecreaseRate" => "玩家体力下降速率",
                "ReloadSpeedUp" => "换弹速度",
                "AttackSpeedUp" => "攻击速度",
                "ResistAdditionalEffect_Burn" => "灼烧抗性",
                "ResistAdditionalEffect_Poison" => "中毒抗性",
                "ResistAdditionalEffect_Stun" => "眩晕抗性",
                "RideJumpCount_Increase" => "骑乘跳跃次数",
                "SelfDeathAddItemDrop" => "自身死亡时掉落物品",
                "WorkSuitabilityAddRank_MonsterFarm" => "养殖场作业等级",
                "WorkSuitabilityAddRank_EmitFlame" => "喷火适性等级",
                "WorkSuitabilityAddRank_Watering" => "浇水适性等级",
                "WorkSuitabilityAddRank_Seeding" => "播种适性等级",
                "WorkSuitabilityAddRank_GenerateElectricity" => "发电适性等级",
                "WorkSuitabilityAddRank_Handcraft" => "手工作业适性等级",
                "WorkSuitabilityAddRank_Collection" => "采集适性等级",
                "WorkSuitabilityAddRank_Deforest" => "伐木适性等级",
                "WorkSuitabilityAddRank_Mining" => "采矿适性等级",
                "WorkSuitabilityAddRank_OilExtraction" => "采油适性等级",
                "WorkSuitabilityAddRank_ProductMedicine" => "制药适性等级",
                "WorkSuitabilityAddRank_Cool" => "冷却适性等级",
                "WorkSuitabilityAddRank_Transport" => "搬运适性等级",
                "WorldTreeDecayImmunity" => "世界树腐朽免疫",
                "ElementAddItemDrop_Normal" => "无属性物品掉落",
                "ElementAddItemDrop_Fire" => "火属性物品掉落",
                "ElementAddItemDrop_Water" => "水属性物品掉落",
                "ElementAddItemDrop_Leaf" => "草属性物品掉落",
                "ElementAddItemDrop_Electricity" => "雷属性物品掉落",
                "ElementAddItemDrop_Ice" => "冰属性物品掉落",
                "ElementAddItemDrop_Earth" => "地属性物品掉落",
                "ElementAddItemDrop_Dark" => "暗属性物品掉落",
                "ElementAddItemDrop_Dragon" => "龙属性物品掉落",
                "AdditionalEffect_Burn" => "附加灼烧",
                "AdditionalEffect_Poison" => "附加中毒",
                "AdditionalEffect_Wetness" => "附加潮湿",
                "AdditionalEffect_Muddy" => "附加泥泞",
                "AdditionalEffect_IvyCling" => "附加缠绕",
                "AdditionalEffect_Darkness" => "附加黑暗",
                "AdditionalEffect_Electrical" => "附加触电",
                "AdditionalEffect_Freeze" => "附加冻结",
                "AttackRateHPThreshold" => "低血量攻击加成",
                "AvoidDurationUp_PartnerSkill" => "回避持续时间(伙伴技能)",
                "CaptureLevel_SneakBonus" => "潜行捕获等级加成",
                "CaptureLevelUpIfTarget_Freeze" => "目标冻结时捕获提升",
                "CaptureLevelUpIfTarget_IvyCling" => "目标缠绕时捕获提升",
                "ClimbMoveSpeedRate" => "攀爬移动速度",
                "CurveType" => "弹道曲线类型",
                "DamageRateByEquippedWeapon" => "依装备武器伤害倍率",
                "DamageRateIfDefender_Burn" => "目标灼烧时伤害",
                "DamageRateIfDefender_Darkness" => "目标黑暗时伤害",
                "DamageRateIfDefender_IvyCling" => "目标缠绕时伤害",
                "DamageRateIfDefender_Muddy" => "目标泥泞时伤害",
                "DamageRateIfDefender_Poison" => "目标中毒时伤害",
                "DamageRateIfDefender_Wetness" => "目标潮湿时伤害",
                "DamageUp_LastBullet" => "最后一发伤害提升",
                "DamageUpPartnerSkillAttack" => "伙伴技能攻击伤害提升",
                "DamageUpToNonBattleEnemy" => "对非战斗敌人伤害提升",
                "DefeatEnemy_ActiveSkillCoolTime_Decrease" => "击杀缩短主动技能冷却",
                "DefeatEnemy_StackBuff" => "击杀叠加增益",
                "Defuser_ExplosiveSpore" => "拆除爆炸孢子",
                "EggAlphaConversion" => "阿尔法蛋转化",
                "EggObtainExtraEgg" => "额外获得蛋",
                "EnemySightDetectionRate" => "敌人视野察觉率",
                "EquipmentDurabilityRate" => "装备耐久消耗",
                "FallDamageRate" => "坠落伤害减免",
                "InvalidToxicGas" => "毒气无效",
                "ItemCorruptionSpeedRate" => "物品腐坏速度",
                "ItemWeightReduction" => "物品重量减轻",
                "LavaDamageInvalid" => "岩浆伤害无效",
                "LifeDrainPower_AttackUp" => "生命汲取·攻击提升",
                "LowGravity" => "低重力",
                "MeatCutAddItemDrop" => "屠宰额外掉落",
                "BulletHit_StackBuff" => "子弹命中叠加增益",
                "Player_ArrowExplosion" => "玩家箭矢爆炸",
                "PlayerElementStepAttack_Leaf" => "玩家草属性踏步攻击",
                "PlayerInflictEffect_AttackBurning_ApplyExplosion" => "灼烧攻击触发爆炸",
                "PlayerInflictEffect_AttackBurning_ApplyFireVortex" => "灼烧攻击触发火旋涡",
                "PlayerInflictEffect_AttackElectrified_ApplySpark" => "触电攻击触发火花",
                "PlayerInflictEffect_AttackIvyCling_ApplyExplosion" => "缠绕攻击触发爆炸",
                "PlayerInflictEffect_AttackPoisoned_ApplyAttackDown" => "中毒攻击降低攻击",
                "PlayerInflictEffect_AttackWet_ApplyFreeze" => "潮湿攻击触发冻结",
                "PlayerInflictEffect_MeleeHitBarrier" => "近战命中屏障",
                "PlayerInflictEffect_WeakPointHit_DamageUp" => "弱点命中伤害提升",
                "PlayerLowHealthBlast" => "玩家低血量爆炸",
                "PlayerShield_RecoverStartTimeRate" => "护盾开始回复时间",
                "RecoverHPOnHPThreshold" => "低血量时回复生命",
                "ShieldDamageCutRate" => "护盾减伤比例",
                "SyncroPassiveWhenCapture" => "捕获时同步被动",
                _ => key
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    // 目标类型显示名称转换器
    public class TargetTypeDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string key = value?.ToString() ?? string.Empty;
            int sep = key.LastIndexOf("::", StringComparison.Ordinal);
            if (sep >= 0) key = key[(sep + 2)..];

            return key switch
            {
                "None" => "无",
                "ToSelf" => "对帕鲁生效",
                "ToTrainer" => "对角色生效",
                "ToSelfAndTrainer" => "对帕鲁与角色生效",
                "ToTrainerAndOtomo" => "对角色与队伍帕鲁生效",
                "ToOtomo" => "对队伍帕鲁生效",
                "ToActiveOtomo" => "对出战帕鲁生效",
                "ToBaseCampPal" => "对据点帕鲁生效",
                "ToBuildObject" => "对建筑生效",
                _ => key
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }

    // 数值范围验证规则
    public class IntegerRangeValidationRule : ValidationRule
    {
        public int Min { get; set; } = int.MinValue;
        public int Max { get; set; } = int.MaxValue;

        public override ValidationResult Validate(object value, CultureInfo cultureInfo)
        {
            if (value == null)
                return new ValidationResult(false, "值不能为空");

            if (!int.TryParse(value.ToString(), out int intValue))
                return new ValidationResult(false, "请输入有效整数");

            if (intValue < Min || intValue > Max)
                return new ValidationResult(false, $"值必须在 {Min} 到 {Max} 之间");

            return ValidationResult.ValidResult;
        }
    }
}

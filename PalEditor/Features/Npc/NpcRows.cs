using System.Globalization;
using PalEditor.Util;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI;

namespace PalEditor
{
    /// <summary>
    /// 人类参数表的字段映射。写入时必须使用 NPC 表的名称空间。
    /// </summary>
    internal static class NpcRows
    {
        internal static NpcItem ConvertToNpcItem(StructPropertyData row)
        {
            var item = new NpcItem { RowName = row.Name.ToString() };
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();

                if (prop is StructPropertyData structProp && propName == "MeshRelativeLocation")
                {
                    foreach (var inner in structProp.Value)
                    {
                        string innerName = inner.Name.ToString();
                        double d = 0;
                        if (inner is DoublePropertyData dp) d = dp.Value;
                        else if (inner is FloatPropertyData fp) d = fp.Value;
                        else continue;
                        string s = d.ToString(CultureInfo.InvariantCulture);
                        if (innerName == "X") item.MeshRelX = s;
                        else if (innerName == "Y") item.MeshRelY = s;
                        else if (innerName == "Z") item.MeshRelZ = s;
                    }
                    continue;
                }

                string value = prop.RawValue?.ToString() ?? string.Empty;
                if (prop is FloatPropertyData floatProp)
                    value = floatProp.Value.ToString(CultureInfo.InvariantCulture);
                else if (prop is DoublePropertyData doubleProp)
                    value = doubleProp.Value.ToString(CultureInfo.InvariantCulture);
                else if (prop is IntPropertyData intProp)
                    value = intProp.Value.ToString();
                else if (prop is BoolPropertyData boolProp)
                {
                    value = boolProp.Value.ToString();
                    switch (propName)
                    {
                        case "WeaponEquip": item.WeaponEquip = boolProp.Value; break;
                        case "IsBoss": item.IsBoss = boolProp.Value; break;
                        case "IsTowerBoss": item.IsTowerBoss = boolProp.Value; break;
                        case "IsRaidBoss": item.IsRaidBoss = boolProp.Value; break;
                        case "UseBossHPGauge": item.UseBossHPGauge = boolProp.Value; break;
                        case "IgnoreLeanBack": item.IgnoreLeanBack = boolProp.Value; break;
                        case "IgnoreBlowAway": item.IgnoreBlowAway = boolProp.Value; break;
                        case "IgnoreStun": item.IgnoreStun = boolProp.Value; break;
                        case "NooseTrap": item.NooseTrap = boolProp.Value; break;
                        case "Nocturnal": item.Nocturnal = boolProp.Value; break;
                        case "Predator": item.Predator = boolProp.Value; break;
                        case "Edible": item.Edible = boolProp.Value; break;
                        case "IgnoreCombi": item.IgnoreCombi = boolProp.Value; break;
                    }
                }
                else if (prop is EnumPropertyData enumProp)
                {
                    value = PropertyValues.NormalizeEnumToken(enumProp.Value?.ToString() ?? string.Empty);
                }

                switch (propName)
                {
                    case "OverrideNameTextID": item.OverrideNameTextID = value; break;
                    case "NamePrefixID": item.NamePrefixID = value; break;
                    case "Tribe": item.Tribe = value; break;
                    case "Size": item.Size = value; break;
                    case "ElementType1": item.ElementType1 = value; break;
                    case "ElementType2": item.ElementType2 = value; break;
                    case "GenusCategory": item.GenusCategory = value; break;
                    case "Organization": item.Organization = value; break;
                    case "Weapon": item.Weapon = value; break;
                    case "AIResponse": item.AIResponse = value; break;
                    case "AISightResponse": item.AISightResponse = value; break;
                    case "BattleBGM": item.BattleBGM = value; break;
                    case "BPClass": item.BPClass = value; break;
                    case "ZukanIndexSuffix": item.ZukanIndexSuffix = value; break;
                    case "Rarity": item.Rarity = value; break;
                    case "BestWorkSuitability": item.BestWorkSuitability = value; break;
                    case "FirstDefeatRewardItemID": item.FirstDefeatRewardItemID = value; break;
                    case "Hp": item.Hp = value; break;
                    case "MeleeAttack": item.MeleeAttack = value; break;
                    case "ShotAttack": item.ShotAttack = value; break;
                    case "Defense": item.Defense = value; break;
                    case "Support": item.Support = value; break;
                    case "CraftSpeed": item.CraftSpeed = value; break;
                    case "Friendship_HP": item.Friendship_HP = value; break;
                    case "Friendship_ShotAttack": item.Friendship_ShotAttack = value; break;
                    case "Friendship_Defense": item.Friendship_Defense = value; break;
                    case "Friendship_CraftSpeed": item.Friendship_CraftSpeed = value; break;
                    case "EnemyMaxHPRate": item.EnemyMaxHPRate = value; break;
                    case "EnemyReceiveDamageRate": item.EnemyReceiveDamageRate = value; break;
                    case "EnemyInflictDamageRate": item.EnemyInflictDamageRate = value; break;
                    case "EnemyWazaCoolTimeRate": item.EnemyWazaCoolTimeRate = value; break;
                    case "CaptureRateCorrect": item.CaptureRateCorrect = value; break;
                    case "Price": item.Price = value; break;
                    case "ExpRatio": item.ExpRatio = value; break;
                    case "StatusResistUpRate": item.StatusResistUpRate = value; break;
                    case "SlowWalkSpeed": item.SlowWalkSpeed = value; break;
                    case "WalkSpeed": item.WalkSpeed = value; break;
                    case "RunSpeed": item.RunSpeed = value; break;
                    case "RideSprintSpeed": item.RideSprintSpeed = value; break;
                    case "TransportSpeed": item.TransportSpeed = value; break;
                    case "SwimSpeed": item.SwimSpeed = value; break;
                    case "SwimDashSpeed": item.SwimDashSpeed = value; break;
                    case "FoodAmount": item.FoodAmount = value; break;
                    case "MaxFullStomach": item.MaxFullStomach = value; break;
                    case "FullStomachDecreaseRate": item.FullStomachDecreaseRate = value; break;
                    case "ViewingDistance": item.ViewingDistance = value; break;
                    case "ViewingAngle": item.ViewingAngle = value; break;
                    case "HearingRate": item.HearingRate = value; break;
                    case "BiologicalGrade": item.BiologicalGrade = value; break;
                    case "Stamina": item.Stamina = value; break;
                    case "MaleProbability": item.MaleProbability = value; break;
                    case "CombiRank": item.CombiRank = value; break;
                    case "CombiDuplicatePriority": item.CombiDuplicatePriority = value; break;
                    case "ZukanIndex": item.ZukanIndex = value; break;
                    case "MeshCapsuleHalfHeight": item.MeshCapsuleHalfHeight = value; break;
                    case "MeshCapsuleRadius": item.MeshCapsuleRadius = value; break;
                    case "WorkSuitability_EmitFlame": item.WorkSuitability_EmitFlame = value; break;
                    case "WorkSuitability_Watering": item.WorkSuitability_Watering = value; break;
                    case "WorkSuitability_Seeding": item.WorkSuitability_Seeding = value; break;
                    case "WorkSuitability_GenerateElectricity": item.WorkSuitability_GenerateElectricity = value; break;
                    case "WorkSuitability_Handcraft": item.WorkSuitability_Handcraft = value; break;
                    case "WorkSuitability_Collection": item.WorkSuitability_Collection = value; break;
                    case "WorkSuitability_Deforest": item.WorkSuitability_Deforest = value; break;
                    case "WorkSuitability_Mining": item.WorkSuitability_Mining = value; break;
                    case "WorkSuitability_OilExtraction": item.WorkSuitability_OilExtraction = value; break;
                    case "WorkSuitability_ProductMedicine": item.WorkSuitability_ProductMedicine = value; break;
                    case "WorkSuitability_Cool": item.WorkSuitability_Cool = value; break;
                    case "WorkSuitability_Transport": item.WorkSuitability_Transport = value; break;
                    case "WorkSuitability_MonsterFarm": item.WorkSuitability_MonsterFarm = value; break;
                    case "PassiveSkill1": item.PassiveSkill1 = value; break;
                    case "PassiveSkill2": item.PassiveSkill2 = value; break;
                    case "PassiveSkill3": item.PassiveSkill3 = value; break;
                    case "PassiveSkill4": item.PassiveSkill4 = value; break;
                }
            }
            return item;
        }

        internal static void UpdateNpcRow(UAsset asset, StructPropertyData row, NpcItem npc)
        {
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "Size": KlctManageHelp.UpdatePropertyValue(prop, npc.Size, asset); break;
                    case "ElementType1": KlctManageHelp.UpdatePropertyValue(prop, npc.ElementType1, asset); break;
                    case "ElementType2": KlctManageHelp.UpdatePropertyValue(prop, npc.ElementType2, asset); break;
                    case "Tribe": KlctManageHelp.UpdatePropertyValue(prop, npc.Tribe, asset); break;
                    case "GenusCategory": KlctManageHelp.UpdatePropertyValue(prop, npc.GenusCategory, asset); break;
                    case "Organization": KlctManageHelp.UpdatePropertyValue(prop, npc.Organization, asset); break;
                    case "Weapon": KlctManageHelp.UpdatePropertyValue(prop, npc.Weapon, asset); break;
                    case "AIResponse": KlctManageHelp.UpdatePropertyValue(prop, npc.AIResponse, asset); break;
                    case "AISightResponse": KlctManageHelp.UpdatePropertyValue(prop, npc.AISightResponse, asset); break;
                    case "BattleBGM": KlctManageHelp.UpdatePropertyValue(prop, npc.BattleBGM, asset); break;
                    case "BestWorkSuitability": KlctManageHelp.UpdatePropertyValue(prop, npc.BestWorkSuitability, asset); break;
                    case "BPClass": KlctManageHelp.UpdatePropertyValue(prop, npc.BPClass, asset); break;
                    case "FirstDefeatRewardItemID": KlctManageHelp.UpdatePropertyValue(prop, npc.FirstDefeatRewardItemID, asset); break;
                    case "Hp": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.Hp), asset); break;
                    case "MeleeAttack": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.MeleeAttack), asset); break;
                    case "ShotAttack": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.ShotAttack), asset); break;
                    case "Defense": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.Defense), asset); break;
                    case "Support": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.Support), asset); break;
                    case "CraftSpeed": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.CraftSpeed), asset); break;
                    case "ZukanIndex": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.ZukanIndex), asset); break;
                    case "Rarity": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.Rarity), asset); break;
                    case "BiologicalGrade": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.BiologicalGrade), asset); break;
                    case "Stamina": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.Stamina), asset); break;
                    case "MaleProbability": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.MaleProbability), asset); break;
                    case "CombiRank": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.CombiRank), asset); break;
                    case "CombiDuplicatePriority": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.CombiDuplicatePriority), asset); break;
                    case "MaxFullStomach": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.MaxFullStomach), asset); break;
                    case "ViewingDistance": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.ViewingDistance), asset); break;
                    case "ViewingAngle": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.ViewingAngle), asset); break;
                    case "FoodAmount": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.FoodAmount), asset); break;
                    case "Friendship_HP": KlctManageHelp.UpdatePropertyValue(prop, float.Parse(npc.Friendship_HP), asset); break;
                    case "Friendship_ShotAttack": KlctManageHelp.UpdatePropertyValue(prop, float.Parse(npc.Friendship_ShotAttack), asset); break;
                    case "Friendship_Defense": KlctManageHelp.UpdatePropertyValue(prop, float.Parse(npc.Friendship_Defense), asset); break;
                    case "Friendship_CraftSpeed": KlctManageHelp.UpdatePropertyValue(prop, float.Parse(npc.Friendship_CraftSpeed), asset); break;
                    case "EnemyMaxHPRate": KlctManageHelp.UpdatePropertyValue(prop, float.Parse(npc.EnemyMaxHPRate), asset); break;
                    case "EnemyReceiveDamageRate": KlctManageHelp.UpdatePropertyValue(prop, float.Parse(npc.EnemyReceiveDamageRate), asset); break;
                    case "EnemyInflictDamageRate": KlctManageHelp.UpdatePropertyValue(prop, float.Parse(npc.EnemyInflictDamageRate), asset); break;
                    case "EnemyWazaCoolTimeRate": KlctManageHelp.UpdatePropertyValue(prop, float.Parse(npc.EnemyWazaCoolTimeRate), asset); break;
                    case "CaptureRateCorrect": KlctManageHelp.UpdatePropertyValue(prop, float.Parse(npc.CaptureRateCorrect), asset); break;
                    case "Price": KlctManageHelp.UpdatePropertyValue(prop, float.Parse(npc.Price), asset); break;
                    case "ExpRatio": KlctManageHelp.UpdatePropertyValue(prop, float.Parse(npc.ExpRatio), asset); break;
                    case "StatusResistUpRate": KlctManageHelp.UpdatePropertyValue(prop, float.Parse(npc.StatusResistUpRate), asset); break;
                    case "FullStomachDecreaseRate": KlctManageHelp.UpdatePropertyValue(prop, float.Parse(npc.FullStomachDecreaseRate), asset); break;
                    case "HearingRate": KlctManageHelp.UpdatePropertyValue(prop, float.Parse(npc.HearingRate), asset); break;
                    case "SlowWalkSpeed": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.SlowWalkSpeed), asset); break;
                    case "WalkSpeed": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.WalkSpeed), asset); break;
                    case "RunSpeed": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.RunSpeed), asset); break;
                    case "RideSprintSpeed": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.RideSprintSpeed), asset); break;
                    case "TransportSpeed": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.TransportSpeed), asset); break;
                    case "SwimSpeed": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.SwimSpeed), asset); break;
                    case "SwimDashSpeed": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.SwimDashSpeed), asset); break;
                    case "MeshCapsuleHalfHeight": KlctManageHelp.UpdatePropertyValue(prop, float.Parse(npc.MeshCapsuleHalfHeight), asset); break;
                    case "MeshCapsuleRadius": KlctManageHelp.UpdatePropertyValue(prop, float.Parse(npc.MeshCapsuleRadius), asset); break;
                    case "WeaponEquip": KlctManageHelp.UpdatePropertyValue(prop, npc.WeaponEquip, asset); break;
                    case "IsBoss": KlctManageHelp.UpdatePropertyValue(prop, npc.IsBoss, asset); break;
                    case "IsTowerBoss": KlctManageHelp.UpdatePropertyValue(prop, npc.IsTowerBoss, asset); break;
                    case "IsRaidBoss": KlctManageHelp.UpdatePropertyValue(prop, npc.IsRaidBoss, asset); break;
                    case "UseBossHPGauge": KlctManageHelp.UpdatePropertyValue(prop, npc.UseBossHPGauge, asset); break;
                    case "IgnoreLeanBack": KlctManageHelp.UpdatePropertyValue(prop, npc.IgnoreLeanBack, asset); break;
                    case "IgnoreBlowAway": KlctManageHelp.UpdatePropertyValue(prop, npc.IgnoreBlowAway, asset); break;
                    case "IgnoreStun": KlctManageHelp.UpdatePropertyValue(prop, npc.IgnoreStun, asset); break;
                    case "NooseTrap": KlctManageHelp.UpdatePropertyValue(prop, npc.NooseTrap, asset); break;
                    case "Nocturnal": KlctManageHelp.UpdatePropertyValue(prop, npc.Nocturnal, asset); break;
                    case "Predator": KlctManageHelp.UpdatePropertyValue(prop, npc.Predator, asset); break;
                    case "Edible": KlctManageHelp.UpdatePropertyValue(prop, npc.Edible, asset); break;
                    case "IgnoreCombi": KlctManageHelp.UpdatePropertyValue(prop, npc.IgnoreCombi, asset); break;
                    case "WorkSuitability_EmitFlame": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.WorkSuitability_EmitFlame), asset); break;
                    case "WorkSuitability_Watering": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.WorkSuitability_Watering), asset); break;
                    case "WorkSuitability_Seeding": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.WorkSuitability_Seeding), asset); break;
                    case "WorkSuitability_GenerateElectricity": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.WorkSuitability_GenerateElectricity), asset); break;
                    case "WorkSuitability_Handcraft": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.WorkSuitability_Handcraft), asset); break;
                    case "WorkSuitability_Collection": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.WorkSuitability_Collection), asset); break;
                    case "WorkSuitability_Deforest": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.WorkSuitability_Deforest), asset); break;
                    case "WorkSuitability_Mining": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.WorkSuitability_Mining), asset); break;
                    case "WorkSuitability_OilExtraction": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.WorkSuitability_OilExtraction), asset); break;
                    case "WorkSuitability_ProductMedicine": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.WorkSuitability_ProductMedicine), asset); break;
                    case "WorkSuitability_Cool": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.WorkSuitability_Cool), asset); break;
                    case "WorkSuitability_Transport": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.WorkSuitability_Transport), asset); break;
                    case "WorkSuitability_MonsterFarm": KlctManageHelp.UpdatePropertyValue(prop, int.Parse(npc.WorkSuitability_MonsterFarm), asset); break;
                    case "PassiveSkill1": if (!string.IsNullOrEmpty(npc.PassiveSkill1)) KlctManageHelp.UpdatePropertyValue(prop, npc.PassiveSkill1, asset); break;
                    case "PassiveSkill2": if (!string.IsNullOrEmpty(npc.PassiveSkill2)) KlctManageHelp.UpdatePropertyValue(prop, npc.PassiveSkill2, asset); break;
                    case "PassiveSkill3": if (!string.IsNullOrEmpty(npc.PassiveSkill3)) KlctManageHelp.UpdatePropertyValue(prop, npc.PassiveSkill3, asset); break;
                    case "PassiveSkill4": if (!string.IsNullOrEmpty(npc.PassiveSkill4)) KlctManageHelp.UpdatePropertyValue(prop, npc.PassiveSkill4, asset); break;
                    case "MeshRelativeLocation":
                        if (prop is StructPropertyData structProp)
                        {
                            foreach (var inner in structProp.Value)
                            {
                                string innerName = inner.Name.ToString();
                                if (innerName == "X") KlctManageHelp.UpdatePropertyValue(inner, float.Parse(npc.MeshRelX), asset);
                                else if (innerName == "Y") KlctManageHelp.UpdatePropertyValue(inner, float.Parse(npc.MeshRelY), asset);
                                else if (innerName == "Z") KlctManageHelp.UpdatePropertyValue(inner, float.Parse(npc.MeshRelZ), asset);
                            }
                        }
                        break;
                }
            }
        }
    }
}

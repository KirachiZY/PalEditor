using System.Globalization;
using PalEditor.Util;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI;

namespace PalEditor
{
    /// <summary>
    /// 帕鲁参数表按属性名读写，保留没有编辑入口的字段。
    /// </summary>
    internal static class MonsterRows
    {
        internal static MonsterItem ConvertToMonsterItem(StructPropertyData row)
        {
            var item = new MonsterItem { RowName = row.Name.ToString() };

            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                object rawValue = prop.RawValue;
                string value = rawValue?.ToString() ?? string.Empty;

                if (prop is FloatPropertyData floatProp)
                {
                    value = floatProp.Value.ToString(CultureInfo.InvariantCulture);
                }
                else if (prop is DoublePropertyData doubleProp)
                {
                    value = doubleProp.Value.ToString(CultureInfo.InvariantCulture);
                }
                else if (prop is IntPropertyData intProp)
                {
                    value = intProp.Value.ToString();
                }
                else if (prop is BoolPropertyData boolProp)
                {
                    value = boolProp.Value.ToString();
                }
                else if (prop is EnumPropertyData enumProp)
                {
                    // 移除枚举前缀
                    value = PropertyValues.NormalizeEnumToken(enumProp.Value?.ToString() ?? string.Empty);
                }

                switch (propName)
                {
                    case "OverrideNameTextID": item.OverrideNameTextID = value; break;
                    case "NamePrefixID": item.NamePrefixID = value; break;
                    case "Size": item.Size = value; break;
                    case "ElementType1": item.ElementType1 = value; break;
                    case "ElementType2": item.ElementType2 = value; break;
                    case "Hp": item.Hp = value; break;
                    case "MeleeAttack": item.MeleeAttack = value; break;
                    case "ShotAttack": item.ShotAttack = value; break;
                    case "Defense": item.Defense = value; break;
                    case "Friendship_HP": item.Friendship_HP = value; break;
                    case "Friendship_ShotAttack": item.Friendship_ShotAttack = value; break;
                    case "Friendship_Defense": item.Friendship_Defense = value; break;
                    case "EnemyMaxHPRate": item.EnemyMaxHPRate = value; break;
                    case "EnemyReceiveDamageRate": item.EnemyReceiveDamageRate = value; break;
                    case "EnemyInflictDamageRate": item.EnemyInflictDamageRate = value; break;
                    case "CaptureRateCorrect": item.CaptureRateCorrect = value; break;
                    case "IgnoreStun": item.IgnoreStun = value; break;
                    case "EnemyWazaCoolTimeRate": item.EnemyWazaCoolTimeRate = value; break;
                    case "Price": item.Price = value; break;
                    case "AIResponse": item.AIResponse = value; break;
                    case "SlowWalkSpeed": item.SlowWalkSpeed = value; break;
                    case "WalkSpeed": item.WalkSpeed = value; break;
                    case "RunSpeed": item.RunSpeed = value; break;
                    case "RideSprintSpeed": item.RideSprintSpeed = value; break;
                    case "TransportSpeed": item.TransportSpeed = value; break;
                    case "SwimSpeed": item.SwimSpeed = value; break;
                    case "SwimDashSpeed": item.SwimDashSpeed = value; break;
                    case "FoodAmount": item.FoodAmount = value; break;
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
                    case "PassiveSkill1": item.PassiveSkill1 = value; break;
                    case "PassiveSkill2": item.PassiveSkill2 = value; break;
                    case "PassiveSkill3": item.PassiveSkill3 = value; break;
                    case "PassiveSkill4": item.PassiveSkill4 = value; break;
                    case "Tribe": item.Tribe = value; break;
                    case "BattleBGM": item.BattleBGM = value; break;
                }
            }
            return item;
        }

        internal static void UpdateMonsterRow(UAsset asset, StructPropertyData row, MonsterItem monster)
        {
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "Size":
                        KlctManageHelp.UpdatePropertyValue(prop, monster.Size, asset);
                        break;
                    case "ElementType1":
                        KlctManageHelp.UpdatePropertyValue(prop, monster.ElementType1, asset);
                        break;
                    case "ElementType2":
                        KlctManageHelp.UpdatePropertyValue(prop, monster.ElementType2, asset);
                        break;
                    case "Hp":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.Hp), asset);
                        break;
                    case "MeleeAttack":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.MeleeAttack), asset);
                        break;
                    case "ShotAttack":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.ShotAttack), asset);
                        break;
                    case "Defense":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.Defense), asset);
                        break;
                    case "Friendship_HP":
                        KlctManageHelp.UpdatePropertyValue(prop, float.Parse(monster.Friendship_HP), asset);
                        break;
                    case "Friendship_ShotAttack":
                        KlctManageHelp.UpdatePropertyValue(prop, float.Parse(monster.Friendship_ShotAttack), asset);
                        break;
                    case "Friendship_Defense":
                        KlctManageHelp.UpdatePropertyValue(prop, float.Parse(monster.Friendship_Defense), asset);
                        break;
                    case "EnemyMaxHPRate":
                        KlctManageHelp.UpdatePropertyValue(prop, float.Parse(monster.EnemyMaxHPRate), asset);
                        break;
                    case "EnemyReceiveDamageRate":
                        KlctManageHelp.UpdatePropertyValue(prop, float.Parse(monster.EnemyReceiveDamageRate), asset);
                        break;
                    case "EnemyInflictDamageRate":
                        KlctManageHelp.UpdatePropertyValue(prop, float.Parse(monster.EnemyInflictDamageRate), asset);
                        break;
                    case "CaptureRateCorrect":
                        KlctManageHelp.UpdatePropertyValue(prop, float.Parse(monster.CaptureRateCorrect), asset);
                        break;
                    case "IgnoreStun":
                        KlctManageHelp.UpdatePropertyValue(prop, monster.IgnoreStun, asset);
                        break;
                    case "EnemyWazaCoolTimeRate":
                        KlctManageHelp.UpdatePropertyValue(prop, float.Parse(monster.EnemyWazaCoolTimeRate), asset);
                        break;
                    case "Price":
                        KlctManageHelp.UpdatePropertyValue(prop, float.Parse(monster.Price), asset);
                        break;
                    case "AIResponse":
                        KlctManageHelp.UpdatePropertyValue(prop, monster.AIResponse, asset);
                        break;
                    case "BattleBGM":
                        KlctManageHelp.UpdatePropertyValue(prop, monster.BattleBGM, asset);
                        break;
                    case "SlowWalkSpeed":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.SlowWalkSpeed), asset);
                        break;
                    case "WalkSpeed":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.WalkSpeed), asset);
                        break;
                    case "RunSpeed":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.RunSpeed), asset);
                        break;
                    case "RideSprintSpeed":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.RideSprintSpeed), asset);
                        break;
                    case "TransportSpeed":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.TransportSpeed), asset);
                        break;
                    case "SwimSpeed":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.SwimSpeed), asset);
                        break;
                    case "SwimDashSpeed":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.SwimDashSpeed), asset);
                        break;
                    case "FoodAmount":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.FoodAmount), asset);
                        break;
                    case "WorkSuitability_EmitFlame":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.WorkSuitability_EmitFlame), asset);
                        break;
                    case "WorkSuitability_Watering":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.WorkSuitability_Watering), asset);
                        break;
                    case "WorkSuitability_Seeding":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.WorkSuitability_Seeding), asset);
                        break;
                    case "WorkSuitability_GenerateElectricity":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.WorkSuitability_GenerateElectricity), asset);
                        break;
                    case "WorkSuitability_Handcraft":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.WorkSuitability_Handcraft), asset);
                        break;
                    case "WorkSuitability_Collection":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.WorkSuitability_Collection), asset);
                        break;
                    case "WorkSuitability_Deforest":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.WorkSuitability_Deforest), asset);
                        break;
                    case "WorkSuitability_Mining":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.WorkSuitability_Mining), asset);
                        break;
                    case "WorkSuitability_OilExtraction":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.WorkSuitability_OilExtraction), asset);
                        break;
                    case "WorkSuitability_ProductMedicine":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.WorkSuitability_ProductMedicine), asset);
                        break;
                    case "WorkSuitability_Cool":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.WorkSuitability_Cool), asset);
                        break;
                    case "WorkSuitability_Transport":
                        KlctManageHelp.UpdatePropertyValue(prop, int.Parse(monster.WorkSuitability_Transport), asset);
                        break;
                    case "PassiveSkill1":
                        if (!string.IsNullOrEmpty(monster.PassiveSkill1))
                        {
                            KlctManageHelp.UpdatePropertyValue(prop, monster.PassiveSkill1, asset);
                        }
                        break;
                    case "PassiveSkill2":
                        if (!string.IsNullOrEmpty(monster.PassiveSkill2))
                        {
                            KlctManageHelp.UpdatePropertyValue(prop, monster.PassiveSkill2, asset);
                        }
                        break;
                    case "PassiveSkill3":
                        if (!string.IsNullOrEmpty(monster.PassiveSkill3))
                        {
                            KlctManageHelp.UpdatePropertyValue(prop, monster.PassiveSkill3, asset);
                        }
                        break;
                    case "PassiveSkill4":
                        if (!string.IsNullOrEmpty(monster.PassiveSkill4))
                        {
                            KlctManageHelp.UpdatePropertyValue(prop, monster.PassiveSkill4, asset);
                        }
                        break;
                }
            }
        }
    }
}

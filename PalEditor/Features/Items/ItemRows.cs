using System.Globalization;
using PalEditor.Util;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI;

namespace PalEditor
{
    /// <summary>
    /// 从静态物品资产提取可编辑属性，并在原始导出对象上回写。
    /// </summary>
    internal static class ItemRows
    {
        internal static WeaponItem ConvertEquipmentFromProps(string rowName, IList<PropertyData> props)
        {
            var item = new WeaponItem { RowName = rowName };
            foreach (var prop in props)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "Rank": if (prop is IntPropertyData wRank) item.Rank = wRank.Value.ToString(); break;
                    case "Rarity": if (prop is IntPropertyData wRarity) item.Rarity = wRarity.Value.ToString(); break;
                    case "MaxStackCount": if (prop is IntPropertyData wMaxStack) item.MaxStackCount = wMaxStack.Value.ToString(); break;
                    case "Weight":
                        if (prop is FloatPropertyData wWeightF) item.Weight = wWeightF.Value.ToString(CultureInfo.InvariantCulture);
                        else if (prop is DoublePropertyData wWeightD) item.Weight = wWeightD.Value.ToString(CultureInfo.InvariantCulture);
                        break;
                    case "Price": if (prop is IntPropertyData wPrice) item.Price = wPrice.Value.ToString(); break;
                    case "SortId": if (prop is IntPropertyData wSort) item.SortId = wSort.Value.ToString(); break;
                    case "TechnologyTreeLock": if (prop is IntPropertyData wTech) item.TechnologyTreeLock = wTech.Value.ToString(); break;
                    case "Durability":
                        if (prop is IntPropertyData wDur) item.Durability = wDur.Value.ToString();
                        else if (prop is FloatPropertyData wDurF) item.Durability = wDurF.Value.ToString(CultureInfo.InvariantCulture);
                        else if (prop is DoublePropertyData wDurD) item.Durability = wDurD.Value.ToString(CultureInfo.InvariantCulture);
                        break;
                    case "MagazineSize": if (prop is IntPropertyData wMag) item.MagazineSize = wMag.Value.ToString(); break;
                    case "SneakAttackRate":
                        if (prop is FloatPropertyData wSneakF) item.SneakAttackRate = wSneakF.Value.ToString(CultureInfo.InvariantCulture);
                        else if (prop is DoublePropertyData wSneakD) item.SneakAttackRate = wSneakD.Value.ToString(CultureInfo.InvariantCulture);
                        break;
                    case "CorruptionFactor":
                        if (prop is FloatPropertyData wCorrF) item.CorruptionFactor = wCorrF.Value.ToString(CultureInfo.InvariantCulture);
                        else if (prop is DoublePropertyData wCorrD) item.CorruptionFactor = wCorrD.Value.ToString(CultureInfo.InvariantCulture);
                        break;
                    case "FloatValue1":
                        if (prop is FloatPropertyData wFloatF) item.FloatValue1 = wFloatF.Value.ToString(CultureInfo.InvariantCulture);
                        else if (prop is DoublePropertyData wFloatD) item.FloatValue1 = wFloatD.Value.ToString(CultureInfo.InvariantCulture);
                        break;
                    case "PhysicalAttackValue":
                    case "AttackValue":
                        if (prop is IntPropertyData wPA) item.PhysicalAttackValue = wPA.Value.ToString();
                        break;
                    case "HPValue": if (prop is IntPropertyData wHP) item.HPValue = wHP.Value.ToString(); break;
                    case "PhysicalDefenseValue":
                    case "DefenseValue":
                        if (prop is IntPropertyData wPD) item.PhysicalDefenseValue = wPD.Value.ToString();
                        break;
                    case "ShieldValue": if (prop is IntPropertyData wShield) item.ShieldValue = wShield.Value.ToString(); break;
                    case "MagicDefenseValue": if (prop is IntPropertyData wMD) item.MagicDefenseValue = wMD.Value.ToString(); break;
                    case "RestoreSatiety": if (prop is IntPropertyData fSatiety) item.RestoreSatiety = fSatiety.Value.ToString(); break;
                    case "RestoreConcentration":
                    case "RestoreSP":
                        if (prop is IntPropertyData fConc) item.RestoreConcentration = fConc.Value.ToString();
                        break;
                    case "RestoreSanity": if (prop is IntPropertyData fSanity) item.RestoreSanity = fSanity.Value.ToString(); break;
                    case "RestoreHealth":
                    case "RestoreHP":
                        if (prop is IntPropertyData fHealth) item.RestoreHealth = fHealth.Value.ToString();
                        break;
                    case "GrantEffect1Id": if (prop is IntPropertyData fE1) item.GrantEffect1Id = fE1.Value.ToString(); break;
                    case "GrantEffect1Time":
                        if (prop is FloatPropertyData fE1tF) item.GrantEffect1Time = fE1tF.Value.ToString(CultureInfo.InvariantCulture);
                        else if (prop is DoublePropertyData fE1tD) item.GrantEffect1Time = fE1tD.Value.ToString(CultureInfo.InvariantCulture);
                        break;
                    case "GrantEffect2Id": if (prop is IntPropertyData fE2) item.GrantEffect2Id = fE2.Value.ToString(); break;
                    case "GrantEffect2Time":
                        if (prop is FloatPropertyData fE2tF) item.GrantEffect2Time = fE2tF.Value.ToString(CultureInfo.InvariantCulture);
                        else if (prop is DoublePropertyData fE2tD) item.GrantEffect2Time = fE2tD.Value.ToString(CultureInfo.InvariantCulture);
                        break;
                    case "GrantEffect3Id": if (prop is IntPropertyData fE3) item.GrantEffect3Id = fE3.Value.ToString(); break;
                    case "GrantEffect3Time":
                        if (prop is FloatPropertyData fE3tF) item.GrantEffect3Time = fE3tF.Value.ToString(CultureInfo.InvariantCulture);
                        else if (prop is DoublePropertyData fE3tD) item.GrantEffect3Time = fE3tD.Value.ToString(CultureInfo.InvariantCulture);
                        break;
                    case "PassiveSkillName":
                    case "PassiveSkill":
                        item.PassiveSkillName1 = PropertyValues.GetPropStringValue(prop); break;
                    case "PassiveSkillName2":
                    case "PassiveSkill2":
                        item.PassiveSkillName2 = PropertyValues.GetPropStringValue(prop); break;
                    case "PassiveSkillName3":
                    case "PassiveSkill3":
                        item.PassiveSkillName3 = PropertyValues.GetPropStringValue(prop); break;
                    case "PassiveSkillName4":
                    case "PassiveSkill4":
                        item.PassiveSkillName4 = PropertyValues.GetPropStringValue(prop); break;
                }
            }
            return item;
        }

        internal static void UpdateEquipmentProps(IList<PropertyData> props, WeaponItem item, UAsset asset)
        {
            foreach (var prop in props)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "Rank": KlctManageHelp.UpdatePropertyValue(prop, item.Rank, asset); break;
                    case "Rarity": KlctManageHelp.UpdatePropertyValue(prop, item.Rarity, asset); break;
                    case "MaxStackCount": KlctManageHelp.UpdatePropertyValue(prop, item.MaxStackCount, asset); break;
                    case "Weight": KlctManageHelp.UpdatePropertyValue(prop, item.Weight, asset); break;
                    case "Price": KlctManageHelp.UpdatePropertyValue(prop, item.Price, asset); break;
                    case "SortId": KlctManageHelp.UpdatePropertyValue(prop, item.SortId, asset); break;
                    case "TechnologyTreeLock": KlctManageHelp.UpdatePropertyValue(prop, item.TechnologyTreeLock, asset); break;
                    case "Durability": KlctManageHelp.UpdatePropertyValue(prop, item.Durability, asset); break;
                    case "MagazineSize": KlctManageHelp.UpdatePropertyValue(prop, item.MagazineSize, asset); break;
                    case "SneakAttackRate": KlctManageHelp.UpdatePropertyValue(prop, item.SneakAttackRate, asset); break;
                    case "CorruptionFactor": KlctManageHelp.UpdatePropertyValue(prop, item.CorruptionFactor, asset); break;
                    case "FloatValue1": KlctManageHelp.UpdatePropertyValue(prop, item.FloatValue1, asset); break;
                    case "PhysicalAttackValue":
                    case "AttackValue":
                        KlctManageHelp.UpdatePropertyValue(prop, item.PhysicalAttackValue, asset); break;
                    case "HPValue": KlctManageHelp.UpdatePropertyValue(prop, item.HPValue, asset); break;
                    case "PhysicalDefenseValue":
                    case "DefenseValue":
                        KlctManageHelp.UpdatePropertyValue(prop, item.PhysicalDefenseValue, asset); break;
                    case "ShieldValue": KlctManageHelp.UpdatePropertyValue(prop, item.ShieldValue, asset); break;
                    case "MagicDefenseValue": KlctManageHelp.UpdatePropertyValue(prop, item.MagicDefenseValue, asset); break;
                    case "RestoreSatiety": KlctManageHelp.UpdatePropertyValue(prop, item.RestoreSatiety, asset); break;
                    case "RestoreConcentration":
                    case "RestoreSP":
                        KlctManageHelp.UpdatePropertyValue(prop, item.RestoreConcentration, asset); break;
                    case "RestoreSanity": KlctManageHelp.UpdatePropertyValue(prop, item.RestoreSanity, asset); break;
                    case "RestoreHealth":
                    case "RestoreHP":
                        KlctManageHelp.UpdatePropertyValue(prop, item.RestoreHealth, asset); break;
                    case "GrantEffect1Id": KlctManageHelp.UpdatePropertyValue(prop, item.GrantEffect1Id, asset); break;
                    case "GrantEffect1Time": KlctManageHelp.UpdatePropertyValue(prop, item.GrantEffect1Time, asset); break;
                    case "GrantEffect2Id": KlctManageHelp.UpdatePropertyValue(prop, item.GrantEffect2Id, asset); break;
                    case "GrantEffect2Time": KlctManageHelp.UpdatePropertyValue(prop, item.GrantEffect2Time, asset); break;
                    case "GrantEffect3Id": KlctManageHelp.UpdatePropertyValue(prop, item.GrantEffect3Id, asset); break;
                    case "GrantEffect3Time": KlctManageHelp.UpdatePropertyValue(prop, item.GrantEffect3Time, asset); break;
                    case "PassiveSkillName":
                    case "PassiveSkill":
                        KlctManageHelp.UpdatePropertyValue(prop, item.PassiveSkillName1, asset); break;
                    case "PassiveSkillName2":
                    case "PassiveSkill2":
                        KlctManageHelp.UpdatePropertyValue(prop, item.PassiveSkillName2, asset); break;
                    case "PassiveSkillName3":
                    case "PassiveSkill3":
                        KlctManageHelp.UpdatePropertyValue(prop, item.PassiveSkillName3, asset); break;
                    case "PassiveSkillName4":
                    case "PassiveSkill4":
                        KlctManageHelp.UpdatePropertyValue(prop, item.PassiveSkillName4, asset); break;
                }
            }
        }
    }
}

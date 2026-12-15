using PalEditor.Util;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI;

namespace PalEditor
{
    /// <summary>
    /// 词条行的字段映射。已有行仅更新可编辑字段，自定义新行的标识由词条模块分配。
    /// </summary>
    internal static class PassiveRows
    {
        internal static PassiveItem ConvertToPassiveItem(StructPropertyData row)
        {
            var item = new PassiveItem { RowName = row.Name.ToString() };

            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                object rawValue = prop.RawValue;
                string value = rawValue?.ToString() ?? string.Empty;
                if (prop is FloatPropertyData floatProp)
                {
                    value = floatProp.ToString();
                }
                if (prop is DoublePropertyData doubleProp)
                {
                    value = doubleProp.ToString();
                }
                switch (propName)
                {
                    case "Rank": item.Rank = value; break;
                    case "LotteryWeight": item.LotteryWeight = value; break;
                    case "OverrideDescMsgID": item.OverrideDescMsgID = value; break;
                    case "TargetElementType": item.TargetElementType = PropertyValues.NormalizeEnumToken(value); break;
                    case "EffectType1": item.EffectType1 = PropertyValues.NormalizeEnumToken(value); break;
                    case "EffectValue1": item.EffectValue1 = value; break;
                    case "TargetType1": item.TargetType1 = PropertyValues.NormalizeEnumToken(value); break;
                    case "EffectType2": item.EffectType2 = PropertyValues.NormalizeEnumToken(value); break;
                    case "EffectValue2": item.EffectValue2 = value; break;
                    case "TargetType2": item.TargetType2 = PropertyValues.NormalizeEnumToken(value); break;
                    case "EffectType3": item.EffectType3 = PropertyValues.NormalizeEnumToken(value); break;
                    case "EffectValue3": item.EffectValue3 = value; break;
                    case "TargetType3": item.TargetType3 = PropertyValues.NormalizeEnumToken(value); break;
                    case "EffectType4": item.EffectType4 = PropertyValues.NormalizeEnumToken(value); break;
                    case "EffectValue4": item.EffectValue4 = value; break;
                    case "TargetType4": item.TargetType4 = PropertyValues.NormalizeEnumToken(value); break;
                    case "InvokeActiveOtomo": item.InvokeActiveOtomo = value == "True"; break;
                    case "InvokeWorker": item.InvokeWorker = value == "True"; break;
                    case "InvokeRiding": item.InvokeRiding = value == "True"; break;
                    case "InvokeReserve": item.InvokeReserve = value == "True"; break;
                    case "InvokeInOtomo": item.InvokeInOtomo = value == "True"; break;
                    case "InvokeAlways": item.InvokeAlways = value == "True"; break;
                    case "InvokeInBaseCamp": item.InvokeInBaseCamp = value == "True"; break;
                    case "AddPal": item.AddPal = value == "True"; break;
                    case "AddRarePal": item.AddRarePal = value == "True"; break;
                    case "AddWorldTreePal": item.AddWorldTreePal = value == "True"; break;
                    case "AddMutationPal": item.AddMutationPal = value == "True"; break;
                    case "AddShotWeapon": item.AddShotWeapon = value == "True"; break;
                    case "AddMeleeWeapon": item.AddMeleeWeapon = value == "True"; break;
                    case "AddArmor": item.AddArmor = value == "True"; break;
                    case "AddAccessory": item.AddAccessory = value == "True"; break;
                    case "OverrideNameTextID": item.OverrideNameTextID = value; break;
                    case "OverrideSummaryTextId": item.OverrideSummaryTextId = value; break;
                    case "Category": item.Category = value; break;
                }
            }

            // 效果4 槽位在表中多为 no / None；缺省时补齐，避免下拉 SelectedValue 对不上选项而空白
            if (string.IsNullOrEmpty(item.EffectType4)) item.EffectType4 = "no";
            if (string.IsNullOrEmpty(item.TargetType4)) item.TargetType4 = "None";
            if (string.IsNullOrEmpty(item.EffectValue4)) item.EffectValue4 = "0";
            return item;
        }

        // 更新帕鲁词条列
        internal static void UpdatePassiveRow(UAsset asset, StructPropertyData row, PassiveItem item)
        {
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "Rank": KlctManageHelp.UpdatePropertyValue(prop, item.Rank, asset); break;
                    case "LotteryWeight": KlctManageHelp.UpdatePropertyValue(prop, item.LotteryWeight, asset); break;
                    //case "OverrideDescMsgID": KlctManageHelp.UpdatePropertyValue(prop, item.OverrideDescMsgID, asset); break;
                    case "TargetElementType": KlctManageHelp.UpdatePropertyValue(prop, item.TargetElementType, asset); break;
                    case "EffectType1": KlctManageHelp.UpdatePropertyValue(prop, item.EffectType1, asset); break;
                    case "EffectValue1": KlctManageHelp.UpdatePropertyValue(prop, item.EffectValue1, asset); break;
                    case "TargetType1": KlctManageHelp.UpdatePropertyValue(prop, item.TargetType1, asset); break;
                    case "EffectType2": KlctManageHelp.UpdatePropertyValue(prop, item.EffectType2, asset); break;
                    case "EffectValue2": KlctManageHelp.UpdatePropertyValue(prop, item.EffectValue2, asset); break;
                    case "TargetType2": KlctManageHelp.UpdatePropertyValue(prop, item.TargetType2, asset); break;
                    case "EffectType3": KlctManageHelp.UpdatePropertyValue(prop, item.EffectType3, asset); break;
                    case "EffectValue3": KlctManageHelp.UpdatePropertyValue(prop, item.EffectValue3, asset); break;
                    case "TargetType3": KlctManageHelp.UpdatePropertyValue(prop, item.TargetType3, asset); break;
                    case "EffectType4": KlctManageHelp.UpdatePropertyValue(prop, item.EffectType4, asset); break;
                    case "EffectValue4": KlctManageHelp.UpdatePropertyValue(prop, item.EffectValue4, asset); break;
                    case "TargetType4": KlctManageHelp.UpdatePropertyValue(prop, item.TargetType4, asset); break;
                    case "InvokeActiveOtomo": prop.RawValue = item.InvokeActiveOtomo; break;
                    case "InvokeWorker": prop.RawValue = item.InvokeWorker; break;
                    case "InvokeRiding": prop.RawValue = item.InvokeRiding; break;
                    case "InvokeReserve": prop.RawValue = item.InvokeReserve; break;
                    case "InvokeInOtomo": prop.RawValue = item.InvokeInOtomo; break;
                    case "InvokeAlways": prop.RawValue = item.InvokeAlways; break;
                    case "InvokeInBaseCamp": prop.RawValue = item.InvokeInBaseCamp; break;
                    case "AddPal": prop.RawValue = item.AddPal; break;
                    case "AddRarePal": prop.RawValue = item.AddRarePal; break;
                    case "AddWorldTreePal": prop.RawValue = item.AddWorldTreePal; break;
                    case "AddMutationPal": prop.RawValue = item.AddMutationPal; break;
                    case "AddShotWeapon": prop.RawValue = item.AddShotWeapon; break;
                    case "AddMeleeWeapon": prop.RawValue = item.AddMeleeWeapon; break;
                    case "AddArmor": prop.RawValue = item.AddArmor; break;
                    case "AddAccessory": prop.RawValue = item.AddAccessory; break;
                    //case "OverrideNameTextID": if(item.OverrideNameTextID!="None" && item.OverrideNameTextID!="null"&&item.OverrideNameTextID!="")
                    //        KlctManageHelp.UpdatePropertyValue(prop, item.NameText, asset); break;
                    //case "OverrideSummaryTextId":
                    //    if (item.OverrideSummaryTextId != "None" && item.OverrideSummaryTextId != "null" && item.OverrideSummaryTextId != "")
                    //        KlctManageHelp.UpdatePropertyValue(prop, item.DescriptionText, asset); break;
                    case "Category": KlctManageHelp.UpdatePropertyValue(prop, item.Category, asset); break;
                }
            }
        }
    }
}

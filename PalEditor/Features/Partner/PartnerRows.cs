using System.Globalization;
using PalEditor.Util;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI;

namespace PalEditor
{
    /// <summary>
    /// 伙伴技能结构体、绑定键和数据库行的读写。显式传入目标资产以使用正确的名称表。
    /// </summary>
    internal static class PartnerRows
    {
        internal static PartnerActiveSkillData ReadPartnerActiveSkill(StructPropertyData paramRow)
        {
            if (paramRow?.Value == null) return null;
            var activeProp = paramRow.Value.FirstOrDefault(p => p.Name.ToString() == "ActiveSkill")
                as StructPropertyData;
            if (activeProp?.Value == null) return null;

            var data = new PartnerActiveSkillData();
            foreach (var prop in activeProp.Value)
            {
                string name = prop.Name.ToString();
                switch (name)
                {
                    case "SkillName":
                        data.SkillName = prop.RawValue?.ToString() ?? string.Empty;
                        break;
                    case "WazaID":
                        data.WazaID = PropertyValues.NormalizeEnumToken(prop.RawValue?.ToString() ?? string.Empty);
                        break;
                    case "ActiveSkill_MainValue_Overview_EditorOnly":
                        data.OverviewLabel = prop.RawValue?.ToString() ?? string.Empty;
                        break;
                    case "bIdlelCostDecreaseEveryFrame":
                        data.IdleCostDecreaseEveryFrame = prop.RawValue?.ToString() == "True";
                        break;
                    case "bIsExecSkillContinuation":
                        data.IsExecSkillContinuation = prop.RawValue?.ToString() == "True";
                        break;
                    case "bIsOneShotRideAction":
                        data.IsOneShotRideAction = prop.RawValue?.ToString() == "True";
                        break;
                    case "IsRidingActiveSkillNotWeapon":
                        data.IsRidingActiveSkillNotWeapon = prop.RawValue?.ToString() == "True";
                        break;
                    case "bIsToggleRidingActiveSkillNotWeapon":
                        data.IsToggleRidingActiveSkillNotWeapon = prop.RawValue?.ToString() == "True";
                        break;
                    case "RidingActiveSkillNotWeaponCondition":
                        data.RidingNotWeaponCondition = PropertyValues.NormalizeEnumToken(prop.RawValue?.ToString() ?? "None");
                        break;
                    case "ActiveSkill_MainValueByRank":
                        data.MainValueByRank = ReadFloatArray(prop);
                        break;
                    case "ActiveSkill_OverWriteCoolTimeByRank":
                        data.CoolTimeByRank = ReadFloatArray(prop);
                        break;
                    case "ActiveSkill_OverWriteEffectTimeByRank":
                        data.EffectTimeByRank = ReadFloatArray(prop);
                        break;
                }
            }
            return data;
        }

        private static List<float> ReadFloatArray(PropertyData prop)
        {
            var list = new List<float>();
            if (prop is not ArrayPropertyData arr || arr.Value == null) return list;
            foreach (var elem in arr.Value)
            {
                if (elem is FloatPropertyData fp)
                    list.Add(fp.Value);
                else if (elem is DoublePropertyData dp)
                    list.Add((float)dp.Value);
                else if (TryParsePartnerFloat(elem?.RawValue?.ToString(), out float f))
                    list.Add(f);
            }
            return list;
        }

        private static bool TryParsePartnerFloat(string text, out float value)
        {
            value = 0f;
            if (string.IsNullOrWhiteSpace(text)) return false;
            if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return true;
            return float.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
        }

        private static bool TryReadFloatProp(PropertyData prop, out float value)
        {
            value = 0f;
            if (prop is FloatPropertyData fp)
            {
                value = fp.Value;
                return true;
            }
            if (prop is DoublePropertyData dp)
            {
                value = (float)dp.Value;
                return true;
            }
            return TryParsePartnerFloat(prop?.RawValue?.ToString(), out value);
        }

        private static string ReadActiveSkillName(StructPropertyData paramRow)
        {
            if (paramRow?.Value == null) return string.Empty;
            var activeProp = paramRow.Value.FirstOrDefault(p => p.Name.ToString() == "ActiveSkill");
            if (activeProp is not StructPropertyData activeStruct || activeStruct.Value == null)
                return string.Empty;
            var skillNameProp = activeStruct.Value.FirstOrDefault(p => p.Name.ToString() == "SkillName");
            return skillNameProp?.RawValue?.ToString() ?? string.Empty;
        }

        private static bool IsMeaningfulActiveSkill(string skillName)
        {
            if (string.IsNullOrWhiteSpace(skillName)) return false;
            return !skillName.Equals("None", StringComparison.OrdinalIgnoreCase)
                && !skillName.Equals("Unknown", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 解析 DT_PartnerSkillParameter 一行的 PassiveSkills：
        /// PassiveSkills[i] = 等级 i+1；SkillAndParametersArray[].SkillName.Key = 主表 RowName。
        /// </summary>
        internal static List<(int Rank, string SkillRowName)> ExtractPartnerSkillBindings(StructPropertyData paramRow)
        {
            var result = new List<(int Rank, string SkillRowName)>();
            if (paramRow?.Value == null) return result;

            var passiveSkillsProp = paramRow.Value.FirstOrDefault(p => p.Name.ToString() == "PassiveSkills")
                as ArrayPropertyData;
            if (passiveSkillsProp?.Value == null || passiveSkillsProp.Value.Length == 0)
                return result;

            for (int rankIdx = 0; rankIdx < passiveSkillsProp.Value.Length; rankIdx++)
            {
                if (passiveSkillsProp.Value[rankIdx] is not StructPropertyData rankStruct || rankStruct.Value == null)
                    continue;

                var arrProp = rankStruct.Value.FirstOrDefault(p => p.Name.ToString() == "SkillAndParametersArray")
                    as ArrayPropertyData;
                if (arrProp?.Value == null) continue;

                foreach (var entry in arrProp.Value)
                {
                    if (entry is not StructPropertyData setStruct || setStruct.Value == null) continue;
                    string key = ReadPassiveSkillRowKey(setStruct);
                    if (string.IsNullOrEmpty(key)) continue;
                    result.Add((rankIdx + 1, key));
                }
            }

            return result;
        }

        /// <summary>
        /// 解析 TextReferencePassiveSkills：主动模块（如 StatusUp）按等级引用的主表被动行。
        /// TextReferencePassiveSkills[i] = 等级 i+1；PassiveSkillIds[].Key = 主表 RowName。
        /// 例：WingGolem 每级引用 Attack_ACC_upN_WingGolem + defense_ACC_upN_WingGolem。
        /// </summary>
        internal static List<(int Rank, string SkillRowName)> ExtractTextReferencePassiveBindings(StructPropertyData paramRow)
        {
            var result = new List<(int Rank, string SkillRowName)>();
            if (paramRow?.Value == null) return result;

            var textRefProp = paramRow.Value.FirstOrDefault(p => p.Name.ToString() == "TextReferencePassiveSkills")
                as ArrayPropertyData;
            if (textRefProp?.Value == null || textRefProp.Value.Length == 0)
                return result;

            for (int rankIdx = 0; rankIdx < textRefProp.Value.Length; rankIdx++)
            {
                if (textRefProp.Value[rankIdx] is not StructPropertyData rankStruct || rankStruct.Value == null)
                    continue;

                var idsProp = rankStruct.Value.FirstOrDefault(p => p.Name.ToString() == "PassiveSkillIds")
                    as ArrayPropertyData;
                if (idsProp?.Value == null) continue;

                foreach (var entry in idsProp.Value)
                {
                    string key = ReadDataTableRowKey(entry);
                    if (string.IsNullOrEmpty(key)) continue;
                    result.Add((rankIdx + 1, key));
                }
            }

            return result;
        }

        /// <summary>从 SkillAndParametersArray 元素读取 SkillName.Key（PalDataTableRowName_PassiveSkillData）。</summary>
        private static string ReadPassiveSkillRowKey(StructPropertyData skillAndParamsSet)
        {
            var skillNameProp = skillAndParamsSet.Value.FirstOrDefault(p => p.Name.ToString() == "SkillName");
            return ReadDataTableRowKey(skillNameProp);
        }

        /// <summary>
        /// 读取 PalDataTableRowName_* 的 Key，或 Struct/裸值上的行名。
        /// TextReference 的 PassiveSkillIds 元素本身就是带 Key 的行名结构。
        /// </summary>
        private static string ReadDataTableRowKey(PropertyData prop)
        {
            if (prop == null) return string.Empty;
            if (prop is StructPropertyData snStruct && snStruct.Value != null)
            {
                var keyProp = snStruct.Value.FirstOrDefault(p => p.Name.ToString() == "Key");
                if (keyProp != null)
                    return keyProp.RawValue?.ToString() ?? string.Empty;
            }
            return prop.RawValue?.ToString() ?? string.Empty;
        }

        internal static void WritePartnerActiveSkill(UAsset asset, StructPropertyData activeStruct, PartnerActiveSkillData data)
        {
            foreach (var prop in activeStruct.Value)
            {
                switch (prop.Name.ToString())
                {
                    case "ActiveSkill_MainValueByRank":
                        WriteFloatArray(prop, data.MainValueByRank, asset);
                        break;
                    case "ActiveSkill_OverWriteCoolTimeByRank":
                        WriteFloatArray(prop, data.CoolTimeByRank, asset);
                        break;
                    case "ActiveSkill_OverWriteEffectTimeByRank":
                        WriteFloatArray(prop, data.EffectTimeByRank, asset);
                        break;
                    case "SkillName":
                        // Database 分叉后需把 SkillName 指到新行
                        if (!string.IsNullOrWhiteSpace(data.SkillName))
                            KlctManageHelp.UpdatePropertyValue(prop, data.SkillName, asset);
                        break;
                    case "WazaID":
                        KlctManageHelp.UpdatePropertyValue(prop, data.WazaID, asset);
                        break;
                    case "RidingActiveSkillNotWeaponCondition":
                        KlctManageHelp.UpdatePropertyValue(prop, data.RidingNotWeaponCondition, asset);
                        break;
                    case "ActiveSkill_MainValue_Overview_EditorOnly":
                        if (!string.IsNullOrWhiteSpace(data.OverviewLabel))
                            KlctManageHelp.UpdatePropertyValue(prop, data.OverviewLabel, asset);
                        break;
                    case "bIdlelCostDecreaseEveryFrame":
                        prop.RawValue = data.IdleCostDecreaseEveryFrame;
                        break;
                    case "bIsExecSkillContinuation":
                        prop.RawValue = data.IsExecSkillContinuation;
                        break;
                    case "bIsOneShotRideAction":
                        prop.RawValue = data.IsOneShotRideAction;
                        break;
                    case "IsRidingActiveSkillNotWeapon":
                        prop.RawValue = data.IsRidingActiveSkillNotWeapon;
                        break;
                    case "bIsToggleRidingActiveSkillNotWeapon":
                        prop.RawValue = data.IsToggleRidingActiveSkillNotWeapon;
                        break;
                }
            }
        }

        /// <summary>
        /// 写回 float 数组；允许长度变化（空 ↔ 5）。
        /// 扩容时优先克隆已有元素，否则新建 FloatPropertyData。
        /// </summary>
        private static void WriteFloatArray(PropertyData prop, List<float> values, UAsset asset)
        {
            if (prop is not ArrayPropertyData arr || values == null) return;
            var existing = arr.Value ?? Array.Empty<PropertyData>();
            PropertyData template = existing.FirstOrDefault(e => e != null);
            var list = new List<PropertyData>(values.Count);
            for (int i = 0; i < values.Count; i++)
            {
                FloatPropertyData fp;
                if (i < existing.Length && existing[i] is FloatPropertyData existingFp)
                {
                    fp = existingFp;
                    fp.Value = values[i];
                }
                else if (template is FloatPropertyData tpl)
                {
                    fp = (FloatPropertyData)KlctManageHelp.CloneProperty(tpl, asset);
                    fp.Value = values[i];
                }
                else
                {
                    fp = new FloatPropertyData(arr.Name) { Value = values[i] };
                }
                list.Add(fp);
            }
            arr.Value = list.ToArray();
        }

        internal static PartnerDatabaseRowData ClonePartnerDatabaseRowData(PartnerDatabaseRowData src)
        {
            if (src == null) return null;
            return new PartnerDatabaseRowData
            {
                RowName = src.RowName,
                DevName = src.DevName,
                EffectTime = src.EffectTime,
                CoolDownTime = src.CoolDownTime,
                ExecCost = src.ExecCost,
                IdleCost = src.IdleCost,
                CanThrowPal = src.CanThrowPal,
                CanChangeWeapon = src.CanChangeWeapon,
                IsToggleKey = src.IsToggleKey,
                TriggerType = src.TriggerType
            };
        }

        internal static PartnerDatabaseRowData ReadPartnerDatabaseRow(StructPropertyData row)
        {
            if (row?.Value == null) return null;
            var data = new PartnerDatabaseRowData { RowName = row.Name.ToString() };
            foreach (var prop in row.Value)
            {
                switch (prop.Name.ToString())
                {
                    case "DevName":
                        data.DevName = prop.RawValue?.ToString() ?? string.Empty;
                        break;
                    case "EffectTime":
                        if (TryReadFloatProp(prop, out float eft)) data.EffectTime = PartnerFloatText.Format(eft);
                        break;
                    case "CoolDownTime":
                        if (TryReadFloatProp(prop, out float cdt)) data.CoolDownTime = PartnerFloatText.Format(cdt);
                        break;
                    case "ExecCost":
                        if (TryReadFloatProp(prop, out float ex)) data.ExecCost = PartnerFloatText.Format(ex);
                        break;
                    case "IdleCost":
                        if (TryReadFloatProp(prop, out float idc)) data.IdleCost = PartnerFloatText.Format(idc);
                        break;
                    case "CanThrowPal":
                        data.CanThrowPal = prop.RawValue?.ToString() == "True";
                        break;
                    case "CanChangeWeapon":
                        data.CanChangeWeapon = prop.RawValue?.ToString() == "True";
                        break;
                    case "IsToggleKey":
                        data.IsToggleKey = prop.RawValue?.ToString() == "True";
                        break;
                    case "TriggerType":
                        data.TriggerType = PropertyValues.NormalizeEnumToken(prop.RawValue?.ToString() ?? "None");
                        break;
                }
            }
            return data;
        }

        internal static void WritePartnerDatabaseRow(UAsset asset, StructPropertyData row, PartnerDatabaseRowData data)
        {
            if (row?.Value == null || data == null) return;
            foreach (var prop in row.Value)
            {
                switch (prop.Name.ToString())
                {
                    case "EffectTime":
                        KlctManageHelp.UpdatePropertyValue(prop, data.ParseEffectTime(), asset);
                        break;
                    case "CoolDownTime":
                        KlctManageHelp.UpdatePropertyValue(prop, data.ParseCoolDownTime(), asset);
                        break;
                    case "ExecCost":
                        KlctManageHelp.UpdatePropertyValue(prop, data.ParseExecCost(), asset);
                        break;
                    case "IdleCost":
                        KlctManageHelp.UpdatePropertyValue(prop, data.ParseIdleCost(), asset);
                        break;
                    case "CanThrowPal":
                        prop.RawValue = data.CanThrowPal;
                        break;
                    case "CanChangeWeapon":
                        prop.RawValue = data.CanChangeWeapon;
                        break;
                    case "IsToggleKey":
                        prop.RawValue = data.IsToggleKey;
                        break;
                    case "TriggerType":
                        KlctManageHelp.UpdatePropertyValue(prop, data.TriggerType, asset);
                        break;
                }
            }
        }

        /// <summary>若 prop 的 Key（或裸值）等于 oldKey，则写为 newKey。</summary>
        internal static bool TryWriteDataTableRowKey(
            PropertyData prop, string oldKey, string newKey, UAsset asset)
        {
            if (prop == null) return false;
            if (prop is StructPropertyData snStruct && snStruct.Value != null)
            {
                var keyProp = snStruct.Value.FirstOrDefault(p => p.Name.ToString() == "Key");
                if (keyProp == null) return false;
                string cur = keyProp.RawValue?.ToString() ?? string.Empty;
                if (!string.Equals(cur, oldKey, StringComparison.OrdinalIgnoreCase))
                    return false;
                KlctManageHelp.UpdatePropertyValue(keyProp, newKey, asset);
                return true;
            }

            string raw = prop.RawValue?.ToString() ?? string.Empty;
            if (!string.Equals(raw, oldKey, StringComparison.OrdinalIgnoreCase))
                return false;
            KlctManageHelp.UpdatePropertyValue(prop, newKey, asset);
            return true;
        }
    }
}

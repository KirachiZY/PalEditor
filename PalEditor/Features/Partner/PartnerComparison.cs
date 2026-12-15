using System.Globalization;

namespace PalEditor
{
    /// <summary>
    /// 比较多个编辑副本的实际数值。忽略枚举前缀及等价数字的显示差异，避免不必要的行分叉。
    /// </summary>
    internal static class PartnerComparison
    {
        internal static List<List<PartnerSkillGroup>> ClusterPartnerDatabaseCopies(
            List<PartnerSkillGroup> members)
        {
            var clusters = new List<List<PartnerSkillGroup>>();
            foreach (var g in members)
            {
                if (g?.DatabaseRow == null) continue;
                var hit = clusters.FirstOrDefault(cl =>
                    PartnerDatabaseFieldsEqual(cl[0].DatabaseRow, g.DatabaseRow));
                if (hit != null) hit.Add(g);
                else clusters.Add(new List<PartnerSkillGroup> { g });
            }
            return clusters;
        }

        internal static bool PartnerDatabaseFieldsEqual(PartnerDatabaseRowData a, PartnerDatabaseRowData b)
        {
            if (a == null || b == null) return ReferenceEquals(a, b);
            return SamePassiveNumber(a.EffectTime, b.EffectTime)
                && SamePassiveNumber(a.CoolDownTime, b.CoolDownTime)
                && SamePassiveNumber(a.ExecCost, b.ExecCost)
                && SamePassiveNumber(a.IdleCost, b.IdleCost)
                && a.CanThrowPal == b.CanThrowPal
                && a.CanChangeWeapon == b.CanChangeWeapon
                && a.IsToggleKey == b.IsToggleKey
                && SamePassiveEnum(a.TriggerType, b.TriggerType);
        }

        internal static void CopyPartnerDatabaseFields(PartnerDatabaseRowData source, PartnerDatabaseRowData target)
        {
            if (source == null || target == null || ReferenceEquals(source, target)) return;
            target.DevName = source.DevName;
            target.EffectTime = source.EffectTime;
            target.CoolDownTime = source.CoolDownTime;
            target.ExecCost = source.ExecCost;
            target.IdleCost = source.IdleCost;
            target.CanThrowPal = source.CanThrowPal;
            target.CanChangeWeapon = source.CanChangeWeapon;
            target.IsToggleKey = source.IsToggleKey;
            target.TriggerType = source.TriggerType;
        }

        /// <summary>按可编辑字段把同名主表行的各帕鲁副本分成若干簇。</summary>
        internal static List<List<PassiveItem>> ClusterPartnerPassiveCopies(List<PassiveItem> copies)
        {
            var clusters = new List<List<PassiveItem>>();
            foreach (var c in copies)
            {
                if (c == null) continue;
                var hit = clusters.FirstOrDefault(cl => PartnerEditableFieldsEqual(cl[0], c));
                if (hit != null) hit.Add(c);
                else clusters.Add(new List<PassiveItem> { c });
            }
            return clusters;
        }

        /// <summary>比较伙伴被动可编辑字段（效果/目标/时机等），数值按 invariant 浮点容差。</summary>
        internal static bool PartnerEditableFieldsEqual(PassiveItem a, PassiveItem b)
        {
            if (a == null || b == null) return ReferenceEquals(a, b);
            return SamePassiveNumber(a.EffectValue1, b.EffectValue1)
                && SamePassiveNumber(a.EffectValue2, b.EffectValue2)
                && SamePassiveNumber(a.EffectValue3, b.EffectValue3)
                && SamePassiveNumber(a.EffectValue4, b.EffectValue4)
                && SamePassiveEnum(a.EffectType1, b.EffectType1)
                && SamePassiveEnum(a.EffectType2, b.EffectType2)
                && SamePassiveEnum(a.EffectType3, b.EffectType3)
                && SamePassiveEnum(a.EffectType4, b.EffectType4)
                && SamePassiveEnum(a.TargetType1, b.TargetType1)
                && SamePassiveEnum(a.TargetType2, b.TargetType2)
                && SamePassiveEnum(a.TargetType3, b.TargetType3)
                && SamePassiveEnum(a.TargetType4, b.TargetType4)
                && SamePassiveEnum(a.TargetElementType, b.TargetElementType)
                && SamePassiveNumber(a.Rank, b.Rank)
                && SamePassiveNumber(a.LotteryWeight, b.LotteryWeight)
                && a.InvokeActiveOtomo == b.InvokeActiveOtomo
                && a.InvokeWorker == b.InvokeWorker
                && a.InvokeRiding == b.InvokeRiding
                && a.InvokeReserve == b.InvokeReserve
                && a.InvokeInOtomo == b.InvokeInOtomo
                && a.InvokeAlways == b.InvokeAlways
                && a.InvokeInBaseCamp == b.InvokeInBaseCamp
                && a.AddPal == b.AddPal
                && a.AddRarePal == b.AddRarePal
                && a.AddWorldTreePal == b.AddWorldTreePal
                && a.AddMutationPal == b.AddMutationPal
                && a.AddShotWeapon == b.AddShotWeapon
                && a.AddMeleeWeapon == b.AddMeleeWeapon
                && a.AddArmor == b.AddArmor
                && a.AddAccessory == b.AddAccessory;
        }

        private static bool SamePassiveEnum(string a, string b)
            => string.Equals(PropertyValues.NormalizeEnumToken(a ?? ""), PropertyValues.NormalizeEnumToken(b ?? ""), StringComparison.OrdinalIgnoreCase);

        private static bool SamePassiveNumber(string a, string b)
        {
            if (string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase))
                return true;
            if (TryParsePassiveDouble(a, out double da) && TryParsePassiveDouble(b, out double db))
                return Math.Abs(da - db) < 1e-4;
            return false;
        }

        private static bool TryParsePassiveDouble(string s, out double value)
        {
            if (double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return true;
            return double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out value);
        }

        /// <summary>把伙伴被动可编辑字段从源副本同步到目标（保留 PalFName / PartnerLevel / Group）。</summary>
        internal static void CopyPartnerEditableFields(PassiveItem source, PassiveItem target)
        {
            if (source == null || target == null) return;
            target.Rank = source.Rank;
            target.LotteryWeight = source.LotteryWeight;
            target.TargetElementType = source.TargetElementType;
            target.EffectType1 = source.EffectType1;
            target.EffectValue1 = source.EffectValue1;
            target.TargetType1 = source.TargetType1;
            target.EffectType2 = source.EffectType2;
            target.EffectValue2 = source.EffectValue2;
            target.TargetType2 = source.TargetType2;
            target.EffectType3 = source.EffectType3;
            target.EffectValue3 = source.EffectValue3;
            target.TargetType3 = source.TargetType3;
            target.EffectType4 = source.EffectType4;
            target.EffectValue4 = source.EffectValue4;
            target.TargetType4 = source.TargetType4;
            target.InvokeActiveOtomo = source.InvokeActiveOtomo;
            target.InvokeWorker = source.InvokeWorker;
            target.InvokeRiding = source.InvokeRiding;
            target.InvokeReserve = source.InvokeReserve;
            target.InvokeInOtomo = source.InvokeInOtomo;
            target.InvokeAlways = source.InvokeAlways;
            target.InvokeInBaseCamp = source.InvokeInBaseCamp;
            target.AddPal = source.AddPal;
            target.AddRarePal = source.AddRarePal;
            target.AddWorldTreePal = source.AddWorldTreePal;
            target.AddMutationPal = source.AddMutationPal;
            target.AddShotWeapon = source.AddShotWeapon;
            target.AddMeleeWeapon = source.AddMeleeWeapon;
            target.AddArmor = source.AddArmor;
            target.AddAccessory = source.AddAccessory;
        }
    }
}

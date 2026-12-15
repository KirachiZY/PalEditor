using UAssetAPI.ExportTypes;

namespace PalEditor
{
    /// <summary>
    /// 传播同一技能族内的修改，保持不同等级及共用行的引用一致。
    /// </summary>
    public partial class MainViewModel
    {
        private bool _suppressPartnerFamilyPropagate;

        private static bool IsPartnerEffectValueField(string propName)
        {
            switch (propName)
            {
                case nameof(PassiveItem.EffectValue1):
                case nameof(PassiveItem.EffectValue2):
                case nameof(PassiveItem.EffectValue3):
                case nameof(PassiveItem.EffectValue4):
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>同一主表行在多等级复用时，效果值必须一致（否则保存会误分叉）。</summary>
        private void PropagatePartnerSharedRowEffectValues(PassiveItem source)
        {
            if (_suppressPartnerFamilyPropagate || source == null) return;
            if (string.IsNullOrEmpty(source.RowName) || string.IsNullOrEmpty(source.PalFName)) return;

            _suppressPartnerFamilyPropagate = true;
            try
            {
                foreach (var other in PartnerItems)
                {
                    if (other == null || ReferenceEquals(other, source)) continue;
                    if (!string.Equals(other.PalFName, source.PalFName, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (!string.Equals(other.RowName, source.RowName, StringComparison.OrdinalIgnoreCase))
                        continue;
                    other.EffectValue1 = source.EffectValue1;
                    other.EffectValue2 = source.EffectValue2;
                    other.EffectValue3 = source.EffectValue3;
                    other.EffectValue4 = source.EffectValue4;
                }
            }
            finally
            {
                _suppressPartnerFamilyPropagate = false;
            }
        }

        private static bool IsPartnerFamilySharedField(string propName)
        {
            switch (propName)
            {
                case nameof(PassiveItem.EffectType1):
                case nameof(PassiveItem.EffectType2):
                case nameof(PassiveItem.EffectType3):
                case nameof(PassiveItem.EffectType4):
                case nameof(PassiveItem.TargetType1):
                case nameof(PassiveItem.TargetType2):
                case nameof(PassiveItem.TargetType3):
                case nameof(PassiveItem.TargetType4):
                case nameof(PassiveItem.TargetElementType):
                case nameof(PassiveItem.InvokeActiveOtomo):
                case nameof(PassiveItem.InvokeWorker):
                case nameof(PassiveItem.InvokeRiding):
                case nameof(PassiveItem.InvokeReserve):
                case nameof(PassiveItem.InvokeInOtomo):
                case nameof(PassiveItem.InvokeAlways):
                case nameof(PassiveItem.InvokeInBaseCamp):
                case nameof(PassiveItem.AddPal):
                case nameof(PassiveItem.AddRarePal):
                case nameof(PassiveItem.AddWorldTreePal):
                case nameof(PassiveItem.AddMutationPal):
                case nameof(PassiveItem.AddShotWeapon):
                case nameof(PassiveItem.AddMeleeWeapon):
                case nameof(PassiveItem.AddArmor):
                case nameof(PassiveItem.AddAccessory):
                    return true;
                default:
                    return false;
            }
        }

        private PartnerSkillEntry FindPartnerSlotForItem(PassiveItem item)
        {
            if (item == null || PartnerPassiveList == null) return null;
            foreach (var pal in PartnerPassiveList)
            {
                if (!string.Equals(pal.PalFName, item.PalFName, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (pal.Passives == null) continue;
                foreach (var slot in pal.Passives)
                {
                    if (slot.Levels != null && slot.Levels.Contains(item))
                        return slot;
                }
            }
            return null;
        }

        /// <summary>把效果类型/目标/时机等从当前等级同步到同族其它等级（效果值不碰）。</summary>
        private void PropagatePartnerFamilySharedFields(PassiveItem source)
        {
            if (_suppressPartnerFamilyPropagate || source == null) return;
            var slot = FindPartnerSlotForItem(source);
            if (slot?.Levels == null || slot.Levels.Count <= 1) return;

            _suppressPartnerFamilyPropagate = true;
            try
            {
                foreach (var level in slot.Levels)
                {
                    if (ReferenceEquals(level, source)) continue;
                    level.EffectType1 = source.EffectType1;
                    level.EffectType2 = source.EffectType2;
                    level.EffectType3 = source.EffectType3;
                    level.EffectType4 = source.EffectType4;
                    level.TargetType1 = source.TargetType1;
                    level.TargetType2 = source.TargetType2;
                    level.TargetType3 = source.TargetType3;
                    level.TargetType4 = source.TargetType4;
                    level.TargetElementType = source.TargetElementType;
                    level.InvokeActiveOtomo = source.InvokeActiveOtomo;
                    level.InvokeWorker = source.InvokeWorker;
                    level.InvokeRiding = source.InvokeRiding;
                    level.InvokeReserve = source.InvokeReserve;
                    level.InvokeInOtomo = source.InvokeInOtomo;
                    level.InvokeAlways = source.InvokeAlways;
                    level.InvokeInBaseCamp = source.InvokeInBaseCamp;
                    level.AddPal = source.AddPal;
                    level.AddRarePal = source.AddRarePal;
                    level.AddWorldTreePal = source.AddWorldTreePal;
                    level.AddMutationPal = source.AddMutationPal;
                    level.AddShotWeapon = source.AddShotWeapon;
                    level.AddMeleeWeapon = source.AddMeleeWeapon;
                    level.AddArmor = source.AddArmor;
                    level.AddAccessory = source.AddAccessory;
                }
            }
            finally
            {
                _suppressPartnerFamilyPropagate = false;
            }
        }

        /// <summary>
        /// 效果类型变更时，若原版存在对应主表行（GiveAIce_Ride→GiveAFire_Ride、
        /// AdditionalEffect_Freeze_Ride_N→Burn_Ride_N），则改 Parameter 绑定并换 RowName。
        /// 仅改 EffectType 不换绑时，游戏仍可能按行名表现旧效果。
        /// </summary>
        private void TryRetargetPartnerFamilyRowsByEffectType(PassiveItem source)
        {
            if (_suppressPartnerFamilyPropagate || source == null) return;
            var slot = FindPartnerSlotForItem(source);
            if (slot?.Levels == null || slot.Levels.Count == 0) return;

            string effect = PropertyValues.NormalizeEnumToken(source.EffectType1 ?? "");
            bool any = false;
            _suppressPartnerFamilyPropagate = true;
            try
            {
                foreach (var level in slot.Levels.ToList())
                {
                    string suggested = SuggestPartnerRowNameForEffectType(
                        level.RowName, effect, level.PartnerLevel);
                    if (string.IsNullOrEmpty(suggested)
                        || string.Equals(suggested, level.RowName, StringComparison.OrdinalIgnoreCase))
                        continue;
                    if (!MainPassiveRowExists(suggested))
                    {
                        // 分叉名 GiveAFire_Ride_IceHorse 可能尚不存在 → 回退原版 GiveAFire_Ride
                        string vanilla = SuggestVanillaGiveAOrAdditionalRow(level.RowName, effect, level.PartnerLevel);
                        if (string.IsNullOrEmpty(vanilla)
                            || string.Equals(vanilla, level.RowName, StringComparison.OrdinalIgnoreCase)
                            || !MainPassiveRowExists(vanilla))
                            continue;
                        suggested = vanilla;
                    }

                    string oldName = level.RowName;
                    if (RetargetPartnerParameterSkillKey(
                            level.PalFName, oldName, suggested, level.IsPartnerTextReference))
                    {
                        any = true;
                    }
                    else if (!string.Equals(oldName, suggested, StringComparison.OrdinalIgnoreCase))
                    {
                        // 同名行已在 Parameter 多等级复用时 Retarget 可能只改一处；仍更新内存 RowName
                        any = true;
                    }
                    level.RowName = suggested;
                    level.EffectType1 = source.EffectType1;
                    RefreshPartnerFamilyKeyAfterRename(level);
                }

                if (any)
                {
                    string famKey = BuildPartnerFamilyKey(slot.Levels[0].RowName, source.PalFName);
                    slot.FamilyKey = famKey;
                    slot.FamilyLabel = ResolveFamilyLabel(famKey, source.PalFName, source.EffectType1);
                    MarkDirty(DirtyTables.PartnerParameter | DirtyTables.PassiveMain);
                    OnPropertyChanged(nameof(SelectedPartnerPassiveSlot));
                }
            }
            finally
            {
                _suppressPartnerFamilyPropagate = false;
            }
        }

        private bool MainPassiveRowExists(string rowName)
        {
            if (string.IsNullOrEmpty(rowName) || _mainAsset?.Exports == null) return false;
            foreach (var export in _mainAsset.Exports)
            {
                if (export is not DataTableExport dt || dt.Table?.Data == null) continue;
                if (dt.Table.Data.Any(r =>
                        string.Equals(r.Name.ToString(), rowName, StringComparison.OrdinalIgnoreCase)))
                    return true;
            }
            return false;
        }

        /// <summary>按效果类型推断原版对应主表行名；无法推断则返回 null（原地改类型）。</summary>
        private static string SuggestPartnerRowNameForEffectType(
            string currentRowName, string effectTypeShort, int partnerLevel)
        {
            if (string.IsNullOrEmpty(currentRowName) || string.IsNullOrEmpty(effectTypeShort))
                return null;

            // GiveAIce_Ride / GiveAIce_Ride_IceHorse / GiveADark_Self / GiveAIce
            if (currentRowName.StartsWith("GiveA", StringComparison.OrdinalIgnoreCase))
            {
                string elem = MapElementEffectToGiveAToken(effectTypeShort);
                if (elem == null) return null;

                // 保留 GiveA{旧元素} 之后的后缀（_Ride、_Ride_IceHorse、_Self…），避免分叉行被剥成原版名
                string rest = ExtractGiveANameSuffix(currentRowName);
                if (rest != null)
                    return "GiveA" + elem + rest;

                if (currentRowName.IndexOf("_Self", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "GiveA" + elem + "_Self";
                if (currentRowName.IndexOf("_Ride", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "GiveA" + elem + "_Ride";
                return "GiveA" + elem;
            }

            if (!currentRowName.StartsWith("AdditionalEffect_", StringComparison.OrdinalIgnoreCase)
                || !effectTypeShort.StartsWith("AdditionalEffect_", StringComparison.OrdinalIgnoreCase))
                return null;

            string status = effectTypeShort.Substring("AdditionalEffect_".Length);

            // AdditionalEffect_Burn_PartnerSkill_KabukiMan_1（主动技能附带的被动异常）
            const string partnerSkillMark = "_PartnerSkill_";
            int psIdx = currentRowName.IndexOf(partnerSkillMark, StringComparison.OrdinalIgnoreCase);
            if (psIdx > 0)
            {
                // 保留 PartnerSkill_… 及等级后缀
                string tail = currentRowName.Substring(psIdx + 1); // PartnerSkill_KabukiMan_1
                return "AdditionalEffect_" + status + "_" + tail;
            }

            // AdditionalEffect_Freeze_Ride_3 / AdditionalEffect_Freeze_Ride_IceHorse_3
            int rideIdx = currentRowName.IndexOf("_Ride", StringComparison.OrdinalIgnoreCase);
            if (rideIdx > 0)
            {
                string suffix = currentRowName.Substring(rideIdx); // _Ride_N 或 _Ride_Pal_N
                return "AdditionalEffect_" + status + suffix;
            }

            // AdditionalEffect_Freeze_1
            int last = currentRowName.LastIndexOf('_');
            if (last > 0 && int.TryParse(currentRowName.Substring(last + 1), out int lv))
                return "AdditionalEffect_" + status + "_" + lv;
            if (partnerLevel > 0)
                return "AdditionalEffect_" + status + "_" + partnerLevel;

            return null;
        }

        /// <summary>原版无分叉后缀的 GiveA / AdditionalEffect 行名（供目标行尚不存在时回退）。</summary>
        private static string SuggestVanillaGiveAOrAdditionalRow(
            string currentRowName, string effectTypeShort, int partnerLevel)
        {
            if (string.IsNullOrEmpty(currentRowName) || string.IsNullOrEmpty(effectTypeShort))
                return null;

            if (currentRowName.StartsWith("GiveA", StringComparison.OrdinalIgnoreCase))
            {
                string elem = MapElementEffectToGiveAToken(effectTypeShort);
                if (elem == null) return null;
                if (currentRowName.IndexOf("_Self", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "GiveA" + elem + "_Self";
                if (currentRowName.IndexOf("_Ride", StringComparison.OrdinalIgnoreCase) >= 0)
                    return "GiveA" + elem + "_Ride";
                return "GiveA" + elem;
            }

            if (!currentRowName.StartsWith("AdditionalEffect_", StringComparison.OrdinalIgnoreCase)
                || !effectTypeShort.StartsWith("AdditionalEffect_", StringComparison.OrdinalIgnoreCase))
                return null;

            string status = effectTypeShort.Substring("AdditionalEffect_".Length);
            int rideIdx = currentRowName.IndexOf("_Ride", StringComparison.OrdinalIgnoreCase);
            if (rideIdx > 0)
            {
                // 只保留 _Ride 或 _Ride_等级
                var afterRide = currentRowName.Substring(rideIdx); // _Ride_IceHorse_3
                var parts = afterRide.Split('_');
                // "", "Ride", ...
                if (parts.Length >= 2 && int.TryParse(parts[^1], out int lv))
                    return "AdditionalEffect_" + status + "_Ride_" + lv;
                return "AdditionalEffect_" + status + "_Ride";
            }

            int last = currentRowName.LastIndexOf('_');
            if (last > 0 && int.TryParse(currentRowName.Substring(last + 1), out int level))
                return "AdditionalEffect_" + status + "_" + level;
            if (partnerLevel > 0)
                return "AdditionalEffect_" + status + "_" + partnerLevel;
            return null;
        }

        /// <summary>GiveAIce_Ride_IceHorse → _Ride_IceHorse；无法识别元素时返回 null。</summary>
        private static string ExtractGiveANameSuffix(string rowName)
        {
            if (string.IsNullOrEmpty(rowName) || !rowName.StartsWith("GiveA", StringComparison.OrdinalIgnoreCase))
                return null;
            // 长名优先，避免 Fire 误匹配 Electricity 等
            string[] elements =
            {
                "Electricity", "Dragon", "Normal", "Water", "Leaf",
                "Fire", "Ice", "Earth", "Dark"
            };
            foreach (var el in elements.OrderByDescending(e => e.Length))
            {
                string prefix = "GiveA" + el;
                if (rowName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    return rowName.Substring(prefix.Length);
            }
            return null;
        }

        private static string MapElementEffectToGiveAToken(string effectTypeShort)
        {
            switch (PropertyValues.NormalizeEnumToken(effectTypeShort))
            {
                case "ElementFire": return "Fire";
                case "ElementWater": return "Water";
                case "ElementLeaf": return "Leaf";
                case "ElementElectricity": return "Electricity";
                case "ElementIce": return "Ice";
                case "ElementEarth": return "Earth";
                case "ElementDark": return "Dark";
                case "ElementDragon": return "Dragon";
                default: return null;
            }
        }
    }
}

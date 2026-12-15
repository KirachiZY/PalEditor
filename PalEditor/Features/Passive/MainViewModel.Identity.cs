using System.Windows.Threading;
using System.Windows;
using UAssetAPI.ExportTypes;

namespace PalEditor
{
    /// <summary>
    /// 分配自定义词条的行名和本地化键。保存前修复重复键，避免不同词条覆盖同一段文本。
    /// </summary>
    public partial class MainViewModel
    {
        /// <summary>新建词条序号，与时间戳一起保证连点也不撞车。</summary>
        private static int _tempPassiveSeq;

        /// <summary>
        /// 自定义词条主表 RowName 最大长度（旧版 temp_+yyMMddHHmmss = 17）。
        /// 描述/名称表键可再拼 PASSIVE_ 前缀（文本表较小，允许）。
        /// </summary>
        private const int MaxCustomPassiveIdLength = 18;

        private const string PassiveTextKeyPrefix = "PASSIVE_";

        private static readonly int MaxCustomPassiveTextKeyLength =
            PassiveTextKeyPrefix.Length + MaxCustomPassiveIdLength;

        private static bool IsCustomTempPassiveRow(string rowName) =>
            !string.IsNullOrEmpty(rowName)
            && rowName.StartsWith("temp_", StringComparison.OrdinalIgnoreCase);

        /// <summary>自定义词条的名称/描述表键：PASSIVE_&lt;RowName&gt;。</summary>
        private static string MakeCustomPassiveTextKey(string rowName) =>
            string.IsNullOrEmpty(rowName) ? string.Empty : PassiveTextKeyPrefix + rowName;

        /// <summary>
        /// 收集已占用的主表行名、Override 文本键（含名称/描述表已有行），用于防撞。
        /// </summary>
        private HashSet<string> CollectUsedPassiveIdentityKeys()
        {
            var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void Add(string s)
            {
                if (!string.IsNullOrEmpty(s) && !string.Equals(s, "None", StringComparison.OrdinalIgnoreCase))
                    taken.Add(s);
            }

            foreach (var item in Items)
            {
                if (item == null) continue;
                Add(item.RowName);
                Add(item.OverrideNameTextID);
                Add(item.OverrideDescMsgID);
                if (!string.IsNullOrEmpty(item.RowName))
                    Add(MakeCustomPassiveTextKey(item.RowName));
            }

            if (_mainAsset?.Exports != null)
            {
                foreach (var export in _mainAsset.Exports)
                {
                    if (export is not DataTableExport dt || dt.Table?.Data == null) continue;
                    foreach (var row in dt.Table.Data)
                        Add(row.Name.ToString());
                }
            }

            if (_descTextList != null)
            {
                foreach (var t in _descTextList)
                    Add(t?.__rowName);
            }

            if (_nameTextList != null)
            {
                foreach (var t in _nameTextList)
                    Add(t?.__rowName);
            }

            if (_priceTable != null)
            {
                foreach (var p in _priceTable)
                    Add(p?.PassiveSkill);
            }

            return taken;
        }

        /// <summary>
        /// 分配唯一自定义词条行名，长度 ≤ <see cref="MaxCustomPassiveIdLength"/>。
        /// 旧版只用到秒会撞车；RowName 过长易触发主表 uasset 问题。文本键另拼 PASSIVE_。
        /// </summary>
        private string AllocateUniqueTempPassiveRowName(HashSet<string> extraTaken = null)
        {
            var taken = CollectUsedPassiveIdentityKeys();
            if (extraTaken != null)
            {
                foreach (var s in extraTaken)
                {
                    if (!string.IsNullOrEmpty(s))
                        taken.Add(s);
                }
            }

            for (int i = 0; i < 256; i++)
            {
                int seq = Interlocked.Increment(ref _tempPassiveSeq);
                string candidate;
                if (i == 0)
                {
                    // 17 位：temp_ + yyMMddHHmmss（与旧版同形）
                    candidate = "temp_" + DateTime.Now.ToString("yyMMddHHmmss");
                }
                else
                {
                    // 18 位：temp_ + MMddHHmmss(10) + 3 hex（同秒连点走这里）
                    string mix = seq.ToString("x") + Guid.NewGuid().ToString("N");
                    candidate = "temp_"
                        + DateTime.Now.ToString("MMddHHmmss")
                        + mix.Substring(0, 3);
                }

                if (candidate.Length > MaxCustomPassiveIdLength)
                    candidate = candidate.Substring(0, MaxCustomPassiveIdLength);

                if (taken.Add(candidate))
                {
                    extraTaken?.Add(candidate);
                    extraTaken?.Add(MakeCustomPassiveTextKey(candidate));
                    return candidate;
                }
            }

            // 最后手段：t + 17 hex = 18
            for (int i = 0; i < 64; i++)
            {
                string candidate = "t" + Guid.NewGuid().ToString("N").Substring(0, 17);
                if (taken.Add(candidate))
                {
                    extraTaken?.Add(candidate);
                    extraTaken?.Add(MakeCustomPassiveTextKey(candidate));
                    return candidate;
                }
            }

            string last = ("t" + Guid.NewGuid().ToString("N")).Substring(0, MaxCustomPassiveIdLength);
            extraTaken?.Add(last);
            extraTaken?.Add(MakeCustomPassiveTextKey(last));
            return last;
        }

        /// <summary>
        /// 分配唯一文本键（PASSIVE_&lt;短 RowName&gt;）。preferred 不可用时改发新短行再拼前缀。
        /// </summary>
        private string AllocateUniquePassiveTextKey(string preferred, HashSet<string> taken)
        {
            if (!string.IsNullOrEmpty(preferred)
                && preferred.Length <= MaxCustomPassiveTextKeyLength
                && taken.Add(preferred))
                return preferred;

            if (!string.IsNullOrEmpty(preferred)
                && preferred.Length <= MaxCustomPassiveTextKeyLength - 2)
            {
                for (int n = 2; n < 100; n++)
                {
                    string suffix = "_" + n;
                    if (preferred.Length + suffix.Length > MaxCustomPassiveTextKeyLength)
                        break;
                    string unique = preferred + suffix;
                    if (taken.Add(unique))
                        return unique;
                }
            }

            // 新短 RowName + PASSIVE_（传入 taken 避免同秒撞上 blocked）
            string row = AllocateUniqueTempPassiveRowName(taken);
            string key = MakeCustomPassiveTextKey(row);
            taken.Add(key);
            return key;
        }

        /// <summary>
        /// 保存前：若多条词条共用同一描述/名称键，或内存里出现重复 RowName，
        /// 给冲突项重分配独立键，避免互相覆盖导致「另一条像消失了」。
        /// 同时把超长自定义 RowName 压到 ≤18，并规范 Override 为 PASSIVE_&lt;RowName&gt;。
        /// </summary>
        private void RepairDuplicatePassiveIdentityKeys()
        {
            var taken = CollectUsedPassiveIdentityKeys();
            bool any = false;

            // 0) 超长自定义 RowName → 缩短；Override 规范为 PASSIVE_<RowName>
            foreach (var item in Items.Where(i => i != null).ToList())
            {
                bool custom = IsCustomTempPassiveRow(item.RowName);
                if (custom && item.RowName.Length > MaxCustomPassiveIdLength)
                {
                    string newRow = AllocateUniqueTempPassiveRowName(taken);
                    string textKey = MakeCustomPassiveTextKey(newRow);
                    item.RowName = newRow;
                    item.OverrideNameTextID = textKey;
                    item.OverrideDescMsgID = textKey;
                    taken.Add(newRow);
                    taken.Add(textKey);
                    MarkDirty(DirtyTables.PassiveMain | DirtyTables.PassiveDesc | DirtyTables.NameText | DirtyTables.PassivePrice);
                    any = true;
                    continue;
                }

                if (!custom) continue;

                string textKeyExpected = MakeCustomPassiveTextKey(item.RowName);
                bool keyFixed = false;
                if (!IsUsablePassiveTextKey(item.OverrideDescMsgID)
                    || item.OverrideDescMsgID.Length > MaxCustomPassiveTextKeyLength
                    || string.Equals(item.OverrideDescMsgID, item.RowName, StringComparison.OrdinalIgnoreCase)
                    || IsMistakenDisplayNameAsTextKey(item.OverrideDescMsgID, item.DescriptionText))
                {
                    item.OverrideDescMsgID = textKeyExpected;
                    keyFixed = true;
                }
                if (!IsUsablePassiveTextKey(item.OverrideNameTextID)
                    || item.OverrideNameTextID.Length > MaxCustomPassiveTextKeyLength
                    || string.Equals(item.OverrideNameTextID, item.RowName, StringComparison.OrdinalIgnoreCase)
                    || IsMistakenDisplayNameAsTextKey(item.OverrideNameTextID, item.NameText))
                {
                    item.OverrideNameTextID = textKeyExpected;
                    keyFixed = true;
                }
                if (keyFixed)
                {
                    taken.Add(textKeyExpected);
                    MarkDirty(DirtyTables.PassiveMain | DirtyTables.PassiveDesc | DirtyTables.NameText);
                    any = true;
                }
            }

            // 1) 重复 RowName：保留第一条，其余换新 temp 行名并同步 Override 键
            foreach (var group in Items
                .Where(i => i != null && !string.IsNullOrEmpty(i.RowName))
                .GroupBy(i => i.RowName, StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .ToList())
            {
                foreach (var item in group.Skip(1).ToList())
                {
                    string newRow = AllocateUniqueTempPassiveRowName(taken);
                    string textKey = MakeCustomPassiveTextKey(newRow);
                    item.RowName = newRow;
                    item.OverrideNameTextID = textKey;
                    item.OverrideDescMsgID = textKey;
                    taken.Add(newRow);
                    taken.Add(textKey);
                    // 价格表：保留项继续占用旧 PassiveSkill；冲突项保存时由 Sync 按新 RowName 新建价目
                    MarkDirty(DirtyTables.PassiveMain | DirtyTables.PassiveDesc | DirtyTables.NameText | DirtyTables.PassivePrice);
                    any = true;
                }
            }

            // 2) 重复 OverrideDescMsgID（非 None）
            if (RepairDuplicateOverrideTextKeys(
                    i => i.OverrideDescMsgID,
                    (i, key) => i.OverrideDescMsgID = key,
                    DirtyTables.PassiveDesc,
                    taken))
                any = true;

            // 3) 重复 OverrideNameTextID（非 None）
            if (RepairDuplicateOverrideTextKeys(
                    i => i.OverrideNameTextID,
                    (i, key) => i.OverrideNameTextID = key,
                    DirtyTables.NameText,
                    taken))
                any = true;

            if (any)
                System.Diagnostics.Debug.WriteLine("[Passive] RepairDuplicatePassiveIdentityKeys: 已拆开撞车/超长键");
        }

        /// <returns>是否发生了重分配</returns>
        private bool RepairDuplicateOverrideTextKeys(
            Func<PassiveItem, string> getKey,
            Action<PassiveItem, string> setKey,
            DirtyTables dirtyFlag,
            HashSet<string> taken)
        {
            bool repaired = false;
            foreach (var group in Items
                .Where(i => i != null && IsUsablePassiveTextKey(getKey(i)))
                .GroupBy(i => getKey(i), StringComparer.OrdinalIgnoreCase)
                .Where(g => g.Count() > 1)
                .ToList())
            {
                bool first = true;
                foreach (var item in group)
                {
                    if (first)
                    {
                        first = false;
                        taken.Add(getKey(item));
                        continue;
                    }

                    // 一律优先 PASSIVE_<RowName>；RowName 超长或空则改发新短行再拼前缀
                    string preferred = null;
                    if (!string.IsNullOrEmpty(item.RowName)
                        && item.RowName.Length <= MaxCustomPassiveIdLength)
                        preferred = MakeCustomPassiveTextKey(item.RowName);

                    var blocked = new HashSet<string>(taken, StringComparer.OrdinalIgnoreCase);
                    foreach (var other in Items)
                    {
                        if (other == null || ReferenceEquals(other, item)) continue;
                        if (IsUsablePassiveTextKey(getKey(other)))
                            blocked.Add(getKey(other));
                        if (IsUsablePassiveTextKey(other.OverrideNameTextID))
                            blocked.Add(other.OverrideNameTextID);
                        if (IsUsablePassiveTextKey(other.OverrideDescMsgID))
                            blocked.Add(other.OverrideDescMsgID);
                    }

                    string unique = AllocateUniquePassiveTextKey(preferred, blocked);
                    foreach (var k in blocked)
                        taken.Add(k);

                    setKey(item, unique);
                    taken.Add(unique);
                    MarkDirty(dirtyFlag | DirtyTables.PassiveMain);
                    repaired = true;
                }
            }

            return repaired;
        }

        private void AddNewItem()
        {
            var baseN = AllocateUniqueTempPassiveRowName();
            // 显示名/描述经 Override* → 文本表 PASSIVE_<RowName>；RowName≤18，可拼前缀；勿写中文
            string nameKey = MakeCustomPassiveTextKey(baseN);
            var newItem = new PassiveItem
            {
                RowName = baseN,
                Rank = "1",
                LotteryWeight = "100",
                OverrideDescMsgID = nameKey,
                TargetElementType = "None",
                EffectType1 = "no",
                EffectValue1 = "0",
                TargetType1 = "ToSelf",
                EffectType2 = "no",
                EffectValue2 = "0",
                TargetType2 = "ToSelf",
                EffectType3 = "no",
                EffectValue3 = "0",
                TargetType3 = "ToSelf",
                EffectType4 = "no",
                EffectValue4 = "0",
                TargetType4 = "None",
                InvokeActiveOtomo = false,
                InvokeWorker = false,
                InvokeRiding = false,
                InvokeReserve = false,
                InvokeInOtomo = false,
                InvokeAlways = true,
                InvokeInBaseCamp = false,
                AddPal = false,
                AddRarePal = false,
                AddWorldTreePal = false,
                AddMutationPal = false,
                AddShotWeapon = false,
                AddMeleeWeapon = false,
                AddArmor = false,
                AddAccessory = false,
                OverrideNameTextID = nameKey,
                OverrideSummaryTextId = "None",
                Category = "SortDisplayable",
                Price = "0",
                InOperatingTable = false,
                NameText = "[新词条]",
                DescriptionText = "[新词条描述]"
            };
            Items.Add(newItem);
            newItem.PropertyChanged -= PassiveItem_OnDirtyChanged;
            newItem.PropertyChanged += PassiveItem_OnDirtyChanged;
            MarkDirty(DirtyTables.PassiveMain | DirtyTables.PassivePrice |
                      DirtyTables.PassiveDesc | DirtyTables.NameText);
            FilterGeneral = true; // 确保新词条可见
            OnPropertyChanged(nameof(FilteredEditItems));
            var newWrapper = new EditListItem { GeneralItem = newItem };
            SelectedEditListItem = newWrapper;
            Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                var listBox = Application.Current.MainWindow.FindName("EditList") as System.Windows.Controls.ListBox;
                listBox?.ScrollIntoView(newWrapper);
            }), System.Windows.Threading.DispatcherPriority.Render);
        }

        /// <summary>名称表查找键：优先 OverrideNameTextID，否则 PASSIVE_&lt;RowName&gt;。</summary>
        private static string GetPassiveNameTextKey(PassiveItem item)
        {
            if (item == null) return string.Empty;
            string ov = item.OverrideNameTextID ?? "";
            if (IsUsablePassiveTextKey(ov) && !IsMistakenDisplayNameAsTextKey(ov, item.NameText))
                return ov;
            return string.IsNullOrEmpty(item.RowName) ? string.Empty : MakeCustomPassiveTextKey(item.RowName);
        }

        private static string GetPassiveDescTextKey(PassiveItem item)
        {
            if (item == null) return string.Empty;
            string ov = item.OverrideDescMsgID ?? "";
            if (IsUsablePassiveTextKey(ov) && !IsMistakenDisplayNameAsTextKey(ov, item.DescriptionText))
                return ov;
            return string.IsNullOrEmpty(item.RowName) ? string.Empty : MakeCustomPassiveTextKey(item.RowName);
        }

        private static bool IsUsablePassiveTextKey(string key)
        {
            if (string.IsNullOrWhiteSpace(key)) return false;
            if (key.Equals("None", StringComparison.OrdinalIgnoreCase)) return false;
            if (key.Equals("null", StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        /// <summary>Override 字段被误写成中文显示名（或「新词条」）时为 true。</summary>
        private static bool IsMistakenDisplayNameAsTextKey(string key, string displayName)
        {
            if (string.IsNullOrWhiteSpace(key)) return false;
            if (key.IndexOf("新词条", StringComparison.Ordinal) >= 0) return true;
            if (!string.IsNullOrEmpty(displayName)
                && string.Equals(key, displayName, StringComparison.Ordinal))
                return true;
            foreach (char c in key)
            {
                if (c >= 0x4E00 && c <= 0x9FFF)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// 规范化要写入主表的 OverrideNameTextID。
        /// 新词条/自定义 temp_：PASSIVE_&lt;RowName&gt;（RowName≤18）；误写中文则纠正；原版 None 保留。
        /// </summary>
        private static string NormalizePassiveOverrideNameId(PassiveItem item, bool isAdd)
        {
            if (item == null || string.IsNullOrEmpty(item.RowName))
                return "None";

            bool isCustom = isAdd || IsCustomTempPassiveRow(item.RowName);
            string expected = MakeCustomPassiveTextKey(item.RowName);
            string cur = item.OverrideNameTextID ?? "None";

            if (IsMistakenDisplayNameAsTextKey(cur, item.NameText))
                return expected;

            if (isCustom)
            {
                if (IsUsablePassiveTextKey(cur)
                    && cur.Length <= MaxCustomPassiveTextKeyLength
                    && !string.Equals(cur, item.RowName, StringComparison.OrdinalIgnoreCase)
                    && !IsMistakenDisplayNameAsTextKey(cur, item.NameText))
                    return cur;
                return expected;
            }

            if (!IsUsablePassiveTextKey(cur))
                return "None";
            return cur;
        }
    }
}

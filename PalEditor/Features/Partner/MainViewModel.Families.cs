using System.Collections.ObjectModel;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI.UnrealTypes;
using UAssetAPI;
using static PalEditor.AssetCatalog;

namespace PalEditor
{
    /// <summary>
    /// 按绑定行、等级与族名组织伙伴被动，处理特殊行名和共享来源。
    /// </summary>
    public partial class MainViewModel
    {
        /// <summary>
        /// 技能族键：去掉纯数字等级、token 末尾数字（up1→up）、PartnerSkill 标记；
        /// 若提供帕鲁 ID，再去掉分叉插入的帕鲁 token（Freeze_Ride_IceHorse_2 → Freeze_Ride），
        /// 否则保存分叉后同族会拆成「仅 Lv1」与「Lv2–5」两个下拉。
        /// </summary>
        private static string BuildPartnerFamilyKey(string skillRowName, string palFName = null)
        {
            if (string.IsNullOrEmpty(skillRowName)) return string.Empty;
            var tokens = skillRowName.Split('_')
                .Select(NormalizeFamilyToken)
                .Where(p => !string.IsNullOrEmpty(p)
                    && !p.Equals("PartnerSkill", StringComparison.OrdinalIgnoreCase)
                    && !p.Equals("Partnerskill", StringComparison.OrdinalIgnoreCase))
                .ToList();

            if (!string.IsNullOrWhiteSpace(palFName))
            {
                var strip = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { palFName.Trim() };
                if (palFName.StartsWith("BOSS_", StringComparison.OrdinalIgnoreCase)
                    && palFName.Length > 5)
                    strip.Add(palFName.Substring(5));
                else
                    strip.Add("BOSS_" + palFName.Trim());

                var withoutPal = tokens.Where(t => !strip.Contains(t)).ToList();
                // 仅当去掉帕鲁后仍有语义 token 时才剥离（CatMage_PartnerSkill_N 只剩帕鲁名时保留）
                if (withoutPal.Count > 0)
                    tokens = withoutPal;
            }

            return tokens.Count == 0 ? skillRowName : string.Join("_", tokens);
        }

        /// <summary>去掉纯数字；去掉 token 末尾连续数字（Attack_ACC_up1_WingGolem → up）。</summary>
        private static string NormalizeFamilyToken(string token)
        {
            if (string.IsNullOrEmpty(token)) return string.Empty;
            if (int.TryParse(token, out _)) return string.Empty;
            int i = token.Length;
            while (i > 0 && char.IsDigit(token[i - 1])) i--;
            if (i == 0) return string.Empty;
            return i < token.Length ? token.Substring(0, i) : token;
        }

        /// <summary>
        /// 仅从 SortNotDisplayable 行收集效果/目标类型（被动库）；词条 SortDisplayable 不进入。
        /// 已挂接的 PartnerItems 值作兜底。
        /// </summary>
        private void RebuildPartnerEnumOptions()
        {
            var effectSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var targetSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void CollectFromPartnerRelatedRow(StructPropertyData row)
            {
                if (row?.Value == null || !IsSortNotDisplayable(row)) return;
                foreach (var prop in row.Value)
                {
                    string propName = prop.Name.ToString();
                    string token = PropertyValues.NormalizeEnumToken(prop.RawValue?.ToString() ?? string.Empty);
                    if (string.IsNullOrEmpty(token)) continue;

                    if (propName.StartsWith("EffectType", StringComparison.Ordinal))
                        effectSet.Add(token);
                    else if (propName.StartsWith("TargetType", StringComparison.Ordinal))
                        targetSet.Add(token);
                }
            }

            void CollectFromAsset(UAsset asset)
            {
                if (asset?.Exports == null) return;
                foreach (var exportItem in asset.Exports)
                {
                    if (exportItem is not DataTableExport dataTableExport || dataTableExport.Table?.Data == null)
                        continue;
                    foreach (var row in dataTableExport.Table.Data)
                        CollectFromPartnerRelatedRow(row);
                }
            }

            CollectFromAsset(_mainAsset);

            try
            {
                // 同目录下另有 DT_PassiveSkill_Main（非 _Common）；混淆后无法按文件名通配，显式加载
                const string siblingLogical = @"Asset\Editor\Passive\DT_PassiveSkill_Main.uasset";
                if (FileManage.Exists(siblingLogical)
                    && !string.Equals(AssetMask.Resolve(siblingLogical), AssetMask.Resolve(MainAssetFile), StringComparison.OrdinalIgnoreCase))
                {
                    try { CollectFromAsset(AssetVault.Load(siblingLogical, _map)); }
                    catch { /* 单文件解析失败不影响主表枚举 */ }
                }
            }
            catch
            {
                // 目录扫描失败时仍保留主表结果
            }

            foreach (var item in PartnerItems)
            {
                void AddEffect(string v) { if (!string.IsNullOrEmpty(v)) effectSet.Add(PropertyValues.NormalizeEnumToken(v)); }
                void AddTarget(string v) { if (!string.IsNullOrEmpty(v)) targetSet.Add(PropertyValues.NormalizeEnumToken(v)); }
                AddEffect(item.EffectType1); AddEffect(item.EffectType2);
                AddEffect(item.EffectType3); AddEffect(item.EffectType4);
                AddTarget(item.TargetType1); AddTarget(item.TargetType2);
                AddTarget(item.TargetType3); AddTarget(item.TargetType4);
            }

            static IEnumerable<string> OrderEnums(HashSet<string> set)
            {
                return set
                    .OrderBy(s => s.Equals("no", StringComparison.OrdinalIgnoreCase) ||
                                  s.Equals("None", StringComparison.OrdinalIgnoreCase) ? 0 : 1)
                    .ThenBy(s => s, StringComparer.OrdinalIgnoreCase);
            }

            PartnerEffectTypeOptions = new ObservableCollection<string>(OrderEnums(effectSet));
            // 保证「无」可选，效果值显隐依赖 TargetType==None
            targetSet.Add("None");
            PartnerTargetTypeOptions = new ObservableCollection<string>(OrderEnums(targetSet));
        }

        private static bool IsSortNotDisplayable(StructPropertyData row)
        {
            try
            {
                return PropertyValues.NormalizeEnumToken(row["Category"]?.ToString())
                    .Equals("SortNotDisplayable", StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 将主表被动行加入 PartnerItems。显示名/描述按 BOSS_ 等变体回退解析。
        /// </summary>
        private bool TryAddPartnerItem(
            StructPropertyData row,
            string rowName,
            string palFName,
            int partnerRankHint = 0,
            bool fromTextReference = false)
        {
            var group = EnsurePartnerGroup(palFName);

            int fromName = ExtractLevel(rowName);
            bool nameHasLevel = rowName.Split('_').Any(p => int.TryParse(p, out _));
            int level = partnerRankHint > 0
                ? partnerRankHint
                : (nameHasLevel ? fromName : 1);
            if (level <= 0) level = 1;

            // 同主表行可对应多等级（共享行）；仅「行+帕鲁+等级」全相同时才跳过
            if (PartnerItems.Any(p =>
                    string.Equals(p.RowName, rowName, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(p.PalFName, palFName, StringComparison.OrdinalIgnoreCase)
                    && p.PartnerLevel == level))
                return true;

            var item = PassiveRows.ConvertToPassiveItem(row);
            item.IsPartnerSkill = true;
            item.IsPartnerTextReference = fromTextReference;
            item.PalFName = palFName;
            item.PartnerLevel = level;
            item.Group = group;
            group.Members.Add(item);
            PartnerItems.Add(item);
            return true;
        }

        /// <summary>
        /// 整理技能族等级列表：同一 PartnerLevel 只留一条（优先行名等级吻合的），
        /// 并按等级排序。避免下拉出现重复等级或乱序导致「只有 Lv1 / 缺 Lv1」。
        /// </summary>
        private void NormalizePartnerSlotLevels(PartnerSkillEntry slot)
        {
            if (slot?.Levels == null || slot.Levels.Count == 0) return;

            var byLevel = new SortedDictionary<int, PassiveItem>();
            foreach (var item in slot.Levels)
            {
                if (item == null) continue;
                int lv = item.PartnerLevel > 0 ? item.PartnerLevel : 1;
                item.PartnerLevel = lv;

                if (!byLevel.TryGetValue(lv, out var existing))
                {
                    byLevel[lv] = item;
                    continue;
                }

                int nameLv = ExtractLevel(item.RowName ?? "");
                int existNameLv = ExtractLevel(existing.RowName ?? "");
                // 行名带的等级与 UI 等级一致的优先；否则保留先到的
                if (nameLv == lv && existNameLv != lv)
                    byLevel[lv] = item;
            }

            slot.Levels = byLevel.Values.ToList();
        }

        /// <summary>
        /// 游戏蓝图绑定、但 DT 行名不含帕鲁 ID 的共享伙伴技能前缀 → 归属帕鲁。
        /// 规律：{效果前缀}_PartnerSkill_{1..5} 为可升级共享行，需显式归属。
        /// 例：AddItemDrop_PartnerSkill_N = CatMage 的 Passive1（掉落）；
        /// CatMage_PartnerSkill_N = CatMage 的 Passive2（球返回）。
        /// 亚种（CatMage_Fire）有独立 PARTNERSKILL / 描述，不自动继承基础种的 orphan。
        /// </summary>
        private static readonly Dictionary<string, string[]> _orphanPartnerSkillOwners =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
            {
                { "AddItemDrop_PartnerSkill", new[] { "CatMage" } },
            };

        /// <summary>工作适性枚举后缀 → 中文族名。</summary>
        private static readonly Dictionary<string, string> _workSuitabilityLabels =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "EmitFlame", "喷火适性" },
                { "Watering", "浇水适性" },
                { "Seeding", "播种适性" },
                { "GenerateElectricity", "发电适性" },
                { "Handcraft", "手工作业适性" },
                { "Collection", "采集适性" },
                { "Deforest", "伐木适性" },
                { "Mining", "采矿适性" },
                { "OilExtraction", "采油适性" },
                { "ProductMedicine", "制药适性" },
                { "Cool", "冷却适性" },
                { "Transport", "搬运适性" },
                { "MonsterFarm", "牧场适性" },
            };

        /// <summary>把无帕鲁名的共享 PartnerSkill 行挂到对应帕鲁，使多技能族可分别编辑。</summary>
        private void AttachSharedOrphanPartnerSkills()
        {
            if (_mainAsset?.Exports == null) return;

            foreach (var exportItem in _mainAsset.Exports)
            {
                if (exportItem is not DataTableExport dataTableExport) continue;

                foreach (var row in dataTableExport.Table.Data)
                {
                    if (!IsSortNotDisplayable(row)) continue;

                    string rowName = row.Name.ToString();
                    if (rowName.IndexOf("PartnerSkill", StringComparison.OrdinalIgnoreCase) < 0)
                        continue;

                    // 已按「行名+帕鲁」挂上的由 TryAddPartnerItem 去重；勿按行名全局跳过，
                    // 否则 orphan 表里多帕鲁共享前缀时后到的帕鲁挂不上。
                    string prefix = StripPartnerSkillLevelSuffix(rowName);
                    if (!_orphanPartnerSkillOwners.TryGetValue(prefix, out var pals))
                        continue;

                    foreach (var palFName in pals)
                        TryAddPartnerItem(row, rowName, palFName);
                }
            }
        }

        /// <summary>
        /// 为名称表中已有 PARTNERSKILL_*、但主表尚无 PartnerSkill_N 行的帕鲁/亚种建立空分组，
        /// 以便后续挂接描述推导出的工作适性等静态被动。
        /// </summary>
        private void EnsurePartnerGroupsFromNameTable()
        {
            foreach (var nameItem in _nameTextList)
            {
                if (string.IsNullOrEmpty(nameItem.__rowName) ||
                    !nameItem.__rowName.StartsWith("PARTNERSKILL_", StringComparison.OrdinalIgnoreCase))
                    continue;

                string palFName = nameItem.__rowName.Substring("PARTNERSKILL_".Length);
                if (string.IsNullOrEmpty(palFName) || _partnerGroups.ContainsKey(palFName))
                    continue;

                EnsurePartnerGroup(palFName);
                // EnsurePartnerGroup 优先 PARTNERSKILL；此处已确认名称表有精确键，再覆盖为精确文案
                if (_partnerGroups.TryGetValue(palFName, out var group))
                {
                    group.NameText = nameItem.Text ?? group.NameText;
                    if (string.IsNullOrEmpty(group.DescriptionText))
                        group.DescriptionText = ResolvePartnerDescription(palFName);
                }
            }
        }

        /// <summary>
        /// 真实规律：伙伴技能介绍里若出现 COMMON_WORK_SUITABILITY_X，
        /// 对应主表静态行 WorkSuitabilityAddRank_X（无 PartnerSkill 后缀、通常无 1..5 等级），
        /// 由蓝图挂为 PassiveN；亚种常只改这类适性，而保留/另有自己的 PartnerSkill_N 行。
        /// 例：CatMage_Fire 描述喷火适性 → WorkSuitabilityAddRank_EmitFlame，
        /// 另有 CatMage_Fire_PartnerSkill_*（球返回）。
        /// </summary>
        private void AttachWorkSuitabilityFromDescriptions()
        {
            if (_mainAsset?.Exports == null) return;

            DataTableExport table = null;
            foreach (var exportItem in _mainAsset.Exports)
            {
                if (exportItem is DataTableExport dte)
                {
                    table = dte;
                    break;
                }
            }
            if (table?.Table?.Data == null) return;

            var rowByName = new Dictionary<string, StructPropertyData>(StringComparer.OrdinalIgnoreCase);
            foreach (var row in table.Table.Data)
                rowByName[row.Name.ToString()] = row;

            foreach (var kv in _partnerGroups.ToList())
            {
                string palFName = kv.Key;
                string descText = kv.Value.DescriptionText;
                if (string.IsNullOrEmpty(descText))
                    descText = ResolvePartnerDescription(palFName);
                if (string.IsNullOrEmpty(descText)) continue;

                // <uiCommon id=|COMMON_WORK_SUITABILITY_EmitFlame| .../>
                int searchFrom = 0;
                const string marker = "COMMON_WORK_SUITABILITY_";
                while (true)
                {
                    int idx = descText.IndexOf(marker, searchFrom, StringComparison.OrdinalIgnoreCase);
                    if (idx < 0) break;
                    int start = idx + marker.Length;
                    int end = start;
                    while (end < descText.Length)
                    {
                        char c = descText[end];
                        if (!(char.IsLetterOrDigit(c) || c == '_')) break;
                        end++;
                    }
                    string suit = descText.Substring(start, end - start);
                    searchFrom = end;
                    if (string.IsNullOrEmpty(suit)) continue;

                    string rowName = "WorkSuitabilityAddRank_" + suit;
                    if (!rowByName.TryGetValue(rowName, out var row)) continue;
                    if (!IsSortNotDisplayable(row)) continue;

                    // 同一行可被多个帕鲁描述引用；各帕鲁各挂一份编辑视图，写回同一 RowName
                    if (PartnerItems.Any(p => p.RowName == rowName && p.PalFName == palFName))
                        continue;

                    TryAddPartnerItem(row, rowName, palFName);
                }
            }
        }

        /// <summary>去掉行名末尾的 _等级，得到共享技能前缀（如 AddItemDrop_PartnerSkill_3 → AddItemDrop_PartnerSkill）。</summary>
        private static string StripPartnerSkillLevelSuffix(string rowName)
        {
            var parts = rowName.Split('_');
            if (parts.Length >= 2 && int.TryParse(parts[^1], out _))
                return string.Join("_", parts.Take(parts.Length - 1));
            return rowName;
        }

        /// <summary>从行名中提取“被动技能族”标识（排除 PalFName / PartnerSkill / PAL 标签 / 纯等级），用于区分同一帕鲁的多个被动技能。</summary>
        private string ExtractFamilyKey(string rowName, string palFName)
        {
            var famTokens = rowName.Split('_')
                .Where(p =>
                    !p.Equals("PartnerSkill", StringComparison.OrdinalIgnoreCase) &&
                    !p.Equals("PAL", StringComparison.OrdinalIgnoreCase) &&
                    !IsPureLevel(p))
                .ToList();

            // 从 token 序列中移除连续的帕鲁名片段（支持 CatMage_Fire 这类复合名）
            var palParts = (palFName ?? string.Empty).Split('_', StringSplitOptions.RemoveEmptyEntries);
            if (palParts.Length > 0)
            {
                for (int i = 0; i <= famTokens.Count - palParts.Length; i++)
                {
                    bool match = true;
                    for (int j = 0; j < palParts.Length; j++)
                    {
                        if (!famTokens[i + j].Equals(palParts[j], StringComparison.OrdinalIgnoreCase))
                        {
                            match = false;
                            break;
                        }
                    }
                    if (match)
                    {
                        famTokens.RemoveRange(i, palParts.Length);
                        break;
                    }
                }
            }

            if (famTokens.Count == 0) return palFName; // 仅帕鲁名+等级，视为单族（用效果类型区分展示）
            return string.Join("_", famTokens);
        }

        // 被动技能族前缀 -> 中文展示名（无映射时回退为原标识）
        private static readonly Dictionary<string, string> _familyLabelMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "CraftSpeed", "制作速度" },
            { "CraftSpeedUp", "制作速度" },
            { "WorkSpeedUp", "工作速度" },
            { "WorkSpeed", "工作速度" },
            { "Attack", "攻击" },
            { "Defense", "防御" },
            { "MoveSpeed", "移动速度" },
            { "Hp", "生命" },
            { "San", "san值" },
            { "Capture", "捕获" },
            { "Ride", "骑乘" },
            { "Cold", "耐寒" },
            { "Heat", "耐暑" },
            { "AddItemDrop", "增加掉落" },
            { "GainItemDrop", "增加掉落" },
            { "ElementAddDrop", "属性掉落" },
            { "ElementAddDrop_Normal_PAL", "无属性掉落" },
            { "SphereRecovery", "帕鲁球返回" },
        };

        private static string FamilyKeyToLabel(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;

            const string suitPrefix = "WorkSuitabilityAddRank_";
            if (key.StartsWith(suitPrefix, StringComparison.OrdinalIgnoreCase))
            {
                string suit = key.Substring(suitPrefix.Length);
                if (_workSuitabilityLabels.TryGetValue(suit, out var suitLbl))
                    return suitLbl;
                return suit + "适性";
            }

            // ElementAddDrop_Normal_PAL → 先试完整键，再试首段
            if (_familyLabelMap.TryGetValue(key, out var fullLbl)) return fullLbl;
            var first = key.Split('_')[0];
            if (_familyLabelMap.TryGetValue(first, out var lbl)) return lbl;
            return key;
        }

        /// <summary>
        /// 解析技能族展示名：优先用 EffectType1 的中文映射（如 ElementDragon→龙属性附魔），
        /// 否则用行名推导的族键。
        /// </summary>
        private static string ResolveFamilyLabel(string famKey, string palFName, string effectType1)
        {
            string effectKey = NormalizeEffectTypeKey(effectType1);
            if (!string.IsNullOrEmpty(effectKey))
            {
                string byEffect = EffectTypeDisplayConverter.ToDisplayName(effectKey);
                if (!string.IsNullOrEmpty(byEffect) &&
                    !byEffect.Equals(effectKey, StringComparison.OrdinalIgnoreCase))
                    return byEffect;
                if (_familyLabelMap.TryGetValue(effectKey, out var mapped))
                    return mapped;
            }
            return FamilyKeyToLabel(famKey);
        }

        private static string NormalizeEffectTypeKey(string effectType)
        {
            if (string.IsNullOrEmpty(effectType)) return string.Empty;
            // EPalPassiveSkillEffectType::SphereRecovery → SphereRecovery
            int idx = effectType.LastIndexOf("::", StringComparison.Ordinal);
            return idx >= 0 ? effectType[(idx + 2)..] : effectType;
        }

        /// <summary>
        /// 从行名中提取帕鲁 FName（以 PARTNERSKILL_ 名称表存在性校验）。
        /// 优先取最长匹配，且要求行名 token 序列中含完整帕鲁 ID，避免短名误匹配。
        /// </summary>
        private string ExtractPalFName(string rowName)
        {
            var parts = rowName.Split('_');
            int idx = Array.FindIndex(parts, p => p.Equals("PartnerSkill", StringComparison.OrdinalIgnoreCase));
            if (idx < 0) return string.Empty;

            var candidates = new List<string>();
            // PartnerSkill 之后、且不是末尾等级数字的 token（及后续非等级片段，少见）
            if (idx + 1 < parts.Length && !IsPureLevel(parts[idx + 1]))
                candidates.Add(parts[idx + 1]);

            // PartnerSkill 之前连续的非标签/非等级 token → 复合名（CatMage_Fire）与末段单名
            var before = new List<string>();
            for (int i = 0; i < idx; i++)
            {
                if (IsLiteralPalTag(parts[i]) || IsPureLevel(parts[i])) continue;
                before.Add(parts[i]);
            }
            if (before.Count > 0)
            {
                candidates.Add(string.Join("_", before)); // CatMage_Fire / Sekhmet 前缀组合
                candidates.Add(before[^1]);               // Fire / Sekhmet
                if (before.Count > 1)
                    candidates.Add(before[0]);            // CatMage
            }

            // 处理 “X_PAL_PartnerSkill_N” 形式：取 PAL 之前的 token
            if (idx - 1 >= 0 && parts[idx - 1].Equals("PAL", StringComparison.OrdinalIgnoreCase) && idx - 2 >= 0)
                candidates.Add(parts[idx - 2]);

            foreach (var c in candidates
                .Where(s => !string.IsNullOrEmpty(s))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderByDescending(s => s.Length)
                .ThenBy(s => s, StringComparer.OrdinalIgnoreCase))
            {
                if (!RowNameContainsPalId(rowName, c)) continue;
                string key = "PARTNERSKILL_" + c;
                if (_nameTextList.Any(n => n.__rowName.Equals(key, StringComparison.OrdinalIgnoreCase)))
                    return c;
            }
            return string.Empty;
        }

        /// <summary>行名是否以连续 _ 分隔 token 包含完整帕鲁 ID（支持 CatMage_Fire）。</summary>
        private static bool RowNameContainsPalId(string rowName, string palFName)
        {
            if (string.IsNullOrEmpty(rowName) || string.IsNullOrEmpty(palFName)) return false;
            var rowParts = rowName.Split('_');
            var palParts = palFName.Split('_', StringSplitOptions.RemoveEmptyEntries);
            if (palParts.Length == 0) return false;
            for (int i = 0; i <= rowParts.Length - palParts.Length; i++)
            {
                bool match = true;
                for (int j = 0; j < palParts.Length; j++)
                {
                    if (!rowParts[i + j].Equals(palParts[j], StringComparison.OrdinalIgnoreCase))
                    {
                        match = false;
                        break;
                    }
                }
                if (match) return true;
            }
            return false;
        }

        private bool IsPureLevel(string s) => int.TryParse(s, out _);

        private bool IsLiteralPalTag(string s) => s.Equals("PAL", StringComparison.OrdinalIgnoreCase);

        /// <summary>从行名末尾提取等级数字（用于“词条名+等级”展示，如 沙漠女帝1）。</summary>
        private int ExtractLevel(string rowName)
        {
            var parts = rowName.Split('_');
            for (int i = parts.Length - 1; i >= 0; i--)
            {
                if (int.TryParse(parts[i], out int lvl)) return lvl;
            }
            return 1;
        }
    }
}

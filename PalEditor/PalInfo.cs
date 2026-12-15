using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;

namespace PalEditor
{
    /// <summary>帕鲁下拉可选项（帕鲁内部名即 PalId，名称取自帕鲁名文本表）。</summary>
    public class PalOption : INotifyPropertyChanged
    {
        private string _displayName;

        public string PalId { get; set; }

        public string DisplayName
        {
            get => _displayName;
            set
            {
                if (_displayName == value) return;
                _displayName = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DisplayText));
            }
        }

        public string DisplayText => $"{DisplayName}({PalId})";

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>
    /// 帕鲁静态信息：从已加载的帕鲁表（MonsterItem.RowName + NameText）构建，
    /// 供怪物分布、商店等处的帕鲁下拉选择使用。
    /// 修改帕鲁名称后调用 <see cref="Build"/> 刷新，下拉会同步显示新名称。
    /// 展示统一为「中文名(内部ID)」，如 捣蛋猫(BOSS_PinkCat)；不再加 Boss 前缀（ID 已区分个体）。
    /// </summary>
    public static class PalInfo
    {
        public static ObservableCollection<PalOption> AllPals { get; } = new ObservableCollection<PalOption>();

        /// <summary>商店售卖列表候选项：首项 (无) + 全部帕鲁 + 全部 NPC。</summary>
        public static ObservableCollection<PalOption> ShopCandidates { get; } = new ObservableCollection<PalOption>();

        /// <summary>
        /// 配种编辑候选项：排除 Boss（BOSS_/Boss_ 前缀），保留亚种（下划线后缀不同视为不同帕鲁）。
        /// </summary>
        public static ObservableCollection<PalOption> CombiCandidates { get; } = new ObservableCollection<PalOption>();

        private static readonly Dictionary<string, string> NameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, PalOption> OptionMap = new Dictionary<string, PalOption>(StringComparer.OrdinalIgnoreCase);

        /// <summary>名称表重建或局部更新后触发，供 PalPicker 刷新已选显示名。</summary>
        public static event Action NamesChanged;

        public static bool IsBossId(string id)
            => !string.IsNullOrEmpty(id)
               && (id.StartsWith("BOSS_", StringComparison.OrdinalIgnoreCase)
                   || id.StartsWith("Boss_", StringComparison.OrdinalIgnoreCase));

        /// <summary>
        /// 解析帕鲁身份候选（用于名称/描述等文本表回退）：
        /// 完整 ID → 去掉 BOSS/RAID/GYM 等变体前缀 → 去掉末尾数字后缀 → 去掉亚种后缀（取首段）。
        /// 例：BOSS_PinkCat → PinkCat；BOSS_Bastet_Ice → Bastet_Ice → Bastet；
        /// Boss_Anubis → Anubis；PinkRabbit_Grass → PinkRabbit。
        /// </summary>
        public static IEnumerable<string> GetIdentityCandidates(string palId)
        {
            if (string.IsNullOrEmpty(palId)) yield break;

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var ordered = new List<string>();
            void Add(string x)
            {
                if (string.IsNullOrEmpty(x) || !seen.Add(x)) return;
                ordered.Add(x);
            }

            Add(palId);

            string s = palId;
            string[] prefixes =
            {
                "BOSS_", "Boss_", "RAID_", "GYM_", "Predator_", "PREDATOR_", "SUMMON_", "Legend_"
            };
            foreach (var prefix in prefixes)
            {
                if (s.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    s = s.Substring(prefix.Length);
                    Add(s);
                    break;
                }
            }

            var parts = s.Split('_', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length >= 2 && int.TryParse(parts[^1], out _))
                Add(string.Join("_", parts.Take(parts.Length - 1)));

            // WeaselDragon_Fire / Bastet_Ice → WeaselDragon / Bastet（末选）
            if (parts.Length >= 2)
                Add(parts[0]);

            foreach (var c in ordered)
                yield return c;
        }

        /// <summary>
        /// 列表/下拉统一展示：「中文名(内部ID)」。无名称时退回 ID；None → (无)。
        /// 不再给 Boss 个体加「Boss」文字前缀（括号内 ID 已区分）。
        /// </summary>
        public static string FormatPalLabel(string id, string baseDisplayName)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Equals("None", StringComparison.OrdinalIgnoreCase))
                return "(无)";
            string name = string.IsNullOrEmpty(baseDisplayName) ? id : baseDisplayName;
            // 兼容旧数据里曾写入的「Boss捣蛋猫」前缀
            if (IsBossId(id) && name.StartsWith("Boss", StringComparison.Ordinal)
                && name.Length > 4)
                name = name.Substring(4);
            return $"{name}({id})";
        }

        /// <summary>兼容旧调用：等同基础中文名（不加 Boss 前缀）。</summary>
        public static string ApplyBossDisplayPrefix(string id, string baseDisplayName)
        {
            if (string.IsNullOrWhiteSpace(id) || id.Equals("None", StringComparison.OrdinalIgnoreCase))
                return "(无)";
            string name = string.IsNullOrEmpty(baseDisplayName) ? id : baseDisplayName;
            if (IsBossId(id) && name.StartsWith("Boss", StringComparison.Ordinal) && name.Length > 4)
                return name.Substring(4);
            return name;
        }

        public static void Build(IEnumerable<MonsterItem> items)
        {
            AllPals.Clear();
            NameMap.Clear();
            OptionMap.Clear();
            if (items == null)
            {
                RebuildShopCandidates();
                RebuildCombiCandidates();
                NamesChanged?.Invoke();
                return;
            }

            var built = new List<PalOption>();
            foreach (var m in items)
            {
                if (m == null) continue;
                string id = m.RowName;
                if (string.IsNullOrEmpty(id)) continue;
                string rawName = string.IsNullOrEmpty(m.NameText) ? id : m.NameText;
                NameMap[id] = rawName;
                var opt = new PalOption { PalId = id, DisplayName = ApplyBossDisplayPrefix(id, rawName) };
                OptionMap[id] = opt;
                built.Add(opt);
            }
            foreach (var opt in Util.DisplaySort.ByDisplayName(built, o => o.DisplayName ?? o.PalId))
                AllPals.Add(opt);

            RebuildShopCandidates();
            RebuildCombiCandidates();
            NamesChanged?.Invoke();
        }

        /// <summary>就地刷新已有选项的显示名（不重建集合，避免打断下拉选中态）。</summary>
        public static void RefreshDisplayNames(IEnumerable<MonsterItem> items)
        {
            if (items == null) return;
            foreach (var m in items)
            {
                if (m == null || string.IsNullOrEmpty(m.RowName)) continue;
                string rawName = string.IsNullOrEmpty(m.NameText) ? m.RowName : m.NameText;
                NameMap[m.RowName] = rawName;
                if (OptionMap.TryGetValue(m.RowName, out var opt))
                    opt.DisplayName = ApplyBossDisplayPrefix(m.RowName, rawName);
            }
            // ShopCandidates 中帕鲁项与 AllPals 共用同一 PalOption 引用，已同步；仅刷新 None/NPC 无关。
            // CombiCandidates 独立副本，需同步非 Boss 项显示名
            foreach (var c in CombiCandidates)
            {
                if (c == null || string.IsNullOrEmpty(c.PalId)) continue;
                if (c.PalId.Equals("None", StringComparison.OrdinalIgnoreCase)) continue;
                if (NameMap.TryGetValue(c.PalId, out var n))
                    c.DisplayName = ApplyBossDisplayPrefix(c.PalId, n);
            }
            NamesChanged?.Invoke();
        }

        /// <summary>重建商店候选项（需在 <see cref="NpcInfo.Build"/> 之后调用）。</summary>
        public static void RebuildShopCandidates()
        {
            ShopCandidates.Clear();
            ShopCandidates.Add(new PalOption { PalId = "None", DisplayName = "(无)" });
            foreach (var p in AllPals)
                ShopCandidates.Add(p);
            foreach (var n in NpcInfo.AllNpcs)
            {
                if (n == null || string.IsNullOrEmpty(n.NpcId)) continue;
                if (n.NpcId.Equals("None", StringComparison.OrdinalIgnoreCase)) continue;
                // 与帕鲁 ID 冲突时保留帕鲁项
                if (OptionMap.ContainsKey(n.NpcId)) continue;
                ShopCandidates.Add(new PalOption
                {
                    PalId = n.NpcId,
                    DisplayName = string.IsNullOrEmpty(n.DisplayName) ? n.NpcId : n.DisplayName
                });
            }
        }

        /// <summary>重建配种候选项：无 Boss，保留亚种。</summary>
        public static void RebuildCombiCandidates()
        {
            CombiCandidates.Clear();
            CombiCandidates.Add(new PalOption { PalId = "None", DisplayName = "(无)" });
            foreach (var p in AllPals)
            {
                if (p == null || string.IsNullOrEmpty(p.PalId)) continue;
                if (IsBossId(p.PalId)) continue;
                string raw = NameMap.TryGetValue(p.PalId, out var n) ? n : p.PalId;
                CombiCandidates.Add(new PalOption { PalId = p.PalId, DisplayName = raw });
            }
        }

        public static string GetDisplayName(string palId)
        {
            if (string.IsNullOrWhiteSpace(palId) || palId.Equals("None", StringComparison.OrdinalIgnoreCase))
                return "(无)";
            string raw = NameMap.TryGetValue(palId, out var n) ? n : palId;
            // NPC 可能出现在商店列表中
            if (!NameMap.ContainsKey(palId))
            {
                string npcName = NpcInfo.GetDisplayName(palId);
                if (!string.IsNullOrEmpty(npcName) && npcName != palId && npcName != "(无)")
                    return npcName;
            }
            return ApplyBossDisplayPrefix(palId, raw);
        }

        /// <summary>下拉/列表完整标签：捣蛋猫(BOSS_PinkCat)。</summary>
        public static string GetDisplayText(string palId)
        {
            if (string.IsNullOrWhiteSpace(palId) || palId.Equals("None", StringComparison.OrdinalIgnoreCase))
                return "(无)";
            return FormatPalLabel(palId, GetDisplayName(palId));
        }

        /// <summary>
        /// 伙伴被动/伙伴技能列表括号内标签：帕鲁中文名；
        /// Boss / RAID / GYM / PREDATOR / SUMMON / Legend 等变体加对应前缀。
        /// 例：Boss捣蛋猫、RAID某某。无中文名时回退内部 ID（含身份候选回退）。
        /// </summary>
        public static string GetPartnerBracketLabel(string palId)
        {
            if (string.IsNullOrWhiteSpace(palId) || palId.Equals("None", StringComparison.OrdinalIgnoreCase))
                return string.Empty;

            string raw = null;
            if (NameMap.TryGetValue(palId, out var direct) && !string.IsNullOrEmpty(direct))
                raw = direct;
            else
            {
                foreach (var id in GetIdentityCandidates(palId))
                {
                    if (id.Equals(palId, StringComparison.OrdinalIgnoreCase)) continue;
                    if (NameMap.TryGetValue(id, out var n) && !string.IsNullOrEmpty(n))
                    {
                        raw = n;
                        break;
                    }
                }
            }
            if (string.IsNullOrEmpty(raw))
                raw = palId;

            // 去掉旧数据/回退名里可能已带的变体前缀，再按 ID 统一加回
            raw = StripVariantDisplayPrefix(raw);

            string badge = PartnerSkillGroup.ResolveVariantBadge(palId);
            if (string.IsNullOrEmpty(badge))
                return raw;

            // Boss 保持既有「Boss」写法；其余用徽章原文（RAID / GYM / …）
            string prefix = badge.Equals("BOSS", StringComparison.OrdinalIgnoreCase) ? "Boss" : badge;
            return prefix + raw;
        }

        /// <summary>去掉展示名上已有的 Boss/RAID/… 前缀，避免叠乘。</summary>
        private static string StripVariantDisplayPrefix(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            string[] prefixes =
            {
                "Boss", "BOSS",
                "RAID", "Raid",
                "GYM", "Gym",
                "PREDATOR", "Predator",
                "SUMMON", "Summon",
                "Legend", "LEGEND",
            };
            foreach (var p in prefixes)
            {
                if (name.Length <= p.Length) continue;
                if (!name.StartsWith(p, StringComparison.OrdinalIgnoreCase)) continue;
                return name.Substring(p.Length);
            }
            return name;
        }

        /// <summary>
        /// 搜索是否命中帕鲁中文名（含 Boss/亚种共用基础名，如搜「捣蛋猫」可命中 BOSS_PinkCat）。
        /// </summary>
        public static bool MatchesPalNameSearch(string palId, string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword) || string.IsNullOrWhiteSpace(palId))
                return false;
            string name = GetDisplayName(palId);
            if (!string.IsNullOrEmpty(name) && name != "(无)"
                && Util.DisplaySort.Matches(name, keyword))
                return true;
            if (Util.DisplaySort.Matches(palId, keyword))
                return true;
            // 再扫身份候选的中文名（如亚种回退到基础种名）
            foreach (var id in GetIdentityCandidates(palId))
            {
                if (id.Equals(palId, StringComparison.OrdinalIgnoreCase)) continue;
                if (!NameMap.TryGetValue(id, out var n) || string.IsNullOrEmpty(n)) continue;
                if (Util.DisplaySort.Matches(n, keyword))
                    return true;
            }
            return false;
        }
    }
}

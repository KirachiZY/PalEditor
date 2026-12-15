using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace PalEditor
{
    /// <summary>NPC 下拉可选项（NPC 行名即 NpcId，名称取自 NPC 名文本表）。</summary>
    public class NpcOption
    {
        public string NpcId { get; set; }
        public string DisplayName { get; set; }
        public string DisplayText => $"{DisplayName} ({NpcId})";
    }

    /// <summary>
    /// NPC 静态信息：从已加载的 NPC 表（NpcItem.RowName + NameText）构建，
    /// 供怪物分布中 NPC_1/2/3 下拉选择使用。
    /// </summary>
    public static class NpcInfo
    {
        public static ObservableCollection<NpcOption> AllNpcs { get; } = new ObservableCollection<NpcOption>();
        private static readonly Dictionary<string, string> NameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static void Build(IEnumerable<NpcItem> items)
        {
            AllNpcs.Clear();
            NameMap.Clear();
            if (items == null) return;
            var built = new List<NpcOption>();
            foreach (var m in items)
            {
                if (m == null) continue;
                string id = m.RowName;
                if (string.IsNullOrEmpty(id)) continue;
                string name = string.IsNullOrEmpty(m.NameText) ? id : m.NameText;
                NameMap[id] = name;
                built.Add(new NpcOption { NpcId = id, DisplayName = name });
            }
            foreach (var opt in Util.DisplaySort.ByDisplayName(built, o => o.DisplayName ?? o.NpcId))
                AllNpcs.Add(opt);
        }

        public static string GetDisplayName(string npcId)
        {
            if (string.IsNullOrWhiteSpace(npcId) || npcId == "None")
                return "(无)";
            return NameMap.TryGetValue(npcId, out var n) ? n : npcId;
        }

        /// <summary>按中文名/ID 模糊匹配（忽略空白与括号）。</summary>
        public static bool MatchesNameSearch(string npcId, string keyword)
        {
            if (string.IsNullOrWhiteSpace(keyword) || string.IsNullOrWhiteSpace(npcId))
                return false;
            if (Util.DisplaySort.Matches(npcId, keyword)) return true;
            string name = GetDisplayName(npcId);
            return !string.IsNullOrEmpty(name) && name != "(无)" && Util.DisplaySort.Matches(name, keyword);
        }
    }
}

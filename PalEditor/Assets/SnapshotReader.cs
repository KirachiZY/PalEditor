using System.Collections.ObjectModel;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json;
using PalEditor.Util;

namespace PalEditor
{
    /// <summary>
    /// 从逻辑路径读取模型集合。单个模块的历史格式兼容规则也放在这里。
    /// </summary>
    internal static class SnapshotReader
    {
        internal static ObservableCollection<T> LoadCollection<T>(string logicalPath) =>
            JsonConvert.DeserializeObject<ObservableCollection<T>>(FileManage.ReadAllText(logicalPath)) ?? new();

        /// <summary>仅当旧版本缺失手术台开关时按价格推断，显式的 false 必须保留。</summary>
        internal static ObservableCollection<PassiveItem> LoadPassiveItemsFromJson(string json)
        {
            var list = new ObservableCollection<PassiveItem>();
            if (string.IsNullOrWhiteSpace(json)) return list;
            var arr = JArray.Parse(json);
            foreach (var token in arr)
            {
                var item = token.ToObject<PassiveItem>();
                if (item == null) continue;
                if (token["InOperatingTable"] == null)
                    item.InOperatingTable = int.TryParse(item.Price, out int p) && p > 0;
                list.Add(item);
            }
            return list;
        }
    }
}

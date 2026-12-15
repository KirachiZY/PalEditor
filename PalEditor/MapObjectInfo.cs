using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using UAssetAPI;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;

namespace PalEditor
{
    /// <summary>建筑（MapObject）下拉可选项：MapObjectId 即行名，名称取自地图物件名文本表。</summary>
    public class BuildingOption
    {
        public string MapObjectId { get; set; }
        public string DisplayName { get; set; }
        public string DisplayText => $"{DisplayName} ({MapObjectId})";
    }

    /// <summary>
    /// 建筑静态信息：从 DT_BuildObjectDataTable_Common（建筑 ID 列表）与
    /// DT_MapObjectNameText（zh-Hans 本地化名称）构建，供终端编辑中“建筑”下拉选择使用。
    /// </summary>
    public static class MapObjectInfo
    {
        public static ObservableCollection<BuildingOption> AllBuildings { get; } = new ObservableCollection<BuildingOption>();
        private static readonly Dictionary<string, string> NameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public static void Build(UAsset buildObjectAsset, UAsset mapObjectNameTextAsset)
        {
            AllBuildings.Clear();
            NameMap.Clear();

            // 1) 地图物件名文本表：行名 = MAPOBJECT_NAME_{MapObjectId}
            if (mapObjectNameTextAsset?.Exports != null)
            {
                foreach (var export in mapObjectNameTextAsset.Exports)
                {
                    if (export is DataTableExport dte)
                    {
                        foreach (var row in dte.Table.Data)
                        {
                            string rowName = row.Name.ToString();
                            if (!rowName.StartsWith("MAPOBJECT_NAME_", StringComparison.OrdinalIgnoreCase))
                                continue;

                            string mapObjectId = rowName.Substring("MAPOBJECT_NAME_".Length);
                            string name = mapObjectId;
                            foreach (var prop in row.Value)
                            {
                                if (prop.Name.ToString() == "TextData" && prop is TextPropertyData tp)
                                {
                                    string src = tp.CultureInvariantString?.Value;
                                    if (string.IsNullOrEmpty(src)) src = tp.Value?.Value;
                                    if (!string.IsNullOrEmpty(src)) name = src;
                                }
                            }
                            NameMap[mapObjectId] = name;
                        }
                    }
                }
            }

            // 2) 建筑数据表：行名即 MapObjectId，构造可选项
            if (buildObjectAsset?.Exports != null)
            {
                foreach (var export in buildObjectAsset.Exports)
                {
                    if (export is DataTableExport dte)
                    {
                        foreach (var row in dte.Table.Data)
                        {
                            string mapObjectId = row.Name.ToString();
                            string display = NameMap.TryGetValue(mapObjectId, out var n) ? n : mapObjectId;
                            AllBuildings.Add(new BuildingOption { MapObjectId = mapObjectId, DisplayName = display });
                        }
                    }
                }
            }
        }

        public static string GetDisplayName(string mapObjectId)
        {
            if (string.IsNullOrWhiteSpace(mapObjectId) || mapObjectId == "None")
                return "(无)";
            return NameMap.TryGetValue(mapObjectId, out var n) ? n : mapObjectId;
        }
    }
}

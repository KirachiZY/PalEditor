using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI;
using static PalEditor.AssetCatalog;
using static PalEditor.SnapshotPaths;

namespace PalEditor
{
    /// <summary>
    /// 刷怪表提供基础行，Sheets 蓝图覆盖实际配置。只保存本会话改动过的蓝图，导出使用持久化清单。
    /// </summary>
    public partial class MainViewModel
    {
        // 怪物分布
        private UAsset _spawnerAsset;

        // 怪物分布
        public ObservableCollection<SpawnerItem> SpawnerItems { get; set; } = new ObservableCollection<SpawnerItem>();

        private ObservableCollection<SpawnerItem> _filteredSpawnerItems = new ObservableCollection<SpawnerItem>();

        /// <summary>本会话内编辑过、待写回 BP 的 SpawnerName（加载时不计入）。</summary>
        private readonly HashSet<string> _dirtySpawnerNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool _spawnerSuppressDirty;
        private readonly HashSet<string> _loadedSheets = new(StringComparer.OrdinalIgnoreCase);

        public ObservableCollection<SpawnerItem> FilteredSpawnerItems
        {
            get => _filteredSpawnerItems;
            set { _filteredSpawnerItems = value; OnPropertyChanged(); }
        }

        public bool HasSelectedSpawnerItem => SelectedSpawnerItem != null;
        private SpawnerItem _selectedSpawnerItem;

        public SpawnerItem SelectedSpawnerItem
        {
            get => _selectedSpawnerItem;
            set
            {
                if (_selectedSpawnerItem != value)
                {
                    try
                    {
                        if (value != null) LoadSpawnerSheet(value.SpawnerName);
                        _selectedSpawnerItem = value;
                    }
                    catch (Exception ex)
                    {
                        _selectedSpawnerItem = null;
                        ShowLoadError(ex);
                    }
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasSelectedSpawnerItem));
                }
            }
        }
        private string _searchSpawnerText;

        public string SearchSpawnerText
        {
            get => _searchSpawnerText;
            set
            {
                if (_searchSpawnerText != value)
                {
                    _searchSpawnerText = value;
                    OnPropertyChanged();
                    FilterSpawnerItems();
                }
            }
        }

        private void LoadSpawnerData()
        {
            try
            {
                _spawnerSuppressDirty = true;
                _dirtySpawnerNames.Clear();
                _spawnerAsset = AssetVault.Load(SpawnerFile, _map);
                SpawnerItems.Clear();
                if (_spawnerAsset?.Exports != null)
                {
                    foreach (var exportItem in _spawnerAsset.Exports)
                    {
                        if (exportItem is DataTableExport dataTableExport)
                        {
                            foreach (var row in dataTableExport.Table.Data)
                                SpawnerItems.Add(SpawnerRows.ConvertToSpawnerItem(row));
                        }
                    }
                }
                // 列表骨架来自 DT；实际刷怪数值覆盖自 BP_PalSpawner_Sheets_{SpawnerName}
                _loadedSheets.Clear();
                SelectedSpawnerItem = null;
                // 已保存的修改需立即参与搜索。未打开的生成器先显示表中数据，不批量解压蓝图。
                foreach (var name in AppSettings.ModifiedSpawnerBps)
                    if (FileManage.Exists(SpawnerSheetsBpIO.BpAssetPath(name))) LoadSpawnerSheet(name);
                foreach (var item in SpawnerItems)
                    HookSpawnerItemDirty(item);
                FilterSpawnerItems();
            }
            finally
            {
                _spawnerSuppressDirty = false;
            }
        }

        private void HookSpawnerItemDirty(SpawnerItem item)
        {
            if (item == null) return;
            item.PropertyChanged -= OnSpawnerItemPropertyChanged;
            item.PropertyChanged += OnSpawnerItemPropertyChanged;
        }

        private void OnSpawnerItemPropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_spawnerSuppressDirty) return;
            if (sender is not SpawnerItem item) return;
            if (string.IsNullOrWhiteSpace(item.SpawnerName)) return;
            _dirtySpawnerNames.Add(item.SpawnerName);
        }

        /// <summary>首次选择一个生成器时加载其蓝图，按行名顺序一次填充整组，不覆盖会话中的修改。</summary>
        private void LoadSpawnerSheet(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || _loadedSheets.Contains(name) || _dirtySpawnerNames.Contains(name))
                return;
            using var cache = new LocalGameAssets(AssetStore.Current, ResolveGameDirectory);
            cache.EnsureSpawnerSheets([name]);
            string path = SpawnerSheetsBpIO.BpAssetPath(name);
            if (FileManage.Exists(path))
            {
                var bp = AssetVault.Load(path, _map);
                if (!SpawnerSheetsBpIO.TryLoadGroups(bp, out var groups, out var error))
                    throw new InvalidOperationException($"无法安全编辑生成器 {name}。{error}");
                var rows = SpawnerItems.Where(r => string.Equals(r.SpawnerName, name, StringComparison.OrdinalIgnoreCase))
                    .OrderBy(r => r.RowName, StringComparer.OrdinalIgnoreCase).ToList();
                bool previous = _spawnerSuppressDirty;
                _spawnerSuppressDirty = true;
                try
                {
                    for (int i = 0; i < Math.Min(rows.Count, groups.Count); i++)
                        SpawnerRows.ApplyGroupToSpawnerItem(rows[i], groups[i]);
                }
                finally { _spawnerSuppressDirty = previous; }
            }
            _loadedSheets.Add(name);
        }

        private void FilterSpawnerItems()
        {
            IEnumerable<SpawnerItem> src = SpawnerItems;
            if (!string.IsNullOrWhiteSpace(SearchSpawnerText))
            {
                string q = SearchSpawnerText.Trim();
                src = SpawnerItems.Where(item =>
                    DisplaySort.MatchesAny(q, item.SpawnerName, item.RowName)
                    || PalMatches(item.Pal_1, q) || PalMatches(item.Pal_2, q) || PalMatches(item.Pal_3, q));
            }
            FilteredSpawnerItems = new ObservableCollection<SpawnerItem>(
                DisplaySort.ByDisplayName(src, s => s.SpawnerName ?? s.RowName));
        }

        private static bool PalMatches(string palId, string q)
        {
            if (string.IsNullOrWhiteSpace(palId) || palId == "None") return false;
            return DisplaySort.Matches(palId, q) || PalInfo.MatchesPalNameSearch(palId, q);
        }

        private bool SaveSpawnerCore()
        {
            // DT 始终写回；Sheets BP 仅写本会话编辑过的 SpawnerName
            UpdateSpawnerAsset();
            AssetVault.Save(_spawnerAsset, SpawnerFile);
            var written = SaveSpawnerValuesToSheetsBps(onlySpawnerNames: _dirtySpawnerNames);
            if (written.Count > 0)
                AppSettings.MarkSpawnerBpsModified(written);
            _dirtySpawnerNames.Clear();
            FileManage.WriteJson(SpawnerJson, SpawnerItems);
            LastSaveTime = DateTime.Now;
            return true;
        }

        /// <summary>
        /// 将 SpawnerItems 写回 Sheets BP。
        /// <paramref name="onlySpawnerNames"/> 非空时只处理其中的 SpawnerName；为空则不写任何 BP。
        /// 返回实际成功写回的 SpawnerName。
        /// </summary>
        private List<string> SaveSpawnerValuesToSheetsBps(ICollection<string> onlySpawnerNames)
        {
            var written = new List<string>();
            if (onlySpawnerNames == null || onlySpawnerNames.Count == 0)
                return written;

            var writeErrors = new List<string>();
            var targets = new HashSet<string>(onlySpawnerNames, StringComparer.OrdinalIgnoreCase);

            // 快照回放和批量导出不一定经过选择器，按同样的清单补齐本地缓存。
            using var cache = new LocalGameAssets(AssetStore.Current, ResolveGameDirectory);
            cache.EnsureSpawnerSheets(targets);
            foreach (var grp in SpawnerItems.GroupBy(s => s.SpawnerName ?? string.Empty, StringComparer.OrdinalIgnoreCase))
            {
                string sn = grp.Key;
                if (string.IsNullOrWhiteSpace(sn) || !targets.Contains(sn)) continue;
                string path = SpawnerSheetsBpIO.BpAssetPath(sn);
                if (!FileManage.Exists(path)) continue;

                try
                {
                    var bp = AssetVault.Load(path, _map);
                    if (!SpawnerSheetsBpIO.TryLoadGroups(bp, out var groups, out var readError))
                        throw new InvalidOperationException(readError);

                    var rows = grp.OrderBy(s => s.RowName, StringComparer.OrdinalIgnoreCase).ToList();
                    int n = Math.Min(rows.Count, groups.Count);
                    for (int i = 0; i < n; i++)
                        SpawnerRows.ApplySpawnerItemToGroup(rows[i], groups[i]);

                    if (!SpawnerSheetsBpIO.TrySaveGroups(bp, groups, out var saveErr))
                    {
                        writeErrors.Add($"{sn}: {saveErr}");
                        continue;
                    }
                    AssetVault.Save(bp, path);
                    written.Add(sn);
                }
                catch (Exception ex)
                {
                    writeErrors.Add($"{sn}: {ex.Message}");
                }
            }

            if (writeErrors.Count > 0)
                throw new InvalidOperationException("部分 Sheets BP 写回失败:\n" + string.Join("\n", writeErrors.Take(8)));
            return written;
        }

        private void UpdateSpawnerAsset()
        {
            if (_spawnerAsset.Exports[0] is not DataTableExport dataTableExport) return;
            foreach (var sp in SpawnerItems)
            {
                var row = dataTableExport.Table.Data.FirstOrDefault(x => x.Name.ToString() == sp.RowName);
                if (row != null)
                    SpawnerRows.UpdateSpawnerRow(_spawnerAsset, row, sp);
            }
        }

        private void RestoreSpawner()
        {
            var result = MessageBox.Show("还原后编辑过的怪物分布数据会丢失。",
                "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                FileManage.RestoreModule(ModuleId.Spawner);
                AppSettings.ClearModifiedSpawnerBps();
                _dirtySpawnerNames.Clear();
                LoadSpawnerData();
                MessageBox.Show("还原成功", "还原完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}

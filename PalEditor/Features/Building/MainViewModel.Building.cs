using System.Collections.ObjectModel;
using System.Windows;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI;
using static PalEditor.AssetCatalog;
using static PalEditor.SnapshotPaths;

namespace PalEditor
{
    /// <summary>
    /// 建筑参数与地图物件名称索引。建筑 ID 同时供基地任务选择。
    /// </summary>
    public partial class MainViewModel
    {
        // 建筑编辑（合并于基地标签页下的子栏目）
        private UAsset _buildObjectAsset;
        private UAsset _mapObjectNameTextAsset;

        // 建筑编辑（DT_BuildObjectDataTable_Common）
        public ObservableCollection<BuildObjectItem> BuildObjectItems { get; set; } = new ObservableCollection<BuildObjectItem>();

        private ObservableCollection<BuildObjectItem> _filteredBuildObjectItems = new ObservableCollection<BuildObjectItem>();

        public ObservableCollection<BuildObjectItem> FilteredBuildObjectItems
        {
            get => _filteredBuildObjectItems;
            set { _filteredBuildObjectItems = value; OnPropertyChanged(); }
        }

        public bool HasSelectedBuildObjectItem => SelectedBuildObjectItem != null;
        private BuildObjectItem _selectedBuildObjectItem;

        public BuildObjectItem SelectedBuildObjectItem
        {
            get => _selectedBuildObjectItem;
            set
            {
                if (_selectedBuildObjectItem != value)
                {
                    _selectedBuildObjectItem = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasSelectedBuildObjectItem));
                }
            }
        }
        private string _searchBuildObjectText;

        public string SearchBuildObjectText
        {
            get => _searchBuildObjectText;
            set
            {
                if (_searchBuildObjectText != value)
                {
                    _searchBuildObjectText = value;
                    OnPropertyChanged();
                    FilterBuildObjectItems();
                }
            }
        }

        private void LoadBuildObjectData()
        {
            BuildObjectItems.Clear();
            if (_buildObjectAsset?.Exports != null)
            {
                foreach (var exportItem in _buildObjectAsset.Exports)
                {
                    if (exportItem is DataTableExport dataTableExport)
                    {
                        foreach (var row in dataTableExport.Table.Data)
                        {
                            var item = BuildingRows.ConvertBuildObjectRow(row);
                            if (item != null)
                                BuildObjectItems.Add(item);
                        }
                    }
                }
            }
            FilterBuildObjectItems();
        }

        private void FilterBuildObjectItems()
        {
            IEnumerable<BuildObjectItem> src = BuildObjectItems;
            if (!string.IsNullOrWhiteSpace(SearchBuildObjectText))
            {
                string q = SearchBuildObjectText.Trim();
                src = BuildObjectItems.Where(item => DisplaySort.MatchesAny(q, item.RowName, item.DisplayName));
            }
            FilteredBuildObjectItems = new ObservableCollection<BuildObjectItem>(
                DisplaySort.ByDisplayName(src, b => b.DisplayName ?? b.RowName));
        }

        private bool SaveBuildObjectCore()
        {
            // 保存前校验：所需物品（4 种建造物品）的数量不能全为 0
            foreach (var item in BuildObjectItems)
            {
                bool anyNonZero = false;
                foreach (var c in new[] { item.Material1Count, item.Material2Count, item.Material3Count, item.Material4Count })
                {
                    if (int.TryParse(c, out int v) && v > 0) { anyNonZero = true; break; }
                }
                if (!anyNonZero)
                {
                    MessageBox.Show($"建筑“{item.DisplayName}”（{item.RowName}）所需的 4 种建造物品数量不能全为 0，请至少填写一种物品的数量。",
                        "保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }

            UpdateBuildObjectAssets();
            AssetVault.Save(_buildObjectAsset, BuildObjectDataFile);
            FileManage.WriteJson(BuildObjectDataJson, BuildObjectItems);
            LastSaveTime = DateTime.Now;
            return true;
        }

        private void UpdateBuildObjectAssets()
        {
            if (_buildObjectAsset.Exports[0] is not DataTableExport export) return;
            foreach (var item in BuildObjectItems)
            {
                var row = export.Table.Data.FirstOrDefault(x => x.Name.ToString() == item.RowName);
                if (row != null)
                    BuildingRows.UpdateBuildObjectRow(_buildObjectAsset, row, item);
            }
        }

        private void RestoreBuildObject()
        {
            var result = MessageBox.Show("还原后编辑过的建筑数据会丢失。",
                "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                FileManage.RestoreModule(ModuleId.Building);
                _buildObjectAsset = AssetVault.Load(BuildObjectDataFile, _map);
                MapObjectInfo.Build(_buildObjectAsset, _mapObjectNameTextAsset);
                LoadBuildObjectData();
                MessageBox.Show("还原成功", "还原完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}

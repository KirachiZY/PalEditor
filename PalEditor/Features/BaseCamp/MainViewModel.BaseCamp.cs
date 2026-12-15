using System.Collections.ObjectModel;
using System.Globalization;
using System.Windows;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI;
using static PalEditor.AssetCatalog;
using static PalEditor.SnapshotPaths;

namespace PalEditor
{
    /// <summary>
    /// 按等级合并基地上限与升级任务，保存时分别写回两个资源。
    /// </summary>
    public partial class MainViewModel
    {
        // 基地编辑
        private UAsset _baseCampLevelAsset;
        private UAsset _baseCampTaskAsset;

        // 基地编辑
        public ObservableCollection<BaseCampItem> BaseCampItems { get; set; } = new ObservableCollection<BaseCampItem>();

        private ObservableCollection<BaseCampItem> _filteredBaseCampItems = new ObservableCollection<BaseCampItem>();

        public ObservableCollection<BaseCampItem> FilteredBaseCampItems
        {
            get => _filteredBaseCampItems;
            set { _filteredBaseCampItems = value; OnPropertyChanged(); }
        }

        public bool HasSelectedBaseCampItem => SelectedBaseCampItem != null;
        private BaseCampItem _selectedBaseCampItem;

        public BaseCampItem SelectedBaseCampItem
        {
            get => _selectedBaseCampItem;
            set
            {
                if (_selectedBaseCampItem != value)
                {
                    _selectedBaseCampItem = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasSelectedBaseCampItem));
                }
            }
        }
        private string _searchBaseCampText;

        public string SearchBaseCampText
        {
            get => _searchBaseCampText;
            set
            {
                if (_searchBaseCampText != value)
                {
                    _searchBaseCampText = value;
                    OnPropertyChanged();
                    FilterBaseCampItems();
                }
            }
        }

        // 基地编辑 - 二级子栏目
        public ObservableCollection<string> BaseCampSubTabs { get; set; } = new ObservableCollection<string> { "终端编辑", "建筑编辑" };

        private string _selectedBaseCampSubTab = "终端编辑";

        public string SelectedBaseCampSubTab
        {
            get => _selectedBaseCampSubTab;
            set
            {
                if (_selectedBaseCampSubTab != value)
                {
                    if (value == null) return;
                    if (_currentTab == 7 && !TryOpenModule(value == "终端编辑" ? ModuleId.BaseCamp : ModuleId.Building))
                    {
                        OnPropertyChanged();
                        return;
                    }
                    _selectedBaseCampSubTab = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsBaseCampTerminalTabSelected));
                    OnPropertyChanged(nameof(IsBaseCampBuildingTabSelected));
                }
            }
        }

        public bool IsBaseCampTerminalTabSelected => SelectedBaseCampSubTab == "终端编辑";

        public bool IsBaseCampBuildingTabSelected => SelectedBaseCampSubTab == "建筑编辑";

        private void LoadBaseCampData()
        {
            _baseCampLevelAsset = AssetVault.Load(BaseCampLevelFile, _map);
            _baseCampTaskAsset = AssetVault.Load(BaseCampTaskFile, _map);

            var dict = new Dictionary<int, BaseCampItem>();
            BaseCampItems.Clear();

            // 1) DT_BaseCampLevelData：终端等级 / 最大帕鲁数量 / 最大基地数量倍率
            if (_baseCampLevelAsset?.Exports != null)
            {
                foreach (var exportItem in _baseCampLevelAsset.Exports)
                {
                    if (exportItem is DataTableExport dataTableExport)
                    {
                        foreach (var row in dataTableExport.Table.Data)
                        {
                            var item = BaseCampRows.ConvertBaseCampLevelRow(row);
                            if (item != null)
                                dict[item.Level] = item;
                        }
                    }
                }
            }

            // 2) DT_BaseCampTask：物品1/2/3 需求量，按 Level 合并
            if (_baseCampTaskAsset?.Exports != null)
            {
                foreach (var exportItem in _baseCampTaskAsset.Exports)
                {
                    if (exportItem is DataTableExport dataTableExport)
                    {
                        foreach (var row in dataTableExport.Table.Data)
                        {
                            int level = BaseCampRows.ParseLevel(row.Name.ToString());
                            if (!dict.TryGetValue(level, out var item))
                            {
                                item = new BaseCampItem { Level = level };
                                dict[level] = item;
                            }
                            BaseCampRows.FillBaseCampTaskRow(item, row);
                        }
                    }
                }
            }

            foreach (var kv in dict.OrderBy(x => x.Key))
                BaseCampItems.Add(kv.Value);

            FilterBaseCampItems();
        }

        private void FilterBaseCampItems()
        {
            IEnumerable<BaseCampItem> src = BaseCampItems;
            if (!string.IsNullOrWhiteSpace(SearchBaseCampText))
            {
                string q = SearchBaseCampText.Trim();
                src = BaseCampItems.Where(item =>
                    DisplaySort.MatchesAny(q, item.Level.ToString(CultureInfo.InvariantCulture), item.DisplayText));
            }
            FilteredBaseCampItems = new ObservableCollection<BaseCampItem>(
                DisplaySort.ByDisplayName(src, b => b.DisplayText));
        }

        private bool SaveBaseCampCore()
        {
            UpdateBaseCampAssets();
            AssetVault.Save(_baseCampLevelAsset, BaseCampLevelFile);
            AssetVault.Save(_baseCampTaskAsset, BaseCampTaskFile);
            // 合并视图的 json 以终端等级为基础导出（仅作查看用，保存仍以两个 uasset 为准）
            FileManage.WriteJson(BaseCampLevelJson, BaseCampItems);
            LastSaveTime = DateTime.Now;
            return true;
        }

        private void UpdateBaseCampAssets()
        {
            // 写回 DT_BaseCampLevelData
            if (_baseCampLevelAsset.Exports[0] is DataTableExport levelExport)
            {
                foreach (var bc in BaseCampItems)
                {
                    var row = levelExport.Table.Data.FirstOrDefault(x => BaseCampRows.ParseLevel(x.Name.ToString()) == bc.Level);
                    if (row != null)
                        BaseCampRows.UpdateBaseCampLevelRow(_baseCampLevelAsset, row, bc);
                }
            }
            // 写回 DT_BaseCampTask
            if (_baseCampTaskAsset.Exports[0] is DataTableExport taskExport)
            {
                foreach (var bc in BaseCampItems)
                {
                    var row = taskExport.Table.Data.FirstOrDefault(x => BaseCampRows.ParseLevel(x.Name.ToString()) == bc.Level);
                    if (row != null)
                        BaseCampRows.UpdateBaseCampTaskRow(_baseCampTaskAsset, row, bc);
                }
            }
        }

        private void RestoreBaseCamp()
        {
            var result = MessageBox.Show("还原后编辑过的基地数据会丢失。",
                "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                FileManage.RestoreModule(ModuleId.BaseCamp);
                LoadBaseCampData();
                MessageBox.Show("还原成功", "还原完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}

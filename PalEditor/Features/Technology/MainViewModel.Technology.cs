using System.Collections.ObjectModel;
using System.Windows;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.UnrealTypes;
using UAssetAPI;
using static PalEditor.AssetCatalog;
using static PalEditor.SnapshotPaths;

namespace PalEditor
{
    /// <summary>
    /// 科技解锁条件、点数和配方引用。数组重建必须沿用所在表的元素类型。
    /// </summary>
    public partial class MainViewModel
    {
        // 点数编辑（科技点数）
        private UAsset _techAsset;
        private UAsset _techNameTextAsset;

        // 点数编辑（科技点数）
        public ObservableCollection<TechItem> TechItems { get; set; } = new ObservableCollection<TechItem>();

        public bool HasSelectedTechItem => SelectedTechItem != null;
        private TechItem _selectedTechItem;

        public TechItem SelectedTechItem
        {
            get => _selectedTechItem;
            set
            {
                if (_selectedTechItem != value)
                {
                    _selectedTechItem = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasSelectedTechItem));
                }
            }
        }

        // 科技检索（左侧只读列表，作为检索基准）
        private string _searchTechText;

        public string SearchTechText
        {
            get => _searchTechText;
            set
            {
                if (_searchTechText != value)
                {
                    _searchTechText = value;
                    OnPropertyChanged();
                    FilterTechItems();
                }
            }
        }

        private ObservableCollection<TechItem> _filteredTechItems = new ObservableCollection<TechItem>();

        public ObservableCollection<TechItem> FilteredTechItems
        {
            get => _filteredTechItems;
            set { _filteredTechItems = value; OnPropertyChanged(); }
        }

        private void FilterTechItems()
        {
            IEnumerable<TechItem> src = TechItems;
            if (!string.IsNullOrWhiteSpace(SearchTechText))
            {
                string kw = SearchTechText.Trim();
                src = TechItems.Where(item => DisplaySort.MatchesAny(kw, item.DisplayName, item.RowName));
            }
            FilteredTechItems = new ObservableCollection<TechItem>(
                DisplaySort.ByDisplayName(src, t => t.DisplayName ?? t.RowName));
        }

        // 科技点数编辑
        private void LoadTechData()
        {
            _techAsset = AssetVault.Load(TechFile, _map);
            TechInfo.Build(_techAsset, _techNameTextAsset);
            TechItems.Clear();
            if (_techAsset?.Exports != null)
            {
                foreach (var exportItem in _techAsset.Exports)
                {
                    if (exportItem is DataTableExport dataTableExport)
                    {
                        foreach (var row in dataTableExport.Table.Data)
                        {
                            var item = TechnologyRows.ConvertTechRow(row);
                            if (item != null)
                                TechItems.Add(item);
                        }
                    }
                }
            }

            FilteredTechItems = new ObservableCollection<TechItem>(TechItems);
            SelectedTechItem = null;
        }

        private bool SaveTechCore()
        {
            foreach (var item in TechItems)
            {
                if (!int.TryParse(item.Cost, out _))
                {
                    MessageBox.Show($"科技 '{item.RowName}' 的点数不是有效整数，无法保存。",
                        "保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
                if (!int.TryParse(item.LevelCap, out _))
                {
                    MessageBox.Show($"科技 '{item.RowName}' 的解锁等级不是有效整数，无法保存。",
                        "保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
            }

            UpdateTechAssets();
            AssetVault.Save(_techAsset, TechFile);
            FileManage.WriteJson(TechJson, TechItems);
            LastSaveTime = DateTime.Now;
            return true;
        }

        private void UpdateTechAssets()
        {
            if (_techAsset.Exports[0] is not DataTableExport export) return;
            var data = export.Table.Data;
            // 从当前资产任意非空数组取一个模板元素，保证新建元素的 FName 归属当前资产
            var buildTpl = TechnologyRows.FindTechArrayTemplate(data, "UnlockBuildObjects");
            var itemTpl = TechnologyRows.FindTechArrayTemplate(data, "UnlockItemRecipes");
            foreach (var row in data)
            {
                var item = TechItems.FirstOrDefault(i => i.RowName == row.Name.ToString());
                if (item != null)
                    TechnologyRows.UpdateTechRow(_techAsset, row, item, buildTpl, itemTpl);
            }
        }

        private void RestoreTech()
        {
            var result = MessageBox.Show("还原后编辑过的科技点数会丢失。",
                "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                FileManage.RestoreModule(ModuleId.Technology);
                LoadTechData();
                MessageBox.Show("还原成功", "还原完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}

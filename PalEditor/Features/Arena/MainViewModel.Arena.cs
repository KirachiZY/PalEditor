using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI;
using static PalEditor.AssetCatalog;
using static PalEditor.SnapshotPaths;

namespace PalEditor
{
    /// <summary>
    /// 竞技场队伍的选中状态、数据装载和保存。队伍成员数组在独立映射器中读写。
    /// </summary>
    public partial class MainViewModel
    {
        // 竞技场 NPC
        private UAsset _arenaSoloNPCAsset;

        public bool HasSelectedArenaSoloNPCItem => SelectedArenaSoloNPCItem != null;
        private ArenaSoloNPCItem _selectedArenaSoloNPCItem;

        public ArenaSoloNPCItem SelectedArenaSoloNPCItem
        {
            get => _selectedArenaSoloNPCItem;
            set
            {
                if (_selectedArenaSoloNPCItem != value)
                {
                    _selectedArenaSoloNPCItem = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasSelectedArenaSoloNPCItem));
                }
            }
        }
        public ObservableCollection<ArenaSoloNPCItem> ArenaSoloNPCItems { get; set; } = new ObservableCollection<ArenaSoloNPCItem>();

        //ArenaSoloNPC相关
        private string _searchArenaSoloNPCText;

        public string SearchArenaSoloNPCText
        {
            get => _searchArenaSoloNPCText;
            set
            {
                if (_searchArenaSoloNPCText != value)
                {
                    _searchArenaSoloNPCText = value;
                    OnPropertyChanged();
                    FilterArenaSoloNPCItems();
                }
            }
        }

        private ObservableCollection<ArenaSoloNPCItem> _filteredArenaSoloNPCItems = new ObservableCollection<ArenaSoloNPCItem>();

        public ObservableCollection<ArenaSoloNPCItem> FilteredArenaSoloNPCItems
        {
            get => _filteredArenaSoloNPCItems;
            set
            {
                _filteredArenaSoloNPCItems = value;
                OnPropertyChanged();
            }
        }

        private void FilterArenaSoloNPCItems()
        {
            IEnumerable<ArenaSoloNPCItem> src = ArenaSoloNPCItems;
            if (!string.IsNullOrWhiteSpace(SearchArenaSoloNPCText))
            {
                string kw = SearchArenaSoloNPCText.Trim();
                src = ArenaSoloNPCItems.Where(item =>
                    DisplaySort.MatchesAny(kw, item.NPCID, item.UniqueNPCID, item.ArenaRank, item.RowName)
                    || NpcInfo.MatchesNameSearch(item.NPCID, kw)
                    || NpcInfo.MatchesNameSearch(item.UniqueNPCID, kw));
            }
            FilteredArenaSoloNPCItems = new ObservableCollection<ArenaSoloNPCItem>(
                DisplaySort.ByDisplayName(src, a => a.NPCID ?? a.RowName));
        }

        private void DeleteArenaSoloNPC()
        {
            if (SelectedArenaSoloNPCItem != null)
            {
                var result = MessageBox.Show(
                    $"确定要删除竞技场NPC '{SelectedArenaSoloNPCItem.NPCID}' 吗？",
                    "确认删除",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result == MessageBoxResult.Yes)
                {
                    // 从主列表和过滤列表中删除
                    ArenaSoloNPCItems.Remove(SelectedArenaSoloNPCItem);
                    FilteredArenaSoloNPCItems.Remove(SelectedArenaSoloNPCItem);

                    // 清除选中项
                    SelectedArenaSoloNPCItem = null;

                    MessageBox.Show("竞技场NPC删除成功！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
        }

        private void LoadArenaSoloNPCData()
        {
            ArenaSoloNPCItems.Clear();

            if (_arenaSoloNPCAsset?.Exports == null) return;

            foreach (var exportItem in _arenaSoloNPCAsset.Exports)
            {
                if (exportItem is DataTableExport dataTableExport)
                {
                    foreach (var row in dataTableExport.Table.Data)
                    {
                        var item = ArenaRows.ConvertToArenaSoloNPCItem(row);
                        if (item != null)
                        {
                            ArenaSoloNPCItems.Add(item);
                        }
                    }
                }
            }

            // 初始化筛选后的集合
            FilteredArenaSoloNPCItems = new ObservableCollection<ArenaSoloNPCItem>(ArenaSoloNPCItems);
        }

        private bool SaveArenaSoloNPCCore()
        {
            ArenaRows.UpdateArenaSoloNPCAsset(_arenaSoloNPCAsset, ArenaSoloNPCItems);
            AssetVault.Save(_arenaSoloNPCAsset, ArenaFile);
            FileManage.WriteJson(ArenaJson, ArenaSoloNPCItems, indented: true);
            LastSaveTime = DateTime.Now;
            return true;
        }

        private void RestoreArenaSoloNPC()
        {
            try
            {
                // 从原始文件中恢复
                FileManage.RestoreModule(ModuleId.Arena);

                // 重新加载数据
                _arenaSoloNPCAsset = AssetVault.Load(ArenaFile, _map);
                LoadArenaSoloNPCData();

                MessageBox.Show("还原成功", "还原完成",
                    MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception)
            {
                MessageBox.Show("竞技场数据还原失败。", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

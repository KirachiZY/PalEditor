using System.Collections.ObjectModel;
using System.Windows;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI;
using static PalEditor.AssetCatalog;
using static PalEditor.SnapshotPaths;

namespace PalEditor
{
    /// <summary>
    /// 人类 NPC 参数与显示名称。列表筛选不会改变原表的行顺序。
    /// </summary>
    public partial class MainViewModel
    {
        //NPC
        private UAsset _npcParamAsset;
        private UAsset _npcNameAsset;

        private List<TextDataItem> _npcNameList = new List<TextDataItem>();

        //NPC（人类参数）
        public ObservableCollection<NpcItem> NpcItems { get; set; } = new ObservableCollection<NpcItem>();

        private ObservableCollection<NpcItem> _filteredNpcItems = new ObservableCollection<NpcItem>();

        public ObservableCollection<NpcItem> FilteredNpcItems
        {
            get => _filteredNpcItems;
            set { _filteredNpcItems = value; OnPropertyChanged(); }
        }

        public bool HasSelectedNpcItem => SelectedNpcItem != null;
        private NpcItem _selectedNpcItem;

        public NpcItem SelectedNpcItem
        {
            get => _selectedNpcItem;
            set
            {
                if (_selectedNpcItem != value)
                {
                    _selectedNpcItem = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasSelectedNpcItem));
                }
            }
        }
        private string _searchNpcText;

        public string SearchNpcText
        {
            get => _searchNpcText;
            set
            {
                if (_searchNpcText != value)
                {
                    _searchNpcText = value;
                    OnPropertyChanged();
                    FilterNpcItems();
                }
            }
        }

        private void LoadNpcData()
        {
            _npcParamAsset = AssetVault.Load(NpcParamFile, _map);
            _npcNameAsset = AssetVault.Load(NpcNameFile, _map);
            LoadNpcParamData();
            LoadNpcNameData();
            LinkNpcData();
            FilterNpcItems();
        }

        private void LoadNpcParamData()
        {
            NpcItems.Clear();
            if (_npcParamAsset?.Exports == null) return;
            foreach (var exportItem in _npcParamAsset.Exports)
            {
                if (exportItem is DataTableExport dataTableExport)
                {
                    foreach (var row in dataTableExport.Table.Data)
                    {
                        var item = NpcRows.ConvertToNpcItem(row);
                        NpcItems.Add(item);
                    }
                }
            }
        }

        private void LoadNpcNameData()
        {
            _npcNameList.Clear();
            if (_npcNameAsset?.Exports == null) return;
            foreach (var exportItem in _npcNameAsset.Exports)
            {
                if (exportItem is DataTableExport dataTableExport)
                {
                    foreach (var row in dataTableExport.Table.Data)
                    {
                        var item = new TextDataItem { __rowName = row.Name.ToString() };
                        foreach (var prop in row.Value)
                        {
                            if (prop.Name.ToString() == "TextData" && prop is TextPropertyData textProp)
                                item.Text = TextRows.ReadTextFromTextProperty(textProp);
                        }
                        _npcNameList.Add(item);
                    }
                }
            }
        }

        private void LinkNpcData()
        {
            foreach (var npc in NpcItems)
            {
                string nameKey = !string.IsNullOrEmpty(npc.OverrideNameTextID)
                    ? npc.OverrideNameTextID
                    : "NAME_NPC_" + npc.RowName;
                var nameItem = _npcNameList.FirstOrDefault(n => n.__rowName == nameKey);
                if (nameItem != null)
                    npc.NameText = nameItem.Text;
            }
            NpcItems = new ObservableCollection<NpcItem>(
                DisplaySort.ByDisplayName(NpcItems, x => string.IsNullOrEmpty(x.NameText) ? x.RowName : x.NameText));
        }

        private void FilterNpcItems()
        {
            IEnumerable<NpcItem> src = NpcItems;
            if (!string.IsNullOrWhiteSpace(SearchNpcText))
            {
                string kw = SearchNpcText.Trim();
                src = NpcItems.Where(item =>
                    DisplaySort.MatchesAny(kw, item.NameText, item.RowName, item.OverrideNameTextID)
                    || NpcInfo.MatchesNameSearch(item.RowName, kw));
            }
            FilteredNpcItems = new ObservableCollection<NpcItem>(
                DisplaySort.ByDisplayName(src, x => string.IsNullOrEmpty(x.NameText) ? x.RowName : x.NameText));
        }

        private bool SaveNpcCore()
        {
            UpdateNpcParamAsset();
            AssetVault.Save(_npcParamAsset, NpcParamFile);
            FileManage.WriteJson(NpcParamJson, NpcItems);
            LastSaveTime = DateTime.Now;
            return true;
        }

        private void UpdateNpcParamAsset()
        {
            if (_npcParamAsset.Exports[0] is not DataTableExport dataTableExport) return;
            foreach (var npc in NpcItems)
            {
                var row = dataTableExport.Table.Data.FirstOrDefault(x => x.Name.ToString() == npc.RowName);
                if (row != null)
                    NpcRows.UpdateNpcRow(_npcParamAsset, row, npc);
            }
        }

        private void RestoreNpc()
        {
            var result = MessageBox.Show("还原后编辑过的NPC数据会丢失。",
                "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                FileManage.RestoreModule(ModuleId.Npc);
                LoadNpcData();
                NpcInfo.Build(NpcItems);
                PalInfo.RebuildShopCandidates();
                MessageBox.Show("还原成功", "还原完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}

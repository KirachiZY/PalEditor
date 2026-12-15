using System.Collections.ObjectModel;
using System.Windows;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI;
using static PalEditor.AssetCatalog;
using static PalEditor.SnapshotPaths;

namespace PalEditor
{
    /// <summary>
    /// 帕鲁商店列表与帕鲁 ID 选择。列表行和子项均从原始结构复制。
    /// </summary>
    public partial class MainViewModel
    {
        // 商店编辑
        private UAsset _shopCreateAsset;
        private StructPropertyData _shopPalIdTemplate;

        // 商店编辑
        public ObservableCollection<string> ShopSubTabs { get; set; } = new ObservableCollection<string> { "帕鲁商店", "物品商店", "商店抽选" };

        private string _selectedShopSubTab = "帕鲁商店";

        public string SelectedShopSubTab
        {
            get => _selectedShopSubTab;
            set
            {
                if (_selectedShopSubTab != value)
                {
                    if (value == null) return;
                    if (_currentTab == 8 && !TryOpenModule(value == "帕鲁商店" ? ModuleId.PalShop : ModuleId.ItemShop))
                    {
                        OnPropertyChanged();
                        return;
                    }
                    _selectedShopSubTab = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(IsShopPalTabSelected));
                    OnPropertyChanged(nameof(IsShopItemTabSelected));
                    OnPropertyChanged(nameof(IsShopLotteryTabSelected));
                }
            }
        }

        public bool IsShopPalTabSelected => SelectedShopSubTab == "帕鲁商店";

        public bool IsShopItemTabSelected => SelectedShopSubTab == "物品商店";

        public bool IsShopLotteryTabSelected => SelectedShopSubTab == "商店抽选";
        public ObservableCollection<PalShopItem> ShopCreateItems { get; set; } = new ObservableCollection<PalShopItem>();

        private ObservableCollection<PalShopItem> _filteredShopCreateItems = new ObservableCollection<PalShopItem>();

        public ObservableCollection<PalShopItem> FilteredShopCreateItems
        {
            get => _filteredShopCreateItems;
            set { _filteredShopCreateItems = value; OnPropertyChanged(); }
        }

        public bool HasSelectedShopCreateItem => SelectedShopCreateItem != null;
        private PalShopItem _selectedShopCreateItem;

        public PalShopItem SelectedShopCreateItem
        {
            get => _selectedShopCreateItem;
            set
            {
                if (_selectedShopCreateItem != value)
                {
                    _selectedShopCreateItem = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasSelectedShopCreateItem));
                }
            }
        }
        private string _searchShopCreateText;

        public string SearchShopCreateText
        {
            get => _searchShopCreateText;
            set
            {
                if (_searchShopCreateText != value)
                {
                    _searchShopCreateText = value;
                    OnPropertyChanged();
                    FilterShopCreateItems();
                }
            }
        }

        private void LoadShopCreateData()
        {
            _shopCreateAsset = AssetVault.Load(ShopCreateFile, _map);
            ShopCreateItems.Clear();
            _shopPalIdTemplate = null;

            if (_shopCreateAsset?.Exports != null)
            {
                foreach (var exportItem in _shopCreateAsset.Exports)
                {
                    if (exportItem is DataTableExport dataTableExport)
                    {
                        foreach (var row in dataTableExport.Table.Data)
                        {
                            var item = ConvertShopCreateRow(row);
                            if (item != null)
                                ShopCreateItems.Add(item);
                        }
                    }
                }
            }

            FilterShopCreateItems();
        }

        private PalShopItem ConvertShopCreateRow(StructPropertyData row)
        {
            var item = new PalShopItem { RowName = row.Name.ToString() };
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "MaxLostPalNum":
                        if (prop is IntPropertyData ipLost) item.MaxLostPalNum = ipLost.Value.ToString();
                        break;
                    case "CharacterNum":
                        if (prop is IntPropertyData ipNum) item.CharacterNum = ipNum.Value.ToString();
                        break;
                    case "MinCharacterLevel":
                        if (prop is IntPropertyData ipMin) item.MinCharacterLevel = ipMin.Value.ToString();
                        break;
                    case "MaxCharacterLevel":
                        if (prop is IntPropertyData ipMax) item.MaxCharacterLevel = ipMax.Value.ToString();
                        break;
                    case "CharacterIDArray":
                        if (prop is ArrayPropertyData arr)
                        {
                            foreach (var elem in arr.Value)
                            {
                                if (elem is StructPropertyData s)
                                {
                                    var keyProp = s.Value.FirstOrDefault(p => p.Name.ToString() == "Key");
                                    string pid = "";
                                    if (keyProp is NamePropertyData np) pid = np.Value?.ToString() ?? "";
                                    else if (keyProp is StrPropertyData sp) pid = sp.Value.ToString();
                                    else if (keyProp != null) pid = keyProp.ToString();
                                    item.CharacterIds.Add(new ShopPalIdItem { PalId = pid });
                                    if (_shopPalIdTemplate == null)
                                        _shopPalIdTemplate = s;
                                }
                            }
                        }
                        break;
                }
            }
            return item;
        }

        private void FilterShopCreateItems()
        {
            IEnumerable<PalShopItem> src = ShopCreateItems;
            if (!string.IsNullOrWhiteSpace(SearchShopCreateText))
            {
                string q = SearchShopCreateText.Trim();
                src = ShopCreateItems.Where(item =>
                    DisplaySort.Matches(item.RowName, q) ||
                    item.CharacterIds.Any(c =>
                        DisplaySort.Matches(c.PalId, q)
                        || PalInfo.MatchesPalNameSearch(c.PalId, q)
                        || NpcInfo.MatchesNameSearch(c.PalId, q)));
            }
            FilteredShopCreateItems = new ObservableCollection<PalShopItem>(
                DisplaySort.ByDisplayName(src, s => s.RowName));
        }

        private bool SaveShopCreateCore()
        {
            UpdateShopCreateAssets();
            AssetVault.Save(_shopCreateAsset, ShopCreateFile);
            FileManage.WriteJson(ShopCreateJson, ShopCreateItems);
            LastSaveTime = DateTime.Now;
            return true;
        }

        private void UpdateShopCreateAssets()
        {
            if (_shopCreateAsset.Exports[0] is DataTableExport export)
            {
                foreach (var item in ShopCreateItems)
                {
                    var row = export.Table.Data.FirstOrDefault(x => x.Name.ToString() == item.RowName);
                    if (row != null)
                        UpdateShopCreateRow(row, item);
                }
            }
        }

        private void UpdateShopCreateRow(StructPropertyData row, PalShopItem item)
        {
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "MaxLostPalNum":
                        KlctManageHelp.UpdatePropertyValue(prop, item.MaxLostPalNum, _shopCreateAsset);
                        break;
                    case "CharacterNum":
                        KlctManageHelp.UpdatePropertyValue(prop, item.CharacterNum, _shopCreateAsset);
                        break;
                    case "MinCharacterLevel":
                        KlctManageHelp.UpdatePropertyValue(prop, item.MinCharacterLevel, _shopCreateAsset);
                        break;
                    case "MaxCharacterLevel":
                        KlctManageHelp.UpdatePropertyValue(prop, item.MaxCharacterLevel, _shopCreateAsset);
                        break;
                    case "CharacterIDArray":
                        if (prop is ArrayPropertyData arr)
                        {
                            var newList = new List<PropertyData>();
                            // 「(无)/None」仅作 UI 占位，不写回 uasset
                            foreach (var pid in item.CharacterIds)
                            {
                                if (pid == null) continue;
                                if (string.IsNullOrWhiteSpace(pid.PalId)
                                    || pid.PalId.Equals("None", StringComparison.OrdinalIgnoreCase))
                                    continue;

                                StructPropertyData elem;
                                if (_shopPalIdTemplate != null)
                                    elem = (StructPropertyData)KlctManageHelp.CloneProperty(_shopPalIdTemplate, _shopCreateAsset);
                                else
                                {
                                    elem = new StructPropertyData();
                                    elem.Value = new List<PropertyData>();
                                }
                                var keyProp = elem.Value.FirstOrDefault(p => p.Name.ToString() == "Key");
                                if (keyProp != null)
                                    KlctManageHelp.UpdatePropertyValue(keyProp, pid.PalId, _shopCreateAsset);
                                newList.Add(elem);
                            }
                            arr.Value = newList.ToArray();
                        }
                        break;
                }
            }
        }

        private void AddShopPalId()
        {
            if (SelectedShopCreateItem == null) return;
            // 新行置顶，默认 (无)；保存时 None 不会写入 uasset
            SelectedShopCreateItem.CharacterIds.Insert(0, new ShopPalIdItem { PalId = "None" });
        }

        private void RemoveShopPalId(ShopPalIdItem item)
        {
            if (SelectedShopCreateItem == null || item == null) return;
            SelectedShopCreateItem.CharacterIds.Remove(item);
        }

        private void RestoreShopCreate()
        {
            var result = MessageBox.Show("还原后编辑过的商店数据会丢失。",
                "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                FileManage.RestoreModule(ModuleId.PalShop);
                LoadShopCreateData();
                MessageBox.Show("还原成功", "还原完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}

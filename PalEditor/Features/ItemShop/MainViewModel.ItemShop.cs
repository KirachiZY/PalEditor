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
    /// 物品商店和抽奖表分别持有子项模板，新增项不能交叉使用模板。
    /// </summary>
    public partial class MainViewModel
    {
        // 物品商店
        private UAsset _itemShopCreateAsset;
        private UAsset _itemShopLotteryAsset;
        private StructPropertyData _itemShopProductTemplate;
        private StructPropertyData _itemShopLotteryEntryTemplate;
        public ObservableCollection<ItemShopProductTypeOption> ItemShopProductTypeOptions { get; } =
            new ObservableCollection<ItemShopProductTypeOption>
            {
                new ItemShopProductTypeOption { Id = "Normal", DisplayName = "普通" },
                new ItemShopProductTypeOption { Id = "OnlyPurchaseOne", DisplayName = "限购一次" },
                new ItemShopProductTypeOption { Id = "Skin", DisplayName = "皮肤" },
            };
        public ObservableCollection<ItemShopCreateItem> ItemShopCreateItems { get; set; } = new ObservableCollection<ItemShopCreateItem>();

        private ObservableCollection<ItemShopCreateItem> _filteredItemShopCreateItems = new ObservableCollection<ItemShopCreateItem>();

        public ObservableCollection<ItemShopCreateItem> FilteredItemShopCreateItems
        {
            get => _filteredItemShopCreateItems;
            set { _filteredItemShopCreateItems = value; OnPropertyChanged(); }
        }

        public bool HasSelectedItemShopCreateItem => SelectedItemShopCreateItem != null;
        private ItemShopCreateItem _selectedItemShopCreateItem;

        public ItemShopCreateItem SelectedItemShopCreateItem
        {
            get => _selectedItemShopCreateItem;
            set
            {
                if (_selectedItemShopCreateItem != value)
                {
                    _selectedItemShopCreateItem = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasSelectedItemShopCreateItem));
                }
            }
        }
        private string _searchItemShopCreateText;

        public string SearchItemShopCreateText
        {
            get => _searchItemShopCreateText;
            set
            {
                if (_searchItemShopCreateText != value)
                {
                    _searchItemShopCreateText = value;
                    OnPropertyChanged();
                    FilterItemShopCreateItems();
                }
            }
        }
        public ObservableCollection<ItemShopLotteryItem> ItemShopLotteryItems { get; set; } = new ObservableCollection<ItemShopLotteryItem>();

        private ObservableCollection<ItemShopLotteryItem> _filteredItemShopLotteryItems = new ObservableCollection<ItemShopLotteryItem>();

        public ObservableCollection<ItemShopLotteryItem> FilteredItemShopLotteryItems
        {
            get => _filteredItemShopLotteryItems;
            set { _filteredItemShopLotteryItems = value; OnPropertyChanged(); }
        }

        public bool HasSelectedItemShopLotteryItem => SelectedItemShopLotteryItem != null;
        private ItemShopLotteryItem _selectedItemShopLotteryItem;

        public ItemShopLotteryItem SelectedItemShopLotteryItem
        {
            get => _selectedItemShopLotteryItem;
            set
            {
                if (_selectedItemShopLotteryItem != value)
                {
                    _selectedItemShopLotteryItem = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasSelectedItemShopLotteryItem));
                }
            }
        }
        private string _searchItemShopLotteryText;

        public string SearchItemShopLotteryText
        {
            get => _searchItemShopLotteryText;
            set
            {
                if (_searchItemShopLotteryText != value)
                {
                    _searchItemShopLotteryText = value;
                    OnPropertyChanged();
                    FilterItemShopLotteryItems();
                }
            }
        }

        private void LoadItemShopData()
        {
            _itemShopCreateAsset = AssetVault.Load(ItemShopCreateFile, _map);
            _itemShopLotteryAsset = AssetVault.Load(ItemShopLotteryFile, _map);
            ItemShopCreateItems.Clear();
            ItemShopLotteryItems.Clear();
            _itemShopProductTemplate = null;
            _itemShopLotteryEntryTemplate = null;

            if (_itemShopCreateAsset?.Exports != null)
            {
                foreach (var exportItem in _itemShopCreateAsset.Exports)
                {
                    if (exportItem is DataTableExport dataTableExport)
                    {
                        foreach (var row in dataTableExport.Table.Data)
                        {
                            var item = ConvertItemShopCreateRow(row);
                            if (item != null)
                                ItemShopCreateItems.Add(item);
                        }
                    }
                }
            }

            if (_itemShopLotteryAsset?.Exports != null)
            {
                foreach (var exportItem in _itemShopLotteryAsset.Exports)
                {
                    if (exportItem is DataTableExport dataTableExport)
                    {
                        foreach (var row in dataTableExport.Table.Data)
                        {
                            var item = ConvertItemShopLotteryRow(row);
                            if (item != null)
                                ItemShopLotteryItems.Add(item);
                        }
                    }
                }
            }

            FilterItemShopCreateItems();
            FilterItemShopLotteryItems();
        }

        private ItemShopCreateItem ConvertItemShopCreateRow(StructPropertyData row)
        {
            var item = new ItemShopCreateItem { RowName = row.Name.ToString() };
            foreach (var prop in row.Value)
            {
                if (prop.Name.ToString() != "productDataArray" || prop is not ArrayPropertyData arr)
                    continue;
                foreach (var elem in arr.Value)
                {
                    if (elem is not StructPropertyData s) continue;
                    if (_itemShopProductTemplate == null)
                        _itemShopProductTemplate = s;
                    var product = new ItemShopProductItem();
                    foreach (var p in s.Value)
                    {
                        string pn = p.Name.ToString();
                        string value = p.RawValue?.ToString() ?? "";
                        if (p is IntPropertyData ip) value = ip.Value.ToString();
                        else if (p is EnumPropertyData ep)
                            value = PropertyValues.NormalizeEnumToken(ep.Value?.ToString() ?? value);
                        else if (p is NamePropertyData np) value = np.Value?.ToString() ?? "";
                        switch (pn)
                        {
                            case "StaticItemId": product.StaticItemId = value; break;
                            case "ProductType": product.ProductType = string.IsNullOrEmpty(value) ? "Normal" : value; break;
                            case "OverridePrice": product.OverridePrice = value; break;
                            case "ProductNum": product.ProductNum = value; break;
                            case "Stock": product.Stock = value; break;
                        }
                    }
                    item.Products.Add(product);
                }
            }
            return item;
        }

        private ItemShopLotteryItem ConvertItemShopLotteryRow(StructPropertyData row)
        {
            var item = new ItemShopLotteryItem { RowName = row.Name.ToString() };
            foreach (var prop in row.Value)
            {
                if (prop.Name.ToString() != "lotteryDataArray" || prop is not ArrayPropertyData arr)
                    continue;
                foreach (var elem in arr.Value)
                {
                    if (elem is not StructPropertyData s) continue;
                    if (_itemShopLotteryEntryTemplate == null)
                        _itemShopLotteryEntryTemplate = s;
                    var entry = new ItemShopLotteryEntry();
                    foreach (var p in s.Value)
                    {
                        string pn = p.Name.ToString();
                        if (pn == "ShopGroupName")
                        {
                            if (p is NamePropertyData np) entry.ShopGroupName = np.Value?.ToString() ?? "None";
                            else entry.ShopGroupName = p.RawValue?.ToString() ?? "None";
                        }
                        else if (pn == "Weight" && p is IntPropertyData ip)
                            entry.Weight = ip.Value.ToString();
                    }
                    item.Entries.Add(entry);
                }
            }
            return item;
        }

        private void FilterItemShopCreateItems()
        {
            IEnumerable<ItemShopCreateItem> src = ItemShopCreateItems;
            if (!string.IsNullOrWhiteSpace(SearchItemShopCreateText))
            {
                string q = SearchItemShopCreateText.Trim();
                src = ItemShopCreateItems.Where(item =>
                    DisplaySort.Matches(item.RowName, q) ||
                    item.Products.Any(p =>
                        DisplaySort.Matches(p.StaticItemId, q)
                        || DisplaySort.Matches(ItemInfo.GetDisplayName(p.StaticItemId), q)));
            }
            FilteredItemShopCreateItems = new ObservableCollection<ItemShopCreateItem>(
                DisplaySort.ByDisplayName(src, i => i.RowName));
        }

        private void FilterItemShopLotteryItems()
        {
            IEnumerable<ItemShopLotteryItem> src = ItemShopLotteryItems;
            if (!string.IsNullOrWhiteSpace(SearchItemShopLotteryText))
            {
                string q = SearchItemShopLotteryText.Trim();
                src = ItemShopLotteryItems.Where(item =>
                    DisplaySort.Matches(item.RowName, q)
                    || item.Entries.Any(e => DisplaySort.Matches(e.ShopGroupName, q)));
            }
            FilteredItemShopLotteryItems = new ObservableCollection<ItemShopLotteryItem>(
                DisplaySort.ByDisplayName(src, i => i.RowName));
        }

        private bool SaveItemShopCore()
        {
            if (_itemShopCreateAsset == null || _itemShopLotteryAsset == null)
                return false;
            UpdateItemShopCreateAssets();
            UpdateItemShopLotteryAssets();
            AssetVault.Save(_itemShopCreateAsset, ItemShopCreateFile);
            AssetVault.Save(_itemShopLotteryAsset, ItemShopLotteryFile);
            FileManage.WriteJson(ItemShopCreateJson, ItemShopCreateItems);
            FileManage.WriteJson(ItemShopLotteryJson, ItemShopLotteryItems);
            LastSaveTime = DateTime.Now;
            return true;
        }

        private void UpdateItemShopCreateAssets()
        {
            if (_itemShopCreateAsset?.Exports[0] is not DataTableExport export) return;
            foreach (var item in ItemShopCreateItems)
            {
                var row = export.Table.Data.FirstOrDefault(x => x.Name.ToString() == item.RowName);
                if (row != null)
                    UpdateItemShopCreateRow(row, item);
            }
        }

        private void UpdateItemShopCreateRow(StructPropertyData row, ItemShopCreateItem item)
        {
            foreach (var prop in row.Value)
            {
                if (prop.Name.ToString() != "productDataArray" || prop is not ArrayPropertyData arr)
                    continue;
                var newList = new List<PropertyData>();
                foreach (var product in item.Products)
                {
                    if (product == null) continue;
                    if (string.IsNullOrWhiteSpace(product.StaticItemId)
                        || product.StaticItemId.Equals("None", StringComparison.OrdinalIgnoreCase))
                        continue;

                    StructPropertyData elem;
                    if (_itemShopProductTemplate != null)
                        elem = (StructPropertyData)KlctManageHelp.CloneProperty(_itemShopProductTemplate, _itemShopCreateAsset);
                    else
                    {
                        elem = new StructPropertyData();
                        elem.Value = new List<PropertyData>();
                    }

                    foreach (var p in elem.Value)
                    {
                        switch (p.Name.ToString())
                        {
                            case "StaticItemId":
                                KlctManageHelp.UpdatePropertyValue(p, product.StaticItemId, _itemShopCreateAsset);
                                break;
                            case "ProductType":
                                KlctManageHelp.UpdatePropertyValue(p, product.ProductType, _itemShopCreateAsset);
                                break;
                            case "OverridePrice":
                                PropertyValues.UpdateInt(p, product.OverridePrice, _itemShopCreateAsset);
                                break;
                            case "ProductNum":
                                PropertyValues.UpdateInt(p, product.ProductNum, _itemShopCreateAsset);
                                break;
                            case "Stock":
                                PropertyValues.UpdateInt(p, product.Stock, _itemShopCreateAsset);
                                break;
                        }
                    }
                    newList.Add(elem);
                }
                arr.Value = newList.ToArray();
            }
        }

        private void UpdateItemShopLotteryAssets()
        {
            if (_itemShopLotteryAsset?.Exports[0] is not DataTableExport export) return;
            foreach (var item in ItemShopLotteryItems)
            {
                var row = export.Table.Data.FirstOrDefault(x => x.Name.ToString() == item.RowName);
                if (row != null)
                    UpdateItemShopLotteryRow(row, item);
            }
        }

        private void UpdateItemShopLotteryRow(StructPropertyData row, ItemShopLotteryItem item)
        {
            foreach (var prop in row.Value)
            {
                if (prop.Name.ToString() != "lotteryDataArray" || prop is not ArrayPropertyData arr)
                    continue;
                var newList = new List<PropertyData>();
                foreach (var entry in item.Entries)
                {
                    if (entry == null) continue;
                    if (string.IsNullOrWhiteSpace(entry.ShopGroupName)
                        || entry.ShopGroupName.Equals("None", StringComparison.OrdinalIgnoreCase))
                        continue;

                    StructPropertyData elem;
                    if (_itemShopLotteryEntryTemplate != null)
                        elem = (StructPropertyData)KlctManageHelp.CloneProperty(_itemShopLotteryEntryTemplate, _itemShopLotteryAsset);
                    else
                    {
                        elem = new StructPropertyData();
                        elem.Value = new List<PropertyData>();
                    }

                    foreach (var p in elem.Value)
                    {
                        switch (p.Name.ToString())
                        {
                            case "ShopGroupName":
                                KlctManageHelp.UpdatePropertyValue(p, entry.ShopGroupName, _itemShopLotteryAsset);
                                break;
                            case "Weight":
                                PropertyValues.UpdateInt(p, entry.Weight, _itemShopLotteryAsset);
                                break;
                        }
                    }
                    newList.Add(elem);
                }
                arr.Value = newList.ToArray();
            }
        }

        private void AddItemShopProduct()
        {
            if (SelectedItemShopCreateItem == null) return;
            SelectedItemShopCreateItem.Products.Insert(0, new ItemShopProductItem
            {
                StaticItemId = "None",
                ProductType = "Normal",
                OverridePrice = "0",
                ProductNum = "1",
                Stock = "0"
            });
        }

        private void RemoveItemShopProduct(ItemShopProductItem item)
        {
            if (SelectedItemShopCreateItem == null || item == null) return;
            SelectedItemShopCreateItem.Products.Remove(item);
        }

        private void AddItemShopLotteryEntry()
        {
            if (SelectedItemShopLotteryItem == null) return;
            string defaultGroup = ItemShopCreateItems.FirstOrDefault()?.RowName ?? "None";
            SelectedItemShopLotteryItem.Entries.Insert(0, new ItemShopLotteryEntry
            {
                ShopGroupName = defaultGroup,
                Weight = "100"
            });
        }

        private void RemoveItemShopLotteryEntry(ItemShopLotteryEntry item)
        {
            if (SelectedItemShopLotteryItem == null || item == null) return;
            SelectedItemShopLotteryItem.Entries.Remove(item);
        }

        private void RestoreItemShop()
        {
            var result = MessageBox.Show("还原后编辑过的物品商店数据会丢失。",
                "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                FileManage.RestoreModule(ModuleId.ItemShop);
                LoadItemShopData();
                MessageBox.Show("还原成功", "还原完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}

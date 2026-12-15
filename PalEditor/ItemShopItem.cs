using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PalEditor
{
    /// <summary>物品商店商品类型下拉项。</summary>
    public class ItemShopProductTypeOption
    {
        public string Id { get; set; }
        public string DisplayName { get; set; }
    }

    /// <summary>物品商店商品条目（PalItemShopCreateDataStruct）。</summary>
    public class ItemShopProductItem : INotifyPropertyChanged
    {
        private string _staticItemId = "None";
        public string StaticItemId
        {
            get => _staticItemId;
            set => Set(ref _staticItemId, value);
        }

        private string _productType = "Normal";
        /// <summary>存表用短枚举名：Normal / OnlyPurchaseOne / Skin。</summary>
        public string ProductType
        {
            get => _productType;
            set => Set(ref _productType, value);
        }

        private string _overridePrice = "0";
        public string OverridePrice
        {
            get => _overridePrice;
            set => Set(ref _overridePrice, value);
        }

        private string _productNum = "1";
        public string ProductNum
        {
            get => _productNum;
            set => Set(ref _productNum, value);
        }

        private string _stock = "0";
        public string Stock
        {
            get => _stock;
            set => Set(ref _stock, value);
        }

        public string DisplayName => ItemInfo.GetDisplayName(_staticItemId);

        /// <summary>物品静态默认价（来自 DA_StaticItemDataAsset.Price）。</summary>
        public string DefaultPriceText
        {
            get
            {
                var p = ItemInfo.GetDefaultPrice(_staticItemId);
                return p.HasValue ? p.Value.ToString() : "—";
            }
        }

        /// <summary>
        /// 游戏内实际售价提示：OverridePrice&gt;0 用覆盖价，否则用默认价。
        /// </summary>
        public string PriceHint
        {
            get
            {
                if (int.TryParse(_overridePrice, out int ov) && ov > 0)
                    return $"实际售价 {ov}（覆盖）";
                var def = ItemInfo.GetDefaultPrice(_staticItemId);
                return def.HasValue ? $"实际售价 {def.Value}（默认）" : "实际售价 —（无默认价）";
            }
        }

        protected bool Set<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            if (propertyName == nameof(StaticItemId))
            {
                OnPropertyChanged(nameof(DisplayName));
                OnPropertyChanged(nameof(DefaultPriceText));
                OnPropertyChanged(nameof(PriceHint));
            }
            else if (propertyName == nameof(OverridePrice))
            {
                OnPropertyChanged(nameof(PriceHint));
            }
            return true;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>物品商店创建行（DT_ItemShopCreateData_Common）。</summary>
    public class ItemShopCreateItem : INotifyPropertyChanged
    {
        public string RowName { get; set; }

        public ObservableCollection<ItemShopProductItem> Products { get; set; }
            = new ObservableCollection<ItemShopProductItem>();

        public string DisplayText => RowName;

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>物品商店抽选条目（PalItemShopLotteryDataStruct）。</summary>
    public class ItemShopLotteryEntry : INotifyPropertyChanged
    {
        private string _shopGroupName = "None";
        public string ShopGroupName
        {
            get => _shopGroupName;
            set => Set(ref _shopGroupName, value);
        }

        private string _weight = "100";
        public string Weight
        {
            get => _weight;
            set => Set(ref _weight, value);
        }

        protected bool Set<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>物品商店抽选表行（DT_ItemShopLotteryData_Common）。</summary>
    public class ItemShopLotteryItem : INotifyPropertyChanged
    {
        public string RowName { get; set; }

        public ObservableCollection<ItemShopLotteryEntry> Entries { get; set; }
            = new ObservableCollection<ItemShopLotteryEntry>();

        public string DisplayText => RowName;

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

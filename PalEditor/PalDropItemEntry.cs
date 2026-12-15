using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PalEditor
{
    /// <summary>
    /// 帕鲁掉落物品的单条记录（每个帕鲁最多 10 条，Index = 1..10）。
    /// ItemId 为物品内部 ID（如 "Wool"），空/未配置为 "None"。
    /// </summary>
    public class PalDropItemEntry : INotifyPropertyChanged
    {
        public int Index { get; set; }

        private string _itemId = "None";
        public string ItemId
        {
            get => _itemId;
            set
            {
                _itemId = string.IsNullOrWhiteSpace(value) ? "None" : value.Trim();
                OnPropertyChanged();
                OnPropertyChanged(nameof(DisplayName));
            }
        }

        public string DisplayName => ItemInfo.GetDisplayName(_itemId);

        private string _rate = "0";
        public string Rate
        {
            get => _rate;
            set { _rate = value; OnPropertyChanged(); }
        }

        private string _min = "0";
        public string Min
        {
            get => _min;
            set { _min = value; OnPropertyChanged(); }
        }

        private string _max = "0";
        public string Max
        {
            get => _max;
            set { _max = value; OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

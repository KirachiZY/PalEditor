using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PalEditor
{
    /// <summary>商店帕鲁ID条目（CharacterIDArray 单个元素，可增删改）。</summary>
    public class ShopPalIdItem : INotifyPropertyChanged
    {
        private string _palId = "None";
        public string PalId
        {
            get => _palId;
            set => Set(ref _palId, value);
        }

        public string DisplayName => PalInfo.GetDisplayName(_palId);

        protected bool Set<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            OnPropertyChanged(nameof(DisplayName));
            return true;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// 商店编辑模型（DT_PalShopCreateData 单行）。
    /// RowName 为键（固定不可编辑）；可编辑项：
    /// MaxLostPalNum（最大丢失帕鲁回收数量）、CharacterNum（最大随机帕鲁数量）、
    /// MinCharacterLevel（商店帕鲁最低等级）、MaxCharacterLevel（最高等级）、
    /// CharacterIds（帕鲁ID列表，可增删改）。
    /// </summary>
    public class PalShopItem : INotifyPropertyChanged
    {
        // 键（固定不可编辑）
        public string RowName { get; set; }

        private string _maxLostPalNum = "0";
        public string MaxLostPalNum
        {
            get => _maxLostPalNum;
            set => Set(ref _maxLostPalNum, value);
        }

        private string _characterNum = "0";
        public string CharacterNum
        {
            get => _characterNum;
            set => Set(ref _characterNum, value);
        }

        private string _minCharacterLevel = "0";
        public string MinCharacterLevel
        {
            get => _minCharacterLevel;
            set => Set(ref _minCharacterLevel, value);
        }

        private string _maxCharacterLevel = "0";
        public string MaxCharacterLevel
        {
            get => _maxCharacterLevel;
            set => Set(ref _maxCharacterLevel, value);
        }

        public ObservableCollection<ShopPalIdItem> CharacterIds { get; set; } = new ObservableCollection<ShopPalIdItem>();

        public string DisplayText => RowName;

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
}

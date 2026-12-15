using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PalEditor
{
    public class CombiUniqueItem : INotifyPropertyChanged
    {
        public string RowName { get; set; }

        /// <summary>列表展示：中文名优先，便于检索。</summary>
        public string DisplayText =>
            $"{PalInfo.GetDisplayName(ParentTribeB)} + {PalInfo.GetDisplayName(ParentTribeA)} → {PalInfo.GetDisplayName(ChildCharacterID)}";

        private string _parentTribeA;
        public string ParentTribeA
        {
            get => _parentTribeA?.Replace("EPalTribeID::", "");
            set
            {
                _parentTribeA = !string.IsNullOrEmpty(value) && !value.StartsWith("EPalTribeID::") ? "EPalTribeID::" + value : value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DisplayText));
            }
        }

        private string _parentGenderA;
        public string ParentGenderA
        {
            get => _parentGenderA;
            set { _parentGenderA = value; OnPropertyChanged(); }
        }

        private string _parentTribeB;
        public string ParentTribeB
        {
            get => _parentTribeB?.Replace("EPalTribeID::", "");
            set
            {
                _parentTribeB = !string.IsNullOrEmpty(value) && !value.StartsWith("EPalTribeID::") ? "EPalTribeID::" + value : value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DisplayText));
            }
        }

        private string _parentGenderB;
        public string ParentGenderB
        {
            get => _parentGenderB;
            set { _parentGenderB = value; OnPropertyChanged(); }
        }

        private string _childCharacterID;
        public string ChildCharacterID
        {
            get => _childCharacterID;
            set
            {
                _childCharacterID = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(DisplayText));
            }
        }

        // 用于JSON序列化的属性，保持原始数据格式
        public string ParentTribeAOriginal
        {
            get => _parentTribeA;
            set => _parentTribeA = value;
        }

        public string ParentTribeBOriginal
        {
            get => _parentTribeB;
            set => _parentTribeB = value;
        }

        public event PropertyChangedEventHandler PropertyChanged;

        protected virtual void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

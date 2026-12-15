using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Newtonsoft.Json;

namespace PalEditor
{
    /// <summary>
    /// 科技解锁数组（UnlockBuildObjects / UnlockItemRecipes）中的单个引用条目。
    /// Id 为建筑内部 ID（MapObjectId）或物品/配方内部 ID；空/未配置为 "None"。
    /// </summary>
    public class TechRefEntry : INotifyPropertyChanged
    {
        private string _id = "None";
        public string Id
        {
            get => _id;
            set { _id = string.IsNullOrWhiteSpace(value) ? "None" : value.Trim(); OnPropertyChanged(); }
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    /// <summary>
    /// 科技点数编辑模型（DT_TechnologyRecipeUnlock_Common 单行）。
    /// RowName 为键（固定不可编辑，对应科技配方 ID）。
    /// 可编辑：Cost（花费点数）、LevelCap（解锁等级）、RequireTechnology（需要的科技）、
    /// IsBossTechnology（是否 Boss 科技）、UnlockBuildObjects（解锁建筑）、UnlockItemRecipes（解锁物品/配方）。
    /// </summary>
    public class TechItem : INotifyPropertyChanged
    {
        // 键（固定不可编辑）
        public string RowName { get; set; }

        /// <summary>
        /// 科技展示名称（只读，仅供显示，不可编辑）。
        /// 规则：若解锁建筑数组有值，则直接用其中第一个元素的名称作为展示名；
        /// 否则回退到科技中文名（文本表 / 物品名解析），再回退到行名。
        /// </summary>
        [JsonIgnore]
        public string DisplayName
        {
            get
            {
                var firstBuilding = UnlockBuildObjects
                    .FirstOrDefault(b => !string.IsNullOrWhiteSpace(b.Id) && b.Id != "None");
                if (firstBuilding != null)
                    return MapObjectInfo.GetDisplayName(firstBuilding.Id);
                return TechInfo.GetDisplayName(RowName);
            }
        }

        private string _cost = "0";
        public string Cost { get => _cost; set => Set(ref _cost, value); }

        // 解锁等级
        private string _levelCap = "1";
        public string LevelCap { get => _levelCap; set => Set(ref _levelCap, value); }

        // 需要的科技（引用其它科技行名；空为 "None"）
        private string _requireTechnology = "None";
        public string RequireTechnology
        {
            get => _requireTechnology;
            set { Set(ref _requireTechnology, string.IsNullOrWhiteSpace(value) ? "None" : value.Trim()); }
        }

        // 是否 Boss 科技
        private bool _isBossTechnology;
        public bool IsBossTechnology { get => _isBossTechnology; set => Set(ref _isBossTechnology, value); }

        // 解锁建筑列表
        public ObservableCollection<TechRefEntry> UnlockBuildObjects { get; } = new ObservableCollection<TechRefEntry>();
        // 解锁物品/配方列表
        public ObservableCollection<TechRefEntry> UnlockItemRecipes { get; } = new ObservableCollection<TechRefEntry>();

        [JsonIgnore] public ICommand AddBuildObjectCommand { get; }
        [JsonIgnore] public ICommand AddItemRecipeCommand { get; }
        [JsonIgnore] public ICommand RemoveBuildObjectCommand { get; }
        [JsonIgnore] public ICommand RemoveItemRecipeCommand { get; }

        public TechItem()
        {
            AddBuildObjectCommand = new RelayCommand(() => UnlockBuildObjects.Add(new TechRefEntry()));
            AddItemRecipeCommand = new RelayCommand(() => UnlockItemRecipes.Add(new TechRefEntry()));
            RemoveBuildObjectCommand = new RelayCommand<TechRefEntry>(e => { if (e != null) UnlockBuildObjects.Remove(e); });
            RemoveItemRecipeCommand = new RelayCommand<TechRefEntry>(e => { if (e != null) UnlockItemRecipes.Remove(e); });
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
}

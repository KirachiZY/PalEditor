using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PalEditor
{
    /// <summary>
    /// 建筑编辑模型（DT_BuildObjectDataTable_Common 单行）。
    /// RowName 即 MapObjectId，为键（固定不可编辑，以中文名为展示基准）。
    /// 可编辑项见各属性；建筑材料的“物品名”参考帕鲁掉落物品编辑（下拉模糊搜索）。
    /// </summary>
    public class BuildObjectItem : INotifyPropertyChanged
    {
        // 键（固定不可编辑）
        public string RowName { get; set; }

        public string DisplayName => MapObjectInfo.GetDisplayName(RowName);

        // 需要工作量
        private string _requiredBuildWorkAmount = "0";
        public string RequiredBuildWorkAmount
        {
            get => _requiredBuildWorkAmount;
            set => Set(ref _requiredBuildWorkAmount, value);
        }

        // 材料 1-4
        private string _material1Id = "None";
        public string Material1Id { get => _material1Id; set => Set(ref _material1Id, value); }
        private string _material1Count = "0";
        public string Material1Count { get => _material1Count; set => Set(ref _material1Count, value); }

        private string _material2Id = "None";
        public string Material2Id { get => _material2Id; set => Set(ref _material2Id, value); }
        private string _material2Count = "0";
        public string Material2Count { get => _material2Count; set => Set(ref _material2Count, value); }

        private string _material3Id = "None";
        public string Material3Id { get => _material3Id; set => Set(ref _material3Id, value); }
        private string _material3Count = "0";
        public string Material3Count { get => _material3Count; set => Set(ref _material3Count, value); }

        private string _material4Id = "None";
        public string Material4Id { get => _material4Id; set => Set(ref _material4Id, value); }
        private string _material4Count = "0";
        public string Material4Count { get => _material4Count; set => Set(ref _material4Count, value); }

        // 建造经验倍率
        private string _buildExpRate = "0";
        public string BuildExpRate
        {
            get => _buildExpRate;
            set => Set(ref _buildExpRate, value);
        }

        // Boss 区域建造最大数量（石板最大数量）
        private string _maxBuildCountInRaidBossArea = "0";
        public string MaxBuildCountInRaidBossArea
        {
            get => _maxBuildCountInRaidBossArea;
            set => Set(ref _maxBuildCountInRaidBossArea, value);
        }

        // 只能在终端内建造
        private bool _bIsInstallOnlyOnBase;
        public bool BIsInstallOnlyOnBase
        {
            get => _bIsInstallOnlyOnBase;
            set => Set(ref _bIsInstallOnlyOnBase, value);
        }

        // 只能在室内建造
        private bool _bIsInstallOnlyInDoor;
        public bool BIsInstallOnlyInDoor
        {
            get => _bIsInstallOnlyInDoor;
            set => Set(ref _bIsInstallOnlyInDoor, value);
        }

        // 据点内最大数量
        private string _installMaxNumInBaseCamp = "0";
        public string InstallMaxNumInBaseCamp
        {
            get => _installMaxNumInBaseCamp;
            set => Set(ref _installMaxNumInBaseCamp, value);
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

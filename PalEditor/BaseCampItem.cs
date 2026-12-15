using System;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace PalEditor
{
    /// <summary>
    /// 基地编辑模型：UI 层面将两个 uasset 按“终端等级(Level)”合并展示。
    /// - DT_BaseCampLevelData：终端等级 / 最大帕鲁数量 / 最大基地数量倍率
    /// - DT_BaseCampTask：物品1/2/3 需求量（BuildObjectNum1/2/3）
    /// Level 为键（固定不可编辑），保存时分别写回两个 uasset。
    /// </summary>
    public class BaseCampItem : INotifyPropertyChanged
    {
        // 键（固定不可编辑）
        public int Level { get; set; }

        // 来自 DT_BaseCampLevelData
        private string _workerMaxNum = "";
        public string WorkerMaxNum
        {
            get => _workerMaxNum;
            set => Set(ref _workerMaxNum, value);
        }

        private string _baseCampMaxNumInGuild = "";
        public string BaseCampMaxNumInGuild
        {
            get => _baseCampMaxNumInGuild;
            set => Set(ref _baseCampMaxNumInGuild, value);
        }

        // 来自 DT_BaseCampTask
        private string _buildObject1 = "None";
        public string BuildObject1
        {
            get => _buildObject1;
            set => Set(ref _buildObject1, value);
        }

        private string _buildObjectNum1 = "";
        public string BuildObjectNum1
        {
            get => _buildObjectNum1;
            set => Set(ref _buildObjectNum1, value);
        }

        private string _buildObject2 = "None";
        public string BuildObject2
        {
            get => _buildObject2;
            set => Set(ref _buildObject2, value);
        }

        private string _buildObjectNum2 = "";
        public string BuildObjectNum2
        {
            get => _buildObjectNum2;
            set => Set(ref _buildObjectNum2, value);
        }

        private string _buildObject3 = "None";
        public string BuildObject3
        {
            get => _buildObject3;
            set => Set(ref _buildObject3, value);
        }

        private string _buildObjectNum3 = "";
        public string BuildObjectNum3
        {
            get => _buildObjectNum3;
            set => Set(ref _buildObjectNum3, value);
        }

        public string DisplayText => $"终端等级 {Level}";

        protected bool Set<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        protected virtual void OnPropertyChanged(string propertyName)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }
    }
}

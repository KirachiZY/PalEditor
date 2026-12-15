using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Windows;
using PalEditor.Util;

namespace PalEditor
{
    /// <summary>
    /// 批量导出 Pak 的选择对话框：列出所有内容分类供勾选，并选择打包方式。
    /// 「怪物分布」等 SoloOnly 分类在合并打包模式下不可勾选。
    /// </summary>
    public partial class BatchExportWindow : Window, INotifyPropertyChanged
    {
        /// <summary>勾选项（与 PakBatch 一一对应）</summary>
        public ObservableCollection<BatchCheckItem> Items { get; } = new ObservableCollection<BatchCheckItem>();

        private bool _mergePack = true;
        /// <summary>合并打包（单个 pak）</summary>
        public bool MergePack
        {
            get => _mergePack;
            set
            {
                if (_mergePack == value) return;
                _mergePack = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(SplitPack));
                RefreshSoloOnlyAvailability();
            }
        }

        /// <summary>分别打包（每类一个 pak，即分批）</summary>
        public bool SplitPack
        {
            get => !MergePack;
            set => MergePack = !value;
        }

        private readonly List<PakBatch> _allBatches;

        public BatchExportWindow(List<PakBatch> batches)
        {
            InitializeComponent();
            _allBatches = batches ?? new List<PakBatch>();
            foreach (var batch in _allBatches)
            {
                Items.Add(new BatchCheckItem
                {
                    Name = batch.SoloOnly ? batch.Name + "（仅单独打包）" : batch.Name,
                    IsSelected = !batch.SoloOnly,
                    IsEnabled = !batch.SoloOnly || !MergePack,
                    Batch = batch
                });
            }
            DataContext = this;
            RefreshSoloOnlyAvailability();
        }

        private void RefreshSoloOnlyAvailability()
        {
            foreach (var item in Items)
            {
                if (item.Batch == null || !item.Batch.SoloOnly) continue;
                if (MergePack)
                {
                    item.IsSelected = false;
                    item.IsEnabled = false;
                }
                else
                {
                    item.IsEnabled = true;
                }
            }
        }

        /// <summary>返回用户勾选的批次列表</summary>
        public List<PakBatch> GetSelectedBatches()
            => Items.Where(i => i.IsSelected).Select(i => i.Batch).ToList();

        private void ExportButton_Click(object sender, RoutedEventArgs e)
        {
            if (!Items.Any(i => i.IsSelected))
            {
                MessageBox.Show("请至少选择一个要导出的分类。", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (MergePack && Items.Any(i => i.IsSelected && i.Batch != null && i.Batch.SoloOnly))
            {
                MessageBox.Show("「怪物分布」等分类不能合并打包", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            DialogResult = true;
        }

        private void CancelButton_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
        }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }

    /// <summary>对话框中的单个勾选项</summary>
    public class BatchCheckItem : INotifyPropertyChanged
    {
        private string _name;
        private bool _isSelected;
        private bool _isEnabled = true;

        public string Name
        {
            get => _name;
            set { _name = value; OnPropertyChanged(); }
        }

        public bool IsSelected
        {
            get => _isSelected;
            set { _isSelected = value; OnPropertyChanged(); }
        }

        public bool IsEnabled
        {
            get => _isEnabled;
            set { _isEnabled = value; OnPropertyChanged(); }
        }

        public PakBatch Batch { get; set; }

        public event PropertyChangedEventHandler PropertyChanged;
        private void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

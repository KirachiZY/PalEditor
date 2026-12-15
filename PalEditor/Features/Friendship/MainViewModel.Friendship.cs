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
    /// 亲密度等级表的增删和保存。
    /// </summary>
    public partial class MainViewModel
    {
        // 点数编辑（亲密度）
        private UAsset _friendshipAsset;

        // 点数编辑（亲密度）
        public ObservableCollection<FriendshipItem> FriendshipItems { get; set; } = new ObservableCollection<FriendshipItem>();

        private ObservableCollection<FriendshipItem> _filteredFriendshipItems = new ObservableCollection<FriendshipItem>();

        public ObservableCollection<FriendshipItem> FilteredFriendshipItems
        {
            get => _filteredFriendshipItems;
            set { _filteredFriendshipItems = value; OnPropertyChanged(); }
        }

        public bool HasSelectedFriendshipItem => SelectedFriendshipItem != null;
        private FriendshipItem _selectedFriendshipItem;

        public FriendshipItem SelectedFriendshipItem
        {
            get => _selectedFriendshipItem;
            set
            {
                if (_selectedFriendshipItem != value)
                {
                    _selectedFriendshipItem = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasSelectedFriendshipItem));
                }
            }
        }

        private void LoadFriendshipData()
        {
            _friendshipAsset = AssetVault.Load(FriendshipFile, _map);
            FriendshipItems.Clear();
            if (_friendshipAsset?.Exports != null)
            {
                foreach (var exportItem in _friendshipAsset.Exports)
                {
                    if (exportItem is DataTableExport dataTableExport)
                    {
                        foreach (var row in dataTableExport.Table.Data)
                        {
                            var item = ConvertFriendshipRow(row);
                            if (item != null)
                                FriendshipItems.Add(item);
                        }
                    }
                }
            }
            FilteredFriendshipItems = new ObservableCollection<FriendshipItem>(FriendshipItems);
            RenumberFriendshipRanks();
        }

        private FriendshipItem ConvertFriendshipRow(StructPropertyData row)
        {
            var item = new FriendshipItem { RowName = row.Name.ToString() };
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "FriendshipRank":
                        if (prop is IntPropertyData ipRank) item.FriendshipRank = ipRank.Value.ToString();
                        break;
                    case "RequiredPoint":
                        if (prop is IntPropertyData ipPoint) item.RequiredPoint = ipPoint.Value.ToString();
                        break;
                }
            }
            return item;
        }

        /// <summary>
        /// 亲密度等级按列表顺序自动生成，以数据表真实起始等级（-3）为基准依次递增，
        /// 保证与数据表一致且不可手工编辑。
        /// </summary>
        private void RenumberFriendshipRanks()
        {
            if (FriendshipItems.Count == 0) return;
            // 以首项的真实等级作为起点（原始数据从 -3 开始），后续依次 +1 连续排列
            int start = -3;
            if (int.TryParse(FriendshipItems[0].FriendshipRank, out int s))
                start = s;
            for (int i = 0; i < FriendshipItems.Count; i++)
                FriendshipItems[i].FriendshipRank = (start + i).ToString();
        }

        /// <summary>
        /// 失去焦点时校验单个亲密度条目的“需要的亲密值”：若其数值小于上一项（或无有效整数），
        /// 则自动修正为「上一项 + 1」，保证严格递增。第一项无前置，跳过。
        /// </summary>
        public void CorrectFriendshipRequiredPoint(FriendshipItem item)
        {
            int idx = FriendshipItems.IndexOf(item);
            if (idx <= 0) return;
            var prev = FriendshipItems[idx - 1];
            if (!int.TryParse(prev.RequiredPoint, out int prevPoint)) return;
            if (!int.TryParse(item.RequiredPoint, out int cur) || cur <= prevPoint)
                item.RequiredPoint = (prevPoint + 1).ToString();
        }

        private bool SaveFriendshipCore()
        {
            // 保存前校验：所需点数必须严格递增
            int prev = int.MinValue;
            foreach (var item in FriendshipItems)
            {
                if (!int.TryParse(item.RequiredPoint, out int cur))
                {
                    MessageBox.Show($"行 '{item.RowName}' 的所需点数不是有效整数，无法保存。",
                        "保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
                if (cur <= prev)
                {
                    MessageBox.Show($"所需点数必须严格递增。\n行 '{item.RowName}'（{cur}）不大于上一行（{prev}），无法保存。",
                        "保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
                    return false;
                }
                prev = cur;
            }

            UpdateFriendshipAssets();
            AssetVault.Save(_friendshipAsset, FriendshipFile);
            FileManage.WriteJson(FriendshipJson, FriendshipItems);
            LastSaveTime = DateTime.Now;
            return true;
        }

        private void UpdateFriendshipAssets()
        {
            if (_friendshipAsset.Exports[0] is not DataTableExport export) return;
            var data = export.Table.Data;

            // 1. 更新匹配项；未在内存列表中的行标记为待删除
            var toRemove = new List<StructPropertyData>();
            foreach (var row in data)
            {
                var item = FriendshipItems.FirstOrDefault(i => i.RowName == row.Name.ToString());
                if (item != null)
                    UpdateFriendshipRow(row, item);
                else
                    toRemove.Add(row);
            }
            foreach (var row in toRemove)
                data.Remove(row);

            // 2. 新增内存中有、但资产里还没有的行
            var template = data.FirstOrDefault();
            if (template != null)
            {
                foreach (var item in FriendshipItems)
                {
                    if (data.All(r => r.Name.ToString() != item.RowName))
                    {
                        var newRow = KlctManageHelp.CloneStructRow(template, item.RowName, _friendshipAsset);
                        UpdateFriendshipRow(newRow, item);
                        data.Add(newRow);
                    }
                }
            }
        }

        private void UpdateFriendshipRow(StructPropertyData row, FriendshipItem item)
        {
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "FriendshipRank":
                        KlctManageHelp.UpdatePropertyValue(prop, item.FriendshipRank, _friendshipAsset);
                        break;
                    case "RequiredPoint":
                        KlctManageHelp.UpdatePropertyValue(prop, item.RequiredPoint, _friendshipAsset);
                        break;
                }
            }
        }

        private void AddFriendship()
        {
            // 固定末尾新增：新等级 = 当前最大等级 + 1，行名按 Friendship_Rank_<等级> 生成
            int maxRank = -99;
            int lastPoint = 0;
            foreach (var item in FriendshipItems)
            {
                if (int.TryParse(item.FriendshipRank, out int r) && r > maxRank)
                    maxRank = r;
                if (int.TryParse(item.RequiredPoint, out int p))
                    lastPoint = p;
            }
            int newRank = maxRank + 1;
            var newItem = new FriendshipItem
            {
                RowName = "Friendship_Rank_" + newRank,
                FriendshipRank = newRank.ToString(),
                RequiredPoint = (lastPoint + 50000).ToString()
            };
            FriendshipItems.Add(newItem);
            RenumberFriendshipRanks();
            FilteredFriendshipItems = new ObservableCollection<FriendshipItem>(FriendshipItems);
            SelectedFriendshipItem = newItem;
        }

        private void DeleteFriendship()
        {
            // 固定末尾删除：始终删除列表最后一项（最高等级）
            if (FriendshipItems.Count == 0) return;
            var last = FriendshipItems[FriendshipItems.Count - 1];
            var result = MessageBox.Show(
                $"将从末尾删除等级 '{last.FriendshipRank}'（{last.RowName}）。确定吗？",
                "确认删除", MessageBoxButton.YesNo, MessageBoxImage.Question);
            if (result == MessageBoxResult.Yes)
            {
                FriendshipItems.RemoveAt(FriendshipItems.Count - 1);
                RenumberFriendshipRanks();
                FilteredFriendshipItems = new ObservableCollection<FriendshipItem>(FriendshipItems);
                SelectedFriendshipItem = null;
                MessageBox.Show("末尾亲密度条目已删除！", "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void RestoreFriendship()
        {
            var result = MessageBox.Show("还原后编辑过的亲密度数据会丢失。",
                "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                FileManage.RestoreModule(ModuleId.Friendship);
                LoadFriendshipData();
                MessageBox.Show("还原成功", "还原完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}

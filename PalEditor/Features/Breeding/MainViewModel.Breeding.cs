using System.Collections.ObjectModel;
using System.Windows.Threading;
using System.Windows;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI.UnrealTypes;
using UAssetAPI;
using static PalEditor.AssetCatalog;
using static PalEditor.SnapshotPaths;

namespace PalEditor
{
    /// <summary>
    /// 特殊配种表的查询、增删与回写，父母与子代通过帕鲁 ID 关联。
    /// </summary>
    public partial class MainViewModel
    {
        // 特殊配种
        private UAsset _combiUniqueAsset;

        public bool HasSelectedCombiUniqueItem => SelectedCombiUniqueItem != null;
        private CombiUniqueItem _selectedCombiUniqueItem;

        public CombiUniqueItem SelectedCombiUniqueItem
        {
            get => _selectedCombiUniqueItem;
            set
            {
                if (_selectedCombiUniqueItem != value)
                {
                    _selectedCombiUniqueItem = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasSelectedCombiUniqueItem));
                }
            }
        }
        public ObservableCollection<CombiUniqueItem> CombiUniqueItems { get; set; } = new ObservableCollection<CombiUniqueItem>();

        //CombiUnique相关
        private string _searchCombiUniqueText;

        public string SearchCombiUniqueText
        {
            get => _searchCombiUniqueText;
            set
            {
                if (_searchCombiUniqueText != value)
                {
                    _searchCombiUniqueText = value;
                    OnPropertyChanged();
                    FilterCombiUniqueItems();
                }
            }
        }

        private ObservableCollection<CombiUniqueItem> _filteredCombiUniqueItems = new ObservableCollection<CombiUniqueItem>();

        public ObservableCollection<CombiUniqueItem> FilteredCombiUniqueItems
        {
            get => _filteredCombiUniqueItems;
            set
            {
                _filteredCombiUniqueItems = value;
                OnPropertyChanged();
            }
        }

        private void FilterCombiUniqueItems()
        {
            IEnumerable<CombiUniqueItem> src = CombiUniqueItems;
            if (!string.IsNullOrWhiteSpace(SearchCombiUniqueText))
            {
                string kw = SearchCombiUniqueText.Trim();
                src = CombiUniqueItems.Where(item =>
                    ContainsCombiSearch(item.ParentTribeA, kw) ||
                    ContainsCombiSearch(item.ParentTribeB, kw) ||
                    ContainsCombiSearch(item.ChildCharacterID, kw) ||
                    DisplaySort.MatchesAny(kw, item.RowName, item.DisplayText));
            }
            FilteredCombiUniqueItems = new ObservableCollection<CombiUniqueItem>(
                DisplaySort.ByDisplayName(src, c => c.DisplayText ?? c.RowName));
        }

        private static bool ContainsCombiSearch(string id, string q)
        {
            if (string.IsNullOrWhiteSpace(q)) return true;
            if (string.IsNullOrEmpty(id)) return false;
            return DisplaySort.Matches(id, q) || DisplaySort.Matches(PalInfo.GetDisplayName(id), q);
        }

        private void AddNewCombiUniqueItem()
        {
            // Find the highest numbered existing RowName to generate the next sequential number
            int nextNumber = 1;
            foreach (var item in CombiUniqueItems)
            {
                if (int.TryParse(item.RowName.Replace("Combi_", ""), out int existingNumber))
                {
                    if (existingNumber >= nextNumber)
                    {
                        nextNumber = existingNumber + 1;
                    }
                }
            }

            var baseN = CombiUniqueItems.Count; // Format as 4-digit number with leading zeros
            var newItem = new CombiUniqueItem
            {
                RowName = baseN + "",
                ParentTribeA = "None",
                ParentGenderA = "EPalGenderType::None",
                ParentTribeB = "None",
                ParentGenderB = "EPalGenderType::None",
                ChildCharacterID = "None"
            };
            CombiUniqueItems.Add(newItem);
            SelectedCombiUniqueItem = newItem;
            Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                var listBox = Application.Current.MainWindow.FindName("CombiUniqueList") as System.Windows.Controls.ListBox;
                listBox?.ScrollIntoView(newItem);
            }), System.Windows.Threading.DispatcherPriority.Render);
        }

        private void LoadCombiUniqueData()
        {
            CombiUniqueItems.Clear();

            if (_combiUniqueAsset?.Exports == null) return;

            foreach (var exportItem in _combiUniqueAsset.Exports)
            {
                if (exportItem is DataTableExport dataTableExport)
                {
                    foreach (var row in dataTableExport.Table.Data)
                    {
                        var item = new CombiUniqueItem { RowName = row.Name.ToString() };

                        foreach (var prop in row.Value)
                        {
                            string propName = prop.Name.ToString();
                            object rawValue = prop.RawValue;
                            string value = rawValue?.ToString() ?? string.Empty;

                            switch (propName)
                            {
                                case "ParentTribeA": item.ParentTribeAOriginal = value; break;
                                case "ParentGenderA": item.ParentGenderA = value; break;
                                case "ParentTribeB": item.ParentTribeBOriginal = value; break;
                                case "ParentGenderB": item.ParentGenderB = value; break;
                                case "ChildCharacterID": item.ChildCharacterID = value; break;
                            }
                        }
                        CombiUniqueItems.Add(item);
                    }
                }
            }

            // 初始化筛选后的配种列表
            FilterCombiUniqueItems();
        }

        private void UpdateCombiUniqueAsset()
        {
            if (_combiUniqueAsset.Exports[0] is not DataTableExport dataTableExport) return;

            foreach (var combiItem in CombiUniqueItems)
            {
                var row = dataTableExport.Table.Data.FirstOrDefault(x => x.Name.ToString() == combiItem.RowName);
                if (row != null)
                {
                    UpdateCombiUniqueRow(row, combiItem);
                }
                else
                {
                    var newRow = CreateNewCombiUniqueRow(combiItem, dataTableExport.Table.Data[0]);
                    dataTableExport.Table.Data.Add(newRow);
                }
            }
        }

        private StructPropertyData CreateNewCombiUniqueRow(CombiUniqueItem item, StructPropertyData template)
        {
            var newRow = new StructPropertyData(FName.FromString(_combiUniqueAsset, item.RowName));
            newRow.StructType = template.StructType;
            newRow.Value = new List<PropertyData>();

            foreach (var prop in template.Value)
            {
                var newProp = PropertyCopies.CreatePropertyCopy(prop);
                UpdateCombiUniqueRowProperty(newProp, item, true);
                newRow.Value.Add(newProp);
            }

            return newRow;
        }

        private void UpdateCombiUniqueRow(StructPropertyData row, CombiUniqueItem item)
        {
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "ParentTribeA":
                        KlctManageHelp.UpdatePropertyValue(prop, item.ParentTribeAOriginal, _combiUniqueAsset);
                        break;
                    case "ParentGenderA":
                        KlctManageHelp.UpdatePropertyValue(prop, item.ParentGenderA, _combiUniqueAsset);
                        break;
                    case "ParentTribeB":
                        KlctManageHelp.UpdatePropertyValue(prop, item.ParentTribeBOriginal, _combiUniqueAsset);
                        break;
                    case "ParentGenderB":
                        KlctManageHelp.UpdatePropertyValue(prop, item.ParentGenderB, _combiUniqueAsset);
                        break;
                    case "ChildCharacterID":
                        KlctManageHelp.UpdatePropertyValue(prop, item.ChildCharacterID, _combiUniqueAsset);
                        break;
                }
            }
        }

        private void UpdateCombiUniqueRowProperty(PropertyData prop, CombiUniqueItem item, bool isAdd)
        {
            string propName = prop.Name.ToString();
            switch (propName)
            {
                case "ParentTribeA":
                    KlctManageHelp.UpdatePropertyValue(prop, item.ParentTribeAOriginal, _combiUniqueAsset);
                    break;
                case "ParentGenderA":
                    KlctManageHelp.UpdatePropertyValue(prop, item.ParentGenderA, _combiUniqueAsset);
                    break;
                case "ParentTribeB":
                    KlctManageHelp.UpdatePropertyValue(prop, item.ParentTribeBOriginal, _combiUniqueAsset);
                    break;
                case "ParentGenderB":
                    KlctManageHelp.UpdatePropertyValue(prop, item.ParentGenderB, _combiUniqueAsset);
                    break;
                case "ChildCharacterID":
                    KlctManageHelp.UpdatePropertyValue(prop, item.ChildCharacterID, _combiUniqueAsset);
                    break;
            }
        }

        // 保存配种数据
        private bool SaveCombiUniqueCore()
        {
            UpdateCombiUniqueAsset();
            AssetVault.Save(_combiUniqueAsset, CombiUniqueParamFile);
            FileManage.WriteJson(CombiUniqueParamJson, CombiUniqueItems);
            LastSaveTime = DateTime.Now;

            // 刷新过滤列表以显示最新数据
            FilterCombiUniqueItems();
            return true;
        }

        private void RestoreCombiUnique()
        {
            var result = MessageBox.Show("还原后编辑过的配种数据会丢失。",
                "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                FileManage.RestoreModule(ModuleId.Breeding);
                _combiUniqueAsset = AssetVault.Load(CombiUniqueParamFile, _map);

                LoadCombiUniqueData();
                MessageBox.Show("还原成功", "还原完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}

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
    /// 技能定义与中文名关联。技能名与词条共用文本索引。
    /// </summary>
    public partial class MainViewModel
    {
        private UAsset _wazaAsset;

        public bool HasSelectedWazaItem => SelectedWazaItem != null;

        private ObservableCollection<WazaItem> _wazaItems = new ObservableCollection<WazaItem>();

        public ObservableCollection<WazaItem> WazaItems
        {
            get => _wazaItems;
            set { _wazaItems = value; OnPropertyChanged(); }
        }
        private WazaItem _selectedWazaItem;

        public WazaItem SelectedWazaItem
        {
            get => _selectedWazaItem;
            set
            {
                if (_selectedWazaItem != value)
                {
                    _selectedWazaItem = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasSelectedWazaItem));
                }
            }
        }

        // 技能属性筛选
        private string _selectedWazaElement = "全部";

        public string SelectedWazaElement
        {
            get => _selectedWazaElement;
            set
            {
                if (_selectedWazaElement != value)
                {
                    _selectedWazaElement = value;
                    OnPropertyChanged();
                    FilterWazaItems();
                }
            }
        }

        private ObservableCollection<WazaItem> _filteredWazaItems = new ObservableCollection<WazaItem>();

        public ObservableCollection<WazaItem> FilteredWazaItems
        {
            get => _filteredWazaItems;
            set
            {
                _filteredWazaItems = value;
                OnPropertyChanged();
            }
        }

        private void FilterWazaItems()
        {
            IEnumerable<WazaItem> src = SelectedWazaElement == "全部"
                ? WazaItems
                : WazaItems.Where(item =>
                    item.Element?.Equals(SelectedWazaElement, StringComparison.OrdinalIgnoreCase) == true);
            FilteredWazaItems = new ObservableCollection<WazaItem>(
                DisplaySort.ByDisplayName(src, w => w.NameText ?? w.WazaType ?? w.RowName));
        }

        private void RestoreWaza()
        {
            var result = MessageBox.Show("还原后编辑过的技能会丢失。",
                "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                FileManage.RestoreModule(ModuleId.Waza);
                // 技能名称依赖前面建立的文本索引。
                _wazaAsset = AssetVault.Load(WazaDataTableFile, _map);
                LoadWazaData();
                LinkRelatedWazaData();
                MessageBox.Show("还原成功", "还原完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private void LoadWazaData()
        {
            WazaItems.Clear();

            if (_wazaAsset?.Exports == null) return;

            foreach (var exportItem in _wazaAsset.Exports)
            {
                if (exportItem is DataTableExport dataTableExport)
                {
                    foreach (var row in dataTableExport.Table.Data)
                    {
                        var item = new WazaItem { RowName = row.Name.ToString() };

                        foreach (var prop in row.Value)
                        {
                            string propName = prop.Name.ToString();
                            object rawValue = prop.RawValue;
                            string value = rawValue?.ToString() ?? string.Empty;
                            if (prop is FloatPropertyData floatProp)
                            {
                                value = floatProp.ToString();
                            }
                            if (prop is DoublePropertyData doubleProp)
                            {
                                value = doubleProp.ToString();
                            }
                            switch (propName)
                            {
                                case "WazaType": item.WazaType = value; break;
                                case "Element": item.Element = value; break;
                                case "Power":
                                    if (int.TryParse(value, out int power))
                                        item.Power = power;
                                    break;
                                case "CameraShake": item.CameraShake = value; break;
                                case "MinRange":
                                    if (int.TryParse(value, out int minRange))
                                        item.MinRange = minRange;
                                    break;
                                case "MaxRange":
                                    if (int.TryParse(value, out int maxRange))
                                        item.MaxRange = maxRange;
                                    break;
                                case "CoolTime":
                                    if (float.TryParse(value, out float coolTime))
                                        item.CoolTime = coolTime;
                                    break;
                                case "EffectType1": item.EffectType1 = value; break;
                                case "EffectValue1":
                                    if (int.TryParse(value, out int effectValue1))
                                        item.EffectValue1 = effectValue1;
                                    break;
                                case "EffectType2": item.EffectType2 = value; break;
                                case "EffectValue2":
                                    if (int.TryParse(value, out int effectValue2))
                                        item.EffectValue2 = effectValue2;
                                    break;
                            }
                        }
                        WazaItems.Add(item);
                    }
                }
            }

            // 初始化筛选后的技能列表
            FilterWazaItems();
        }

        private void LinkRelatedWazaData()
        {
            // 行键不随显示语言改变。复用大小写无关的索引，避免每项技能遍历整张文本表。
            var names = IndexTextRows(_nameTextList);
            foreach (var item in WazaItems)
            {
                item.NameText = names.TryGetValue("ACTION_SKILL_" + item.WazaType, out var entry)
                    ? entry.Text ?? item.WazaType : item.WazaType;
            }
        }

        private void UpdateWazaAsset()
        {
            if (_wazaAsset.Exports[0] is not DataTableExport dataTableExport) return;

            foreach (var wazaItem in WazaItems)
            {
                var row = dataTableExport.Table.Data.FirstOrDefault(x => x.Name.ToString() == wazaItem.RowName);
                if (row != null)
                {
                    UpdateWazaRow(row, wazaItem);
                }
            }
        }

        private void UpdateWazaRow(StructPropertyData row, WazaItem item)
        {
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "Element":
                        KlctManageHelp.UpdatePropertyValue(prop, item.Element, _wazaAsset);
                        break;
                    case "Power":
                        KlctManageHelp.UpdatePropertyValue(prop, item.Power, _wazaAsset);
                        break;
                    case "DisplayPower":
                        KlctManageHelp.UpdatePropertyValue(prop, item.Power, _wazaAsset);
                        break;
                    case "CameraShake":
                        KlctManageHelp.UpdatePropertyValue(prop, item.CameraShake, _wazaAsset);
                        break;
                    case "MinRange":
                        KlctManageHelp.UpdatePropertyValue(prop, item.MinRange, _wazaAsset);
                        break;
                    case "MaxRange":
                        KlctManageHelp.UpdatePropertyValue(prop, item.MaxRange, _wazaAsset);
                        break;
                    case "CoolTime":
                        KlctManageHelp.UpdatePropertyValue(prop, item.CoolTime, _wazaAsset);
                        break;
                    case "EffectType1":
                        KlctManageHelp.UpdatePropertyValue(prop, item.EffectType1, _wazaAsset);
                        break;
                    case "EffectValue1":
                        KlctManageHelp.UpdatePropertyValue(prop, item.EffectValue1, _wazaAsset);
                        break;
                    case "EffectType2":
                        KlctManageHelp.UpdatePropertyValue(prop, item.EffectType2, _wazaAsset);
                        break;
                    case "EffectValue2":
                        KlctManageHelp.UpdatePropertyValue(prop, item.EffectValue2, _wazaAsset);
                        break;
                }
            }
        }

        // 添加技能保存方法
        private bool SaveWazaCore()
        {
            UpdateWazaAsset();
            AssetVault.Save(_wazaAsset, WazaDataTableFile);
            FileManage.WriteJson(WazaDataTableJson, WazaItems);
            LastSaveTime = DateTime.Now;
            return true;
        }
    }
}

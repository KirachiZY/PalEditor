using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.Unversioned;
using UAssetAPI;
using static PalEditor.AssetCatalog;

namespace PalEditor
{
    /// <summary>
    /// 普通词条的读取、文本关联和还原。伙伴被动也引用同一张主表。
    /// </summary>
    public partial class MainViewModel
    {
        private UAsset _mainAsset;
        private UAsset _priceTableAsset;
        private UAsset _descTextAsset;
        private UAsset _nameTextAsset;

        // 词条数据为主要数据做一下绑定，次要数据在保存的时候同步。
        private ObservableCollection<PassiveItem> _items = new();

        public ObservableCollection<PassiveItem> Items
        {
            get => _items;
            set { _items = value; OnPropertyChanged(); }
        }

        public List<PriceTableItem> _priceTable = new List<PriceTableItem>();

        public List<TextDataItem> _descTextList = new List<TextDataItem>();

        public List<TextDataItem> _nameTextList = new List<TextDataItem>();

        private void LoadMainData()
        {
            Items.Clear();

            if (_mainAsset?.Exports == null) return;

            foreach (var exportItem in _mainAsset.Exports)
            {
                if (exportItem is DataTableExport dataTableExport)
                {
                    foreach (var row in dataTableExport.Table.Data)
                    {
                        if (row["Category"].ToString() == "SortDisplayable")
                        {
                            var item = PassiveRows.ConvertToPassiveItem(row);
                            if (IsValidItem(item))
                            {
                                Items.Add(item);
                            }
                        }
                    }
                }
            }

            if (Items.Count == 0)
            {
                MessageBox.Show("没有找到有效的可编辑项目。\n将创建一个新项目。",
                    "信息", MessageBoxButton.OK, MessageBoxImage.Information);
                AddNewItem();
            }
        }

        private void LoadPriceTable()
        {
            _priceTable.Clear();

            if (_priceTableAsset?.Exports == null) return;

            foreach (var exportItem in _priceTableAsset.Exports)
            {
                if (exportItem is DataTableExport dataTableExport)
                {
                    foreach (var row in dataTableExport.Table.Data)
                    {
                        var item = new PriceTableItem { __rowName = row.Name.ToString() };

                        foreach (var prop in row.Value)
                        {
                            string propName = prop.Name.ToString();
                            object rawValue = prop.RawValue;
                            string value = rawValue?.ToString() ?? string.Empty;

                            switch (propName)
                            {
                                case "PassiveSkill": item.PassiveSkill = value; break;
                                case "Price": item.Price = value; break;
                                case "RequireItemId": item.RequireItemId = value; break;
                            }
                        }
                        _priceTable.Add(item);
                    }
                }
            }
        }

        private void LoadDescText()
        {
            _descTextList.Clear();

            if (_descTextAsset?.Exports == null) return;

            foreach (var exportItem in _descTextAsset.Exports)
            {
                if (exportItem is DataTableExport dataTableExport)
                {
                    foreach (var row in dataTableExport.Table.Data)
                    {
                        var item = new TextDataItem { __rowName = row.Name.ToString() };
                        foreach (var prop in row.Value)
                        {
                            if (prop.Name.ToString() == "TextData")
                            {
                                if (prop is TextPropertyData textProp)
                                {
                                    // 处理TextProperty类型 - 使用字符串分割解析
                                    string textValue = textProp.ToString();
                                    string[] parts = textValue.Split(',');

                                    if (parts.Length >= 4)
                                    {
                                        item.Base = parts[0].Trim();
                                        item.Table = parts[1].Trim();
                                        item.Key = parts[2].Trim();
                                        item.Text = string.Join(",", parts.Skip(3)).Trim();
                                    }
                                    else
                                    {
                                        item.Text = textValue;
                                    }
                                }
                            }
                        }
                        _descTextList.Add(item);
                    }
                }
            }
        }

        private void LoadNameText()
        {
            _nameTextList.Clear();

            if (_nameTextAsset?.Exports == null) return;

            foreach (var exportItem in _nameTextAsset.Exports)
            {
                if (exportItem is DataTableExport dataTableExport)
                {
                    foreach (var row in dataTableExport.Table.Data)
                    {
                        var item = new TextDataItem { __rowName = row.Name.ToString() };
                        foreach (var prop in row.Value)
                        {
                            if (prop.Name.ToString() == "TextData")
                            {
                                if (prop is TextPropertyData textProp)
                                {
                                    // 优先 CultureInvariant；与写回 MakeBaseTextProperty 路径一致
                                    item.Text = TextRows.ReadTextFromTextProperty(textProp);
                                    item.Base = "Base";
                                    item.Table = "PassiveSkillName";
                                    item.Key = item.__rowName;
                                }
                            }
                        }
                        _nameTextList.Add(item);
                    }
                }
            }
        }

        private void LinkRelatedData()
        {
            var priceBySkill = new Dictionary<string, PriceTableItem>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in _priceTable)
            {
                if (!string.IsNullOrEmpty(p.PassiveSkill))
                    priceBySkill[p.PassiveSkill] = p;
            }
            var descByRow = IndexTextRows(_descTextList);
            var nameByRow = IndexTextRows(_nameTextList);

            foreach (var item in Items)
            {
                if (priceBySkill.TryGetValue(item.RowName ?? "", out var priceItem))
                {
                    item.InOperatingTable = true;
                    item.Price = priceItem.Price ?? "0";
                }
                else
                {
                    item.InOperatingTable = false;
                    item.Price = "0";
                }

                string descKey = GetPassiveDescTextKey(item);
                if (!string.IsNullOrEmpty(descKey) && descByRow.TryGetValue(descKey, out var descByOverride))
                    item.DescriptionText = descByOverride.Text;
                else if (descByRow.TryGetValue("PASSIVE_" + item.RowName, out descByOverride))
                    item.DescriptionText = descByOverride.Text;

                string nameKey = GetPassiveNameTextKey(item);
                if (!string.IsNullOrEmpty(nameKey) && nameByRow.TryGetValue(nameKey, out var nameTextItem))
                    item.NameText = nameTextItem.Text;
                else if (nameByRow.TryGetValue("PASSIVE_" + item.RowName, out nameTextItem))
                    item.NameText = nameTextItem.Text;
            }

            Items = new ObservableCollection<PassiveItem>(
                DisplaySort.ByDisplayName(Items, i => i.NameText ?? i.RowName));
        }

        private static Dictionary<string, TextDataItem> IndexTextRows(IEnumerable<TextDataItem> rows)
        {
            var dict = new Dictionary<string, TextDataItem>(StringComparer.OrdinalIgnoreCase);
            if (rows == null) return dict;
            foreach (var r in rows)
            {
                if (!string.IsNullOrEmpty(r.__rowName))
                    dict[r.__rowName] = r;
            }
            return dict;
        }

        private bool IsValidItem(PassiveItem item)
        {
            return item.Category == "SortDisplayable";
        }

        private void RestoreDefault()
        {
            var result = MessageBox.Show("还原后编辑过的词条会丢失。",
                "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                FileManage.RestoreModule(ModuleId.Passive);
                _mainAsset = AssetVault.Load(MainAssetFile, _map);
                _priceTableAsset = AssetVault.Load(PriceTableFile, _map);
                _descTextAsset = AssetVault.Load(DescTextFile, _map);
                _nameTextAsset = AssetVault.Load(NameTextFile, _map);
                try { _palFirstActivatedInfoAsset = AssetVault.Load(PalFirstActivatedInfoFile, _map); }
                catch (Exception) { _palFirstActivatedInfoAsset = null; }
                try { _partnerSkillParameterAsset = AssetVault.Load(PartnerSkillParameterFile, _map); }
                catch (Exception) { _partnerSkillParameterAsset = null; }
                // 词条相关mod
                _suppressDirtyMarks = true;
                try
                {
                    LoadMainData();
                    LoadPriceTable();
                    LoadDescText();
                    LoadNameText();
                    LinkRelatedData();
                    // 被动（帕鲁固定被动/伙伴技能）
                    LoadPalFirstActivatedInfo();
                    LoadPartnerData();
                    AttachPartnerDatabaseRows();
                    AttachPassiveAndPartnerDirtyTracking();
                }
                finally
                {
                    _suppressDirtyMarks = false;
                    _dirtyTables = DirtyTables.None;
                }
                MessageBox.Show("还原成功", "还原完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}

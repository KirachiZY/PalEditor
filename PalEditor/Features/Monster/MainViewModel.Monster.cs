using System.Collections.ObjectModel;
using System.Windows;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.Unversioned;
using UAssetAPI;
using static PalEditor.AssetCatalog;
using static PalEditor.SnapshotPaths;

namespace PalEditor
{
    /// <summary>
    /// 组织帕鲁参数、名称、掌握技能与掉落。按行名关联，跨页选择器依赖这里建立的索引。
    /// </summary>
    public partial class MainViewModel
    {
        private UAsset _palLongDescAsset;
        private UAsset _monsterParamAsset;
        private UAsset _monsterNameAsset;
        private UAsset _monsterTitleAsset;

        public bool HasSelectedMonsterItem => SelectedMonsterItem != null;
        private MonsterItem _selectedMonsterItem;

        public MonsterItem SelectedMonsterItem
        {
            get => _selectedMonsterItem;
            set
            {
                if (_selectedMonsterItem != value)
                {
                    _selectedMonsterItem = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasSelectedMonsterItem));
                }
            }
        }
        public ObservableCollection<MonsterItem> MonsterItems { get; set; } = new ObservableCollection<MonsterItem>();

        public List<TextDataItem> _monsterNameList = new List<TextDataItem>();

        public List<TextDataItem> _monsterTitleList = new List<TextDataItem>();

        /// <summary>防止共享名称联动时 PropertyChanged 递归。</summary>
        private bool _syncingSharedMonsterName;

        // 检索
        private string _searchMonsterText;

        public string SearchMonsterText
        {
            get => _searchMonsterText;
            set
            {
                if (_searchMonsterText != value)
                {
                    _searchMonsterText = value;
                    OnPropertyChanged();
                    FilterMonsterItems();
                }
            }
        }

        private void FilterMonsterItems()
        {
            IEnumerable<MonsterItem> src = MonsterItems;
            if (!string.IsNullOrWhiteSpace(SearchMonsterText))
            {
                string kw = SearchMonsterText.Trim();
                // 忽略空格/括号：如「自卫队骑士」「[自卫队 骑士]」均可命中「自卫队 骑士」
                src = MonsterItems.Where(item =>
                    DisplaySort.MatchesAny(kw, item.DisplayText, item.NameText, item.TitleText, item.RowName, item.OverrideNameTextID)
                    || PalInfo.MatchesPalNameSearch(item.RowName, kw));
            }
            FilteredMonsterItems = new ObservableCollection<MonsterItem>(
                DisplaySort.ByDisplayName(src, m => m.DisplayText));
        }

        private ObservableCollection<MonsterItem> _filteredMonsterItems = new ObservableCollection<MonsterItem>();

        public ObservableCollection<MonsterItem> FilteredMonsterItems
        {
            get => _filteredMonsterItems;
            set
            {
                _filteredMonsterItems = value;
                OnPropertyChanged();
            }
        }

        private void LoadMonsterData()
        {
            var map = _map;
            var tParam = Task.Run(() => AssetVault.Load(MonsterParamFile, map));
            var tName = Task.Run(() => AssetVault.Load(MonsterNameFile, map));
            var tTitle = Task.Run(() => AssetVault.Load(MonsterTitleFile, map));
            var tLong = Task.Run(() => AssetVault.Load(PalLongDescFile, map));
            var tWazaMaster = Task.Run(() => AssetVault.Load(WazaMasterLevelFile, map));
            var tItemDt = Task.Run(() => AssetVault.Load(ItemDataTableFile, map));
            var tItemName = Task.Run(() => AssetVault.Load(ItemNameTextFile, map));
            var tDrop = Task.Run(() => AssetVault.Load(PalDropItemFile, map));
            Task.WaitAll(tParam, tName, tTitle, tLong, tWazaMaster, tItemDt, tItemName, tDrop);

            _monsterParamAsset = tParam.Result;
            _monsterNameAsset = tName.Result;
            _monsterTitleAsset = tTitle.Result;
            _palLongDescAsset = tLong.Result;
            _wazaMasterLevelAsset = tWazaMaster.Result;
            _itemDataTableAsset = tItemDt.Result;
            _itemNameTextAsset = tItemName.Result;
            _palDropItemAsset = tDrop.Result;

            LoadMonsterParamData();
            LoadMonsterNameData();
            RebuildMonsterNameIndex();
            LoadMonsterTitleData();
            RebuildPalLongDescIndex();

            LoadWazaMasterLevelData();

            ItemInfo.Build(_itemDataTableAsset, _itemNameTextAsset);
            LoadPalDropItemData();

            LinkMonsterData();
            FilterMonsterItems();
        }

        private void LoadMonsterParamData()
        {
            MonsterItems.Clear();

            if (_monsterParamAsset?.Exports == null) return;

            foreach (var exportItem in _monsterParamAsset.Exports)
            {
                if (exportItem is DataTableExport dataTableExport)
                {
                    foreach (var row in dataTableExport.Table.Data)
                    {
                        var item = MonsterRows.ConvertToMonsterItem(row);
                        MonsterItems.Add(item);
                    }
                }
            }
        }

        private bool SaveMonsterCore()
        {
            SyncMonsterData();
            UpdateMonsterParamAsset();
            UpdateMonsterTitleAsset();
            UpdateMonsterNameAsset();

            AssetVault.Save(_monsterParamAsset, MonsterParamFile);
            FileManage.WriteJson(MonsterParamJson, MonsterItems);

            AssetVault.Save(_monsterTitleAsset, MonsterTitleFile);
            AssetVault.Save(_monsterNameAsset, MonsterNameFile);

            UpdateWazaMasterLevelAsset();
            AssetVault.Save(_wazaMasterLevelAsset, WazaMasterLevelFile);

            UpdatePalDropItemAsset();
            AssetVault.Save(_palDropItemAsset, PalDropItemFile);
            FileManage.WriteJson(PalDropItemJson,
                MonsterItems.Select(m => new
                {
                    Monster = m.RowName,
                    NormalDrops = m.NormalDropItems,
                    LegendaryDrops = m.HasLegendaryDrop ? m.LegendaryDropItems : null
                }).ToList());

            FileManage.WriteJson(WazaMasterJson, MonsterItems.SelectMany(m => m.WazaMasterLevels).ToList());

            // 帕鲁介绍（长描述）随帕鲁保存一并写回
            UpdatePalLongDescAsset();
            AssetVault.Save(_palLongDescAsset, PalLongDescFile);

            // 帕鲁固定被动（伙伴技能）介绍文本表：与帕鲁共享，编辑被动描述时一并写回。
            // 否则在帕鲁编辑里改了被动描述，单独保存/导出帕鲁不会带上这张表。
            if (_palFirstActivatedInfoAsset?.Exports != null)
            {
                foreach (var group in _partnerGroups.Values)
                {
                    string descKey = "PAL_FIRST_SPAWN_DESC_" + group.PalFName;
                    var descItem = _palFirstActivatedInfoList.FirstOrDefault(d => d.__rowName.Equals(descKey, StringComparison.OrdinalIgnoreCase));
                    if (descItem != null) descItem.Text = group.DescriptionText;
                    else _palFirstActivatedInfoList.Add(new TextDataItem { __rowName = descKey, Text = group.DescriptionText, Base = "Base", Table = "PalFirstActivatedInfo", Key = group.PalFName });
                }
                UpdatePalFirstActivatedInfoAsset();
                AssetVault.Save(_palFirstActivatedInfoAsset, PalFirstActivatedInfoFile);
            }

            // 确保分布/商店等下拉使用最新名称
            PalInfo.RefreshDisplayNames(MonsterItems);

            LastSaveTime = DateTime.Now;
            return true;
        }

        private void SyncMonsterData()
        {
            // 按名称表键归并：共用同一 PAL_NAME_* 的个体（PinkCat / BOSS_PinkCat）只写一条。
            // 若同键下各体 NameText 不一致，优先采用「精确拥有该键」的个体（基础帕鲁）。
            var nameByKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var preferExact = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var monster in MonsterItems)
            {
                string nameKey = ResolveMonsterNameKey(monster);
                if (string.IsNullOrEmpty(nameKey)) continue;

                bool isExactOwner =
                    (IsUsableTextId(monster.OverrideNameTextID)
                     && string.Equals(monster.OverrideNameTextID, nameKey, StringComparison.OrdinalIgnoreCase))
                    || string.Equals("PAL_NAME_" + monster.RowName, nameKey, StringComparison.OrdinalIgnoreCase);

                if (!nameByKey.ContainsKey(nameKey) || (isExactOwner && !preferExact.Contains(nameKey)))
                {
                    nameByKey[nameKey] = monster.NameText ?? string.Empty;
                    if (isExactOwner) preferExact.Add(nameKey);
                }
            }

            foreach (var kv in nameByKey)
            {
                var nameItem = FindMonsterNameRow(kv.Key);
                if (nameItem != null)
                    nameItem.Text = kv.Value;
                else
                    _monsterNameList.Add(new TextDataItem { __rowName = kv.Key, Text = kv.Value });
            }

            // 回写到所有共用该键的个体，保证内存态一致
            _syncingSharedMonsterName = true;
            try
            {
                foreach (var monster in MonsterItems)
                {
                    string nameKey = ResolveMonsterNameKey(monster);
                    if (!string.IsNullOrEmpty(nameKey) && nameByKey.TryGetValue(nameKey, out var text))
                        monster.NameText = text;
                }
            }
            finally
            {
                _syncingSharedMonsterName = false;
            }

            foreach (var monster in MonsterItems)
            {
                // 同步称谓
                string titleKey = IsUsableTextId(monster.NamePrefixID)
                    ? monster.NamePrefixID
                    : "PAL_NAME_" + monster.RowName;

                var titleItem = _monsterTitleList.FirstOrDefault(t => t.__rowName == titleKey);
                if (titleItem != null)
                {
                    titleItem.Text = monster.TitleText;
                }
                else
                {
                    _monsterTitleList.Add(new TextDataItem
                    {
                        __rowName = titleKey,
                        Text = monster.TitleText
                    });
                }
            }
        }

        private void UpdateMonsterParamAsset()
        {
            if (_monsterParamAsset.Exports[0] is not DataTableExport dataTableExport) return;

            foreach (var monster in MonsterItems)
            {
                var row = dataTableExport.Table.Data.FirstOrDefault(x => x.Name.ToString() == monster.RowName);
                if (row != null)
                {
                    MonsterRows.UpdateMonsterRow(_monsterParamAsset, row, monster);
                }
            }
        }

        private void RestoreMonster()
        {
            var result = MessageBox.Show("还原后编辑过的帕鲁数据会丢失。",
                "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning);

            if (result == MessageBoxResult.Yes)
            {
                FileManage.RestoreModule(ModuleId.Monster);
                LoadMonsterData();
                PalInfo.Build(MonsterItems);
                PalInfo.RebuildShopCandidates();
                RefreshPartnerListsAfterNamesReady();
                MessageBox.Show("还原成功", "还原完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}

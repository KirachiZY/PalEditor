using System.Collections.ObjectModel;
using System.ComponentModel;
using System.IO;
using System.Windows;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI;
using static PalEditor.AssetCatalog;
using static PalEditor.SnapshotPaths;

namespace PalEditor
{
    /// <summary>
    /// 物品数值维护在 DA_StaticItemDataAsset，中文名维护在文本表。DT_ItemDataTable 只参与索引。
    /// </summary>
    public partial class MainViewModel
    {
        private UAsset _itemDataTableAsset;
        private UAsset _staticItemDataAsset;
        private UAsset _itemNameTextAsset;

        // 装备编辑（DA_StaticItemDataAsset，按 TypeA 过滤）
        public ObservableCollection<WeaponItem> EquipmentItems { get; set; } = new ObservableCollection<WeaponItem>();

        private ObservableCollection<WeaponItem> _filteredEquipmentItems = new ObservableCollection<WeaponItem>();

        public ObservableCollection<WeaponItem> FilteredEquipmentItems
        {
            get => _filteredEquipmentItems;
            set { _filteredEquipmentItems = value; OnPropertyChanged(); }
        }

        // 二级子栏目（装备类别）
        public ObservableCollection<string> EquipmentSubTabs { get; set; } = new ObservableCollection<string> { "武器", "防具", "护盾", "配件", "滑翔翼", "特殊武器", "弹药", "食物", "其他物品" };

        private string _selectedEquipmentSubTab = "武器";

        public string SelectedEquipmentSubTab
        {
            get => _selectedEquipmentSubTab;
            set
            {
                if (_selectedEquipmentSubTab != value)
                {
                    _selectedEquipmentSubTab = value;
                    OnPropertyChanged();
                    FilterEquipmentItems();
                    RefreshFieldVisibility();
                }
            }
        }

        public bool HasSelectedEquipmentItem => SelectedEquipmentItem != null;
        private WeaponItem _selectedEquipmentItem;

        public WeaponItem SelectedEquipmentItem
        {
            get => _selectedEquipmentItem;
            set
            {
                if (_selectedEquipmentItem != value)
                {
                    _selectedEquipmentItem = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasSelectedEquipmentItem));
                }
            }
        }
        private string _searchEquipmentText;

        public string SearchEquipmentText
        {
            get => _searchEquipmentText;
            set
            {
                if (_searchEquipmentText != value)
                {
                    _searchEquipmentText = value;
                    OnPropertyChanged();
                    FilterEquipmentItems();
                }
            }
        }

        // 各字段/分组是否显示（随子栏目 + 全表统一值 动态计算）
        private bool _showRank, _showRarity, _showMaxStack, _showPrice, _showTech, _showWeight, _showDurability, _showMagazine;

        private bool _showPhysicalAttack, _showSneakAttackRate, _showFloatValue1, _showHPValue, _showShieldValue, _showDefense;

        private bool _showValueGroup, _showFoodGroup, _showAccessoryGroup;

        private string _defenseLabel = "物理防御";

        public bool ShowRank { get => _showRank; set { _showRank = value; OnPropertyChanged(); } }

        public bool ShowRarity { get => _showRarity; set { _showRarity = value; OnPropertyChanged(); } }

        public bool ShowMaxStackCount { get => _showMaxStack; set { _showMaxStack = value; OnPropertyChanged(); } }

        public bool ShowPrice { get => _showPrice; set { _showPrice = value; OnPropertyChanged(); } }

        public bool ShowTech { get => _showTech; set { _showTech = value; OnPropertyChanged(); } }

        public bool ShowWeight { get => _showWeight; set { _showWeight = value; OnPropertyChanged(); } }

        public bool ShowDurability { get => _showDurability; set { _showDurability = value; OnPropertyChanged(); } }

        public bool ShowMagazineSize { get => _showMagazine; set { _showMagazine = value; OnPropertyChanged(); } }

        public bool ShowPhysicalAttack { get => _showPhysicalAttack; set { _showPhysicalAttack = value; OnPropertyChanged(); } }

        public bool ShowSneakAttackRate { get => _showSneakAttackRate; set { _showSneakAttackRate = value; OnPropertyChanged(); } }

        public bool ShowFloatValue1 { get => _showFloatValue1; set { _showFloatValue1 = value; OnPropertyChanged(); } }

        public bool ShowHPValue { get => _showHPValue; set { _showHPValue = value; OnPropertyChanged(); } }

        public bool ShowShieldValue { get => _showShieldValue; set { _showShieldValue = value; OnPropertyChanged(); } }

        public bool ShowDefense { get => _showDefense; set { _showDefense = value; OnPropertyChanged(); } }

        public bool ShowValueGroup { get => _showValueGroup; set { _showValueGroup = value; OnPropertyChanged(); } }

        public bool ShowFoodGroup { get => _showFoodGroup; set { _showFoodGroup = value; OnPropertyChanged(); } }

        public bool ShowAccessoryGroup { get => _showAccessoryGroup; set { _showAccessoryGroup = value; OnPropertyChanged(); } }

        public string DefenseLabel { get => _defenseLabel; set { _defenseLabel = value; OnPropertyChanged(); } }

        // 配件效果（被动技能）可选枚举：RowName 为存表用的键，DisplayName 为中文显示名。
        // 来源是技能名文本表 DT_SkillNameText_Common（被动技能也在此联合参考），
        // 而非「词条编辑」的被动技能主表（Items），两者不可混用。
        public ObservableCollection<PassiveOption> AccessoryEffectOptions { get; } = new ObservableCollection<PassiveOption>();

        private static string NormalizeType(string raw)
            => string.IsNullOrEmpty(raw) ? string.Empty
               : (raw.Contains("::") ? raw.Substring(raw.LastIndexOf("::") + 2) : raw);

        private static string CategoryOf(string typeA, string typeB)
        {
            switch (NormalizeType(typeA))
            {
                case "Weapon": return "武器";
                case "Armor": return NormalizeType(typeB) == "Shield" ? "护盾" : "防具";
                case "Accessory": return "配件";
                case "Glider": return "滑翔翼";
                case "SpecialWeapon":
                case "MonsterEquipWeapon": return "特殊武器";
                case "Ammo": return "弹药";
                case "Food": return "食物";
                default: return "其他物品";
            }
        }

        private void LoadEquipmentData()
        {
            EquipmentItems.Clear();
            if (_staticItemDataAsset?.Exports == null) return;

            foreach (var exportItem in _staticItemDataAsset.Exports)
            {
                if (exportItem is not NormalExport ne || ne.Data == null || ne.Data.Count == 0)
                    continue;
                string typeA = null, typeB = null, id = null;
                foreach (var p in ne.Data)
                {
                    var n = p.Name.ToString();
                    if (n == "TypeA") typeA = PropertyValues.GetPropStringValue(p);
                    else if (n == "TypeB") typeB = PropertyValues.GetPropStringValue(p);
                    else if (n == "ID") id = PropertyValues.GetPropStringValue(p);
                }
                if (string.IsNullOrEmpty(id))
                    continue;

                var item = ItemRows.ConvertEquipmentFromProps(id, ne.Data);
                item.Category = CategoryOf(typeA, typeB);
                item.NameText = ItemInfo.GetWeaponDisplayName(id);
                item.PropertyChanged += EquipmentItem_PropertyChanged;
                EquipmentItems.Add(item);
            }

            BuildAccessoryEffectOptions();
            FilterEquipmentItems();
            RefreshFieldVisibility();
        }
        private bool _suppressEquipmentNameSync;

        private void EquipmentItem_PropertyChanged(object sender, PropertyChangedEventArgs e)
        {
            if (_suppressEquipmentNameSync) return;
            if (e.PropertyName != nameof(WeaponItem.NameText)) return;
            if (sender is not WeaponItem item) return;
            SyncEquipmentFamilyNames(item);
        }

        /// <summary>
        /// 同族武器改名称时同步为同一显示名。
        /// 覆盖两种 1 品命名：SemiAutoRifle + SemiAutoRifle_2..5，以及 AssaultRifle_Default1..5。
        /// </summary>
        private void SyncEquipmentFamilyNames(WeaponItem source)
        {
            if (source == null || string.IsNullOrEmpty(source.RowName)) return;

            string sharedName = ItemInfo.ExtractFamilyBaseName(source.RowName, source.NameText);
            string familyKey = ItemInfo.GetFamilyKey(source.RowName);
            if (string.IsNullOrEmpty(familyKey)) return;

            var family = new List<WeaponItem>();
            foreach (var it in EquipmentItems)
            {
                if (it == null || string.IsNullOrEmpty(it.RowName)) continue;
                if (ItemInfo.GetFamilyKey(it.RowName).Equals(familyKey, StringComparison.OrdinalIgnoreCase))
                    family.Add(it);
            }

            if (family.Count == 0)
                family.Add(source);

            _suppressEquipmentNameSync = true;
            try
            {
                foreach (var it in family)
                {
                    ItemInfo.SetName(it.RowName, sharedName);
                    if (it.NameText != sharedName)
                        it.NameText = sharedName;
                }
            }
            finally
            {
                _suppressEquipmentNameSync = false;
            }

            // 不在此重跑模糊筛选：改名中重建列表会因关键字不匹配丢掉选中、编辑区消失。
            // 列表 DisplayText 已由 NameText 的 PropertyChanged 刷新；筛选仅在检索框变更/失焦时执行。
        }

        // 构建配件效果（被动技能）下拉：
        // 可选项限定为「所有配件实际拥有的效果」之并集，而非技能名文本表中的全部枚举。
        // 每个效果键（如 "HP_ACC_up3"）的中文名取自技能名文本表行 "PASSIVE_HP_ACC_up3"，
        // 与配件现有 PassiveSkillName 值天然匹配，编辑时默认即生效。
        // 注意：禁止使用「词条编辑」(Items) 的内容，那属于被动技能主表而非配件枚举。
        private void BuildAccessoryEffectOptions()
        {
            AccessoryEffectOptions.Clear();
            AccessoryEffectOptions.Add(new PassiveOption { RowName = "None", DisplayName = "(无)" });

            // 1) 收集所有配件拥有的效果键（去重，排除 None / 空）
            var owned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var it in EquipmentItems)
            {
                if (it.Category != "配件")
                    continue;
                CollectAccessoryEffect(owned, it.PassiveSkillName1);
                CollectAccessoryEffect(owned, it.PassiveSkillName2);
                CollectAccessoryEffect(owned, it.PassiveSkillName3);
                CollectAccessoryEffect(owned, it.PassiveSkillName4);
            }
            if (owned.Count == 0)
                return;

            // 2) 建立 效果键 -> 中文显示名 的查找（来自技能名文本表 PASSIVE_ 行）
            var nameMap = BuildPassiveNameMap();

            // 3) 生成可选项（按中文名排序，便于检索）
            foreach (var key in owned.OrderBy(k => nameMap.TryGetValue(k, out var d) && !string.IsNullOrWhiteSpace(d) ? d : k))
            {
                nameMap.TryGetValue(key, out var display);
                if (string.IsNullOrWhiteSpace(display))
                    display = key;
                AccessoryEffectOptions.Add(new PassiveOption { RowName = key, DisplayName = display });
            }
        }

        private static void CollectAccessoryEffect(HashSet<string> set, string value)
        {
            if (string.IsNullOrWhiteSpace(value) || value == "None")
                return;
            set.Add(value);
        }

        // 扫描技能名文本表，返回 效果键(去 PASSIVE_ 前缀) -> 中文显示名 的映射。
        private Dictionary<string, string> BuildPassiveNameMap()
        {
            var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (_nameTextAsset?.Exports == null)
                return map;

            foreach (var export in _nameTextAsset.Exports)
            {
                if (export is not DataTableExport dte)
                    continue;

                foreach (var row in dte.Table.Data)
                {
                    string rowName = row.Name.ToString();
                    if (!rowName.StartsWith("PASSIVE_", StringComparison.OrdinalIgnoreCase))
                        continue;

                    string key = rowName.Substring("PASSIVE_".Length);
                    if (string.IsNullOrWhiteSpace(key))
                        continue;

                    string display = key;
                    foreach (var prop in row.Value)
                    {
                        if (prop.Name.ToString() == "TextData" && prop is TextPropertyData tp)
                        {
                            string src = TextRows.ReadTextFromTextProperty(tp);
                            if (!string.IsNullOrWhiteSpace(src))
                                display = src;
                        }
                    }

                    map[key] = display;
                }
            }

            return map;
        }

        // 按当前子栏目 + “全表统一值则隐藏”规则，计算各字段/分组显隐
        private void RefreshFieldVisibility()
        {
            var cat = SelectedEquipmentSubTab;
            var items = EquipmentItems.Where(i => i.Category == cat).ToList();
            bool V(Func<WeaponItem, string> sel) => items.Count > 0 && items.Select(sel).Distinct().Count() > 1;

            bool rank = false, rarity = false, maxStack = false, price = false, tech = false, weight = false, durability = false, magazine = false;
            bool pAtk = false, sneak = false, floatV = false, hp = false, shield = false, def = false;
            bool foodGroup = false, accGroup = false;
            string defLabel = "物理防御";

            switch (cat)
            {
                case "武器":
                    rank = rarity = price = weight = durability = magazine = true;
                    pAtk = sneak = floatV = hp = shield = def = true;
                    defLabel = "防御";
                    break;
                case "防具":
                case "护盾":
                    rank = rarity = price = weight = durability = tech = true;
                    hp = shield = def = true;
                    break;
                case "配件":
                    rank = rarity = price = weight = durability = tech = true;
                    hp = shield = def = true;
                    accGroup = true;
                    break;
                case "滑翔翼":
                case "特殊武器":
                    rank = rarity = price = weight = durability = tech = true;
                    break;
                case "弹药":
                    rank = rarity = maxStack = price = weight = true;
                    break;
                case "食物":
                    rank = rarity = maxStack = price = weight = true;
                    foodGroup = true;
                    break;
                case "其他物品":
                    // 商店默认价对照：始终展示价格等基础字段
                    rank = rarity = maxStack = price = weight = true;
                    break;
            }

            bool forceShow = cat == "其他物品";
            ShowRank = rank && (forceShow || V(i => i.Rank));
            ShowRarity = rarity && (forceShow || V(i => i.Rarity));
            ShowMaxStackCount = maxStack && (forceShow || V(i => i.MaxStackCount));
            ShowPrice = price && (forceShow || V(i => i.Price));
            ShowTech = tech && V(i => i.TechnologyTreeLock);
            ShowWeight = weight && (forceShow || V(i => i.Weight));
            ShowDurability = durability && V(i => i.Durability);
            ShowMagazineSize = magazine && V(i => i.MagazineSize);
            ShowPhysicalAttack = pAtk && V(i => i.PhysicalAttackValue);
            ShowSneakAttackRate = sneak && V(i => i.SneakAttackRate);
            ShowFloatValue1 = floatV && V(i => i.FloatValue1);
            ShowHPValue = hp && V(i => i.HPValue);
            ShowShieldValue = shield && V(i => i.ShieldValue);
            ShowDefense = def && V(i => i.PhysicalDefenseValue);
            DefenseLabel = defLabel;

            ShowValueGroup = ShowPhysicalAttack || ShowSneakAttackRate || ShowFloatValue1 || ShowHPValue || ShowShieldValue || ShowDefense;
            ShowFoodGroup = foodGroup;
            ShowAccessoryGroup = accGroup;
        }

        /// <summary>按子栏目 + 检索关键字重建物品列表。改名过程中勿调用。</summary>
        private void FilterEquipmentItems()
        {
            var selected = SelectedEquipmentItem;
            var cat = SelectedEquipmentSubTab;
            IEnumerable<WeaponItem> q = EquipmentItems.Where(i => i.Category == cat);
            var search = SearchEquipmentText?.Trim();
            if (!string.IsNullOrWhiteSpace(search))
            {
                q = q.Where(item => DisplaySort.MatchesAny(search, item.RowName, item.DisplayName, item.NameText));
            }
            var list = DisplaySort.ByDisplayName(q, w => w.DisplayName ?? w.NameText ?? w.RowName).ToList();

            // 修改态保底：当前选中项即使不再命中关键字也留在列表，避免编辑区被刷没
            if (selected != null
                && selected.Category == cat
                && !list.Contains(selected))
            {
                list.Insert(0, selected);
            }

            FilteredEquipmentItems = new ObservableCollection<WeaponItem>(list);

            if (selected != null
                && list.Contains(selected)
                && !ReferenceEquals(SelectedEquipmentItem, selected))
            {
                SelectedEquipmentItem = selected;
            }
        }

        /// <summary>检索框失焦时再应用一次筛选（改名后可用同一关键字收紧列表）。</summary>
        public void ApplyEquipmentSearchFilter() => FilterEquipmentItems();

        private bool SaveEquipmentCore()
        {
            if (_staticItemDataAsset == null)
                _staticItemDataAsset = AssetVault.Load(StaticItemDataAssetFile, _map);
            if (_itemNameTextAsset == null)
                _itemNameTextAsset = AssetVault.Load(ItemNameTextFile, _map);
            UpdateStaticItemDataAsset();
            UpdateItemNameTextAsset();
            AssetVault.Save(_staticItemDataAsset, StaticItemDataAssetFile);
            AssetVault.Save(_itemNameTextAsset, ItemNameTextFile);
            ItemInfo.BuildPrices(_staticItemDataAsset);
            FileManage.WriteJson(EquipmentItemJson, EquipmentItems);
            LastSaveTime = DateTime.Now;
            return true;
        }

        /// <summary>将 EquipmentItems 的 NameText 写回 DT_ItemNameText_Common（ITEM_NAME_*）。</summary>
        private void UpdateItemNameTextAsset()
        {
            if (_itemNameTextAsset?.Exports == null) return;
            if (_itemNameTextAsset.Exports[0] is not DataTableExport dataTableExport) return;
            var table = dataTableExport.Table;
            if (table?.Data == null || table.Data.Count == 0) return;

            var template = table.Data[0];
            foreach (var item in EquipmentItems)
            {
                if (item == null || string.IsNullOrEmpty(item.RowName)) continue;
                string name = item.NameText ?? string.Empty;
                ItemInfo.SetName(item.RowName, name);

                string rowKey = "ITEM_NAME_" + item.RowName;
                var textItem = new TextDataItem { __rowName = rowKey, Text = name };
                var row = table.Data.FirstOrDefault(x =>
                    x.Name.ToString().Equals(rowKey, StringComparison.OrdinalIgnoreCase));
                if (row != null)
                {
                    TextRows.UpdateTextRow(row, textItem, "DT_ItemNameText_Common");
                }
                else
                {
                    var newRow = TextRows.CreateTextDataRow(textItem, template, _itemNameTextAsset, "DT_ItemNameText_Common");
                    table.Data.Add(newRow);
                }
            }
        }

        private void UpdateStaticItemDataAsset()
        {
            if (_staticItemDataAsset?.Exports == null) return;
            var byId = new Dictionary<string, NormalExport>(StringComparer.OrdinalIgnoreCase);
            foreach (var exportItem in _staticItemDataAsset.Exports)
            {
                if (exportItem is not NormalExport ne || ne.Data == null) continue;
                var idProp = ne.Data.FirstOrDefault(p => p.Name.ToString() == "ID");
                var id = idProp != null ? PropertyValues.GetPropStringValue(idProp) : null;
                if (!string.IsNullOrEmpty(id))
                    byId[id] = ne;
            }

            foreach (var item in EquipmentItems)
            {
                if (!byId.TryGetValue(item.RowName, out var ne))
                    continue;
                ItemRows.UpdateEquipmentProps(ne.Data, item, _staticItemDataAsset);
            }
        }

        private void RestoreEquipment()
        {
            var result = MessageBox.Show("还原后编辑过的物品数据会丢失。",
                "确认", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (result == MessageBoxResult.Yes)
            {
                FileManage.RestoreModule(ModuleId.Item);
                _staticItemDataAsset = AssetVault.Load(StaticItemDataAssetFile, _map);
                _itemNameTextAsset = AssetVault.Load(ItemNameTextFile, _map);
                if (_itemDataTableAsset != null)
                    ItemInfo.Build(_itemDataTableAsset, _itemNameTextAsset);
                ItemInfo.BuildPrices(_staticItemDataAsset);
                LoadEquipmentData();
                MessageBox.Show("还原成功", "还原完成", MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }
    }
}

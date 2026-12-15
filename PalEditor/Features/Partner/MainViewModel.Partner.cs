using System.Collections.ObjectModel;
using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI;

namespace PalEditor
{
    /// <summary>
    /// 按帕鲁聚合主动技能与被动等级。帕鲁名称索引建立后需要刷新列表显示名。
    /// </summary>
    public partial class MainViewModel
    {
        private UAsset _palFirstActivatedInfoAsset;
        private UAsset _partnerSkillParameterAsset;
        private UAsset _partnerSkillDatabaseAsset;

        /// <summary>DT_PartnerSkill 按 SkillName（如 OnHeadShoot）索引，多帕鲁可共用同一行。</summary>
        private readonly Dictionary<string, PartnerDatabaseRowData> _partnerDbBySkill =
            new Dictionary<string, PartnerDatabaseRowData>(StringComparer.OrdinalIgnoreCase);

        // 被动（帕鲁固定被动）介绍文本表 DT_PalFirstActivatedInfoText 的行缓存
        public List<TextDataItem> _palFirstActivatedInfoList = new List<TextDataItem>();

        // 帕鲁被动分组（PalFName -> 组），承载共享名称/描述
        public Dictionary<string, PartnerSkillGroup> _partnerGroups = new Dictionary<string, PartnerSkillGroup>();

        // 被动词条集合（全部帕鲁固定被动，按帕鲁检索；用于写回主表）
        private ObservableCollection<PassiveItem> _partnerItems = new();

        public ObservableCollection<PassiveItem> PartnerItems
        {
            get => _partnerItems;
            set { _partnerItems = value; OnPropertyChanged(); OnPropertyChanged(nameof(FilteredPartnerItems)); }
        }

        // 被动技能族集合（遗留；现按帕鲁聚合到 PartnerPassiveList）
        private ObservableCollection<PartnerSkillEntry> _partnerFamilies = new();

        public ObservableCollection<PartnerSkillEntry> PartnerFamilies
        {
            get => _partnerFamilies;
            set { _partnerFamilies = value; OnPropertyChanged(); }
        }

        /// <summary>词条「伙伴被动」：按帕鲁一行，Passives 内含多技能族。</summary>
        private ObservableCollection<PartnerPalEntry> _partnerPassiveList = new();

        public ObservableCollection<PartnerPalEntry> PartnerPassiveList
        {
            get => _partnerPassiveList;
            set { _partnerPassiveList = value; OnPropertyChanged(); OnPropertyChanged(nameof(FilteredEditItems)); }
        }

        /// <summary>顶栏「伙伴技能」：有 ActiveSkill 可编辑参数的帕鲁。</summary>
        private ObservableCollection<PartnerPalEntry> _partnerActiveList = new();

        public ObservableCollection<PartnerPalEntry> PartnerActiveList
        {
            get => _partnerActiveList;
            set { _partnerActiveList = value; OnPropertyChanged(); OnPropertyChanged(nameof(FilteredPartnerActiveItems)); }
        }

        private string _partnerActiveSearchText = string.Empty;

        public string PartnerActiveSearchText
        {
            get => _partnerActiveSearchText;
            set { _partnerActiveSearchText = value; OnPropertyChanged(); OnPropertyChanged(nameof(FilteredPartnerActiveItems)); }
        }

        public IEnumerable<PartnerPalEntry> FilteredPartnerActiveItems
        {
            get
            {
                if (string.IsNullOrWhiteSpace(_partnerActiveSearchText))
                    return PartnerActiveList;
                string kw = _partnerActiveSearchText.Trim();
                return PartnerActiveList.Where(p =>
                    DisplaySort.MatchesAny(kw, p.DisplayText, p.PalFName, p.NameText, p.DescriptionText)
                    || PalInfo.MatchesPalNameSearch(p.PalFName, kw)
                    || (p.ActiveSkill != null && DisplaySort.Matches(p.ActiveSkill.SkillName, kw)));
            }
        }

        /// <summary>
        /// 被动专用效果类型枚举：从被动相关 uasset（DT_PassiveSkill_*）扫描 EffectType1~4 去重得到，
        /// 与通用词条的 EffectTypeOptions 分离维护。
        /// </summary>
        private ObservableCollection<string> _partnerEffectTypeOptions = new();

        public ObservableCollection<string> PartnerEffectTypeOptions
        {
            get => _partnerEffectTypeOptions;
            private set { _partnerEffectTypeOptions = value; OnPropertyChanged(); }
        }

        /// <summary>被动专用目标类型枚举：同样从被动 uasset 的 TargetType1~4 扫描去重。</summary>
        private ObservableCollection<string> _partnerTargetTypeOptions = new();

        public ObservableCollection<string> PartnerTargetTypeOptions
        {
            get => _partnerTargetTypeOptions;
            private set { _partnerTargetTypeOptions = value; OnPropertyChanged(); }
        }

        // 被动检索关键字（按帕鲁/词条名过滤）
        private string _partnerSearchText = string.Empty;

        public string PartnerSearchText
        {
            get => _partnerSearchText;
            set { _partnerSearchText = value; OnPropertyChanged(); OnPropertyChanged(nameof(FilteredPartnerItems)); }
        }

        // 过滤后的被动列表（供左侧列表绑定）
        public IEnumerable<PassiveItem> FilteredPartnerItems
        {
            get
            {
                if (string.IsNullOrWhiteSpace(_partnerSearchText))
                    return PartnerItems;
                string kw = _partnerSearchText.Trim();
                return PartnerItems.Where(p =>
                    (!string.IsNullOrEmpty(p.NameText) && p.NameText.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(p.PalFName) && p.PalFName.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                    (!string.IsNullOrEmpty(p.RowName) && p.RowName.Contains(kw, StringComparison.OrdinalIgnoreCase)) ||
                    PalInfo.MatchesPalNameSearch(p.PalFName, kw));
            }
        }

        /// <summary>加载被动介绍文本表 DT_PalFirstActivatedInfoText 到 _palFirstActivatedInfoList。</summary>
        private void LoadPalFirstActivatedInfo()
        {
            _palFirstActivatedInfoList.Clear();
            if (_palFirstActivatedInfoAsset?.Exports == null) return;

            foreach (var exportItem in _palFirstActivatedInfoAsset.Exports)
            {
                if (exportItem is DataTableExport dataTableExport)
                {
                    foreach (var row in dataTableExport.Table.Data)
                    {
                        var item = new TextDataItem { __rowName = row.Name.ToString() };
                        foreach (var prop in row.Value)
                        {
                            if (prop.Name.ToString() == "TextData" && prop is TextPropertyData textProp)
                            {
                                item.Text = TextRows.ReadTextFromTextProperty(textProp);
                            }
                        }
                        _palFirstActivatedInfoList.Add(item);
                    }
                }
            }
        }

        /// <summary>
        /// 从 DT_PartnerSkillParameter 读取绑定，产出：
        /// - PartnerPassiveList：有 PassiveSkills 的帕鲁（按帕鲁一行，Passives 内多族）
        /// - PartnerActiveList：有 ActiveSkill 可编辑参数的帕鲁
        /// </summary>
        private void LoadPartnerData()
        {
            PartnerItems.Clear();
            _partnerGroups.Clear();

            if (_mainAsset?.Exports == null) return;

            var mainRows = new Dictionary<string, StructPropertyData>(StringComparer.OrdinalIgnoreCase);
            foreach (var exportItem in _mainAsset.Exports)
            {
                if (exportItem is not DataTableExport dataTableExport || dataTableExport.Table?.Data == null)
                    continue;
                foreach (var row in dataTableExport.Table.Data)
                    mainRows[row.Name.ToString()] = row;
            }

            if (_partnerSkillParameterAsset?.Exports == null)
            {
                PartnerPassiveList = new ObservableCollection<PartnerPalEntry>();
                PartnerActiveList = new ObservableCollection<PartnerPalEntry>();
                PartnerFamilies = new ObservableCollection<PartnerSkillEntry>();
                RebuildPartnerEnumOptions();
                OnPropertyChanged(nameof(PartnerItems));
                OnPropertyChanged(nameof(FilteredPartnerItems));
                OnPropertyChanged(nameof(FilteredEditItems));
                OnPropertyChanged(nameof(FilteredPartnerActiveItems));
                return;
            }

            // 按技能行、帕鲁和等级去重，不合并同一技能的不同等级。
            var partnerPairKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var exportItem in _partnerSkillParameterAsset.Exports)
            {
                if (exportItem is not DataTableExport dataTableExport || dataTableExport.Table?.Data == null)
                    continue;

                foreach (var paramRow in dataTableExport.Table.Data)
                {
                    string palFName = paramRow.Name.ToString();
                    if (string.IsNullOrEmpty(palFName)) continue;

                    AttachActiveSkillToGroup(paramRow, palFName);

                    void AddBindings(IEnumerable<(int Rank, string SkillRowName)> bindings, bool fromTextReference)
                    {
                        foreach (var (rank, skillRowName) in bindings)
                        {
                            if (string.IsNullOrEmpty(skillRowName) ||
                                skillRowName.Equals("None", StringComparison.OrdinalIgnoreCase))
                                continue;
                            if (!mainRows.TryGetValue(skillRowName, out var skillRow))
                                continue;
                            // 同一主表行可在多等级复用（如 GiveAIce_Ride×5）：按等级分别占位，
                            // 否则等级下拉只剩 Lv1。
                            string pairKey = skillRowName + "\n" + palFName + "\n" + rank;
                            if (!partnerPairKeys.Add(pairKey))
                                continue;
                            TryAddPartnerItem(skillRow, skillRowName, palFName, rank, fromTextReference);
                        }
                    }

                    // 常驻/触发被动：PassiveSkills[i] → 主表行
                    AddBindings(PartnerRows.ExtractPartnerSkillBindings(paramRow), fromTextReference: false);
                    // 主动模块引用的五阶 buff（如 WingGolem/StatusUp）：TextReferencePassiveSkills[i]
                    AddBindings(PartnerRows.ExtractTextReferencePassiveBindings(paramRow), fromTextReference: true);

                    // 有些帕鲁只有文案和主动参数，仍需保留共享分组。
                    EnsurePartnerGroup(palFName);
                }
            }

            // 按帕鲁聚合被动技能族
            var palDict = new Dictionary<string, PartnerPalEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (var item in PartnerItems)
            {
                if (!palDict.TryGetValue(item.PalFName, out var palEntry))
                {
                    palEntry = new PartnerPalEntry
                    {
                        PalFName = item.PalFName,
                        Group = item.Group ?? EnsurePartnerGroup(item.PalFName)
                    };
                    palDict[item.PalFName] = palEntry;
                }

                // 传入 PalFName：分叉行名（…_IceHorse_2）仍归入原技能族，避免下拉只剩 Lv2–5 / 只剩 Lv1
                string famKey = BuildPartnerFamilyKey(item.RowName, item.PalFName);
                var slot = palEntry.Passives.FirstOrDefault(s =>
                    s.FamilyKey.Equals(famKey, StringComparison.OrdinalIgnoreCase)
                    && s.IsTextReference == item.IsPartnerTextReference);
                if (slot == null)
                {
                    slot = new PartnerSkillEntry
                    {
                        Group = palEntry.Group,
                        PalFName = item.PalFName,
                        FamilyKey = famKey,
                        FamilyLabel = ResolveFamilyLabel(famKey, item.PalFName, item.EffectType1),
                        IsTextReference = item.IsPartnerTextReference
                    };
                    palEntry.Passives.Add(slot);
                }
                slot.Levels.Add(item);
            }

            foreach (var pal in palDict.Values)
            {
                foreach (var slot in pal.Passives)
                    NormalizePartnerSlotLevels(slot);
            }

            PartnerPassiveList = new ObservableCollection<PartnerPalEntry>(
                DisplaySort.ByDisplayName(palDict.Values, p => p.DisplayText));

            PartnerActiveList = new();
            if (_initialized.Contains(ModuleId.Partner)) BuildPartnerActiveList();

            // 遗留扁平族列表（兼容旧代码路径）
            PartnerFamilies = new ObservableCollection<PartnerSkillEntry>(
                PartnerPassiveList.SelectMany(p => p.Passives));

            RebuildPartnerEnumOptions();

            OnPropertyChanged(nameof(PartnerItems));
            OnPropertyChanged(nameof(FilteredPartnerItems));
            OnPropertyChanged(nameof(FilteredEditItems));
            OnPropertyChanged(nameof(FilteredPartnerActiveItems));
        }

        /// <summary>
        /// PalInfo 建好后：刷新伙伴列表中文括号名，并按「中文优先于拉丁字母」重排。
        /// LoadPartnerData 早于 PalInfo.Build，首次排序时括号内常为内部 ID。
        /// </summary>
        private void RefreshPartnerListsAfterNamesReady()
        {
            if (PartnerPassiveList != null)
            {
                foreach (var p in PartnerPassiveList) p?.NotifyDisplayChanged();
                PartnerPassiveList = new ObservableCollection<PartnerPalEntry>(
                    DisplaySort.ByDisplayName(PartnerPassiveList, p => p.DisplayText));
            }
            if (PartnerActiveList != null)
            {
                foreach (var p in PartnerActiveList) p?.NotifyDisplayChanged();
                PartnerActiveList = new ObservableCollection<PartnerPalEntry>(
                    DisplaySort.ByDisplayName(PartnerActiveList, p => p.DisplayText));
            }
            if (PartnerPassiveList != null)
            {
                PartnerFamilies = new ObservableCollection<PartnerSkillEntry>(
                    PartnerPassiveList.SelectMany(p => p.Passives));
            }
            OnPropertyChanged(nameof(FilteredEditItems));
            OnPropertyChanged(nameof(FilteredPartnerActiveItems));
        }

        /// <summary>从参数表行解析 ActiveSkill 并挂到对应 PartnerSkillGroup。</summary>
        private void AttachActiveSkillToGroup(StructPropertyData paramRow, string palFName)
        {
            var data = PartnerRows.ReadPartnerActiveSkill(paramRow);
            if (data == null || !data.HasData) return;
            var group = EnsurePartnerGroup(palFName);
            group.ActiveSkill = data;
        }

        /// <summary>
        /// BOSS_/RAID_/GYM_ 等变体常无独立 PARTNERSKILL_ / PAL_FIRST_SPAWN_DESC_，
        /// 回退到去掉前缀后的基础帕鲁键（与 <see cref="PalInfo.GetIdentityCandidates"/> 一致）。
        /// </summary>
        private static IEnumerable<string> GetPartnerIdentityCandidates(string palFName)
            => PalInfo.GetIdentityCandidates(palFName);

        /// <summary>
        /// 解析伙伴技能显示名（列表「技能名[帕鲁名]」中的技能名部分）。
        /// 精确 PARTNERSKILL_ → 变体回退到基础种 PARTNERSKILL_ → 原始 ID。
        /// 不回退 PAL_NAME_。若变体精确键被误写成帕鲁名、而基础种有真正技能名，则用基础种。
        /// </summary>
        private string ResolvePartnerDisplayName(string palFName)
        {
            string exact = null;
            string fallback = null;
            foreach (var id in GetPartnerIdentityCandidates(palFName))
            {
                string skillKey = "PARTNERSKILL_" + id;
                var skillName = _nameTextList.FirstOrDefault(n =>
                    n.__rowName.Equals(skillKey, StringComparison.OrdinalIgnoreCase));
                if (skillName == null || string.IsNullOrWhiteSpace(skillName.Text))
                    continue;
                if (id.Equals(palFName, StringComparison.OrdinalIgnoreCase))
                    exact = skillName.Text;
                else if (fallback == null)
                    fallback = skillName.Text;
            }

            if (!string.IsNullOrWhiteSpace(exact))
            {
                if (!string.IsNullOrWhiteSpace(fallback)
                    && IsPartnerSkillNameLikelyPalName(palFName, exact)
                    && !IsPartnerSkillNameLikelyPalName(palFName, fallback))
                    return fallback;
                return exact;
            }

            if (!string.IsNullOrWhiteSpace(fallback))
                return fallback;
            return palFName;
        }

        /// <summary>判断技能名文案是否其实是帕鲁中文名（误回退/误写回检测）。</summary>
        private bool IsPartnerSkillNameLikelyPalName(string palFName, string skillText)
        {
            if (string.IsNullOrWhiteSpace(skillText)) return false;
            foreach (var id in GetPartnerIdentityCandidates(palFName))
            {
                string palKey = "PAL_NAME_" + id;
                var palName = _monsterNameList?.FirstOrDefault(n =>
                    n.__rowName.Equals(palKey, StringComparison.OrdinalIgnoreCase));
                if (palName != null
                    && !string.IsNullOrWhiteSpace(palName.Text)
                    && skillText.Equals(palName.Text.Trim(), StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        /// <summary>若存在可解析的伙伴技能名表项则返回原文，否则 null（用于判断是否列入 ActiveSkill-only）。</summary>
        private string ResolvePartnerSkillName(string palFName, out string matchedKey)
        {
            matchedKey = null;
            foreach (var id in GetPartnerIdentityCandidates(palFName))
            {
                string skillKey = "PARTNERSKILL_" + id;
                var skillName = _nameTextList.FirstOrDefault(n =>
                    n.__rowName.Equals(skillKey, StringComparison.OrdinalIgnoreCase));
                if (skillName != null && !string.IsNullOrWhiteSpace(skillName.Text))
                {
                    matchedKey = skillKey;
                    return skillName.Text;
                }
            }
            return null;
        }

        private string ResolvePartnerDescription(string palFName)
        {
            foreach (var id in GetPartnerIdentityCandidates(palFName))
            {
                string descKey = "PAL_FIRST_SPAWN_DESC_" + id;
                var descItem = _palFirstActivatedInfoList.FirstOrDefault(d =>
                    d.__rowName.Equals(descKey, StringComparison.OrdinalIgnoreCase));
                if (descItem != null && !string.IsNullOrWhiteSpace(descItem.Text))
                    return descItem.Text;
            }
            return string.Empty;
        }

        private PartnerSkillGroup EnsurePartnerGroup(string palFName)
        {
            if (_partnerGroups.TryGetValue(palFName, out var group))
                return group;

            group = new PartnerSkillGroup
            {
                PalFName = palFName,
                VariantBadge = PartnerSkillGroup.ResolveVariantBadge(palFName)
            };
            group.NameText = ResolvePartnerDisplayName(palFName);
            group.DescriptionText = ResolvePartnerDescription(palFName);
            _partnerGroups[palFName] = group;
            return group;
        }

        // 被动编辑已创建共享组。主动页首次打开时只补充数据库，不能重读并丢掉未保存的被动。
        private void LoadPartnerActivePage()
        {
            _partnerSkillDatabaseAsset = AssetVault.Load(AssetCatalog.PartnerSkillDatabaseFile, _map);
            BuildPartnerActiveList();
            AttachPartnerDatabaseRows();
            AttachPassiveAndPartnerDirtyTracking();
        }

        private void BuildPartnerActiveList()
        {
            var palDict = PartnerPassiveList.ToDictionary(p => p.PalFName, StringComparer.OrdinalIgnoreCase);
            // 主动列表：有 ActiveSkill.HasData 的帕鲁（含兼有被动的）
            var activeList = new List<PartnerPalEntry>();
            foreach (var kv in _partnerGroups)
            {
                if (kv.Value?.HasActiveSkill != true) continue;
                if (palDict.TryGetValue(kv.Key, out var existing))
                {
                    activeList.Add(existing);
                }
                else
                {
                    activeList.Add(new PartnerPalEntry
                    {
                        PalFName = kv.Key,
                        Group = kv.Value
                    });
                }
            }
            PartnerActiveList = new ObservableCollection<PartnerPalEntry>(
                DisplaySort.ByDisplayName(activeList, p => p.DisplayText));
        }
    }
}

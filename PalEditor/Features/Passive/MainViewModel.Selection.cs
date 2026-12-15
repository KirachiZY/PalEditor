using System.Windows.Threading;
using System.Windows;
using PalEditor.Util;

namespace PalEditor
{
    /// <summary>
    /// 普通词条与伙伴词条的联合检索、选择和等级切换。选择变化只更新视图状态。
    /// </summary>
    public partial class MainViewModel
    {
        private PassiveItem _selectedItem;

        public PassiveItem SelectedItem
        {
            get => _selectedItem;
            set
            {
                if (_selectedItem != value)
                {
                    _selectedItem = value;
                    // 选中通用词条时，清空被动选择（两个列表互斥）
                    if (value != null && _selectedPartnerItem != null)
                    {
                        _selectedPartnerItem = null;
                        OnPropertyChanged(nameof(SelectedPartnerItem));
                        OnPropertyChanged(nameof(HasSelectedPartnerItem));
                    }
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasSelectedItem));
                }
            }
        }

        // 当前选中的被动词条
        private PassiveItem _selectedPartnerItem;

        public PassiveItem SelectedPartnerItem
        {
            get => _selectedPartnerItem;
            set
            {
                if (_selectedPartnerItem != value)
                {
                    _selectedPartnerItem = value;
                    // 选中被动词条时，清空通用词条选择（两个列表互斥）
                    if (value != null && _selectedItem != null)
                    {
                        _selectedItem = null;
                        OnPropertyChanged(nameof(SelectedItem));
                        OnPropertyChanged(nameof(HasSelectedItem));
                    }
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(HasSelectedPartnerItem));
                }
            }
        }

        public bool HasSelectedPartnerItem => SelectedPartnerItem != null;

        /// <summary>筛选：是否显示通用词条（默认勾选）。</summary>
        private bool _filterGeneral = true;

        public bool FilterGeneral
        {
            get => _filterGeneral;
            set { _filterGeneral = value; OnPropertyChanged(); OnPropertyChanged(nameof(FilteredEditItems)); }
        }

        /// <summary>筛选：是否显示伙伴被动（默认不勾选）。</summary>
        private bool _filterPartner = false;

        public bool FilterPartner
        {
            get => _filterPartner;
            set { _filterPartner = value; OnPropertyChanged(); OnPropertyChanged(nameof(FilteredEditItems)); }
        }

        /// <summary>模糊查询关键字：对词条与伙伴被动按 名称/描述/标识 不区分大小写匹配。空串表示不过滤。</summary>
        private string _editSearchText = string.Empty;
        private DispatcherTimer _editSearchDebounceTimer;

        public string EditSearchText
        {
            get => _editSearchText;
            set
            {
                if (_editSearchText == value) return;
                _editSearchText = value;
                OnPropertyChanged();
                // 防抖：避免每个按键都重建列表
                if (_editSearchDebounceTimer == null)
                {
                    _editSearchDebounceTimer = new DispatcherTimer
                    {
                        Interval = TimeSpan.FromMilliseconds(220)
                    };
                    _editSearchDebounceTimer.Tick += (_, __) =>
                    {
                        _editSearchDebounceTimer.Stop();
                        OnPropertyChanged(nameof(FilteredEditItems));
                    };
                }
                _editSearchDebounceTimer.Stop();
                _editSearchDebounceTimer.Start();
            }
        }

        /// <summary>词条 + 伙伴被动（按帕鲁聚合）统一列表。</summary>
        public IEnumerable<EditListItem> FilteredEditItems
        {
            get
            {
                var list = new List<EditListItem>();
                string kw = _editSearchText?.Trim();
                bool hasKw = !string.IsNullOrEmpty(kw);

                if (_filterGeneral)
                {
                    foreach (var i in Items)
                    {
                        if (hasKw)
                        {
                            bool hit = DisplaySort.MatchesAny(kw, i.NameText, i.DescriptionText, i.RowName);
                            if (!hit) continue;
                        }
                        list.Add(new EditListItem { GeneralItem = i });
                    }
                }

                if (_filterPartner)
                {
                    foreach (var p in PartnerPassiveList)
                    {
                        if (hasKw)
                        {
                            bool hit =
                                DisplaySort.MatchesAny(kw, p.DisplayText, p.PalFName, p.NameText, p.DescriptionText)
                                || PalInfo.MatchesPalNameSearch(p.PalFName, kw)
                                || p.Passives.Any(s => DisplaySort.MatchesAny(kw, s.FamilyLabel, s.FamilyKey));
                            if (!hit) continue;
                        }
                        list.Add(new EditListItem { PartnerPal = p });
                    }
                }

                return list;
            }
        }

        /// <summary>当前选中的列表项包装（词条或按帕鲁聚合的伙伴被动），由 ListBox.SelectedItem 绑定。</summary>
        private EditListItem _selectedEditListItem;

        public object SelectedEditListItem
        {
            get => _selectedEditListItem;
            set
            {
                _selectedEditListItem = value as EditListItem;
                if (_selectedEditListItem?.IsPartner == true)
                {
                    var pal = _selectedEditListItem.PartnerPal;
                    bool samePal = ReferenceEquals(_selectedPartnerPal, pal);
                    _selectedPartnerPal = pal;
                    if (!samePal)
                    {
                        // 换帕鲁：默认被动 A + Lv1（先写好等级再通知，避免效果区先绑到上一只的等级）
                        _selectedPartnerPassiveSlot = pal?.Passives?.FirstOrDefault();
                        _selectedPartnerLevelItem = PickPartnerLevel(_selectedPartnerPassiveSlot, 1);
                    }
                    // 重复点击同一行：不重置被动槽与等级
                    _selectedEditItem = null;
                    OnPropertyChanged(nameof(SelectedEditListItem));
                    OnPropertyChanged(nameof(SelectedEditItem));
                    OnPropertyChanged(nameof(SelectedPartnerPal));
                    OnPropertyChanged(nameof(SelectedPartnerFamily));
                    OnPropertyChanged(nameof(SelectedPartnerPassiveSlot));
                    OnPropertyChanged(nameof(SelectedPartnerLevelItem));
                    OnPropertyChanged(nameof(SelectedPartnerLevelValue));
                    if (!samePal)
                        EnsurePartnerPassiveSlotSelectionVisual(preferLevel: 1);
                    OnPropertyChanged(nameof(SelectedEditDisplayText));
                    OnPropertyChanged(nameof(HasSelectedEditItem));
                    OnPropertyChanged(nameof(SelectedIsPartner));
                    OnPropertyChanged(nameof(SelectedIsGeneral));
                    OnPropertyChanged(nameof(HasSelectedItem));
                    return;
                }

                if (_selectedEditListItem != null)
                {
                    _selectedPartnerPal = null;
                    _selectedPartnerPassiveSlot = null;
                    _selectedPartnerLevelItem = null;
                    _selectedEditItem = _selectedEditListItem.GeneralItem;
                }
                else
                {
                    _selectedPartnerPal = null;
                    _selectedPartnerPassiveSlot = null;
                    _selectedPartnerLevelItem = null;
                    _selectedEditItem = null;
                }
                OnPropertyChanged(nameof(SelectedEditListItem));
                OnPropertyChanged(nameof(SelectedEditItem));
                OnPropertyChanged(nameof(SelectedPartnerPal));
                OnPropertyChanged(nameof(SelectedPartnerFamily));
                OnPropertyChanged(nameof(SelectedPartnerPassiveSlot));
                OnPropertyChanged(nameof(SelectedPartnerLevelItem));
                OnPropertyChanged(nameof(SelectedEditDisplayText));
                OnPropertyChanged(nameof(HasSelectedEditItem));
                OnPropertyChanged(nameof(SelectedIsPartner));
                OnPropertyChanged(nameof(SelectedIsGeneral));
                OnPropertyChanged(nameof(HasSelectedItem));
            }
        }

        /// <summary>当前选中的通用词条（右侧通用编辑表单绑定）。</summary>
        private PassiveItem _selectedEditItem;

        public PassiveItem SelectedEditItem
        {
            get => _selectedEditItem;
            set
            {
                if (_selectedEditItem != value)
                {
                    _selectedEditItem = value;
                    _selectedItem = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(SelectedEditDisplayText));
                    OnPropertyChanged(nameof(HasSelectedEditItem));
                    OnPropertyChanged(nameof(SelectedIsGeneral));
                    OnPropertyChanged(nameof(HasSelectedItem));
                }
            }
        }

        /// <summary>词条侧选中的伙伴被动帕鲁（按帕鲁聚合）。</summary>
        private PartnerPalEntry _selectedPartnerPal;

        public PartnerPalEntry SelectedPartnerPal
        {
            get => _selectedPartnerPal;
            set
            {
                if (_selectedPartnerPal != value)
                {
                    _selectedPartnerPal = value;
                    if (value != null)
                    {
                        // 换帕鲁：默认被动 A + Lv1
                        _selectedPartnerPassiveSlot = value.Passives?.FirstOrDefault();
                        _selectedPartnerLevelItem = PickPartnerLevel(_selectedPartnerPassiveSlot, 1);
                    }
                    else
                    {
                        _selectedPartnerPassiveSlot = null;
                        _selectedPartnerLevelItem = null;
                    }
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(SelectedPartnerFamily));
                    OnPropertyChanged(nameof(SelectedPartnerPassiveSlot));
                    OnPropertyChanged(nameof(SelectedPartnerLevelItem));
                    OnPropertyChanged(nameof(SelectedPartnerLevelValue));
                    if (value != null)
                        EnsurePartnerPassiveSlotSelectionVisual(preferLevel: 1);
                    OnPropertyChanged(nameof(SelectedEditDisplayText));
                    OnPropertyChanged(nameof(SelectedIsPartner));
                    OnPropertyChanged(nameof(HasSelectedEditItem));
                }
            }
        }

        /// <summary>兼容旧绑定名：等同 SelectedPartnerPal。</summary>
        public PartnerPalEntry SelectedPartnerFamily
        {
            get => SelectedPartnerPal;
            set => SelectedPartnerPal = value;
        }

        /// <summary>当前帕鲁下选中的被动技能族（同页多被动列表）。</summary>
        private PartnerSkillEntry _selectedPartnerPassiveSlot;

        public PartnerSkillEntry SelectedPartnerPassiveSlot
        {
            get => _selectedPartnerPassiveSlot;
            set
            {
                // ListBox 在 ItemsSource 随帕鲁切换时会短暂写回 null，忽略以免清掉等级下拉。
                if (value == null && _selectedPartnerPal?.Passives?.Count > 0)
                {
                    EnsurePartnerPassiveSlotSelectionVisual(preferLevel: 1);
                    return;
                }

                if (_selectedPartnerPassiveSlot != value)
                {
                    // 用户点另一条被动：默认落到该被动 Lv1
                    _selectedPartnerPassiveSlot = value;
                    _selectedPartnerLevelItem = PickPartnerLevel(value, 1);
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(SelectedPartnerLevelItem));
                    OnPropertyChanged(nameof(SelectedPartnerLevelValue));
                    SyncPartnerPassiveSlotSelectionFlags();
                    SchedulePinPartnerLevelSelection(1);
                }
                else
                {
                    SyncPartnerPassiveSlotSelectionFlags();
                }
            }
        }

        /// <summary>
        /// 同步同页多被动列表的淡黄高亮，并保证默认槽位/等级就绪。
        /// 不对槽位做 null↔回写（会换掉 Levels ItemsSource，连带效果区多次重绑闪烁）。
        /// 等级只在 ContextIdle 钉一次，且不先清空。
        /// </summary>
        private void EnsurePartnerPassiveSlotSelectionVisual(int preferLevel = 1)
        {
            if (_selectedPartnerPal?.Passives == null || _selectedPartnerPal.Passives.Count == 0)
            {
                SyncPartnerPassiveSlotSelectionFlags();
                return;
            }

            if (_selectedPartnerPassiveSlot == null
                || !_selectedPartnerPal.Passives.Contains(_selectedPartnerPassiveSlot))
            {
                _selectedPartnerPassiveSlot = _selectedPartnerPal.Passives[0];
                OnPropertyChanged(nameof(SelectedPartnerPassiveSlot));
            }

            SyncPartnerPassiveSlotSelectionFlags();
            SchedulePinPartnerLevelSelection(preferLevel);
        }

        /// <summary>按当前槽位刷新各 PartnerSkillEntry.IsSelectedSlot（UI 淡黄底绑定此属性）。</summary>
        private PartnerPalEntry _lastPartnerPassiveFlagPal;

        private void SyncPartnerPassiveSlotSelectionFlags()
        {
            if (_lastPartnerPassiveFlagPal != null
                && !ReferenceEquals(_lastPartnerPassiveFlagPal, _selectedPartnerPal)
                && _lastPartnerPassiveFlagPal.Passives != null)
            {
                foreach (var p in _lastPartnerPassiveFlagPal.Passives)
                {
                    if (p != null) p.IsSelectedSlot = false;
                }
            }

            _lastPartnerPassiveFlagPal = _selectedPartnerPal;
            var passives = _selectedPartnerPal?.Passives;
            if (passives == null) return;
            foreach (var p in passives)
            {
                if (p == null) continue;
                p.IsSelectedSlot = ReferenceEquals(p, _selectedPartnerPassiveSlot);
            }
        }

        /// <summary>选取被动等级：优先保留 preferLevel，否则 Lv1，再否则最低级。</summary>
        private static PassiveItem PickPartnerLevel(PartnerSkillEntry fam, int preferLevel = 1)
        {
            if (fam?.Levels == null || fam.Levels.Count == 0) return null;
            return fam.Levels.FirstOrDefault(l => l.PartnerLevel == preferLevel)
                ?? fam.Levels.FirstOrDefault(l => l.PartnerLevel == 1)
                ?? fam.Levels.OrderBy(l => l.PartnerLevel).FirstOrDefault();
        }

        /// <summary>兼容旧调用：默认优先 Lv1。</summary>
        private static PassiveItem PickDefaultPartnerLevel(PartnerSkillEntry fam)
            => PickPartnerLevel(fam, 1);

        /// <summary>
        /// 钉住等级下拉。不先清空（清空会触发效果区整页重绑闪烁）；
        /// 仅在引用变化时通知 SelectedPartnerLevelItem，SelectedValue 始终轻推一次给 ComboBox。
        /// </summary>
        private void PinPartnerLevelSelection(int preferLevel)
        {
            var picked = PickPartnerLevel(_selectedPartnerPassiveSlot, preferLevel);
            if (ReferenceEquals(_selectedPartnerLevelItem, picked))
            {
                OnPropertyChanged(nameof(SelectedPartnerLevelValue));
                return;
            }

            _selectedPartnerLevelItem = picked;
            OnPropertyChanged(nameof(SelectedPartnerLevelItem));
            OnPropertyChanged(nameof(SelectedPartnerLevelValue));
        }

        /// <summary>
        /// 在绑定空闲后再钉等级一次。ComboBox 换源后的清空发生在当前栈之后，
        /// 同步写入可能被清掉；只排一次 ContextIdle，避免多次渲染。
        /// </summary>
        private void SchedulePinPartnerLevelSelection(int preferLevel)
        {
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null)
            {
                PinPartnerLevelSelection(preferLevel);
                return;
            }

            // 合并同帧多次调度，只保留最后一次 preferLevel
            _pendingPartnerLevelPrefer = preferLevel;
            if (_partnerLevelPinScheduled)
                return;

            _partnerLevelPinScheduled = true;
            var slot = _selectedPartnerPassiveSlot;
            dispatcher.BeginInvoke(
                System.Windows.Threading.DispatcherPriority.ContextIdle,
                new Action(() =>
                {
                    _partnerLevelPinScheduled = false;
                    int level = _pendingPartnerLevelPrefer;
                    if (slot != null && !ReferenceEquals(_selectedPartnerPassiveSlot, slot))
                        return;
                    PinPartnerLevelSelection(level);
                }));
        }
        private bool _partnerLevelPinScheduled;

        private int _pendingPartnerLevelPrefer = 1;

        /// <summary>当前被动技能族中选中的等级（效果值按等级分别编辑）。</summary>
        private PassiveItem _selectedPartnerLevelItem;

        public PassiveItem SelectedPartnerLevelItem
        {
            get => _selectedPartnerLevelItem;
            set
            {
                // ComboBox 换源时会写回 null，忽略以免与延后钉选打架。
                if (value == null)
                    return;

                if (_selectedPartnerLevelItem != value)
                {
                    _selectedPartnerLevelItem = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(SelectedPartnerLevelValue));
                }
            }
        }

        /// <summary>
        /// 等级下拉的 SelectedValue（PartnerLevel）。比直接绑 SelectedItem 更耐 ItemsSource 换绑。
        /// </summary>
        public int? SelectedPartnerLevelValue
        {
            get => _selectedPartnerLevelItem?.PartnerLevel;
            set
            {
                if (value == null || value.Value <= 0)
                    return;

                var picked = PickPartnerLevel(_selectedPartnerPassiveSlot, value.Value);
                if (picked == null)
                    return;

                if (!ReferenceEquals(_selectedPartnerLevelItem, picked))
                {
                    _selectedPartnerLevelItem = picked;
                    OnPropertyChanged(nameof(SelectedPartnerLevelItem));
                }
                OnPropertyChanged();
            }
        }

        /// <summary>顶栏「伙伴技能」选中的帕鲁。</summary>
        private PartnerPalEntry _selectedPartnerActivePal;

        public PartnerPalEntry SelectedPartnerActivePal
        {
            get => _selectedPartnerActivePal;
            set
            {
                if (_selectedPartnerActivePal != value)
                {
                    _selectedPartnerActivePal = value;
                    OnPropertyChanged();
                    OnPropertyChanged(nameof(SelectedPartnerActiveSkill));
                    OnPropertyChanged(nameof(HasSelectedPartnerActiveSkill));
                    OnPropertyChanged(nameof(SelectedPartnerDatabase));
                    OnPropertyChanged(nameof(HasSelectedPartnerDatabase));
                    OnPropertyChanged(nameof(HasPartnerSkillDatabaseAsset));
                    OnPropertyChanged(nameof(ShowMissingPartnerSkillDatabaseHint));
                    OnPropertyChanged(nameof(UseCoolTimeOverride));
                    OnPropertyChanged(nameof(UseEffectTimeOverride));
                    OnPropertyChanged(nameof(HasSelectedPartnerActivePal));
                }
            }
        }

        public bool HasSelectedPartnerActivePal => SelectedPartnerActivePal != null;

        /// <summary>主动栏目当前 ActiveSkill；词条侧不再绑定主动参数。</summary>
        public PartnerActiveSkillData SelectedPartnerActiveSkill => SelectedPartnerActivePal?.ActiveSkill;

        public bool HasSelectedPartnerActiveSkill => SelectedPartnerActiveSkill?.HasData == true;

        /// <summary>DT_PartnerSkill 行（ExecCost / IdleCost / CoolDownTime 等）。</summary>
        public PartnerDatabaseRowData SelectedPartnerDatabase => SelectedPartnerActivePal?.DatabaseRow;

        public bool HasSelectedPartnerDatabase => SelectedPartnerDatabase != null;

        public bool HasPartnerSkillDatabaseAsset => _partnerSkillDatabaseAsset?.Exports != null;

        public bool ShowMissingPartnerSkillDatabaseHint => !HasPartnerSkillDatabaseAsset;

        /// <summary>启用后写 ActiveSkill_OverWriteCoolTimeByRank；关闭则空数组，回退 Database.CoolDownTime。</summary>
        public bool UseCoolTimeOverride
        {
            get => SelectedPartnerActiveSkill?.UseCoolTimeOverride ?? false;
            set
            {
                var skill = SelectedPartnerActiveSkill;
                if (skill == null) return;
                if (value == skill.UseCoolTimeOverride) return;
                if (value)
                {
                    float seed = PartnerFloatText.ParseOrDefault(SelectedPartnerDatabase?.CoolDownTime);
                    skill.SeedCoolTimesFromBase(seed);
                }
                else
                {
                    skill.UseCoolTimeOverride = false;
                }
                MarkDirty(DirtyTables.PartnerParameter);
                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedPartnerActiveSkill));
            }
        }

        public bool UseEffectTimeOverride
        {
            get => SelectedPartnerActiveSkill?.UseEffectTimeOverride ?? false;
            set
            {
                var skill = SelectedPartnerActiveSkill;
                if (skill == null) return;
                if (value == skill.UseEffectTimeOverride) return;
                if (value)
                {
                    float seed = PartnerFloatText.ParseOrDefault(SelectedPartnerDatabase?.EffectTime);
                    skill.SeedEffectTimesFromBase(seed);
                }
                else
                {
                    skill.UseEffectTimeOverride = false;
                }
                MarkDirty(DirtyTables.PartnerParameter);
                OnPropertyChanged();
                OnPropertyChanged(nameof(SelectedPartnerActiveSkill));
            }
        }

        /// <summary>标题栏显示的当前编辑项文本。</summary>
        public string SelectedEditDisplayText
        {
            get
            {
                if (SelectedPartnerPal != null) return SelectedPartnerPal.DisplayText;
                if (SelectedEditItem != null) return SelectedEditItem.DisplayText;
                return string.Empty;
            }
        }

        public bool HasSelectedEditItem => SelectedEditItem != null || SelectedPartnerPal != null;

        public bool SelectedIsPartner => SelectedPartnerPal != null;

        public bool SelectedIsGeneral => SelectedEditItem != null && !SelectedEditItem.IsPartnerSkill;

        public bool HasSelectedItem => SelectedItem != null;
    }
}

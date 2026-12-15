using System.Collections.ObjectModel;
using System.Windows.Input;

namespace PalEditor
{
    /// <summary>
    /// 主窗口的选项卡状态与帮助面板。选项卡顺序需与 MainWindow.xaml 保持一致。
    /// </summary>
    public partial class MainViewModel
    {
        // 使用说明
        public ObservableCollection<HelpModuleItem> HelpModules { get; } = HelpGuideCatalog.CreateAll();
        public ICommand ToggleHelpModuleCommand { get; }
        private HelpModuleItem _selectedHelpModule;

        public HelpModuleItem SelectedHelpModule
        {
            get => _selectedHelpModule;
            private set
            {
                if (_selectedHelpModule == value) return;
                _selectedHelpModule = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(HasExpandedHelpModule));
            }
        }

        public bool HasExpandedHelpModule => SelectedHelpModule != null;

        private string _isPassiveSkillTabSelected = "Visible";

        private string _isWazaSkillTabSelected = "Collapsed";

        private string _isMonsterTabSelected = "Collapsed";

        private string _isCombiUniqueTabSelected = "Collapsed";

        public string IsMonsterTabSelected
        {
            get => _isMonsterTabSelected;
            set
            {
                if (_isMonsterTabSelected != value)
                {
                    _isMonsterTabSelected = value;
                    OnPropertyChanged();
                }
            }
        }

        public string IsPassiveSkillTabSelected
        {
            get => _isPassiveSkillTabSelected;
            set
            {
                if (_isPassiveSkillTabSelected != value)
                {
                    _isPassiveSkillTabSelected = value;
                    OnPropertyChanged();
                }
            }
        }

        public string IsPartnerSkillTabSelected
        {
            get => _isPartnerSkillTabSelected;
            set
            {
                if (_isPartnerSkillTabSelected != value)
                {
                    _isPartnerSkillTabSelected = value;
                    OnPropertyChanged();
                }
            }
        }

        private string _isPartnerSkillTabSelected = "Collapsed";

        public string IsWazaSkillTabSelected
        {
            get => _isWazaSkillTabSelected;
            set
            {
                if (_isWazaSkillTabSelected != value)
                {
                    _isWazaSkillTabSelected = value;
                    OnPropertyChanged();
                }
            }
        }

        public string IsCombiUniqueTabSelected
        {
            get => _isCombiUniqueTabSelected;
            set
            {
                if (_isCombiUniqueTabSelected != value)
                {
                    _isCombiUniqueTabSelected = value;
                    OnPropertyChanged();
                }
            }
        }

        private int _currentTab;
        private int _selectedProgressIndex;

        public int SelectedProgressIndex
        {
            get => _selectedProgressIndex;
            set
            {
                if (value < 0 || value == _selectedProgressIndex) return;
                if (_currentTab == 10 && !TryOpenModule(value == 0 ? ModuleId.Friendship : ModuleId.Technology))
                {
                    OnPropertyChanged();
                    return;
                }
                _selectedProgressIndex = value;
                OnPropertyChanged();
            }
        }

        public void OnTabChanged(int selectedIndex) => TrySelectTab(selectedIndex);

        internal bool TrySelectTab(int selectedIndex)
        {
            ModuleId? module = selectedIndex switch
            {
                1 => ModuleId.Partner,
                4 => ModuleId.Npc,
                5 => ModuleId.Breeding,
                6 => ModuleId.Spawner,
                7 => IsBaseCampBuildingTabSelected ? ModuleId.Building : ModuleId.BaseCamp,
                8 => IsShopPalTabSelected ? ModuleId.PalShop : ModuleId.ItemShop,
                9 => ModuleId.Item,
                10 => SelectedProgressIndex == 0 ? ModuleId.Friendship : ModuleId.Technology,
                11 => ModuleId.Arena,
                _ => null
            };
            if (module.HasValue && !TryOpenModule(module.Value)) return false;
            _currentTab = selectedIndex;
            IsPassiveSkillTabSelected = selectedIndex == 0 ? "Visible" : "Collapsed";
            IsPartnerSkillTabSelected = selectedIndex == 1 ? "Visible" : "Collapsed";
            IsWazaSkillTabSelected = selectedIndex == 2 ? "Visible" : "Collapsed";
            IsMonsterTabSelected = selectedIndex == 3 ? "Visible" : "Collapsed";
            IsCombiUniqueTabSelected = selectedIndex == 5 ? "Visible" : "Collapsed";
            return true;
        }

        private void ToggleHelpModule(HelpModuleItem item)
        {
            if (item == null) return;
            bool open = !item.IsExpanded;
            foreach (var m in HelpModules)
                m.IsExpanded = false;
            item.IsExpanded = open;
            SelectedHelpModule = open ? item : null;
        }
    }
}

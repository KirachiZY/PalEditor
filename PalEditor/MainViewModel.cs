using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using PalEditor.Util;

namespace PalEditor
{
    /// <summary>
    /// 主窗口的绑定入口。负责初始化顺序和通知，具体命令与编辑逻辑按功能分布在 Features 和 Workspace 中。
    /// </summary>
    public partial class MainViewModel : INotifyPropertyChanged
    {
        private DateTime _lastSaveTime = DateTime.MinValue;

        public DateTime LastSaveTime
        {
            get => _lastSaveTime;
            set
            {
                _lastSaveTime = value;
                OnPropertyChanged();
            }
        }

        // 将保存与导出绑定到同一个模块，避免命令名和显示名称之间产生隐式依赖。
        private (ICommand Save, ICommand Export) ModuleCommands(ModuleId id) =>
            (new RelayCommand(() => SaveSingle(id)), new RelayCommand(() => ExportSingle(id)));

        public MainViewModel()
        {
            LoadAllData();

            // 更新包旧布局：启动迁移后自动把 vm 里的上次修改同步进新资源
            if (AssetStartupState.ConsumePendingAutoSync())
                SyncVersions(silent: true);

            LoadCommand = new RelayCommand(LoadAllData);
            SaveCommand = new RelayCommand(SaveAllData);
            AddNewItemCommand = new RelayCommand(AddNewItem);
            (SavePassiveCommand, ExportModCommand) = ModuleCommands(ModuleId.Passive);
            RestoreDefaultCommand = new RelayCommand(RestoreDefault);
            (SavePartnerActiveCommand, ExportPartnerActiveModCommand) = ModuleCommands(ModuleId.Partner);
            RestorePartnerActiveCommand = new RelayCommand(RestorePartnerActive);
            ToggleHelpModuleCommand = new RelayCommand<HelpModuleItem>(ToggleHelpModule);

            // 一键还原全部
            RestoreAllCommand = new RelayCommand(RestoreAll);

            // 主动技能
            (SaveWazaCommand, ExportWazaModCommand) = ModuleCommands(ModuleId.Waza);
            RestoreWazaCommand = new RelayCommand(RestoreWaza);

            (SaveMonsterCommand, ExportMonsterModCommand) = ModuleCommands(ModuleId.Monster);
            RestoreMonsterCommand = new RelayCommand(RestoreMonster);

            (SaveNpcCommand, ExportNpcModCommand) = ModuleCommands(ModuleId.Npc);
            RestoreNpcCommand = new RelayCommand(RestoreNpc);

            // 怪物分布
            (SaveSpawnerCommand, ExportSpawnerModCommand) = ModuleCommands(ModuleId.Spawner);
            RestoreSpawnerCommand = new RelayCommand(RestoreSpawner);
            // 基地编辑
            (SaveBaseCampCommand, ExportBaseCampModCommand) = ModuleCommands(ModuleId.BaseCamp);
            RestoreBaseCampCommand = new RelayCommand(RestoreBaseCamp);
            // 建筑编辑
            (SaveBuildObjectCommand, ExportBuildObjectModCommand) = ModuleCommands(ModuleId.Building);
            RestoreBuildObjectCommand = new RelayCommand(RestoreBuildObject);
            // 商店编辑
            (SaveShopCreateCommand, ExportShopCreateModCommand) = ModuleCommands(ModuleId.PalShop);
            RestoreShopCreateCommand = new RelayCommand(RestoreShopCreate);
            AddShopPalIdCommand = new RelayCommand(AddShopPalId);
            RemoveShopPalIdCommand = new RelayCommand<ShopPalIdItem>(RemoveShopPalId);

            // 物品商店
            (SaveItemShopCommand, ExportItemShopModCommand) = ModuleCommands(ModuleId.ItemShop);
            RestoreItemShopCommand = new RelayCommand(RestoreItemShop);
            AddItemShopProductCommand = new RelayCommand(AddItemShopProduct);
            RemoveItemShopProductCommand = new RelayCommand<ItemShopProductItem>(RemoveItemShopProduct);
            AddItemShopLotteryEntryCommand = new RelayCommand(AddItemShopLotteryEntry);
            RemoveItemShopLotteryEntryCommand = new RelayCommand<ItemShopLotteryEntry>(RemoveItemShopLotteryEntry);

            // 物品与点数
            (SaveEquipmentCommand, ExportEquipmentModCommand) = ModuleCommands(ModuleId.Item);
            RestoreEquipmentCommand = new RelayCommand(RestoreEquipment);
            (SaveFriendshipCommand, ExportFriendshipModCommand) = ModuleCommands(ModuleId.Friendship);
            RestoreFriendshipCommand = new RelayCommand(RestoreFriendship);
            AddFriendshipCommand = new RelayCommand(AddFriendship);
            DeleteFriendshipCommand = new RelayCommand(DeleteFriendship, () => FriendshipItems.Count > 0);
            (SaveTechCommand, ExportTechCommand) = ModuleCommands(ModuleId.Technology);
            RestoreTechCommand = new RelayCommand(RestoreTech);

            AddWazaMasterLevelCommand = new RelayCommand(AddWazaMasterLevel);
            RemoveWazaMasterLevelCommand = new RelayCommand<WazaMasterLevelItem>(RemoveWazaMasterLevel);

            // 特殊配种
            (SaveCombiUniqueCommand, ExportCombiUniqueModCommand) = ModuleCommands(ModuleId.Breeding);
            RestoreCombiUniqueCommand = new RelayCommand(RestoreCombiUnique);
            AddNewCombiUniqueItemCommand = new RelayCommand(AddNewCombiUniqueItem);

            // 竞技场 NPC
            (SaveArenaSoloNPCCommand, ExportArenaSoloNPCModCommand) = ModuleCommands(ModuleId.Arena);
            RestoreArenaSoloNPCCommand = new RelayCommand(RestoreArenaSoloNPC);
            DeleteArenaSoloNPCCommand = new RelayCommand(DeleteArenaSoloNPC, () => SelectedArenaSoloNPCItem != null);

            // 批量导出
            ExportBatchCommand = new RelayCommand(ExportBatchMod);
            // 游戏 Pak 路径设置
            AutoDetectPakPathCommand = new RelayCommand(DetectAndSetPakPath);
            DeleteModsCommand = new RelayCommand(DeleteMods, () => IsGamePakPathValid);

            SyncVersionsCommand = new RelayCommand(SyncVersions, () => !IsSyncingGamePak);
            SyncGamePakCommand = new RelayCommand(StartSyncGamePak, () => !IsSyncingGamePak && IsGamePakPathValid);
        }

        public event PropertyChangedEventHandler? PropertyChanged;

        protected void OnPropertyChanged([CallerMemberName] string? name = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
    }
}

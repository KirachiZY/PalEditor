using System.Windows.Input;

namespace PalEditor
{
    /// <summary>
    /// 保留 XAML 使用的命令属性。命令只构造一次，避免切换页面时重复订阅。
    /// </summary>
    public partial class MainViewModel
    {
        public ICommand SyncVersionsCommand { get; }
        public ICommand SyncGamePakCommand { get; }

        // 基础操作与词条
        public ICommand LoadCommand { get; }
        public ICommand SaveCommand { get; }
        public ICommand AddNewItemCommand { get; }
        public ICommand ExportModCommand { get; }
        public ICommand SavePassiveCommand { get; }
        public ICommand RestoreDefaultCommand { get; }
        public ICommand SavePartnerActiveCommand { get; }
        public ICommand ExportPartnerActiveModCommand { get; }
        public ICommand RestorePartnerActiveCommand { get; }

        // 一键还原全部
        public ICommand RestoreAllCommand { get; }

        // 主动技能
        public ICommand SaveWazaCommand { get; }
        public ICommand ExportWazaModCommand { get; }
        public ICommand RestoreWazaCommand { get; }

        // 帕鲁与 NPC
        public ICommand SaveMonsterCommand { get; }
        public ICommand ExportMonsterModCommand { get; }
        public ICommand RestoreMonsterCommand { get; }
        public ICommand SaveNpcCommand { get; }
        public ICommand ExportNpcModCommand { get; }
        public ICommand RestoreNpcCommand { get; }

        // 怪物分布
        public ICommand SaveSpawnerCommand { get; }
        public ICommand ExportSpawnerModCommand { get; }
        public ICommand RestoreSpawnerCommand { get; }

        // 基地编辑
        public ICommand SaveBaseCampCommand { get; }
        public ICommand ExportBaseCampModCommand { get; }
        public ICommand RestoreBaseCampCommand { get; }

        // 建筑编辑
        public ICommand SaveBuildObjectCommand { get; }
        public ICommand ExportBuildObjectModCommand { get; }
        public ICommand RestoreBuildObjectCommand { get; }

        // 商店编辑
        public ICommand SaveShopCreateCommand { get; }
        public ICommand ExportShopCreateModCommand { get; }
        public ICommand RestoreShopCreateCommand { get; }
        public ICommand AddShopPalIdCommand { get; }
        public ICommand RemoveShopPalIdCommand { get; }

        // 物品商店
        public ICommand SaveItemShopCommand { get; }
        public ICommand ExportItemShopModCommand { get; }
        public ICommand RestoreItemShopCommand { get; }
        public ICommand AddItemShopProductCommand { get; }
        public ICommand RemoveItemShopProductCommand { get; }
        public ICommand AddItemShopLotteryEntryCommand { get; }
        public ICommand RemoveItemShopLotteryEntryCommand { get; }

        // 装备编辑
        public ICommand SaveEquipmentCommand { get; }
        public ICommand ExportEquipmentModCommand { get; }
        public ICommand RestoreEquipmentCommand { get; }
        public ICommand SaveFriendshipCommand { get; }
        public ICommand ExportFriendshipModCommand { get; }
        public ICommand RestoreFriendshipCommand { get; }
        public ICommand AddFriendshipCommand { get; }
        public ICommand DeleteFriendshipCommand { get; }

        // 科技点数与帕鲁掌握等级
        public ICommand SaveTechCommand { get; }
        public ICommand RestoreTechCommand { get; }
        public ICommand ExportTechCommand { get; }
        public ICommand AddWazaMasterLevelCommand { get; }
        public ICommand RemoveWazaMasterLevelCommand { get; }

        // 特殊配种
        public ICommand SaveCombiUniqueCommand { get; }
        public ICommand ExportCombiUniqueModCommand { get; }
        public ICommand RestoreCombiUniqueCommand { get; }
        public ICommand AddNewCombiUniqueItemCommand { get; }

        // 竞技场 NPC
        public ICommand SaveArenaSoloNPCCommand { get; }
        public ICommand ExportArenaSoloNPCModCommand { get; }
        public ICommand RestoreArenaSoloNPCCommand { get; }
        public ICommand DeleteArenaSoloNPCCommand { get; }

        // 批量导出
        public ICommand ExportBatchCommand { get; }

        // 游戏 Pak 路径设置
        public ICommand AutoDetectPakPathCommand { get; }
        public ICommand DeleteModsCommand { get; }
    }
}

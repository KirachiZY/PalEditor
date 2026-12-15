namespace PalEditor;

/// <summary>
/// 旧版本已保存的模型使用这些键查找 JSON。快照可以合并多张表，路径与游戏包中的文件并非一一对应。
/// 例如基地等级快照也含基地任务，物品快照命名沿用旧版 Equipment。
/// </summary>
internal static class SnapshotPaths
{
    public const string MainAssetJson = @"Asset\vm\Passive\DT_PassiveSkill_Main_Common.json";
    public const string WazaDataTableJson = @"Asset\vm\Waza\DT_WazaDataTable_Common.json";
    public const string MonsterParamJson = @"Asset\vm\Character\DT_PalMonsterParameter_Common.json";
    public const string CombiUniqueParamJson = @"Asset\vm\Character\DT_PalCombiUnique.json";
    public const string ArenaJson = @"Asset\vm\Arean\DT_ArenaSoloNPCTable.json";
    public const string PalDropItemJson = @"Asset\vm\Character\DT_PalDropItem_Common.json";
    public const string EquipmentItemJson = @"Asset\vm\Item\DT_ItemDataTable_Equipment.json";
    public const string NpcParamJson = @"Asset\vm\Character\DT_PalHumanParameter_Common.json";
    public const string SpawnerJson = @"Asset\vm\Spawner\DT_PalWildSpawner.json";
    public const string BaseCampLevelJson = @"Asset\vm\BaseCamp\DT_BaseCampLevelData.json";
    public const string BuildObjectDataJson = @"Asset\vm\MapObject\Building\DT_BuildObjectDataTable_Common.json";
    public const string ShopCreateJson = @"Asset\vm\PalShop\DT_PalShopCreateData.json";
    public const string ItemShopCreateJson = @"Asset\vm\ItemShop\DT_ItemShopCreateData_Common.json";
    public const string ItemShopLotteryJson = @"Asset\vm\ItemShop\DT_ItemShopLotteryData_Common.json";
    public const string FriendshipJson = @"Asset\vm\Friendship\DT_FriendshipRankTable.json";
    public const string TechJson = @"Asset\vm\Technology\DT_TechnologyRecipeUnlock_Common.json";
    public const string WazaMasterJson = @"Asset\vm\Waza\DT_WazaMasterLevel_Common.json";
}

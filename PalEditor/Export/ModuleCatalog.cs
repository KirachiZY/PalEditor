using static PalEditor.AssetCatalog;

namespace PalEditor;

/// <summary>稳定的业务标识。界面标题可以调整，不参与保存方法的查找。</summary>
internal enum ModuleId
{
    Passive,
    Partner,
    Waza,
    Monster,
    Npc,
    Breeding,
    Spawner,
    BaseCamp,
    Building,
    Item,
    PalShop,
    ItemShop,
    Friendship,
    Arena,
    Technology,
}

/// <summary>固定依赖只列出模组需要覆盖的文件。只读索引与按需加载的蓝图不在这里。</summary>
internal sealed record EditorModule(ModuleId Id, string Title, string Prefix, IReadOnlyList<string> Files)
{
    public bool SoloOnly => Id == ModuleId.Spawner;
}

/// <summary>这里的顺序同时决定选择窗口的顺序和全部保存的顺序。</summary>
internal static class ModuleCatalog
{
    public static IReadOnlyList<EditorModule> All { get; } = Array.AsReadOnly<EditorModule>(
    [
        // 伙伴被动换绑后，主表和 Parameter 必须一起进入模组。
        new(ModuleId.Passive, "词条", "Passive", [
            DescTextFile, NameTextFile, MainAssetFile,
            PartnerSkillParameterFile, PriceTableFile, PalFirstActivatedInfoFile]),
        new(ModuleId.Partner, "伙伴技能", "PartnerSkill", [PartnerSkillParameterFile]),
        new(ModuleId.Waza, "技能", "WAZA", [WazaDataTableFile]),
        // 掌握等级和掉落由帕鲁页维护，技能页只导出技能定义。
        new(ModuleId.Monster, "帕鲁", "Pal", [
            MonsterParamFile, MonsterNameFile, MonsterTitleFile,
            PalLongDescFile, WazaMasterLevelFile, PalDropItemFile]),
        new(ModuleId.Npc, "NPC", "NPC", [NpcParamFile, NpcNameFile]),
        new(ModuleId.Breeding, "配种", "CombiUnique", [CombiUniqueParamFile]),
        new(ModuleId.Spawner, "怪物分布", "Spawner", [SpawnerFile]),
        new(ModuleId.BaseCamp, "基地", "BaseCamp", [BaseCampLevelFile, BaseCampTaskFile]),
        new(ModuleId.Building, "建筑", "BuildObject", [BuildObjectDataFile]),
        new(ModuleId.Item, "物品", "Item", [StaticItemDataAssetFile, ItemNameTextFile]),
        new(ModuleId.PalShop, "商店", "PalShop", [ShopCreateFile]),
        new(ModuleId.ItemShop, "物品商店", "ItemShop", [ItemShopCreateFile, ItemShopLotteryFile]),
        new(ModuleId.Friendship, "亲密度", "Friendship", [FriendshipFile]),
        new(ModuleId.Arena, "竞技场NPC", "ArenaSoloNPC", [ArenaFile]),
        new(ModuleId.Technology, "科技", "Technology", [TechFile]),
    ]);

    public static EditorModule Get(ModuleId id) => All.Single(module => module.Id == id);
}

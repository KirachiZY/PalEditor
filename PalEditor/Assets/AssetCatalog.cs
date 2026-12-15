using System.Collections.Frozen;
using System.IO;

namespace PalEditor;

/// <summary>
/// 编辑器维护的固定资产。读取、还原和导出始终使用逻辑路径，由 AssetMask 处理磁盘命名。
/// 生成游戏路径时保留原名。新增表时同步登记 ContentDirectories，并指定导出模块。
/// </summary>
internal static class AssetCatalog
{
    public const string MapFile = "Mappings.usmap";
    public const string SheetsDirectory = @"Pal\Content\Pal\Blueprint\Spawner\SheetsVariant";
    public const string EditorSheetsDirectory = @"Asset\Editor\Spawner\SheetsVariant";
    private const string Tables = @"Pal\Content\Pal\DataTable";
    private const string ChineseText = @"Pal\Content\L10N\zh-Hans\Pal\DataTable\Text";

    public const string MainAssetFile = @"Asset\Editor\Passive\DT_PassiveSkill_Main_Common.uasset";
    // 帕鲁到词条行的绑定表。词条和伙伴技能都可能修改。
    public const string PartnerSkillParameterFile = @"Asset\Editor\Passive\DT_PartnerSkillParameter.uasset";
    // 仅同步复合表。词条编辑和导出使用 Main_Common。
    public const string PassiveCompositeFile = @"Asset\Editor\Passive\DT_PassiveSkill_Main.uasset";
    public const string PriceTableFile = @"Asset\Editor\Passive\DT_OperatingTablePassiveSkillDataTable.uasset";
    public const string DescTextFile = @"Asset\Editor\Passive\DT_SkillDescText_Common.uasset";
    public const string NameTextFile = @"Asset\Editor\Passive\DT_SkillNameText_Common.uasset";

    public const string PartnerSkillDatabaseFile = @"Asset\Editor\PartnerSkill\DT_PartnerSkill.uasset";

    public const string WazaDataTableFile = @"Asset\Editor\Waza\DT_WazaDataTable_Common.uasset";
    public const string WazaMasterLevelFile = @"Asset\Editor\Waza\DT_WazaMasterLevel_Common.uasset";

    public const string MonsterParamFile = @"Asset\Editor\Character\DT_PalMonsterParameter_Common.uasset";
    public const string PalDropItemFile = @"Asset\Editor\Character\DT_PalDropItem_Common.uasset";
    public const string CombiUniqueParamFile = @"Asset\Editor\Character\DT_PalCombiUnique.uasset";
    public const string NpcParamFile = @"Asset\Editor\Character\DT_PalHumanParameter_Common.uasset";
    public const string MonsterNameFile = @"Asset\Editor\Character\DT_PalNameText_Common.uasset";
    public const string MonsterTitleFile = @"Asset\Editor\Character\DT_NamePrefixText_Common.uasset";

    public const string PalLongDescFile = @"Asset\Editor\Text\DT_PalLongDescriptionText.uasset";
    // 词条与帕鲁共用介绍文本。
    public const string PalFirstActivatedInfoFile = @"Asset\Editor\Text\DT_PalFirstActivatedInfoText.uasset";
    public const string ItemNameTextFile = @"Asset\Editor\Text\DT_ItemNameText_Common.uasset";
    public const string NpcNameFile = @"Asset\Editor\Text\DT_UniqueNPCText_Common.uasset";
    public const string MapObjectNameTextFile = @"Asset\Editor\Text\DT_MapObjectNameText_Common.uasset";
    public const string TechNameTextFile = @"Asset\Editor\Text\DT_TechnologyNameText_Common.uasset";

    public const string SpawnerFile = @"Asset\Editor\Spawner\DT_PalWildSpawner.uasset";

    public const string BaseCampLevelFile = @"Asset\Editor\BaseCamp\DT_BaseCampLevelData.uasset";
    public const string BaseCampTaskFile = @"Asset\Editor\BaseCamp\DT_BaseCampTask.uasset";

    public const string BuildObjectDataFile = @"Asset\Editor\MapObject\Building\DT_BuildObjectDataTable_Common.uasset";

    public const string StaticItemDataAssetFile = @"Asset\Editor\DataAsset\Item\DA_StaticItemDataAsset.uasset";

    // 提供物品 ID 索引。物品数值写入 DA_StaticItemDataAsset。
    public const string ItemDataTableFile = @"Asset\Editor\Item\DT_ItemDataTable.uasset";

    public const string ShopCreateFile = @"Asset\Editor\PalShop\DT_PalShopCreateData.uasset";

    public const string ItemShopCreateFile = @"Asset\Editor\ItemShop\DT_ItemShopCreateData_Common.uasset";
    public const string ItemShopLotteryFile = @"Asset\Editor\ItemShop\DT_ItemShopLotteryData_Common.uasset";

    public const string FriendshipFile = @"Asset\Editor\Friendship\DT_FriendshipRankTable.uasset";

    public const string TechFile = @"Asset\Editor\Technology\DT_TechnologyRecipeUnlock_Common.uasset";

    // 历史目录拼写 Arean 参与磁盘路径映射，游戏内目录是 Arena。
    public const string ArenaFile = @"Asset\Editor\Arean\DT_ArenaSoloNPCTable.uasset";

    // 同一个逻辑源只能对应一个游戏目录。注册只读索引不会使它自动进入任何模组。
    public static IReadOnlyDictionary<string, string> ContentDirectories { get; } =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [MainAssetFile] = Tables + @"\PassiveSkill",
            [PartnerSkillParameterFile] = Tables + @"\PassiveSkill",
            [PassiveCompositeFile] = Tables + @"\PassiveSkill",
            [PriceTableFile] = Tables + @"\MapObject",
            [DescTextFile] = ChineseText,
            [NameTextFile] = ChineseText,
            [PartnerSkillDatabaseFile] = Tables + @"\PartnerSkill",
            [WazaDataTableFile] = Tables + @"\Waza",
            [WazaMasterLevelFile] = Tables + @"\Waza",
            [MonsterParamFile] = Tables + @"\Character",
            [PalDropItemFile] = Tables + @"\Character",
            [CombiUniqueParamFile] = Tables + @"\Character",
            [NpcParamFile] = Tables + @"\Character",
            [MonsterNameFile] = ChineseText,
            [MonsterTitleFile] = ChineseText,
            [PalLongDescFile] = ChineseText,
            [PalFirstActivatedInfoFile] = ChineseText,
            [ItemNameTextFile] = ChineseText,
            [NpcNameFile] = ChineseText,
            [MapObjectNameTextFile] = ChineseText,
            [TechNameTextFile] = ChineseText,
            [SpawnerFile] = Tables + @"\Spawner",
            [BaseCampLevelFile] = Tables + @"\BaseCamp",
            [BaseCampTaskFile] = Tables + @"\BaseCamp",
            [BuildObjectDataFile] = Tables + @"\MapObject\Building",
            [StaticItemDataAssetFile] = @"Pal\Content\Pal\DataAsset\Item",
            [ItemDataTableFile] = Tables + @"\Item",
            [ShopCreateFile] = Tables + @"\PalShop",
            [ItemShopCreateFile] = Tables + @"\ItemShop",
            [ItemShopLotteryFile] = Tables + @"\ItemShop",
            [FriendshipFile] = Tables + @"\Friendship",
            [TechFile] = Tables + @"\Technology",
            [ArenaFile] = Tables + @"\Arena",
        }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);

    /// <summary>由导出路径反向建立主包索引。CUE4Parse 使用正斜杠，每组有两个独立的包内条目。</summary>
    public static IReadOnlyDictionary<string, string> SyncMap { get; } = BuildSyncMap();

    private static IReadOnlyDictionary<string, string> BuildSyncMap()
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (editorFile, gameDirectory) in ContentDirectories)
        {
            var gameFile = Path.Combine(gameDirectory, Path.GetFileName(editorFile)).Replace('\\', '/');
            result.Add(gameFile, editorFile);
            result.Add(Path.ChangeExtension(gameFile, ".uexp"), Path.ChangeExtension(editorFile, ".uexp"));
        }
        return result.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
    }
}

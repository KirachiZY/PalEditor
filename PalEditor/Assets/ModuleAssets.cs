using static PalEditor.AssetCatalog;

namespace PalEditor;

/// <summary>模块的读取依赖与导出清单分开。只读索引不能意外进入用户的模组。</summary>
internal static class ModuleAssets
{
    public static readonly IReadOnlyList<ModuleId> Startup = [ModuleId.Passive, ModuleId.Waza, ModuleId.Monster];

    public static IReadOnlyList<string> Required(ModuleId id)
    {
        var files = ModuleCatalog.Get(id).Files;
        return id switch
        {
            ModuleId.Passive => [..files, PassiveCompositeFile],
            // 掉落物选择器需要物品名称和 ID，但启动无需读取物品属性 DataAsset。
            ModuleId.Monster => [..files, ItemDataTableFile, ItemNameTextFile],
            ModuleId.Partner => [..files, PartnerSkillDatabaseFile],
            ModuleId.Building => [..files, MapObjectNameTextFile],
            ModuleId.BaseCamp => [..files, BuildObjectDataFile, MapObjectNameTextFile],
            ModuleId.Technology => [..files, TechNameTextFile, BuildObjectDataFile, MapObjectNameTextFile],
            ModuleId.ItemShop => [..files, StaticItemDataAssetFile],
            ModuleId.Arena or ModuleId.Spawner or ModuleId.PalShop => [..files, NpcParamFile, NpcNameFile],
            _ => files
        };
    }

    public static IEnumerable<string> SeedFiles => Startup.SelectMany(Required).Distinct(StringComparer.OrdinalIgnoreCase);
}

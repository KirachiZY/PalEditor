using PalEditor.Util;
using static PalEditor.AssetCatalog;

namespace PalEditor;

/// <summary>
/// 只负责决定打包内容。保存和打包均由调用方执行，测试可以传入虚拟文件清单。
/// </summary>
internal static class ExportPlanner
{
    public static PakBatch Describe(EditorModule module) => new()
    {
        Module = module.Id,
        Name = module.Title,
        RootFolderPrefix = module.Prefix,
        SoloOnly = module.SoloOnly
    };

    /// <summary>
    /// 先保存全部所选模块，再读取动态依赖。保存刷怪数据会更新已修改蓝图集合，
    /// 提前构建文件列表会漏掉本次首次编辑的蓝图。任何校验失败均阻止打包。
    /// </summary>
    public static List<PakBatch> Prepare(
        IEnumerable<ModuleId> selected,
        Func<ModuleId, bool> save,
        Func<IEnumerable<string>> modifiedSpawners,
        Func<string, bool> exists,
        bool singleCommand = false)
    {
        var modules = selected.Distinct().Select(ModuleCatalog.Get).ToList();
        foreach (var module in modules)
        {
            if (!save(module.Id))
                throw new InvalidOperationException($"模块“{module.Title}”校验未通过，已取消导出。");
        }

        var batches = new List<PakBatch>();
        foreach (var module in modules)
        {
            var batch = Describe(module);
            foreach (string file in module.Files)
                AddFixed(batch, file);

            switch (module.Id)
            {
                case ModuleId.Partner:
                    // 兼容旧版单模块文件名 kzy_PARTNER_*。缺少可选数据库时仍可导出绑定表。
                    if (singleCommand)
                        batch.RootFolderPrefix = "PARTNER";
                    if (exists(PartnerSkillDatabaseFile))
                        AddFixed(batch, PartnerSkillDatabaseFile);
                    break;

                case ModuleId.Monster when !singleCommand:
                    // 旧单模块导出不覆盖共享介绍。批量导出必须放回 zh-Hans 的 Text 目录。
                    AddFixed(batch, PalFirstActivatedInfoFile);
                    break;

                case ModuleId.Spawner:
                    foreach (string name in modifiedSpawners().Distinct(StringComparer.OrdinalIgnoreCase))
                    {
                        if (string.IsNullOrWhiteSpace(name)) continue;
                        string path = SpawnerSheetsBpIO.BpAssetPath(name);
                        if (exists(path))
                            batch.Files.Add(new PakFileEntry { SourceUasset = path, ContentRelativePath = SheetsDirectory });
                    }
                    break;
            }
            batches.Add(batch);
        }
        return batches;
    }

    private static void AddFixed(PakBatch batch, string path) =>
        batch.Files.Add(new PakFileEntry { SourceUasset = path, ContentRelativePath = ContentDirectories[path] });
}

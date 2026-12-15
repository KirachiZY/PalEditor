using PalEditor.Util;
using Xunit;

namespace PalEditor.Tests;

public class ExportPlannerTests
{
    private static PakBatch Plan(ModuleId id, bool single = false, bool hasOptionalFiles = true) =>
        Assert.Single(ExportPlanner.Prepare([id], _ => true, () => [], _ => hasOptionalFiles, single));

    [Fact]
    public void EveryModuleHasAnExportWithNoReadOnlyIndex()
    {
        Assert.Equal(Enum.GetValues<ModuleId>(), ModuleCatalog.All.Select(m => m.Id));
        Assert.Equal(15, ModuleCatalog.All.Count);
        foreach (var module in ModuleCatalog.All)
        {
            var plan = Plan(module.Id);
            Assert.NotEmpty(plan.Files);
            Assert.Equal(module.Id == ModuleId.Spawner, plan.SoloOnly);
            Assert.All(plan.Files, file =>
            {
                Assert.Equal(AssetCatalog.ContentDirectories[file.SourceUasset], file.ContentRelativePath);
                Assert.DoesNotContain(file.SourceUasset, new[]
                {
                    AssetCatalog.ItemDataTableFile, AssetCatalog.MapObjectNameTextFile,
                    AssetCatalog.TechNameTextFile, AssetCatalog.PassiveCompositeFile
                });
            });
        }
    }

    [Fact]
    public void SharedDescriptionHasOnlyOneGamePath()
    {
        var shared = new[] { Plan(ModuleId.Passive), Plan(ModuleId.Monster) }
            .SelectMany(p => p.Files).Where(f => f.SourceUasset == AssetCatalog.PalFirstActivatedInfoFile).ToList();
        Assert.Equal(2, shared.Count);
        Assert.All(shared, file => Assert.Equal(@"Pal\Content\L10N\zh-Hans\Pal\DataTable\Text", file.ContentRelativePath));
        Assert.DoesNotContain(Plan(ModuleId.Monster, single: true).Files,
            file => file.SourceUasset == AssetCatalog.PalFirstActivatedInfoFile);
    }

    [Fact]
    public void PartnerDatabaseIsOptionalAndSingleCommandKeepsLegacyPrefix()
    {
        var single = Plan(ModuleId.Partner, single: true, hasOptionalFiles: false);
        Assert.Equal("PARTNER", single.RootFolderPrefix);
        Assert.Equal(AssetCatalog.PartnerSkillParameterFile, Assert.Single(single.Files).SourceUasset);
        Assert.Contains(Plan(ModuleId.Partner).Files, f => f.SourceUasset == AssetCatalog.PartnerSkillDatabaseFile);
        Assert.Contains(Plan(ModuleId.Passive).Files, f => f.SourceUasset == AssetCatalog.PartnerSkillParameterFile);
    }

    [Fact]
    public void SavePrecedesBlueprintSelectionAndDoesNotTouchOtherModules()
    {
        var writes = new List<ModuleId>();
        var names = new List<string>();
        var batches = ExportPlanner.Prepare([ModuleId.Spawner, ModuleId.Spawner], id =>
        {
            writes.Add(id);
            names.AddRange(["new", "missing", "new"]);
            return true;
        }, () => names, path => path.EndsWith("_new.uasset"));
        Assert.Equal(ModuleId.Spawner, Assert.Single(writes));
        var batch = Assert.Single(batches);
        Assert.Equal(new[] { AssetCatalog.SpawnerFile, SpawnerSheetsBpIO.BpAssetPath("new") },
            batch.Files.Select(file => file.SourceUasset));
    }

    [Fact]
    public void ValidationFailureStopsBeforePackagingOrSavingLaterModules()
    {
        var writes = new List<ModuleId>();
        Assert.Throws<InvalidOperationException>(() => ExportPlanner.Prepare(
            [ModuleId.Item, ModuleId.Spawner], id => { writes.Add(id); return false; },
            () => throw new Exception("不应读取蓝图"), _ => true));
        Assert.Equal(ModuleId.Item, Assert.Single(writes));
    }
}

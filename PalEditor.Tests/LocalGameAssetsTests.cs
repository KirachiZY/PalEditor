using System.IO;
using PalEditor.Util;
using Xunit;
using static PalEditor.AssetCatalog;

namespace PalEditor.Tests;

public sealed class LocalGameAssetsTests : IDisposable
{
    private readonly string _root = Directory.CreateTempSubdirectory("PalAssets-").FullName;
    private AssetStore Store => new(_root);

    [Fact]
    public void SeedContainsOnlyStartupDependencies()
    {
        Assert.Equal(new[] { ModuleId.Passive, ModuleId.Waza, ModuleId.Monster }, ModuleAssets.Startup);
        var expected = ModuleAssets.SeedFiles.SelectMany(path =>
        {
            string key = Path.GetRelativePath(Path.Combine("Asset", "zh"), AssetMask.ToPhysicalRelative(path));
            return new[] { key, Path.ChangeExtension(key, ".uexp") };
        });
        string seed = Path.Combine(AppContext.BaseDirectory, "Seed");
        Assert.True(File.Exists(Path.Combine(seed, "Mappings.usmap")));
        string folder = Path.Combine(seed, "en");
        Assert.Equal(expected.Order(), Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(folder, f)).Order());
        Assert.DoesNotContain(PartnerSkillDatabaseFile, ModuleAssets.SeedFiles);
        Assert.DoesNotContain(SpawnerFile, ModuleAssets.SeedFiles);
        Assert.DoesNotContain(StaticItemDataAssetFile, ModuleAssets.SeedFiles);
    }

    [Fact]
    public void OfflineStartupDoesNotTouchSteamOrWriteTheEditorFolder()
    {
        var store = AssetStore.Current;
        using var cache = new LocalGameAssets(store, () => throw new Exception("Unexpected Steam lookup"));
        cache.Ensure(ModuleAssets.SeedFiles);
        foreach (var path in ModuleAssets.SeedFiles)
            Assert.Contains(@"\Seed\en\", store.ReadPath(path));
    }

    [Fact]
    public void CacheHitsNeverOpenGameOrOverwriteSavedEdits()
    {
        var store = Store;
        store.CachePair(ArenaFile, [1], [2]);
        string modified = Path.Combine(_root, AssetMask.ToPhysicalRelative(ArenaFile));
        AssetStore.WritePair(modified, [3], [4]);
        store.CachePair(ArenaFile, [5], [6]);
        using var cache = new LocalGameAssets(store, () => throw new Exception("Unexpected Steam lookup"));
        cache.Ensure([ArenaFile, ArenaFile]);
        Assert.Equal(3, File.ReadAllBytes(store.ReadPath(ArenaFile))[0]);
        Assert.Equal(4, File.ReadAllBytes(store.ReadPath(Path.ChangeExtension(ArenaFile, ".uexp")))[0]);
        store.RestoreEdits();
        Assert.Equal(1, File.ReadAllBytes(modified)[0]);
        Assert.Equal(2, File.ReadAllBytes(Path.ChangeExtension(modified, ".uexp"))[0]);
        Assert.False(store.IsCached(NpcParamFile));
    }

    [Fact]
    public void IncompleteEditIsNotMixedWithOriginal()
    {
        var store = Store;
        store.CachePair(TechFile, [1], [2]);
        var edited = Path.Combine(_root, AssetMask.ToPhysicalRelative(TechFile));
        Directory.CreateDirectory(Path.GetDirectoryName(edited)!);
        File.WriteAllBytes(edited, [3]);
        Assert.Throws<InvalidDataException>(() => store.ReadPath(TechFile));
        Assert.Equal(3, File.ReadAllBytes(edited)[0]);
    }

    [Fact]
    public void MissingGameDoesNotProduceEmptyTables()
    {
        var store = Store;
        using var cache = new LocalGameAssets(store, () => _root);
        Assert.Throws<FileNotFoundException>(() => cache.Ensure([NpcParamFile]));
        Assert.False(store.IsCached(NpcParamFile));
        Assert.Empty(Directory.GetFiles(_root, "*", SearchOption.AllDirectories));
    }

    [Fact]
    public void SpawnerSheetCacheIsPerGenerator()
    {
        var store = Store;
        string first = SpawnerSheetsBpIO.BpAssetPath("A");
        store.CachePair(first, [1], [2]);
        using var cache = new LocalGameAssets(store, () => throw new Exception("Unexpected Steam lookup"));
        cache.EnsureSpawnerSheets(["A", "A"]);
        Assert.False(store.IsCached(SpawnerSheetsBpIO.BpAssetPath("B")));
        Assert.False(store.IsCached(SpawnerFile));
    }

    public void Dispose() => Directory.Delete(_root, true);
}

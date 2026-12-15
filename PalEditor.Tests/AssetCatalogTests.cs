using System.IO;
using PalEditor.Util;
using Xunit;

namespace PalEditor.Tests;

/// <summary>无需游戏安装，即可核对提取、混淆和导出的路径约定。</summary>
public class AssetCatalogTests
{
    [Fact]
    public void FixedSourcesHaveDistinctPairsInBothDirections()
    {
        Assert.Equal(33, AssetCatalog.ContentDirectories.Count);
        Assert.Equal(66, AssetCatalog.SyncMap.Count);
        var physical = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (source, directory) in AssetCatalog.ContentDirectories)
        {
            string path = Path.Combine(directory, Path.GetFileName(source));
            foreach (var ext in new[] { ".uasset", ".uexp" })
            {
                string game = "../../../" + Path.ChangeExtension(path, ext).Replace('\\', '/');
                Assert.True(GamePakSync.TryMapToLogicalEditor(game, out string editor), game);
                Assert.Equal(Path.ChangeExtension(source, ext), editor);
                Assert.True(physical.Add(AssetMask.ToPhysicalRelative(editor)), editor);
            }
        }
    }

    [Theory]
    [InlineData("Pal/Content/Pal/DataTable/Arena/DT_ArenaSoloNPCTable.uasset", @"Asset\Editor\Arean\DT_ArenaSoloNPCTable.uasset")]
    [InlineData("Pal/Content/Pal/DataTable/MapObject/DT_OperatingTablePassiveSkillDataTable.uexp", @"Asset\Editor\Passive\DT_OperatingTablePassiveSkillDataTable.uexp")]
    [InlineData(@"..\..\..\Pal\Content\L10N\zh-Hans\Pal\DataTable\Text\DT_PalNameText_Common.uasset", @"Asset\Editor\Character\DT_PalNameText_Common.uasset")]
    [InlineData("Pal/Content/Pal/Blueprint/Spawner/SheetsVariant/BP_PalSpawner_Sheets_A.uexp", @"Asset\Editor\Spawner\SheetsVariant\BP_PalSpawner_Sheets_A.uexp")]
    public void KnownSpecialCaseRetainsLogicalCategory(string input, string expected)
    {
        Assert.True(GamePakSync.TryMapToLogicalEditor(input, out string actual));
        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData("Pal/Content/Pal/Blueprint/Spawner/SheetsVariant/sub/A.uasset")]
    [InlineData("Pal/Content/Pal/DataTable/Unknown/DT_PalWildSpawner.uasset")]
    [InlineData("Pal/Content/Pal/DataTable/Spawner/DT_PalWildSpawner.json")]
    public void UnregisteredFilesStayOutOfWorkspace(string input) =>
        Assert.False(GamePakSync.TryMapToLogicalEditor(input, out _));

    [Fact]
    public void RestoreAndEditUseSameStemButDifferentRoots()
    {
        var editor = AssetMask.ToPhysicalRelative(AssetCatalog.ArenaFile);
        var origin = AssetMask.ToPhysicalRelative(AssetCatalog.ArenaFile.Replace(@"\Editor\", @"\Origin\"));
        Assert.Equal(@"Asset\zh\ar\x1c126f575c.uasset", editor);
        Assert.Equal(@"Asset\en\ar\x1c126f575c.uasset", origin);
    }
}

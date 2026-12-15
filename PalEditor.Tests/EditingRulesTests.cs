using PalEditor.Util;
using Xunit;

namespace PalEditor.Tests;

public class EditingRulesTests
{
    [Theory]
    [InlineData("""[{"Price":"18"}]""", true)]
    [InlineData("""[{"Price":"18","InOperatingTable":false}]""", false)]
    [InlineData("""[{"Price":"0","InOperatingTable":true}]""", true)]
    [InlineData("""[{"Price":"0"}]""", false)]
    public void LegacySnapshotsOnlyInferMissingFlag(string json, bool expected)
    {
        var row = Assert.Single(SnapshotReader.LoadPassiveItemsFromJson(json));
        Assert.Equal(expected, row.InOperatingTable);
    }

    [Fact]
    public void PartnerCopiesSplitOnlyWhenEditableValuesDiffer()
    {
        var a = new PassiveItem { PalFName = "PalA", EffectType1 = "EPalPassiveSkillEffectType::MoveSpeed", EffectValue1 = "1.0" };
        var b = new PassiveItem { PalFName = "PalB", EffectType1 = "MoveSpeed", EffectValue1 = "1" };
        var c = new PassiveItem { PalFName = "PalC", EffectType1 = "MoveSpeed", EffectValue1 = "2" };
        var groups = PartnerComparison.ClusterPartnerPassiveCopies([a, b, c]);
        Assert.Equal(2, groups.Count);
        Assert.Equal(new[] { a, b }, groups[0]);
        PartnerComparison.CopyPartnerEditableFields(c, a);
        Assert.Equal("PalA", a.PalFName);
        Assert.True(PartnerComparison.PartnerEditableFieldsEqual(c, a));
    }

    [Fact]
    public void BlueprintValuesOverrideTableWhilePreservingUneditedFields()
    {
        var group = new SpawnGroupEdit
        {
            Weight = 12,
            OnlyTime = 1,
            OnlyWeather = 7,
            OriginalRowName = "Example",
            Pals = [new SpawnTribeEdit { PalId = "PalA", Level = 3, LevelMax = 7, Num = 1, NumMax = 2 }]
        };
        var item = new SpawnerItem { Pal_2 = "stale" };
        SpawnerRows.ApplyGroupToSpawnerItem(item, group);
        Assert.Equal("None", item.Pal_2);
        Assert.Equal("Day", item.OnlyTime);
        item.OnlyTime = "Night";
        item.LvMax_1 = "10";
        SpawnerRows.ApplySpawnerItemToGroup(item, group);
        Assert.Equal(10, Assert.Single(group.Pals).LevelMax);
        Assert.Equal(2, group.OnlyTime);
        Assert.Equal(7, group.OnlyWeather);
        Assert.Equal("Example", group.OriginalRowName);
    }
}

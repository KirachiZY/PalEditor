using PalEditor.Util;
using UAssetAPI.ExportTypes;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI;

namespace PalEditor;

/// <summary>
/// 竞技场的队长和随行帕鲁共用 StatusRank 结构。NPC、帕鲁和被动技能使用带 Key 的行引用，
/// 主动技能直接存储在数组中。按原字段类型写入，避免把行引用改成普通名称。
/// </summary>
internal static class ArenaRows
{
    internal static ArenaSoloNPCItem ConvertToArenaSoloNPCItem(StructPropertyData row)
    {
        var item = new ArenaSoloNPCItem { RowName = row.Name.ToString() };
        foreach (var prop in row.Value)
        {
            string value = PropertyValues.GetPropStringValue(prop);
            switch (prop.Name.ToString())
            {
                case "ArenaRank": item.ArenaRank = value; break;
                case "NPCID" when Key(prop) is { } key: item.NPCID = RawText(key); break;
                case "UniqueNPCID" when Key(prop) is { } unique: item.UniqueNPCID = RawText(unique); break;
                case "Level" when int.TryParse(value, out int level): item.Level = level; break;
                case "TalentLevel" when int.TryParse(value, out int talent): item.TalentLevel = talent; break;
                case "Rank" when int.TryParse(value, out int rank): item.Rank = rank; break;
                case "StatusRank" when prop is ArrayPropertyData stats:
                    item.StatusRank = ReadStats(stats);
                    break;
                case "OtomoList" when prop is ArrayPropertyData team:
                    item.OtomoList = new(team.Value.OfType<StructPropertyData>().Select(ReadMember));
                    break;
            }
        }
        return item;
    }

    private static OtomoItem ReadMember(StructPropertyData member)
    {
        var item = new OtomoItem();
        foreach (var prop in member.Value)
        {
            string value = RawText(prop);
            switch (prop.Name.ToString())
            {
                case "PalId" when Key(prop) is { } key: item.PalId = RawText(key); break;
                case "Level" when int.TryParse(value, out int level): item.Level = level; break;
                case "TalentLevel" when int.TryParse(value, out int talent): item.TalentLevel = talent; break;
                case "Rank" when int.TryParse(value, out int rank): item.Rank = rank; break;
                case "FriendshipRank" when int.TryParse(value, out int friendship): item.FriendshipRank = friendship; break;
                case "isAlwaysPicked" when bool.TryParse(value, out bool always): item.IsAlwaysPicked = always; break;
                case "StatusRank" when prop is ArrayPropertyData stats:
                    item.StatusRank = ReadStats(stats);
                    break;
                case "WazaList" when prop is ArrayPropertyData skills:
                    item.WazaList = new(skills.Value.Select(RawText));
                    break;
                case "PassiveSkill" when prop is ArrayPropertyData passives:
                    item.PassiveSkill = passives.Value.Select(Key).OfType<PropertyData>().Select(RawText).ToList();
                    break;
            }
        }
        return item;
    }

    private static List<StatusRankItem> ReadStats(ArrayPropertyData array)
    {
        var stats = new List<StatusRankItem>();
        foreach (var entry in array.Value.OfType<StructPropertyData>())
        {
            var stat = new StatusRankItem();
            foreach (var field in entry.Value)
            {
                switch (field.Name.ToString())
                {
                    case "OperationName": stat.OperationName = RawText(field); break;
                    case "Rank" when int.TryParse(RawText(field), out int rank): stat.Rank = rank; break;
                }
            }
            stats.Add(stat);
        }
        return stats;
    }

    private static string RawText(PropertyData prop) => prop.RawValue?.ToString() ?? string.Empty;

    private static PropertyData? Key(PropertyData prop) =>
        (prop as StructPropertyData)?.Value?.FirstOrDefault(field => field.Name.ToString() == "Key");

    internal static void UpdateArenaSoloNPCAsset(UAsset asset, IEnumerable<ArenaSoloNPCItem> items)
    {
        // 保留旧版同名行取第一项的约定。界面删除某行时不主动删除未匹配的游戏数据。
        var byName = items.ToLookup(item => item.RowName, StringComparer.Ordinal);
        foreach (var table in asset.Exports.OfType<DataTableExport>())
            foreach (var row in table.Table.Data)
            {
                var item = byName[row.Name.ToString()].FirstOrDefault();
                if (item == null) continue;
                foreach (var prop in row.Value)
                {
                    switch (prop.Name.ToString())
                    {
                        case "Level": Write(asset, prop, item.Level); break;
                        case "TalentLevel": Write(asset, prop, item.TalentLevel); break;
                        case "Rank": Write(asset, prop, item.Rank); break;
                        case "ArenaRank": Write(asset, prop, item.ArenaRank); break;
                        case "NPCID": Write(asset, Key(prop), item.NPCID); break;
                        case "UniqueNPCID": Write(asset, Key(prop), item.UniqueNPCID); break;
                        case "StatusRank" when prop is ArrayPropertyData stats:
                            WriteStructures(asset, stats, item.StatusRank, WriteStat);
                            break;
                        case "OtomoList" when prop is ArrayPropertyData team:
                            WriteStructures(asset, team, item.OtomoList, WriteMember);
                            break;
                    }
                }
            }
    }

    private static void WriteMember(UAsset asset, StructPropertyData member, OtomoItem item)
    {
        foreach (var prop in member.Value)
        {
            switch (prop.Name.ToString())
            {
                case "PalId": Write(asset, Key(prop), item.PalId); break;
                case "Level": Write(asset, prop, item.Level); break;
                case "TalentLevel": Write(asset, prop, item.TalentLevel); break;
                case "Rank": Write(asset, prop, item.Rank); break;
                case "FriendshipRank": Write(asset, prop, item.FriendshipRank); break;
                case "isAlwaysPicked": Write(asset, prop, item.IsAlwaysPicked); break;
                case "StatusRank" when prop is ArrayPropertyData stats:
                    WriteStructures(asset, stats, item.StatusRank, WriteStat);
                    break;
                case "PassiveSkill" when prop is ArrayPropertyData passives:
                    WriteStructures(asset, passives, item.PassiveSkill,
                        (owner, entry, value) => Write(owner, Key(entry), value));
                    break;
                case "WazaList" when prop is ArrayPropertyData skills:
                    Resize<PropertyData>(skills, item.WazaList.Count, EmptyField);
                    for (int i = 0; i < Math.Min(skills.Value.Length, item.WazaList.Count); i++)
                        Write(asset, skills.Value[i], item.WazaList[i]);
                    break;
            }
        }
    }

    private static void WriteStat(UAsset asset, StructPropertyData entry, StatusRankItem stat)
    {
        foreach (var field in entry.Value)
        {
            switch (field.Name.ToString())
            {
                case "OperationName": Write(asset, field, stat.OperationName); break;
                case "Rank": Write(asset, field, stat.Rank); break;
            }
        }
    }

    private static void Write(UAsset asset, PropertyData? field, object value)
    {
        if (field != null)
            KlctManageHelp.UpdatePropertyValue(field, value, asset);
    }

    private static void WriteStructures<T>(UAsset asset, ArrayPropertyData array, IReadOnlyList<T> items,
        Action<UAsset, StructPropertyData, T> update)
    {
        Resize<StructPropertyData>(array, items.Count, template =>
            new StructPropertyData { Value = template.Value.Select(EmptyField).ToList() });

        for (int i = 0; i < Math.Min(array.Value.Length, items.Count); i++)
            if (array.Value[i] is StructPropertyData entry)
                update(asset, entry, items[i]);
    }

    /// <summary>
    /// 长度不变时保留原数组。扩展沿用首元素的结构，并保留所有已有元素的字段。
    /// 空数组没有可靠的类型模板，沿用旧行为，不凭空构造元素。
    /// </summary>
    private static void Resize<T>(ArrayPropertyData array, int count, Func<T, PropertyData> create)
        where T : PropertyData
    {
        var existing = array.Value;
        if (existing.Length == count) return;

        var resized = new List<PropertyData>(count);
        for (int i = 0; i < count; i++)
        {
            if (i < existing.Length && existing[i] is T original)
                resized.Add(original);
            else if (existing.Length > 0 && existing[0] is T template)
                resized.Add(create(template));
        }
        array.Value = resized.ToArray();
    }

    private static PropertyData EmptyField(PropertyData template)
    {
        var result = Activator.CreateInstance(template.GetType()) as PropertyData
            ?? throw new InvalidOperationException($"无法创建竞技场属性 {template.Name}");
        result.Name = template.Name;
        return result;
    }
}

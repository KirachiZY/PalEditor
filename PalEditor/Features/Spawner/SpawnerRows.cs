using System.Globalization;
using PalEditor.Util;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI;

namespace PalEditor
{
    /// <summary>
    /// 刷怪表的行映射和蓝图槽位转换。二进制蓝图的布局由 SpawnerSheetsBpIO 单独维护。
    /// </summary>
    internal static class SpawnerRows
    {
        internal static void ApplyGroupToSpawnerItem(SpawnerItem item, SpawnGroupEdit g)
        {
            item.Weight = g.Weight.ToString(CultureInfo.InvariantCulture);
            item.OnlyTime = SpawnerSheetsBpIO.OnlyTimeToEnumName(g.OnlyTime);
            item.bHasWorldTreeAura = g.HasWorldTreeAura;

            void ClearSlot(int slot)
            {
                SetPalSlot(item, slot, "None", "None", "", "", "", "");
            }

            for (int slot = 1; slot <= 3; slot++)
            {
                if (slot <= g.Pals.Count)
                {
                    var p = g.Pals[slot - 1];
                    SetPalSlot(item, slot, p.PalId, p.NpcId,
                        p.Level.ToString(CultureInfo.InvariantCulture),
                        p.LevelMax.ToString(CultureInfo.InvariantCulture),
                        p.Num.ToString(CultureInfo.InvariantCulture),
                        p.NumMax.ToString(CultureInfo.InvariantCulture));
                }
                else ClearSlot(slot);
            }
        }

        private static void SetPalSlot(SpawnerItem item, int slot, string pal, string npc, string lvMin, string lvMax, string numMin, string numMax)
        {
            switch (slot)
            {
                case 1:
                    item.Pal_1 = pal; item.NPC_1 = npc;
                    item.LvMin_1 = lvMin; item.LvMax_1 = lvMax;
                    item.NumMin_1 = numMin; item.NumMax_1 = numMax;
                    break;
                case 2:
                    item.Pal_2 = pal; item.NPC_2 = npc;
                    item.LvMin_2 = lvMin; item.LvMax_2 = lvMax;
                    item.NumMin_2 = numMin; item.NumMax_2 = numMax;
                    break;
                case 3:
                    item.Pal_3 = pal; item.NPC_3 = npc;
                    item.LvMin_3 = lvMin; item.LvMax_3 = lvMax;
                    item.NumMin_3 = numMin; item.NumMax_3 = numMax;
                    break;
            }
        }

        internal static SpawnerItem ConvertToSpawnerItem(StructPropertyData row)
        {
            var item = new SpawnerItem { RowName = row.Name.ToString() };
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                string value = prop.RawValue?.ToString() ?? string.Empty;
                if (prop is DoublePropertyData doubleProp)
                    value = doubleProp.Value.ToString(CultureInfo.InvariantCulture);
                else if (prop is FloatPropertyData floatProp)
                    value = floatProp.Value.ToString(CultureInfo.InvariantCulture);
                else if (prop is IntPropertyData intProp)
                    value = intProp.Value.ToString();
                else if (prop is EnumPropertyData enumProp)
                    value = PropertyValues.NormalizeEnumToken(enumProp.Value?.ToString() ?? string.Empty);
                else if (prop is BoolPropertyData boolProp)
                {
                    if (propName == "bIsAllowRandomizer") item.bIsAllowRandomizer = boolProp.Value;
                    else if (propName == "bHasWorldTreeAura") item.bHasWorldTreeAura = boolProp.Value;
                    continue;
                }

                switch (propName)
                {
                    case "SpawnerName": item.SpawnerName = value; break;
                    case "SpawnerType": item.SpawnerType = value; break;
                    case "Weight": item.Weight = value; break;
                    case "OnlyTime": item.OnlyTime = value; break;
                    case "OnlyWeather": break;
                    default:
                        var pi = typeof(SpawnerItem).GetProperty(propName);
                        if (pi != null && pi.PropertyType == typeof(string))
                            pi.SetValue(item, value);
                        break;
                }
            }
            return item;
        }

        internal static void ApplySpawnerItemToGroup(SpawnerItem item, SpawnGroupEdit g)
        {
            if (int.TryParse(item.Weight, NumberStyles.Integer, CultureInfo.InvariantCulture, out int w))
                g.Weight = w;
            g.OnlyTime = SpawnerSheetsBpIO.EnumNameToOnlyTime(item.OnlyTime);
            g.HasWorldTreeAura = item.bHasWorldTreeAura;

            EnsurePalSlots(g, 1);
            ApplySlot(g.Pals[0], item.Pal_1, item.NPC_1, item.LvMin_1, item.LvMax_1, item.NumMin_1, item.NumMax_1);

            if (!IsNoneId(item.Pal_2) || !IsNoneId(item.NPC_2) || g.Pals.Count >= 2)
            {
                EnsurePalSlots(g, 2);
                ApplySlot(g.Pals[1], item.Pal_2, item.NPC_2, item.LvMin_2, item.LvMax_2, item.NumMin_2, item.NumMax_2);
            }
            if (!IsNoneId(item.Pal_3) || !IsNoneId(item.NPC_3) || g.Pals.Count >= 3)
            {
                EnsurePalSlots(g, 3);
                ApplySlot(g.Pals[2], item.Pal_3, item.NPC_3, item.LvMin_3, item.LvMax_3, item.NumMin_3, item.NumMax_3);
            }
        }

        private static void EnsurePalSlots(SpawnGroupEdit g, int count)
        {
            while (g.Pals.Count < count)
                g.Pals.Add(new SpawnTribeEdit());
        }

        private static void ApplySlot(SpawnTribeEdit t, string pal, string npc, string lvMin, string lvMax, string numMin, string numMax)
        {
            t.PalId = string.IsNullOrWhiteSpace(pal) ? "None" : pal;
            t.NpcId = string.IsNullOrWhiteSpace(npc) ? "None" : npc;
            if (int.TryParse(lvMin, NumberStyles.Integer, CultureInfo.InvariantCulture, out int a)) t.Level = a;
            if (int.TryParse(lvMax, NumberStyles.Integer, CultureInfo.InvariantCulture, out int b)) t.LevelMax = b;
            if (int.TryParse(numMin, NumberStyles.Integer, CultureInfo.InvariantCulture, out int c)) t.Num = c;
            if (int.TryParse(numMax, NumberStyles.Integer, CultureInfo.InvariantCulture, out int d)) t.NumMax = d;
        }

        private static bool IsNoneId(string id)
            => string.IsNullOrWhiteSpace(id) || id.Equals("None", StringComparison.OrdinalIgnoreCase);

        internal static void UpdateSpawnerRow(UAsset asset, StructPropertyData row, SpawnerItem sp)
        {
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "SpawnerName": KlctManageHelp.UpdatePropertyValue(prop, sp.SpawnerName, asset); break;
                    case "SpawnerType": KlctManageHelp.UpdatePropertyValue(prop, sp.SpawnerType, asset); break;
                    case "Weight": PropertyValues.UpdateDbl(prop, sp.Weight, asset); break;
                    case "OnlyTime": KlctManageHelp.UpdatePropertyValue(prop, sp.OnlyTime, asset); break;
                    case "OnlyWeather": break;
                    case "Pal_1": KlctManageHelp.UpdatePropertyValue(prop, sp.Pal_1, asset); break;
                    case "Pal_2": KlctManageHelp.UpdatePropertyValue(prop, sp.Pal_2, asset); break;
                    case "Pal_3": KlctManageHelp.UpdatePropertyValue(prop, sp.Pal_3, asset); break;
                    case "NPC_1": KlctManageHelp.UpdatePropertyValue(prop, sp.NPC_1, asset); break;
                    case "NPC_2": KlctManageHelp.UpdatePropertyValue(prop, sp.NPC_2, asset); break;
                    case "NPC_3": KlctManageHelp.UpdatePropertyValue(prop, sp.NPC_3, asset); break;
                    case "LvMin_1": PropertyValues.UpdateInt(prop, sp.LvMin_1, asset); break;
                    case "LvMax_1": PropertyValues.UpdateInt(prop, sp.LvMax_1, asset); break;
                    case "NumMin_1": PropertyValues.UpdateInt(prop, sp.NumMin_1, asset); break;
                    case "NumMax_1": PropertyValues.UpdateInt(prop, sp.NumMax_1, asset); break;
                    case "LvMin_2": PropertyValues.UpdateInt(prop, sp.LvMin_2, asset); break;
                    case "LvMax_2": PropertyValues.UpdateInt(prop, sp.LvMax_2, asset); break;
                    case "NumMin_2": PropertyValues.UpdateInt(prop, sp.NumMin_2, asset); break;
                    case "NumMax_2": PropertyValues.UpdateInt(prop, sp.NumMax_2, asset); break;
                    case "LvMin_3": PropertyValues.UpdateInt(prop, sp.LvMin_3, asset); break;
                    case "LvMax_3": PropertyValues.UpdateInt(prop, sp.LvMax_3, asset); break;
                    case "NumMin_3": PropertyValues.UpdateInt(prop, sp.NumMin_3, asset); break;
                    case "NumMax_3": PropertyValues.UpdateInt(prop, sp.NumMax_3, asset); break;
                    case "bIsAllowRandomizer": KlctManageHelp.UpdatePropertyValue(prop, sp.bIsAllowRandomizer, asset); break;
                    case "bHasWorldTreeAura": KlctManageHelp.UpdatePropertyValue(prop, sp.bHasWorldTreeAura, asset); break;
                }
            }
        }
    }
}

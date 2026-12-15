using System.Globalization;
using PalEditor.Util;
using UAssetAPI.PropertyTypes.Objects;
using UAssetAPI.PropertyTypes.Structs;
using UAssetAPI;

namespace PalEditor
{
    /// <summary>
    /// 建筑属性按字段名匹配，数量和材料均使用原表结构。
    /// </summary>
    internal static class BuildingRows
    {
        internal static BuildObjectItem ConvertBuildObjectRow(StructPropertyData row)
        {
            var item = new BuildObjectItem { RowName = row.Name.ToString() };
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "RequiredBuildWorkAmount":
                        if (prop is FloatPropertyData fp) item.RequiredBuildWorkAmount = fp.Value.ToString(CultureInfo.InvariantCulture);
                        else if (prop is DoublePropertyData dp) item.RequiredBuildWorkAmount = dp.Value.ToString(CultureInfo.InvariantCulture);
                        break;
                    case "Material1_Id": if (prop is NamePropertyData n1) item.Material1Id = n1.Value?.ToString() ?? "None"; break;
                    case "Material1_Count": if (prop is IntPropertyData i1) item.Material1Count = i1.Value.ToString(); break;
                    case "Material2_Id": if (prop is NamePropertyData n2) item.Material2Id = n2.Value?.ToString() ?? "None"; break;
                    case "Material2_Count": if (prop is IntPropertyData i2) item.Material2Count = i2.Value.ToString(); break;
                    case "Material3_Id": if (prop is NamePropertyData n3) item.Material3Id = n3.Value?.ToString() ?? "None"; break;
                    case "Material3_Count": if (prop is IntPropertyData i3) item.Material3Count = i3.Value.ToString(); break;
                    case "Material4_Id": if (prop is NamePropertyData n4) item.Material4Id = n4.Value?.ToString() ?? "None"; break;
                    case "Material4_Count": if (prop is IntPropertyData i4) item.Material4Count = i4.Value.ToString(); break;
                    case "BuildExpRate":
                        if (prop is FloatPropertyData fe) item.BuildExpRate = fe.Value.ToString(CultureInfo.InvariantCulture);
                        else if (prop is DoublePropertyData de) item.BuildExpRate = de.Value.ToString(CultureInfo.InvariantCulture);
                        break;
                    case "MaxBuildCountInRaidBossArea": if (prop is IntPropertyData ir) item.MaxBuildCountInRaidBossArea = ir.Value.ToString(); break;
                    case "bIsInstallOnlyOnBase": if (prop is BoolPropertyData bb) item.BIsInstallOnlyOnBase = bb.Value; break;
                    case "bIsInstallOnlyInDoor": if (prop is BoolPropertyData bd) item.BIsInstallOnlyInDoor = bd.Value; break;
                    case "InstallMaxNumInBaseCamp": if (prop is IntPropertyData ib) item.InstallMaxNumInBaseCamp = ib.Value.ToString(); break;
                }
            }
            return item;
        }

        internal static void UpdateBuildObjectRow(UAsset asset, StructPropertyData row, BuildObjectItem item)
        {
            foreach (var prop in row.Value)
            {
                string propName = prop.Name.ToString();
                switch (propName)
                {
                    case "RequiredBuildWorkAmount": KlctManageHelp.UpdatePropertyValue(prop, item.RequiredBuildWorkAmount, asset); break;
                    case "Material1_Id": KlctManageHelp.UpdatePropertyValue(prop, item.Material1Id, asset); break;
                    case "Material1_Count": KlctManageHelp.UpdatePropertyValue(prop, item.Material1Count, asset); break;
                    case "Material2_Id": KlctManageHelp.UpdatePropertyValue(prop, item.Material2Id, asset); break;
                    case "Material2_Count": KlctManageHelp.UpdatePropertyValue(prop, item.Material2Count, asset); break;
                    case "Material3_Id": KlctManageHelp.UpdatePropertyValue(prop, item.Material3Id, asset); break;
                    case "Material3_Count": KlctManageHelp.UpdatePropertyValue(prop, item.Material3Count, asset); break;
                    case "Material4_Id": KlctManageHelp.UpdatePropertyValue(prop, item.Material4Id, asset); break;
                    case "Material4_Count": KlctManageHelp.UpdatePropertyValue(prop, item.Material4Count, asset); break;
                    case "BuildExpRate": KlctManageHelp.UpdatePropertyValue(prop, item.BuildExpRate, asset); break;
                    case "MaxBuildCountInRaidBossArea": KlctManageHelp.UpdatePropertyValue(prop, item.MaxBuildCountInRaidBossArea, asset); break;
                    case "bIsInstallOnlyOnBase": KlctManageHelp.UpdatePropertyValue(prop, item.BIsInstallOnlyOnBase, asset); break;
                    case "bIsInstallOnlyInDoor": KlctManageHelp.UpdatePropertyValue(prop, item.BIsInstallOnlyInDoor, asset); break;
                    case "InstallMaxNumInBaseCamp": KlctManageHelp.UpdatePropertyValue(prop, item.InstallMaxNumInBaseCamp, asset); break;
                }
            }
        }
    }
}

using System;
using System.Globalization;
using System.Windows.Data;

namespace PalEditor.Util
{
    public class BattleBGMDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            string key = value?.ToString() ?? "";
            int idx = key.LastIndexOf("::", StringComparison.Ordinal);
            if (idx >= 0) key = key.Substring(idx + 2);

            return key switch
            {
                "None" => "无",
                "Cute" => "低等级",
                "Cool" => "中等级",
                "Strong" => "高等级",
                "Human_Common" => "与NPC战斗·普通",
                "Human_Villain" => "与NPC战斗·史诗",
                "FieldBoss_Tier_1" => "野外Boss·一阶",
                "FieldBoss_Tier_2" => "野外Boss·二阶",
                "FieldBoss_Tier_3" => "野外Boss·三阶",
                "FieldBoss_Tier_4" => "野外Boss·四阶",
                "FieldBoss_Tier_5" => "野外Boss·五阶",
                "Predator" => "捕食者帕鲁",
                "EyeofCthulhu" => "克苏鲁之眼",
                "WildlifeSanctuaryDrone" => "野生动物保护区无人机",
                "Machine" => "机械",
                "Legend" => "传说",
                "KingWhale" => "海皇🐋",
                "RaidBoss" => "贝菈👩·石板",
                "TowerBoss" => "塔主",
                "RaidBoss_KingBahamut" => "殁殃🦍·石板",
                "RaidBoss_DarkMechaDragon" => "杰诺多兰🦖·石板",
                "RaidBoss_MoonLord" => "月总·石板",
                "RaidBoss_LegendDeer" => "默世🦌·石板",
                "RaidBoss_LegendDeer2" => "[极]默世🦌·石板",
                "WorldTreeDragon" => "最终之战·枯星龙",
                _ => string.IsNullOrEmpty(key) ? value?.ToString() : key
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

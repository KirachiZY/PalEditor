using System;
using System.Globalization;
using System.Windows.Data;

namespace PalEditor.Util
{
    public class WeaponDisplayConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            return value switch
            {
                "AssaultRifle" => "突击步枪",
                "BowGun" => "弓枪",
                "FlameThrower" => "火焰喷射器",
                "GatlingGun" => "加特林机枪",
                "GiantClub" => "巨棍",
                "GrenadeLauncher" => "榴弹发射器",
                "Handgun" => "手枪",
                "Katana" => "武士刀",
                "LaserRifle" => "激光步枪",
                "MeleeWeapon" => "近战武器",
                "MissileLauncher" => "导弹发射器",
                "None" => "无",
                "RocketLauncher" => "火箭发射器",
                "Shotgun" => "霰弹枪",
                "ThrowObject" => "投掷物",
                _ => value?.ToString()
            };
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}

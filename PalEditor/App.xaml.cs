using System;
using System.IO;
using System.Reflection;
using System.Windows;
using PalEditor.Util;

namespace PalEditor;

/// <summary>
/// Interaction logic for App.xaml
/// </summary>
public partial class App : Application
{
    static App()
    {
        // PalUasset.dll 程序集名仍为 UAssetAPI；在 Costura 未命中或仅有改名文件时解析
        AppDomain.CurrentDomain.AssemblyResolve += (_, args) =>
        {
            string? simple = new AssemblyName(args.Name).Name;
            if (!string.Equals(simple, "UAssetAPI", StringComparison.OrdinalIgnoreCase))
                return null;

            string baseDir = AppContext.BaseDirectory;
            foreach (var candidate in new[]
            {
                Path.Combine(baseDir, "PalUasset.dll"),
                Path.Combine(baseDir, "Util", "PalUasset.dll"),
                Path.Combine(Environment.CurrentDirectory, "Util", "PalUasset.dll"),
                Path.Combine(baseDir, "UAssetAPI.dll"),
            })
            {
                if (File.Exists(candidate))
                    return Assembly.LoadFrom(candidate);
            }
            return null;
        };
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        try { Environment.CurrentDirectory = AppContext.BaseDirectory; } catch { /* 忽略 */ }

        // 必须在创建 MainWindow / MainViewModel 之前完成迁移，否则 LoadAllData 会读到半迁移状态
        try
        {
            AssetVault.DecryptLegacyEncryptedAssets();
            AssetMask.MigrateLegacyPhysicalRoots();

            // 仅「明文 Editor/Origin 里确有资源」才视为更新包旧布局；
            // 空壳目录只会清掉，不会自动同步，日常用户无感。
            var cleartext = AssetMask.RunCleartextUpdateMigration();
            AssetStartupState.PendingAutoSync = cleartext.ShouldAutoSync;
        }
        catch
        {
            // 迁移失败不阻断启动；也不误触发自动同步
            AssetStartupState.PendingAutoSync = false;
        }

        base.OnStartup(e);
    }
}

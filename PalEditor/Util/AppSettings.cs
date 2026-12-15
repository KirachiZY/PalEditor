using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace PalEditor.Util
{
    /// <summary>
    /// 应用级设置（持久化到程序目录下的加密 <c>setting.config</c>）：
    ///  - 游戏 Pak 路径
    ///  - 是否启用“直接导出到游戏 Pak 路径”
    ///  - 怪物分布：相对原版已修改过的 Sheets 蓝图 SpawnerName 列表
    /// </summary>
    public static class AppSettings
    {
        static AppSettings()
        {
            Load();
        }

        /// <summary>合法游戏 Pak 路径应以该后缀结尾（不区分大小写）。</summary>
        public const string ExpectedSuffix = @"palworld\pal\content\paks";

        /// <summary>所有导出的 pak 统一加此前缀，便于识别与一键删除。</summary>
        public const string PakPrefix = "kzy_";

        private const string ConfigFileName = "setting.config";
        private const string LegacyJsonFileName = "appsettings.json";

        /// <summary>本地混淆密钥（非高安全场景；防止明文改配置）。</summary>
        private static readonly byte[] AesKey = Convert.FromHexString("CE339420C92E4E9877899A3E37A6B311B08A1A17571F48FD0D0B0256F74240DF");
        private static readonly byte[] AesIv = MD5.HashData(Encoding.UTF8.GetBytes("PalEditor.Setting.IV"));

        private static string ConfigPath =>
            Path.Combine(Environment.CurrentDirectory, ConfigFileName);

        private static string LegacyJsonPath =>
            Path.Combine(Environment.CurrentDirectory, LegacyJsonFileName);

        public static string GamePakPath { get; set; } = "";

        public static bool AutoExportEnabled { get; set; }

        /// <summary>
        /// 相对原版已修改过的 Sheets 刷怪蓝图（存 SpawnerName，对应 BP_PalSpawner_Sheets_{name}）。
        /// 仅在一键/手动还原时清空；改回原数值不清除。
        /// </summary>
        public static HashSet<string> ModifiedSpawnerBps { get; private set; } =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static void Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    ApplyFromJson(DecryptToJson(File.ReadAllBytes(ConfigPath)));
                    return;
                }

                // 迁移旧版明文 appsettings.json → 加密 setting.config
                if (File.Exists(LegacyJsonPath))
                {
                    ApplyFromJson(File.ReadAllText(LegacyJsonPath, Encoding.UTF8));
                    Save();
                    try { File.Delete(LegacyJsonPath); } catch { /* 忽略 */ }
                }
            }
            catch
            {
                // 配置损坏时忽略，使用默认值。
            }
        }

        public static void Save()
        {
            try
            {
                var obj = new JObject
                {
                    ["GamePakPath"] = GamePakPath ?? "",
                    ["AutoExportEnabled"] = AutoExportEnabled,
                    ["ModifiedSpawnerBps"] = new JArray(
                        ModifiedSpawnerBps.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
                };
                File.WriteAllBytes(ConfigPath, EncryptFromJson(obj.ToString(Formatting.None)));
            }
            catch
            {
                // 保存失败时忽略，不影响主流程。
            }
        }

        /// <summary>将若干 SpawnerName 记为已修改并落盘（累加，不清除已有项）。</summary>
        public static void MarkSpawnerBpsModified(IEnumerable<string> spawnerNames)
        {
            if (spawnerNames == null) return;
            bool changed = false;
            foreach (var name in spawnerNames)
            {
                if (string.IsNullOrWhiteSpace(name)) continue;
                if (ModifiedSpawnerBps.Add(name.Trim()))
                    changed = true;
            }
            if (changed) Save();
        }

        /// <summary>还原怪物分布时调用：清空已修改蓝图标记。</summary>
        public static void ClearModifiedSpawnerBps()
        {
            if (ModifiedSpawnerBps.Count == 0) return;
            ModifiedSpawnerBps.Clear();
            Save();
        }

        private static void ApplyFromJson(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return;
            var obj = JObject.Parse(json);
            GamePakPath = (string)obj["GamePakPath"] ?? "";
            AutoExportEnabled = (bool)(obj["AutoExportEnabled"] ?? false);
            if (AutoExportEnabled && !IsValidGamePakPath(GamePakPath))
                AutoExportEnabled = false;

            ModifiedSpawnerBps = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (obj["ModifiedSpawnerBps"] is JArray arr)
            {
                foreach (var t in arr)
                {
                    var s = t?.ToString();
                    if (!string.IsNullOrWhiteSpace(s))
                        ModifiedSpawnerBps.Add(s.Trim());
                }
            }
        }

        private static byte[] EncryptFromJson(string json)
        {
            var plain = Encoding.UTF8.GetBytes(json ?? "{}");
            using var aes = Aes.Create();
            aes.Key = AesKey;
            aes.IV = AesIv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            using var enc = aes.CreateEncryptor();
            var cipher = enc.TransformFinalBlock(plain, 0, plain.Length);
            // 文件内容：Base64 文本，便于识别为配置而非裸二进制误删
            return Encoding.ASCII.GetBytes(Convert.ToBase64String(cipher));
        }

        private static string DecryptToJson(byte[] fileBytes)
        {
            string b64 = Encoding.ASCII.GetString(fileBytes).Trim();
            byte[] cipher = Convert.FromBase64String(b64);
            using var aes = Aes.Create();
            aes.Key = AesKey;
            aes.IV = AesIv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            using var dec = aes.CreateDecryptor();
            var plain = dec.TransformFinalBlock(cipher, 0, cipher.Length);
            return Encoding.UTF8.GetString(plain);
        }

        /// <summary>
        /// 判断路径是否为合法的游戏 Pak 目录：
        /// 必须存在，且以 ...\Palworld\Pal\Content\Paks 结尾。
        /// </summary>
        public static bool IsValidGamePakPath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            if (!Directory.Exists(path)) return false;
            string norm = path.Replace('/', '\\').TrimEnd('\\').ToLowerInvariant();
            return norm.EndsWith(ExpectedSuffix);
        }

        /// <summary>
        /// 自动识别 Steam 版 Palworld 的 Paks 目录。
        /// </summary>
        public static string DetectPalworldPakPath()
        {
            var roots = new List<string>();

            foreach (var reg in ReadSteamPathsFromRegistry())
                roots.Add(reg);

            foreach (var drive in new[] { "C", "D", "E", "F", "G", "H" })
            {
                roots.Add($@"{drive}:\Program Files (x86)\Steam");
                roots.Add($@"{drive}:\Program Files\Steam");
                roots.Add($@"{drive}:\Program\Steam");
                roots.Add($@"{drive}:\Steam");
                roots.Add($@"{drive}:\SteamLibrary");
                roots.Add($@"{drive}:\Games\Steam");
                roots.Add($@"{drive}:\Games\SteamLibrary");
            }

            foreach (var root in roots.ToList())
            {
                foreach (var vdf in new[]
                {
                    Path.Combine(root, @"steamapps\libraryfolders.vdf"),
                    Path.Combine(root, @"config\libraryfolders.vdf")
                })
                {
                    if (!File.Exists(vdf)) continue;
                    try
                    {
                        foreach (var line in File.ReadAllLines(vdf))
                        {
                            var m = Regex.Match(line, @"""path""\s+""([^""]+)""");
                            if (m.Success)
                                roots.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
                        }
                    }
                    catch
                    {
                        // 忽略单个文件解析失败。
                    }
                }
            }

            foreach (var r in roots.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(r)) continue;
                string candidate = Path.Combine(r, @"steamapps\common\Palworld\Pal\Content\Paks");
                if (Directory.Exists(candidate)) return candidate;
            }
            return null;
        }

        private static IEnumerable<string> ReadSteamPathsFromRegistry()
        {
            var results = new List<string>();
            var candidates = new (RegistryKey root, string subKey, string valueName)[]
            {
                (Registry.CurrentUser,  @"Software\Valve\Steam",              "SteamPath"),
                (Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam",  "InstallPath"),
                (Registry.LocalMachine, @"SOFTWARE\Valve\Steam",              "InstallPath"),
            };

            foreach (var (root, subKey, valueName) in candidates)
            {
                try
                {
                    using var key = root.OpenSubKey(subKey);
                    var val = key?.GetValue(valueName) as string;
                    if (!string.IsNullOrWhiteSpace(val))
                        results.Add(val.Replace('/', '\\'));
                }
                catch
                {
                    // 忽略读取失败（如权限不足）。
                }
            }
            return results;
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace PalEditor.Util
{
    /// <summary>
    /// Asset 目录混淆：代码与配置始终使用逻辑路径（Asset\Editor\...），
    /// 磁盘上为混淆后的根目录 / 分类目录 / 文件名。打 pak 时仍按逻辑原名写出。
    /// 规则见仓库根目录 readMe.txt。
    /// </summary>
    public static class AssetMask
    {
        public const string AssetRootName = "Asset";

        /// <summary>逻辑根 → 磁盘根</summary>
        public static readonly IReadOnlyDictionary<string, string> Roots =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["Editor"] = "zh",
                ["Origin"] = "en",
                ["vm"] = "vm",
            };

        /// <summary>旧版磁盘根名 → 当前磁盘根名（启动时自动改名）。</summary>
        private static readonly (string From, string To)[] LegacyPhysicalRoots =
        {
            ("_e", "zh"),
            ("_o", "en"),
            ("_m", "vm"),
        };

        /// <summary>
        /// 逻辑分类相对路径 → 磁盘分类（最长匹配优先）。
        /// 仅含 Editor/Origin/vm 之下的第一级及嵌套分类。
        /// </summary>
        public static readonly IReadOnlyDictionary<string, string> Categories =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                ["DataAsset\\Item"] = "da\\it",
                ["MapObject\\Building"] = "mo\\bd",
                ["Spawner\\SheetsVariant"] = "sp\\sv",
                ["Arean"] = "ar",
                ["BaseCamp"] = "bc",
                ["Character"] = "ch",
                ["DataAsset"] = "da",
                ["Friendship"] = "fr",
                ["Item"] = "it",
                ["ItemShop"] = "is",
                ["MapObject"] = "mo",
                ["PalShop"] = "ph",
                ["Passive"] = "pa",
                ["PartnerSkill"] = "ps",
                ["Spawner"] = "sp",
                ["Technology"] = "te",
                ["Text"] = "tx",
                ["Waza"] = "wz",
            };

        private const string StemSalt = "kzy|";

        /// <summary>将任意路径解析为实际磁盘路径（相对路径基于 CurrentDirectory）。</summary>
        public static string Resolve(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return path;

            if (TryGetAssetRelative(path, out string assetRel))
            {
                string physicalRel = ToPhysicalRelative(assetRel);
                return Path.Combine(Environment.CurrentDirectory, physicalRel);
            }

            if (Path.IsPathRooted(path)) return path;
            return Path.Combine(Environment.CurrentDirectory, path);
        }

        /// <summary>逻辑相对路径是否指向 Asset 树（含已混淆形态）。</summary>
        public static bool IsAssetTreePath(string path)
        {
            return TryGetAssetRelative(path, out _);
        }

        /// <summary>打 pak / 对外写出时使用的原始文件名（含扩展名）。</summary>
        public static string LogicalFileName(string logicalOrAnyPath)
        {
            if (string.IsNullOrWhiteSpace(logicalOrAnyPath)) return logicalOrAnyPath;
            if (TryGetAssetRelative(logicalOrAnyPath, out string assetRel))
            {
                // Asset\Editor\Passive\DT_xxx.uasset → DT_xxx.uasset
                // 若已是混淆路径，尝试反查 stem（失败则退回当前文件名）
                string file = Path.GetFileName(assetRel);
                string ext = Path.GetExtension(file);
                string stem = Path.GetFileNameWithoutExtension(file);
                if (LooksLikeObfuscatedStem(stem) && TryReverseStemFromContext(assetRel, out string logicalStem))
                    return logicalStem + ext;
                return file;
            }
            return Path.GetFileName(logicalOrAnyPath);
        }

        /// <summary>
        /// 将旧磁盘根 _e/_o/_m 重命名为 zh/en/vm（若目标已存在则合并文件后删源）。
        /// </summary>
        public static int MigrateLegacyPhysicalRoots()
        {
            int moved = 0;
            string assetRoot = Path.Combine(Environment.CurrentDirectory, AssetRootName);
            if (!Directory.Exists(assetRoot)) return 0;

            foreach (var (from, to) in LegacyPhysicalRoots)
            {
                string src = Path.Combine(assetRoot, from);
                string dst = Path.Combine(assetRoot, to);
                if (!Directory.Exists(src)) continue;

                if (!Directory.Exists(dst))
                {
                    Directory.Move(src, dst);
                    moved++;
                    continue;
                }

                foreach (string sourceFile in Directory.EnumerateFiles(src, "*", SearchOption.AllDirectories))
                {
                    string rel = Path.GetRelativePath(src, sourceFile);
                    string destFile = Path.Combine(dst, rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(destFile)!);
                    if (File.Exists(destFile)) File.Delete(destFile);
                    File.Move(sourceFile, destFile);
                    moved++;
                }
                try { Directory.Delete(src, true); } catch { /* 忽略 */ }
            }
            return moved;
        }

        /// <summary>
        /// 若存在明文逻辑目录（Asset\Editor 等），迁入混淆布局后删除空的明文树。
        /// 版本更新：把原名文件拷进 Asset\Editor 或 Asset\Origin 后启动即可（vm 一般无需维护）。
        /// </summary>
        public static int MigrateCleartextIfPresent()
        {
            int moved = 0;
            string assetRoot = Path.Combine(Environment.CurrentDirectory, AssetRootName);
            if (!Directory.Exists(assetRoot)) return 0;

            foreach (var kv in Roots)
            {
                // 逻辑名与物理名相同（如 vm→vm）时，仅处理仍含明文分类名的文件；
                // 已混淆的 pa\x.... 等会因 source==dest 被跳过。
                string clearRoot = Path.Combine(assetRoot, kv.Key);
                if (!Directory.Exists(clearRoot)) continue;

                foreach (string sourceFile in Directory.EnumerateFiles(clearRoot, "*", SearchOption.AllDirectories))
                {
                    string relUnderRoot = Path.GetRelativePath(clearRoot, sourceFile);
                    // 相对路径已是物理分类+哈希名时，用物理根拼逻辑路径会错；改为：
                    // 仅当 rel 以明文分类开头时才迁移。
                    if (!IsCleartextRelative(relUnderRoot))
                        continue;

                    string logicalRel = Path.Combine(AssetRootName, kv.Key, relUnderRoot);
                    string dest = Resolve(logicalRel);
                    if (string.Equals(Path.GetFullPath(sourceFile), Path.GetFullPath(dest), StringComparison.OrdinalIgnoreCase))
                        continue;

                    Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                    if (File.Exists(dest))
                        File.Delete(dest);
                    File.Move(sourceFile, dest);
                    moved++;
                }

                try
                {
                    TryDeleteEmptyDirs(clearRoot);
                    // 逻辑名≠物理名时，清空后的 Editor/Origin 目录可删
                    if (!kv.Key.Equals(kv.Value, StringComparison.OrdinalIgnoreCase)
                        && Directory.Exists(clearRoot)
                        && !Directory.EnumerateFileSystemEntries(clearRoot).Any())
                        Directory.Delete(clearRoot, true);
                }
                catch { /* 忽略 */ }
            }

            return moved;
        }

        private static bool IsCleartextRelative(string relUnderRoot)
        {
            string norm = NormalizeSeparators(relUnderRoot);
            if (string.IsNullOrEmpty(norm)) return false;
            // 明文：Passive\DT_xxx 或 Spawner\SheetsVariant\BP_...
            foreach (var key in Categories.Keys.OrderByDescending(k => k.Length))
            {
                if (norm.Equals(key, StringComparison.OrdinalIgnoreCase)
                    || norm.StartsWith(key + "\\", StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            // 文件直接落在根下且未哈希
            string stem = Path.GetFileNameWithoutExtension(norm);
            if (!norm.Contains('\\') && !LooksLikeObfuscatedStem(stem))
                return true;
            return false;
        }

        /// <summary>Asset\Editor\Passive\DT_x.uasset → Asset\zh\pa\x........uasset</summary>
        public static string ToPhysicalRelative(string assetRelativeLogical)
        {
            string norm = NormalizeSeparators(assetRelativeLogical);
            if (!norm.StartsWith(AssetRootName + "\\", StringComparison.OrdinalIgnoreCase))
                return norm;

            string rest = norm.Substring(AssetRootName.Length + 1);
            string[] parts = rest.Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
                return norm;

            // 仅根：Asset\Origin → Asset\en
            if (parts.Length == 1)
            {
                if (Roots.TryGetValue(parts[0], out string onlyRoot))
                    return Path.Combine(AssetRootName, onlyRoot);
                if (Roots.Values.Any(v => v.Equals(parts[0], StringComparison.OrdinalIgnoreCase)))
                    return norm;
                return norm;
            }

            string rootLogical = parts[0];
            if (!Roots.TryGetValue(rootLogical, out string rootPhysical))
            {
                // 已是混淆根
                if (Roots.Values.Any(v => v.Equals(rootLogical, StringComparison.OrdinalIgnoreCase)))
                    return norm;
                return norm;
            }

            // 已混淆文件：目录已是物理名且 stem 已是 x+hex
            if (parts.Length >= 3 && LooksLikeObfuscatedStem(Path.GetFileNameWithoutExtension(parts[^1])))
            {
                // 若中间段已是物理分类，原样返回
                string maybeCat = string.Join("\\", parts.Skip(1).Take(parts.Length - 2));
                if (Categories.Values.Any(v => v.Equals(maybeCat, StringComparison.OrdinalIgnoreCase)))
                    return norm;
            }

            string fileName = parts[^1];
            bool isDirectoryPath = !Path.HasExtension(fileName);

            if (isDirectoryPath)
            {
                string catLogicalDir = string.Join("\\", parts.Skip(1));
                string catPhysicalDir = MapCategory(catLogicalDir);
                return string.IsNullOrEmpty(catPhysicalDir)
                    ? Path.Combine(AssetRootName, rootPhysical)
                    : Path.Combine(AssetRootName, rootPhysical, catPhysicalDir);
            }

            string catLogical = string.Join("\\", parts.Skip(1).Take(parts.Length - 2));
            string catPhysical = MapCategory(catLogical);
            string stem = Path.GetFileNameWithoutExtension(fileName);
            string ext = Path.GetExtension(fileName);
            string stemPhysical = ObfuscateStem(stem);

            if (string.IsNullOrEmpty(catPhysical))
                return Path.Combine(AssetRootName, rootPhysical, stemPhysical + ext);
            return Path.Combine(AssetRootName, rootPhysical, catPhysical, stemPhysical + ext);
        }

        public static string ObfuscateStem(string logicalStem)
        {
            if (string.IsNullOrEmpty(logicalStem)) return logicalStem;
            if (LooksLikeObfuscatedStem(logicalStem)) return logicalStem;
            byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(StemSalt + logicalStem));
            var sb = new StringBuilder(11);
            sb.Append('x');
            for (int i = 0; i < 5; i++)
                sb.Append(hash[i].ToString("x2"));
            return sb.ToString();
        }

        public static bool LooksLikeObfuscatedStem(string stem)
        {
            if (string.IsNullOrEmpty(stem) || stem.Length != 11 || stem[0] != 'x') return false;
            for (int i = 1; i < 11; i++)
            {
                char c = stem[i];
                bool hex = (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f') || (c >= 'A' && c <= 'F');
                if (!hex) return false;
            }
            return true;
        }

        private static string MapCategory(string catLogical)
        {
            if (string.IsNullOrEmpty(catLogical)) return "";
            string norm = NormalizeSeparators(catLogical);

            string matchedKey = Categories.Keys
                .Where(k => norm.Equals(k, StringComparison.OrdinalIgnoreCase)
                            || norm.StartsWith(k + "\\", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(k => k.Length)
                .FirstOrDefault();

            if (matchedKey == null)
                return ObfuscateStem(norm);

            string best = Categories[matchedKey];
            if (norm.Length > matchedKey.Length)
            {
                string rem = norm.Substring(matchedKey.Length).TrimStart('\\');
                if (!string.IsNullOrEmpty(rem))
                    best = Path.Combine(best, ObfuscateStem(rem));
            }
            return best;
        }

        private static bool TryGetAssetRelative(string path, out string assetRelative)
        {
            assetRelative = null;
            if (string.IsNullOrWhiteSpace(path)) return false;

            string full;
            try
            {
                full = Path.IsPathRooted(path)
                    ? Path.GetFullPath(path)
                    : Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, path));
            }
            catch
            {
                return false;
            }

            string assetRoot = Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, AssetRootName));
            if (!full.StartsWith(assetRoot, StringComparison.OrdinalIgnoreCase))
            {
                // 相对形式 Asset\...
                string norm = NormalizeSeparators(path);
                if (norm.StartsWith(AssetRootName + "\\", StringComparison.OrdinalIgnoreCase)
                    || norm.Equals(AssetRootName, StringComparison.OrdinalIgnoreCase))
                {
                    assetRelative = norm;
                    return true;
                }
                return false;
            }

            string rel = Path.GetRelativePath(Environment.CurrentDirectory, full);
            assetRelative = NormalizeSeparators(rel);
            return true;
        }

        private static bool TryReverseStemFromContext(string assetRel, out string logicalStem)
        {
            logicalStem = null;
            // 打 pak 时入口均为逻辑路径，一般不走到这里；保留接口避免误用混淆名。
            return false;
        }

        private static string NormalizeSeparators(string path)
            => (path ?? "").Replace('/', '\\').TrimEnd('\\');

        private static void TryDeleteEmptyDirs(string root)
        {
            foreach (var dir in Directory.EnumerateDirectories(root, "*", SearchOption.AllDirectories)
                         .OrderByDescending(d => d.Length)
                         .ToList())
            {
                try
                {
                    if (!Directory.EnumerateFileSystemEntries(dir).Any())
                        Directory.Delete(dir);
                }
                catch { /* 忽略 */ }
            }
            try
            {
                if (!Directory.EnumerateFileSystemEntries(root).Any())
                    Directory.Delete(root);
            }
            catch { /* 忽略 */ }
        }

        /// <summary>
        /// 是否存在明文逻辑根目录 Asset\Editor 或 Asset\Origin（更新包投放旧布局）。
        /// 不含物理根 zh/en；也不含逻辑名与物理名相同的 vm。
        /// </summary>
        public static bool HasCleartextEditorOrOriginRoots()
        {
            string assetRoot = Path.Combine(Environment.CurrentDirectory, AssetRootName);
            if (!Directory.Exists(assetRoot)) return false;
            string editor = Path.Combine(assetRoot, "Editor");
            string origin = Path.Combine(assetRoot, "Origin");
            return Directory.Exists(editor) || Directory.Exists(origin);
        }

        /// <summary>Asset\vm 下是否有可同步的 JSON。</summary>
        public static bool HasVmSyncData()
        {
            string vmRoot = Resolve(@"Asset\vm");
            return Directory.Exists(vmRoot)
                && Directory.EnumerateFiles(vmRoot, "*.json", SearchOption.AllDirectories).Any();
        }

        /// <summary>
        /// 统计明文 Editor/Origin 下可迁移的资源文件数（空目录 / 残留空壳不计）。
        /// </summary>
        public static int CountCleartextEditorOriginMigratableFiles()
        {
            string assetRoot = Path.Combine(Environment.CurrentDirectory, AssetRootName);
            if (!Directory.Exists(assetRoot)) return 0;

            int count = 0;
            foreach (string name in new[] { "Editor", "Origin" })
            {
                string clearRoot = Path.Combine(assetRoot, name);
                if (!Directory.Exists(clearRoot)) continue;
                foreach (string sourceFile in Directory.EnumerateFiles(clearRoot, "*", SearchOption.AllDirectories))
                {
                    string rel = Path.GetRelativePath(clearRoot, sourceFile);
                    if (IsCleartextRelative(rel))
                        count++;
                }
            }
            return count;
        }

        /// <summary>
        /// 更新包旧布局一次性处理：迁移明文 Editor/Origin → zh/en，再删除明文根；
        /// 仅当确有可迁移资源且存在 vm JSON 时，才建议启动后自动同步。
        /// 日常启动（无明文根 / 空壳目录）不会触发自动同步。
        /// </summary>
        public static CleartextUpdateMigrationResult RunCleartextUpdateMigration()
        {
            var result = new CleartextUpdateMigrationResult
            {
                HadCleartextRoots = HasCleartextEditorOrOriginRoots(),
            };
            if (!result.HadCleartextRoots)
                return result;

            result.MigratableFileCount = CountCleartextEditorOriginMigratableFiles();
            result.FilesMoved = MigrateCleartextIfPresent();

            // 无论是否迁到文件，都清掉明文根，避免下次启动重复判定
            RemoveCleartextEditorAndOriginRoots();

            // 关键：必须「真有更新资源」+「有旧版 vm」，才自动同步；
            // 空目录残留、新用户无 vm、日常 zh/en 用户均不会进来。
            result.ShouldAutoSync = result.MigratableFileCount > 0 && HasVmSyncData();
            return result;
        }

        /// <summary>
        /// 强制删除明文 Asset\Editor 与 Asset\Origin（及常见误写的 .Editor）。
        /// 不触碰 zh / en / vm。迁移完成后调用，避免旧布局残留。
        /// </summary>
        public static void RemoveCleartextEditorAndOriginRoots()
        {
            string assetRoot = Path.Combine(Environment.CurrentDirectory, AssetRootName);
            if (!Directory.Exists(assetRoot)) return;

            foreach (string name in new[] { "Editor", "Origin", ".Editor", ".Origin" })
            {
                string dir = Path.Combine(assetRoot, name);
                if (!Directory.Exists(dir)) continue;
                try { Directory.Delete(dir, recursive: true); }
                catch
                {
                    // 尽力删除：先清文件再删目录
                    try
                    {
                        foreach (string f in Directory.EnumerateFiles(dir, "*", SearchOption.AllDirectories))
                        {
                            try { File.SetAttributes(f, FileAttributes.Normal); File.Delete(f); } catch { /* 忽略 */ }
                        }
                        TryDeleteEmptyDirs(dir);
                        if (Directory.Exists(dir))
                            Directory.Delete(dir, true);
                    }
                    catch { /* 忽略 */ }
                }
            }
        }
    }

    /// <summary>明文 Editor/Origin 更新包迁移结果。</summary>
    public sealed class CleartextUpdateMigrationResult
    {
        public bool HadCleartextRoots { get; set; }
        public int MigratableFileCount { get; set; }
        public int FilesMoved { get; set; }
        public bool ShouldAutoSync { get; set; }
    }
}

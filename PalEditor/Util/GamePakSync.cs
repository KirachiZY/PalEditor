using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System;
using CUE4Parse.Compression;
using CUE4Parse.Encryption.Aes;
using CUE4Parse.FileProvider.Objects;
using CUE4Parse.UE4.Pak;
using CUE4Parse.UE4.Versions;

namespace PalEditor.Util
{
    /// <summary>从游戏主包提取进度。</summary>
    public sealed class GamePakSyncProgress
    {
        public string Message { get; init; } = "";
        public int Current { get; init; }
        public int Total { get; init; }
        public bool IsIndeterminate { get; init; }
        public int Percent => Total <= 0 || IsIndeterminate
            ? 0
            : Math.Clamp((int)Math.Round(Current * 100.0 / Total), 0, 100);
    }

    /// <summary>从游戏主包同步结果。</summary>
    public sealed class GamePakSyncResult
    {
        public int FilesWritten { get; set; }
        public int FilesSkipped { get; set; }
        public string PakPath { get; set; } = "";
    }

    /// <summary>
    /// 从游戏 Paks 目录下的 Pal-Windows.pak（仅主包，不含 kzy_ mod）提取本工具用到的 uasset/uexp，
    /// 普通初始化只补缺，用户主动同步版本才覆盖已使用的资源。
    /// </summary>
    public static class GamePakSync
    {
        public static string? FindMainPak(string paksDir)
        {
            if (string.IsNullOrWhiteSpace(paksDir) || !Directory.Exists(paksDir))
                return null;

            foreach (var name in new[] { "Pal-Windows.pak", "Pal-WinGDK.pak" })
            {
                string p = Path.Combine(paksDir, name);
                if (File.Exists(p)) return p;
            }

            try
            {
                var pals = Directory.GetFiles(paksDir, "Pal-*.pak");
                return pals
                    .Where(p => !Path.GetFileName(p).StartsWith("kzy_", StringComparison.OrdinalIgnoreCase))
                    .OrderByDescending(p => new FileInfo(p).Length)
                    .FirstOrDefault();
            }
            catch
            {
                return null;
            }
        }

        /// <summary>挂载一次后只保留本工具能识别的条目。读取结束释放主包文件句柄。</summary>
        internal sealed class Source : IDisposable
        {
            private readonly PakFileReader _pak;
            private readonly Dictionary<string, GameFile> _files = new(StringComparer.OrdinalIgnoreCase);
            public string PakPath { get; }
            public IEnumerable<string> Headers => _files.Keys.Where(p => p.EndsWith(".uasset", StringComparison.OrdinalIgnoreCase));

            public Source(string paksDir)
            {
                PakPath = FindMainPak(paksDir) ?? throw new FileNotFoundException(
                    @"未找到 Pal-Windows.pak。请在设置中选择 Palworld\Pal\Content\Paks，再重新打开该模块。");
                EnsureOodle();
                _pak = new PakFileReader(PakPath, new VersionContainer(EGame.GAME_UE5_1));
                try
                {
                    if (_pak.IsEncrypted) _pak.AesKey = new FAesKey(new byte[32]);
                    _pak.Mount(StringComparer.OrdinalIgnoreCase);
                    foreach (var (gamePath, file) in _pak.Files)
                        if (file != null && TryMapToLogicalEditor(gamePath, out var logical))
                            _files.TryAdd(logical, file);
                    if (_files.Count == 0) throw new InvalidDataException("主包缺少已知的配表。请检查游戏版本。");
                }
                catch
                {
                    _pak.Dispose();
                    throw;
                }
            }

            public bool Contains(string logical) => _files.ContainsKey(logical);

            public (byte[] Header, byte[] Export) ReadPair(string logical)
            {
                byte[] Read(string file)
                {
                    if (!_files.TryGetValue(file, out var entry))
                        throw new FileNotFoundException($"游戏主包缺少 {Path.GetFileName(file)}，请检查游戏版本。");
                    var data = entry.Read();
                    if (data == null || data.Length == 0) throw new InvalidDataException($"无法读取 {file}");
                    return data;
                }

                return (Read(logical), Read(Path.ChangeExtension(logical, ".uexp")));
            }

            public void Dispose() => _pak.Dispose();
        }

        /// <summary>用户明确要求同步版本时，仅同步启动资源和本机已经使用的表，不展开未访问模块。</summary>
        public static GamePakSyncResult Run(string paksDir, IProgress<GamePakSyncProgress>? progress, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();
            progress?.Report(new GamePakSyncProgress { Message = "正在读取主包索引", IsIndeterminate = true });
            using var source = new Source(paksDir);
            var store = AssetStore.Current;
            var wanted = ModuleAssets.SeedFiles.Concat(AssetCatalog.ContentDirectories.Keys.Where(store.IsCached))
                .Concat(source.Headers.Where(p => p.StartsWith(AssetCatalog.EditorSheetsDirectory + "\\",
                    StringComparison.OrdinalIgnoreCase) && store.IsCached(p)))
                .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var result = new GamePakSyncResult { PakPath = source.PakPath };
            for (int i = 0; i < wanted.Length; i++)
            {
                ct.ThrowIfCancellationRequested();
                string path = wanted[i];
                var editor = AssetMask.Resolve(path);
                (byte[] Header, byte[] Export) parts;
                try { parts = source.ReadPair(path); }
                catch (Exception) { result.FilesSkipped += 2; continue; }
                AssetStore.WritePair(store.OriginPath(path), parts.Header, parts.Export);
                result.FilesWritten += 2;
                if (path == AssetCatalog.SpawnerFile) File.Delete(store.OriginPath(path) + ".sheets");
                if (File.Exists(editor))
                {
                    AssetStore.WritePair(editor, parts.Header, parts.Export);
                    result.FilesWritten += 2;
                }
                progress?.Report(new GamePakSyncProgress
                {
                    Message = $"正在同步 {i + 1}/{wanted.Length}", Current = i + 1, Total = wanted.Length
                });
            }
            return result;
        }

        private const string OodleFileName = "oo2core_9_win64.dll";

        private static void EnsureOodle()
        {
            if (OodleHelper.Instance != null) return;
            string found = FindBundledOodle() ?? throw new FileNotFoundException(
                "读取游戏主包需要 oo2core_9_win64.dll。请将与游戏配套的文件放在 PalEditor.exe 旁，重新打开此页。");

            if (OodleHelper.Instance == null) OodleHelper.Initialize(found);
            if (OodleHelper.Instance == null)
                throw new InvalidOperationException("Oodle 组件已找到但未能加载：" + found);
        }

        private static string? FindBundledOodle()
        {
            foreach (var p in new[]
            {
                Path.Combine(AppContext.BaseDirectory, OodleFileName),
                Path.Combine(AppContext.BaseDirectory, "Util", OodleFileName),
                Path.Combine(Environment.CurrentDirectory, OodleFileName),
            })
            {
                if (File.Exists(p)) return p;
            }
            return null;
        }

        private static string NormalizeGamePath(string path)
        {
            string n = (path ?? "").Replace('\\', '/').Trim().TrimStart('/');
            while (n.StartsWith("../", StringComparison.Ordinal))
                n = n.Substring(3);
            if (n.StartsWith("Pal/Content/", StringComparison.OrdinalIgnoreCase))
                return n;
            int idx = n.IndexOf("/Pal/Content/", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0)
                return n.Substring(idx + 1);
            idx = n.IndexOf("Pal/Content/", StringComparison.OrdinalIgnoreCase);
            return idx >= 0 ? n.Substring(idx) : n;
        }

        private static readonly string SheetsPrefix = AssetCatalog.SheetsDirectory.Replace('\\', '/') + "/";

        /// <summary>将主包条目转换到工作副本，兼容 UnrealPak 列表中的 ../../../ 前缀。</summary>
        internal static bool TryMapToLogicalEditor(string gamePath, out string logicalEditor)
        {
            logicalEditor = "";
            string n = NormalizeGamePath(gamePath);
            if (string.IsNullOrEmpty(n)) return false;

            if (AssetCatalog.SyncMap.TryGetValue(n, out var mapped))
            {
                logicalEditor = mapped;
                return true;
            }

            // Sheets 的文件名随版本变化，只接收该目录的直接子文件。
            if (n.StartsWith(SheetsPrefix, StringComparison.OrdinalIgnoreCase))
            {
                string file = n.Substring(SheetsPrefix.Length);
                if (string.IsNullOrEmpty(file) || file.Contains('/')) return false;
                logicalEditor = Path.Combine(AssetCatalog.EditorSheetsDirectory, file);
                return true;
            }

            return false;
        }
    }
}

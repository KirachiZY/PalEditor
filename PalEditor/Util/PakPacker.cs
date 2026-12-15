using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace PalEditor.Util
{
    /// <summary>
    /// UnrealPak 对非 ASCII（含中文）路径极不友好。
    /// 安装目录无中文时：按原始方案在程序目录直接打包；
    /// 含中文时：改走纯英文工作区（C:\ProgramData\PalEditorPakWork），
    /// 并把 UnrealPak.exe 拷到该目录再执行，避免工具自身也落在中文路径下。
    /// </summary>
    public static class PakPacker
    {
        private const string WorkFolderName = "PalEditorPakWork";

        private static string? _workRoot;
        private static bool? _needsAsciiFallback;

        /// <summary>程序所在目录（安装目录），优先用 BaseDirectory。</summary>
        public static string ToolDirectory
        {
            get
            {
                string baseDir = AppContext.BaseDirectory;
                if (!string.IsNullOrWhiteSpace(baseDir))
                    return Path.GetFullPath(baseDir);
                return Path.GetFullPath(Environment.CurrentDirectory);
            }
        }

        /// <summary>
        /// 安装目录是否含非 ASCII（中文等）。为 true 时启用备选英文工作区。
        /// </summary>
        public static bool NeedsAsciiFallback
            => _needsAsciiFallback ??= !IsAsciiPath(ToolDirectory) && File.Exists(Path.Combine(ToolDirectory, "UnrealPak.exe"));

        /// <summary>纯 ASCII 备选工作根（仅 NeedsAsciiFallback 时使用）。</summary>
        public static string WorkRoot => _workRoot ??= ResolveWorkRoot();

        /// <summary>
        /// 准备打包内容根目录。
        /// 无中文：程序目录下；有中文：英文工作区下。
        /// </summary>
        public static string PrepareContentRoot(string rootFolderName)
        {
            if (string.IsNullOrWhiteSpace(rootFolderName))
                throw new ArgumentException("内容根目录名不能为空", nameof(rootFolderName));

            string safeName = Path.GetFileName(rootFolderName.TrimEnd('\\', '/'));
            if (string.IsNullOrEmpty(safeName) || !IsAscii(safeName))
                safeName = "ModPack" + DateTime.Now.ToString("HHmmss") + "_P";

            string parent = NeedsAsciiFallback ? WorkRoot : ToolDirectory;
            string dir = Path.Combine(parent, safeName);
            if (Directory.Exists(dir))
                Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            return dir;
        }

        /// <summary>
        /// 中间 pak 输出路径（与内容根同策略：无中文→程序目录，有中文→英文工作区）。
        /// </summary>
        public static string GetIntermediatePakPath(string pakFileName)
        {
            string name = Path.GetFileName(pakFileName);
            string parent = NeedsAsciiFallback ? WorkRoot : ToolDirectory;
            return Path.Combine(parent, name);
        }

        /// <summary>
        /// 用 UnrealPak 打包 contentRoot（其下应为 Pal\Content\... 结构），结果写到 outputPakPath。
        /// </summary>
        public static void Pack(string contentRoot, string outputPakPath)
        {
            if (string.IsNullOrWhiteSpace(contentRoot) || !Directory.Exists(contentRoot))
                throw new DirectoryNotFoundException($"打包内容目录不存在: {contentRoot}");
            if (string.IsNullOrWhiteSpace(outputPakPath))
                throw new ArgumentException("输出 pak 路径不能为空", nameof(outputPakPath));

            string toolDir = ToolDirectory;
            string unrealPak = Path.Combine(toolDir, "UnrealPak.exe");
            string pakBat = Path.Combine(toolDir, "pak.bat");

            // 公开源码默认使用内置打包器，单独的 pak.bat 不能说明本机装有 UnrealPak。
            if (!File.Exists(unrealPak))
            {
                PakV3Writer.Pack(contentRoot, outputPakPath);
                return;
            }

            // 原始方案：安装目录无中文 → 直接在原地打包
            if (!NeedsAsciiFallback)
            {
                PackDirect(contentRoot, outputPakPath, toolDir, unrealPak, pakBat);
                return;
            }

            // 备选方案：英文工作区 + 本地化 UnrealPak
            PackViaAsciiStaging(contentRoot, outputPakPath, unrealPak);
        }

        /// <summary>原始方案：内容与输出均在程序目录（ASCII），直接调用 UnrealPak / pak.bat。</summary>
        private static void PackDirect(
            string contentRoot,
            string outputPakPath,
            string toolDir,
            string unrealPak,
            string pakBat)
        {
            string? outDir = Path.GetDirectoryName(outputPakPath);
            if (!string.IsNullOrEmpty(outDir))
                Directory.CreateDirectory(outDir);
            if (File.Exists(outputPakPath))
                File.Delete(outputPakPath);

            if (File.Exists(pakBat))
            {
                var psi = new ProcessStartInfo
                {
                    FileName = pakBat,
                    Arguments = $"\"{contentRoot}\" \"{outputPakPath}\"",
                    WorkingDirectory = toolDir,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                };
                using (var process = Process.Start(psi))
                {
                    if (process == null)
                        throw new InvalidOperationException("无法启动 pak.bat");
                    process.WaitForExit();
                }
            }
            else
            {
                RunUnrealPak(contentRoot, outputPakPath, unrealPak, workingDirectory: toolDir, fileListDir: toolDir);
            }

            if (!File.Exists(outputPakPath))
                throw new InvalidOperationException("UnrealPak 未生成 pak 文件（原始方案）。");
        }

        /// <summary>
        /// 备选方案：内容在英文区打包；UnrealPak.exe 也拷到英文区执行，
        /// WorkingDirectory 必须是 ASCII，否则部分环境下会直接失败。
        /// </summary>
        private static void PackViaAsciiStaging(string contentRoot, string outputPakPath, string sourceUnrealPak)
        {
            if (!File.Exists(sourceUnrealPak))
                throw new FileNotFoundException("找不到 UnrealPak.exe，无法打包。", sourceUnrealPak);

            Directory.CreateDirectory(WorkRoot);

            // 把 UnrealPak 放到英文目录再跑（安装路径含中文时的关键）
            string localUnrealPak = Path.Combine(WorkRoot, "UnrealPak.exe");
            try
            {
                File.Copy(sourceUnrealPak, localUnrealPak, overwrite: true);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException(
                    $"无法将 UnrealPak.exe 复制到英文工作区：{WorkRoot}\n{ex.Message}", ex);
            }

            string packContentRoot = contentRoot;
            string? mirrored = null;
            if (!IsUnderWorkRoot(contentRoot) || !IsAsciiPath(contentRoot))
            {
                mirrored = Path.Combine(WorkRoot, "_stage_" + DateTime.Now.ToString("HHmmssfff"));
                CopyDirectory(contentRoot, mirrored);
                packContentRoot = mirrored;
            }

            // 中间包始终先写在英文区
            string intermediatePak = Path.Combine(WorkRoot, Path.GetFileName(outputPakPath));

            try
            {
                if (File.Exists(intermediatePak))
                    File.Delete(intermediatePak);

                RunUnrealPak(
                    packContentRoot,
                    intermediatePak,
                    localUnrealPak,
                    workingDirectory: WorkRoot,
                    fileListDir: WorkRoot);

                if (!File.Exists(intermediatePak))
                    throw new InvalidOperationException(
                        $"UnrealPak 未生成 pak 文件（备选方案）。\n工作区: {WorkRoot}");

                string? outDir = Path.GetDirectoryName(outputPakPath);
                if (!string.IsNullOrEmpty(outDir))
                    Directory.CreateDirectory(outDir);

                if (PathsEqual(intermediatePak, outputPakPath))
                    return;

                if (File.Exists(outputPakPath))
                    File.Delete(outputPakPath);
                File.Move(intermediatePak, outputPakPath);
            }
            finally
            {
                try
                {
                    if (File.Exists(intermediatePak) && !PathsEqual(intermediatePak, outputPakPath))
                        File.Delete(intermediatePak);
                }
                catch { /* ignore */ }
                try
                {
                    if (mirrored != null && Directory.Exists(mirrored))
                        Directory.Delete(mirrored, true);
                }
                catch { /* ignore */ }
            }
        }

        private static void RunUnrealPak(
            string contentRoot,
            string outputPakPath,
            string unrealPakExe,
            string workingDirectory,
            string fileListDir)
        {
            Directory.CreateDirectory(fileListDir);
            // 固定名 filelist.txt，与旧 pak.bat 一致，避免部分 UnrealPak 对奇怪文件名过敏
            string fileListPath = Path.Combine(fileListDir, "filelist.txt");

            string line = $"\"{NormalizeForPak(contentRoot)}\\*.*\" \"..\\..\\..\\*.*\"";
            File.WriteAllText(fileListPath, line + "\r\n", Encoding.ASCII);

            var psi = new ProcessStartInfo
            {
                FileName = unrealPakExe,
                Arguments = $"\"{NormalizeForPak(outputPakPath)}\" -create=\"{NormalizeForPak(fileListPath)}\"",
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                CreateNoWindow = true,
                // 不重定向：避免管道缓冲区塞满导致卡死；成败以是否生成 pak 为准
            };

            using (var process = Process.Start(psi))
            {
                if (process == null)
                    throw new InvalidOperationException("无法启动 UnrealPak.exe");
                // 最长等 10 分钟，防止极端卡死
                if (!process.WaitForExit(600_000))
                {
                    try { process.Kill(entireProcessTree: true); } catch { /* ignore */ }
                    throw new TimeoutException("UnrealPak 打包超时。");
                }
            }

            // 注意：不根据 ExitCode 判失败。旧 pak.bat 也不检查；部分版本有警告仍返回非 0，但 pak 已生成。
            if (!File.Exists(outputPakPath))
            {
                throw new InvalidOperationException(
                    $"UnrealPak 已退出但未生成文件。\n" +
                    $"exe: {unrealPakExe}\n" +
                    $"cwd: {workingDirectory}\n" +
                    $"content: {contentRoot}\n" +
                    $"filelist: {line}");
            }
        }

        private static string ResolveWorkRoot()
        {
            foreach (var candidate in new[]
                     {
                         Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), WorkFolderName),
                         Path.Combine(Path.GetPathRoot(Environment.SystemDirectory) ?? @"C:\", WorkFolderName),
                         Path.Combine(Path.GetTempPath(), WorkFolderName),
                     })
            {
                if (string.IsNullOrWhiteSpace(candidate) || !IsAsciiPath(candidate))
                    continue;
                try
                {
                    Directory.CreateDirectory(candidate);
                    string probe = Path.Combine(candidate, ".write_probe");
                    File.WriteAllText(probe, "ok");
                    File.Delete(probe);
                    return Path.GetFullPath(candidate);
                }
                catch
                {
                    // try next
                }
            }

            throw new InvalidOperationException(
                "无法创建纯英文打包工作目录。请检查是否有权限写入 C:\\ProgramData\\PalEditorPakWork。");
        }

        private static bool IsUnderWorkRoot(string path)
        {
            try
            {
                string full = Path.GetFullPath(path)
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                string root = Path.GetFullPath(WorkRoot)
                    .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                return full.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                       || full.Equals(root, StringComparison.OrdinalIgnoreCase);
            }
            catch
            {
                return false;
            }
        }

        private static bool IsAsciiPath(string path) => IsAscii(path);

        private static bool IsAscii(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s)
            {
                if (c > 0x7F) return false;
            }
            return true;
        }

        private static string NormalizeForPak(string path)
            => Path.GetFullPath(path).TrimEnd('\\', '/');

        private static bool PathsEqual(string a, string b)
            => string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);

        private static void CopyDirectory(string sourceDir, string destDir)
        {
            Directory.CreateDirectory(destDir);
            foreach (string file in Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
            {
                string rel = Path.GetRelativePath(sourceDir, file);
                string dest = Path.Combine(destDir, rel);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(file, dest, true);
            }
        }
    }
}

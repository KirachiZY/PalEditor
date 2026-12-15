using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows;
using System;
using Microsoft.Win32;

namespace PalEditor.Util
{
    /// <summary>
    /// 一个需要打进 pak 的文件条目：源 uasset 与其在 pak 内的内容相对路径。
    /// 对应的 .uexp 会一并被复制（若存在）。
    /// </summary>
    public class PakFileEntry
    {
        /// <summary>相对工作目录的源 uasset 路径，如 Asset\Editor\Passive\DT_xxx.uasset</summary>
        public string SourceUasset { get; set; } = string.Empty;

        /// <summary>pak 内的相对路径（不含盘符），如 Pal\Content\Pal\DataTable\PassiveSkill</summary>
        public string ContentRelativePath { get; set; } = string.Empty;
    }

    /// <summary>
    /// 一个可导出的 pak 批次（对应一个内容分类，如“词条”“帕鲁”）。
    /// </summary>
    public class PakBatch
    {
        internal ModuleId Module { get; init; }

        /// <summary>显示名称</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>临时根目录前缀，如 "Passive"，最终目录名为 {前缀}{时间}_P</summary>
        public string RootFolderPrefix { get; set; } = string.Empty;

        /// <summary>
        /// 为 true 时不可参与「合并打包」，只能单独/分别打包。
        /// 用于怪物分布（含大量 Sheets BP，体积大且需独立覆盖）。
        /// </summary>
        public bool SoloOnly { get; set; }

        /// <summary>该批次包含的文件列表</summary>
        public List<PakFileEntry> Files { get; set; } = new List<PakFileEntry>();
    }

    /// <summary>
    /// 通用 pak 打包助手：把若干批次的 uasset 按内容路径复制到纯英文临时目录，
    /// 经 <see cref="PakPacker"/> 调用 UnrealPak.exe 打包，再让用户选择导出位置。
    /// 支持两种模式：
    ///  - 合并打包：所有选中批次打进同一个 pak；
    ///  - 分别打包（分批）：每个批次单独打一个 pak。
    /// </summary>
    public static class PakBatchExporter
    {
        /// <summary>所有导出的 pak 统一加此前缀，便于识别与一键删除。</summary>
        public const string PakPrefix = AppSettings.PakPrefix;

        /// <summary>
        /// 将选中的批次导出为 pak。所有生成的 pak 文件名都会加上 <see cref="PakPrefix"/> 前缀。
        /// </summary>
        /// <param name="batches">选中的批次列表</param>
        /// <param name="splitPerBatch">true=分别打包（每个分类一个 pak，即分批）；false=合并打包（单个 pak）</param>
        /// <param name="outputDir">非空时直接保存到该目录（不再弹窗）；为 null/空时弹出保存对话框</param>
        public static void Export(List<PakBatch> batches, bool splitPerBatch, string? outputDir = null)
        {
            if (batches == null || batches.Count == 0)
            {
                MessageBox.Show("没有选择任何可导出的内容。", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            string unrealPak = Path.Combine(PakPacker.ToolDirectory, "UnrealPak.exe");
            if (!File.Exists(unrealPak))
            {
                MessageBox.Show("导出需要 UnrealPak.exe。请将 Unreal Engine 5.1.1 的打包工具及所需依赖放在 PalEditor.exe 旁。",
                    "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            if (splitPerBatch)
                ExportSplit(batches, outputDir);
            else
                ExportMerged(batches, outputDir);
        }

        /// <summary>
        /// 生成 pak 根名（不含 kzy_ 前缀）：模组类型名大写_时间戳_P。
        /// 最终 pak 文件名 = kzy_ + 该名 + .pak，例如 kzy_TECHNOLOGY_143022_P.pak。
        /// </summary>
        private static string MakeRootFolderName(string typePrefix)
            => (string.IsNullOrWhiteSpace(typePrefix) ? "MOD" : typePrefix.ToUpperInvariant())
               + "_" + DateTime.Now.ToString("HHmmss") + "_P";

        private static void ExportMerged(List<PakBatch> batches, string? outputDir)
        {
            // 合并打包时剔除 SoloOnly（怪物分布等），避免误打进大包
            var merged = batches.Where(b => !b.SoloOnly).ToList();
            var skipped = batches.Where(b => b.SoloOnly).Select(b => b.Name).ToList();
            if (merged.Count == 0)
            {
                MessageBox.Show(
                    skipped.Count > 0
                        ? $"所选分类均需单独打包（{string.Join("、", skipped)}），请改用「分别打包」。"
                        : "没有可合并导出的内容。",
                    "提示", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }

            // 合并（右上角“大合并导出”）：所有批次打进同一个 pak，沿用 ModPack 命名。
            // PrepareContentRoot：无中文→程序目录；有中文→英文工作区。
            string rootFolderName = "ModPack" + DateTime.Now.ToString("HHmmss") + "_P";
            string basePath = PakPacker.PrepareContentRoot(rootFolderName);
            try
            {
                foreach (var batch in merged)
                    CopyBatchFiles(batch, basePath);

                // 直接导出到路径（outputDir 非空）与选择文件夹（弹窗）都提示一次完成信息。
                string? dir = PackAndSave(basePath, rootFolderName, outputDir);
                if (dir != null)
                {
                    MessageBox.Show("导出成功。",
                        "成功", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            catch (Exception)
            {
                MessageBox.Show("导出失败。", "错误",
                    MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void ExportSplit(List<PakBatch> batches, string? outputDir)
        {
            string? outDir = outputDir;
            var exported = new List<string>();
            foreach (var batch in batches)
            {
                // 单模组命名：kzy_模组类型名大写_时间戳_P.pak
                string rootFolderName = MakeRootFolderName(batch.RootFolderPrefix);
                string basePath = PakPacker.PrepareContentRoot(rootFolderName);
                try
                {
                    CopyBatchFiles(batch, basePath);
                    string? dir = PackAndSave(basePath, rootFolderName, outDir);
                    if (dir != null)
                    {
                        outDir = dir;
                        exported.Add(PakPrefix + rootFolderName + ".pak");
                    }
                }
                catch (Exception)
                {
                    MessageBox.Show("导出失败。", "错误",
                        MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }

            if (exported.Count > 0)
                MessageBox.Show("导出成功。",
                    "成功", MessageBoxButton.OK, MessageBoxImage.Information);
            else if (outDir == null)
                MessageBox.Show("已取消导出。", "提示",
                    MessageBoxButton.OK, MessageBoxImage.Information);
        }

        /// <summary>
        /// 把批次内文件复制到 basePath 下的内容路径中（uasset 与 uexp 各一份）。
        /// </summary>
        private static void CopyBatchFiles(PakBatch batch, string basePath)
        {
            foreach (var entry in batch.Files)
            {
                string destDir = Path.Combine(basePath, entry.ContentRelativePath);
                Directory.CreateDirectory(destDir);
                FileManage.CopyFile(entry.SourceUasset, destDir);

                string uexp = Path.ChangeExtension(entry.SourceUasset, "uexp");
                if (FileManage.Exists(uexp))
                    FileManage.CopyFile(uexp, destDir);
            }
        }

        /// <summary>
        /// 调用 UnrealPak 打包（经 <see cref="PakPacker"/> 走纯英文工作区），
        /// 并将生成的 pak（带 <see cref="PakPrefix"/> 前缀）移动到目标位置。
        /// </summary>
        /// <param name="outputDir">非空时直接保存到该目录；为 null/空时弹出保存对话框</param>
        /// <returns>实际保存目录；用户取消则返回 null</returns>
        private static string? PackAndSave(string basePath, string rootFolderName, string? outputDir)
        {
            string pakFileName = PakPrefix + rootFolderName + ".pak";
            // 中间 pak：无中文→程序目录；有中文→英文工作区
            string pakFilePath = PakPacker.GetIntermediatePakPath(pakFileName);

            try
            {
                PakPacker.Pack(basePath, pakFilePath);
            }
            catch (Exception ex)
            {
                Cleanup(basePath, pakFilePath);
                throw new InvalidOperationException($"打包失败: {ex.Message}", ex);
            }

            if (!string.IsNullOrWhiteSpace(outputDir))
            {
                try
                {
                    Directory.CreateDirectory(outputDir);
                    string dest = Path.Combine(outputDir, pakFileName);
                    if (File.Exists(dest)) File.Delete(dest);
                    File.Move(pakFilePath, dest);
                    Directory.Delete(basePath, true);
                    return outputDir;
                }
                catch (Exception ex)
                {
                    Cleanup(basePath, pakFilePath);
                    throw new InvalidOperationException($"保存文件时出错: {ex.Message}", ex);
                }
            }

            var saveDialog = new SaveFileDialog
            {
                Title = "选择导出位置",
                Filter = "PAK文件|*.pak",
                FileName = pakFileName,
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop)
            };

            if (saveDialog.ShowDialog() == true)
            {
                string destPath = saveDialog.FileName;
                try
                {
                    string parent = Path.GetDirectoryName(Path.GetFullPath(destPath))!;
                    Directory.CreateDirectory(parent);
                    if (File.Exists(destPath)) File.Delete(destPath);
                    File.Move(pakFilePath, destPath);
                    Directory.Delete(basePath, true);
                    return parent;
                }
                catch (Exception ex)
                {
                    Cleanup(basePath, pakFilePath);
                    throw new InvalidOperationException($"移动文件时出错: {ex.Message}", ex);
                }
            }

            Cleanup(basePath, pakFilePath);
            return null;
        }

        private static void Cleanup(string basePath, string pakFilePath)
        {
            if (File.Exists(pakFilePath)) File.Delete(pakFilePath);
            if (Directory.Exists(basePath)) Directory.Delete(basePath, true);
        }
    }
}

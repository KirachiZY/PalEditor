using System;
using System.IO;
using System.Text;
using Newtonsoft.Json;

namespace PalEditor.Util
{
    public class FileManage
    {
        /// <summary>
        /// 将对象序列化为 JSON 并写入指定路径；会自动创建缺失的父目录，
        /// 避免 vm 版本镜像目录/文件不存在时抛 DirectoryNotFoundException。
        /// </summary>
        public static void WriteJson(string path, object data, bool indented = false)
        {
            if (string.IsNullOrEmpty(path))
                throw new ArgumentException("JSON 路径不能为空", nameof(path));

            string physical = AssetMask.Resolve(path);
            string dir = Path.GetDirectoryName(physical);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            string json = JsonConvert.SerializeObject(data, indented ? Formatting.Indented : Formatting.None);
            File.WriteAllText(physical, json, Encoding.UTF8);
        }

        /// <summary>按模块精确还原，避免同一目录中的帕鲁、NPC 和配种数据互相覆盖。</summary>
        internal static void RestoreModule(ModuleId id)
        {
            foreach (string path in ModuleCatalog.Get(id).Files)
                AssetStore.Current.RestorePair(AssetMask.Resolve(path));
            if (id == ModuleId.Partner)
                AssetStore.Current.RestorePair(AssetMask.Resolve(AssetCatalog.PartnerSkillDatabaseFile));
            if (id == ModuleId.Spawner)
                AssetStore.Current.RestoreEdits(AssetMask.Categories[@"Spawner\SheetsVariant"]);
        }

        /// <summary>
        /// 复制文件到目标目录。源路径可为逻辑 Asset 路径（自动解析混淆）。
        /// 目标文件名始终使用传入路径的文件名（调用方须传逻辑原名，以便打 pak）。
        /// </summary>
        public static void CopyFile(string fileName, string targetDir)
        {
            string sourcePath = AssetStore.Current.ReadPath(fileName);
            string logicalName = Path.GetFileName(fileName);
            string destPath = Path.Combine(targetDir, logicalName);

            Directory.CreateDirectory(targetDir);
            File.Copy(sourcePath, destPath, overwrite: true);
        }

        public static bool Exists(string path) => File.Exists(AssetStore.Current.ReadPath(path));

        public static string ReadAllText(string path, Encoding encoding = null)
            => File.ReadAllText(AssetMask.Resolve(path), encoding ?? Encoding.UTF8);

    }
}

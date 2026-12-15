using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UAssetAPI;
using UAssetAPI.UnrealTypes;
using UAssetAPI.Unversioned;

namespace PalEditor.Util
{
    /// <summary>
    /// Asset 加载/保存入口：逻辑路径进，混淆磁盘路径出。文件内容保持明文 uasset。
    /// </summary>
    public static class AssetVault
    {
        private static readonly byte[] LegacyMagic = Encoding.ASCII.GetBytes("PALASET1");
        // 保留旧资源的派生值，改名后仍能读取存量文件。
        private static readonly byte[] LegacyAesKey =
            Convert.FromHexString("AC974B0CA3A75FD787E190F62ABCA0D475DE7AF70C0B44DD2BF20E9B16E11BB0");

        public static bool IsAssetTreePath(string path) => AssetMask.IsAssetTreePath(path);

        public static string Resolve(string path) => AssetMask.Resolve(path);

        public static UAsset Load(string path, Usmap map, bool loadUexp = true)
        {
            string physical = AssetStore.Current.ReadPath(path);
            if (!File.Exists(physical))
                throw new FileNotFoundException("找不到资源文件", path);
            return new UAsset(physical, loadUexp, EngineVersion.VER_UE5_1, map);
        }

        public static void Save(UAsset asset, string path)
        {
            if (asset == null || string.IsNullOrWhiteSpace(path)) return;
            string physical = AssetMask.Resolve(path);
            Directory.CreateDirectory(Path.GetDirectoryName(physical)!);
            asset.Write(physical);
        }

        /// <summary>
        /// 兼容旧版：若磁盘上仍有 PALASET1 加密文件，就地解密为明文（只执行解密，不再加密）。
        /// </summary>
        public static int DecryptLegacyEncryptedAssets()
        {
            int count = 0;
            string assetRoot = Path.Combine(Environment.CurrentDirectory, "Asset");
            if (!Directory.Exists(assetRoot)) return 0;

            foreach (var file in Directory.EnumerateFiles(assetRoot, "*.*", SearchOption.AllDirectories))
            {
                string ext = Path.GetExtension(file);
                if (!ext.Equals(".uasset", StringComparison.OrdinalIgnoreCase)
                    && !ext.Equals(".uexp", StringComparison.OrdinalIgnoreCase))
                    continue;
                try
                {
                    // 已缓存的表只检查旧版文件头，避免每次启动都把完整蓝图读一遍。
                    using (var input = File.OpenRead(file))
                    {
                        var prefix = new byte[LegacyMagic.Length];
                        if (input.Read(prefix) != prefix.Length || !IsLegacyEncrypted(prefix)) continue;
                    }
                    byte[] raw = File.ReadAllBytes(file);
                    File.WriteAllBytes(file, DecryptLegacy(raw));
                    count++;
                }
                catch { /* 单个失败不中断 */ }
            }
            return count;
        }

        private static bool IsLegacyEncrypted(byte[] raw)
        {
            if (raw == null || raw.Length < LegacyMagic.Length) return false;
            for (int i = 0; i < LegacyMagic.Length; i++)
                if (raw[i] != LegacyMagic[i]) return false;
            return true;
        }

        private static byte[] DecryptLegacy(byte[] raw)
        {
            int offset = LegacyMagic.Length;
            if (raw.Length < offset + 16)
                throw new InvalidDataException("损坏的旧版加密资源");
            byte[] iv = new byte[16];
            Buffer.BlockCopy(raw, offset, iv, 0, 16);
            offset += 16;
            byte[] cipher = new byte[raw.Length - offset];
            Buffer.BlockCopy(raw, offset, cipher, 0, cipher.Length);
            using var aes = Aes.Create();
            aes.Key = LegacyAesKey;
            aes.IV = iv;
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;
            using var dec = aes.CreateDecryptor();
            return dec.TransformFinalBlock(cipher, 0, cipher.Length);
        }
    }
}

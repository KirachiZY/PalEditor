using System.Collections.Generic;
using System.IO;
using System.Linq;
using System;
using UAssetAPI.ExportTypes;
using UAssetAPI.UnrealTypes;
using UAssetAPI.Unversioned;
using UAssetAPI;

namespace PalEditor.Util
{
    /// <summary>
    /// Sheets 刷怪蓝图 CDO 上 <c>SpawnGroupList</c> 的读写。
    /// CDO 在 UAssetAPI 中为 RawExport，需按 UE5 unversioned 布局手动解析。
    /// </summary>
    public static class SpawnerSheetsBpIO
    {
        public const string SheetsBpPrefix = "BP_PalSpawner_Sheets_";
        public const string EditorSheetsDir = AssetCatalog.EditorSheetsDirectory;
        public const string OriginSheetsDir = @"Asset\Origin\Spawner\SheetsVariant";
        public const string ContentSheetsPath = AssetCatalog.SheetsDirectory;

        public static string BpAssetPath(string spawnerName)
            => Path.Combine(EditorSheetsDir, SheetsBpPrefix + spawnerName + ".uasset");

        public static bool TryLoadGroups(UAsset asset, out List<SpawnGroupEdit> groups, out string error)
        {
            groups = null;
            error = null;
            try
            {
                var raw = asset.Exports.OfType<RawExport>()
                    .FirstOrDefault(e => e.ObjectName.ToString().StartsWith("Default__", StringComparison.Ordinal));
                if (raw?.Data == null || raw.Data.Length == 0)
                {
                    error = "无 CDO RawExport";
                    return false;
                }

                using var ms = new MemoryStream(raw.Data);
                var br = new AssetBinaryReader(ms, asset);
                var objectHeader = new FUnversionedHeader(br);
                // 只解码 SpawnGroupList。当前版本少数生成器在它之前另存了固定宽度的设置。
                // 前置和后置数据都原样保留。遇到未知布局时拒绝写入，不猜测组数的位置。
                bool found = false;
                foreach (var fragment in objectHeader.Fragments)
                {
                    for (int i = 0; i < fragment.ValueNum; i++)
                    {
                        int index = fragment.FirstNum + i;
                        if (index == 13) { found = true; break; }
                        int width = index switch { 5 => 1, 8 or 9 or 12 => 8, _ => 0 };
                        if (objectHeader.ZeroMaskNum > 0 || width == 0 || ms.Position + width > ms.Length)
                            throw new InvalidDataException($"不支持的生成器前置属性 index={index}");
                        ms.Position += width;
                    }
                    if (found) break;
                }
                if (!found) throw new InvalidDataException("未找到 SpawnGroupList");

                byte[] objectHdrBytes = raw.Data[..(int)ms.Position];
                var parsed = ReadSpawnGroupList(br, asset);
                byte[] trailing = raw.Data[(int)ms.Position..];

                foreach (var g in parsed)
                {
                    g.ObjectHeaderBytes = objectHdrBytes;
                    g.TrailingBytes = trailing;
                }

                groups = parsed;
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static bool TrySaveGroups(UAsset asset, List<SpawnGroupEdit> groups, out string error)
        {
            error = null;
            try
            {
                var raw = asset.Exports.OfType<RawExport>()
                    .FirstOrDefault(e => e.ObjectName.ToString().StartsWith("Default__", StringComparison.Ordinal));
                if (raw == null)
                {
                    error = "无 CDO RawExport";
                    return false;
                }

                byte[] objectHdr = groups.FirstOrDefault()?.ObjectHeaderBytes;
                byte[] trailing = groups.FirstOrDefault()?.TrailingBytes ?? Array.Empty<byte>();
                if (objectHdr == null || objectHdr.Length == 0)
                {
                    // 回退：仅 SpawnGroupList 的常见 4 字节头
                    objectHdr = new byte[] { 0x0D, 0x02, 0x05, 0x03 };
                }

                using var ms = new MemoryStream();
                using (var bw = new AssetBinaryWriter(ms, asset))
                {
                    bw.Write(objectHdr);
                    bw.Write(groups.Count);
                    foreach (var g in groups)
                        WriteGroup(bw, asset, g);
                    if (trailing.Length > 0)
                        bw.Write(trailing);
                }

                raw.Data = ms.ToArray();
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        private static List<SpawnGroupEdit> ReadSpawnGroupList(AssetBinaryReader br, UAsset asset)
        {
            int count = br.ReadInt32();
            if (count <= 0 || count > (br.BaseStream.Length - br.BaseStream.Position) / 2)
                throw new InvalidDataException("生成器分组数量无效。");
            var list = new List<SpawnGroupEdit>(count);
            for (int i = 0; i < count; i++)
                list.Add(ReadGroup(br, asset));
            return list;
        }

        private static SpawnGroupEdit ReadGroup(AssetBinaryReader br, UAsset asset)
        {
            var hdr = new FUnversionedHeader(br);
            var g = new SpawnGroupEdit();
            int zm = 0;
            foreach (var frag in hdr.Fragments)
            {
                for (int i = 0; i < frag.ValueNum; i++)
                {
                    int prop = frag.FirstNum + i;
                    bool isZero = hdr.ZeroMask != null && zm < hdr.ZeroMask.Count && hdr.ZeroMask[zm];
                    zm++;
                    if (isZero) continue;
                    switch (prop)
                    {
                        case 0: g.OriginalRowName = br.ReadFName().ToString(); break;
                        case 1: g.OriginalSpawnerName = br.ReadFName().ToString(); break;
                        case 2: g.Weight = br.ReadInt32(); break;
                        case 3: g.OnlyTime = br.ReadByte(); break;
                        case 4: g.OnlyWeather = br.ReadByte(); break;
                        case 5:
                            int n = br.ReadInt32();
                            for (int p = 0; p < n; p++)
                                g.Pals.Add(ReadTribe(br, asset));
                            break;
                        case 6: g.HasWorldTreeAura = br.ReadBoolean(); break;
                    }
                }
            }
            return g;
        }

        private static SpawnTribeEdit ReadTribe(AssetBinaryReader br, UAsset asset)
        {
            var hdr = new FUnversionedHeader(br);
            var t = new SpawnTribeEdit();
            int zm = 0;
            foreach (var frag in hdr.Fragments)
            {
                for (int i = 0; i < frag.ValueNum; i++)
                {
                    int prop = frag.FirstNum + i;
                    bool isZero = hdr.ZeroMask != null && zm < hdr.ZeroMask.Count && hdr.ZeroMask[zm];
                    zm++;
                    if (isZero) continue;
                    switch (prop)
                    {
                        case 0: t.PalId = ReadRowNameKey(br); break;
                        case 1: t.NpcId = ReadRowNameKey(br); break;
                        case 2: t.Level = br.ReadInt32(); break;
                        case 3: t.LevelMax = br.ReadInt32(); break;
                        case 4: t.Num = br.ReadInt32(); break;
                        case 5: t.NumMax = br.ReadInt32(); break;
                    }
                }
            }
            return t;
        }

        private static string ReadRowNameKey(AssetBinaryReader br)
        {
            var nested = new FUnversionedHeader(br);
            int zm = 0;
            string key = "None";
            foreach (var frag in nested.Fragments)
            {
                for (int i = 0; i < frag.ValueNum; i++)
                {
                    int prop = frag.FirstNum + i;
                    bool isZero = nested.ZeroMask != null && zm < nested.ZeroMask.Count && nested.ZeroMask[zm];
                    zm++;
                    if (isZero) continue;
                    if (prop == 0)
                        key = br.ReadFName().ToString();
                }
            }
            return key;
        }

        private static void WriteGroup(AssetBinaryWriter bw, UAsset asset, SpawnGroupEdit g)
        {
            // 与常见烘焙数据一致：全 7 属性 + zero mask
            bool rowZero = IsNone(g.OriginalRowName);
            bool spawnerZero = IsNone(g.OriginalSpawnerName);
            // 权重为零时 UE 只记录掩码位，不再写四个 Int32 字节。
            bool weightZero = g.Weight == 0;
            bool timeZero = g.OnlyTime == 0;
            bool weatherZero = g.OnlyWeather == 0;
            bool auraZero = !g.HasWorldTreeAura;

            // Fragment: FirstNum=0 ValueNum=7 last, with zeroes
            WriteFragment(bw, firstNum: 0, valueNum: 7, hasZeroes: true, isLast: true);
            WriteZeroMask(bw, 7, rowZero, spawnerZero, weightZero, timeZero, weatherZero, false, auraZero);

            if (!rowZero) bw.Write(FName.FromString(asset, g.OriginalRowName));
            if (!spawnerZero) bw.Write(FName.FromString(asset, g.OriginalSpawnerName));
            if (!weightZero) bw.Write(g.Weight);
            if (!timeZero) bw.Write((byte)g.OnlyTime);
            if (!weatherZero) bw.Write((byte)g.OnlyWeather);

            bw.Write(g.Pals.Count);
            foreach (var p in g.Pals)
                WriteTribe(bw, asset, p);

            if (!auraZero) bw.Write(g.HasWorldTreeAura);
        }

        private static void WriteTribe(AssetBinaryWriter bw, UAsset asset, SpawnTribeEdit t)
        {
            // 个别组的最少数量为零。与游戏一致，用掩码省略零字段，嵌套的帕鲁和 NPC 键各有自己的头。
            bool zeroes = t.Level == 0 || t.LevelMax == 0 || t.Num == 0 || t.NumMax == 0;
            WriteFragment(bw, firstNum: 0, valueNum: 6, hasZeroes: zeroes, isLast: true);
            if (zeroes)
                WriteZeroMask(bw, 6, false, false, t.Level == 0, t.LevelMax == 0, t.Num == 0, t.NumMax == 0);
            WriteRowNameKey(bw, asset, t.PalId, IsNone(t.PalId));
            WriteRowNameKey(bw, asset, t.NpcId, IsNone(t.NpcId));
            if (t.Level != 0) bw.Write(t.Level);
            if (t.LevelMax != 0) bw.Write(t.LevelMax);
            if (t.Num != 0) bw.Write(t.Num);
            if (t.NumMax != 0) bw.Write(t.NumMax);
        }

        private static void WriteRowNameKey(AssetBinaryWriter bw, UAsset asset, string key, bool isZero)
        {
            if (isZero)
            {
                // 嵌套头：单属性 + zero
                WriteFragment(bw, firstNum: 0, valueNum: 1, hasZeroes: true, isLast: true);
                WriteZeroMask(bw, 1, true);
            }
            else
            {
                WriteFragment(bw, firstNum: 0, valueNum: 1, hasZeroes: false, isLast: true);
                bw.Write(FName.FromString(asset, string.IsNullOrEmpty(key) ? "None" : key));
            }
        }

        /// <summary>写入单个 FFragment（与 UE FFragment::Pack 兼容的常用形态）。</summary>
        private static void WriteFragment(AssetBinaryWriter bw, int firstNum, int valueNum, bool hasZeroes, bool isLast)
        {
            // 直接构造 FFragment 并 Pack，避免手写 bit 布局出错
            var frag = new FFragment
            {
                FirstNum = firstNum,
                ValueNum = valueNum,
                bHasAnyZeroes = hasZeroes,
                bIsLast = isLast,
                SkipNum = firstNum // 当作为首个 fragment 时 Skip=First
            };
            // 多 fragment 链时 SkipNum 应为相对跳过；单 fragment 场景 FirstNum 即 SkipNum
            ushort packed = frag.Pack();
            bw.Write(packed);
            if (!isLast)
                throw new InvalidOperationException("WriteFragment 当前仅支持单 fragment 结尾");
        }

        private static void WriteZeroMask(AssetBinaryWriter bw, int bitCount, params bool[] zeroes)
        {
            // UE：按 bit 存，凑满字节；与 FUnversionedHeader.LoadZeroMaskData 对应
            int byteCount = (bitCount + 7) / 8;
            var bytes = new byte[byteCount];
            for (int i = 0; i < bitCount && i < zeroes.Length; i++)
            {
                if (zeroes[i])
                    bytes[i / 8] |= (byte)(1 << (i % 8));
            }
            bw.Write(bytes);
        }

        private static bool IsNone(string s)
            => string.IsNullOrWhiteSpace(s) || s.Equals("None", StringComparison.OrdinalIgnoreCase);

        public static string OnlyTimeToEnumName(int v) => v switch
        {
            1 => "Day",
            2 => "Night",
            _ => "Undefined"
        };

        public static int EnumNameToOnlyTime(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return 0;
            var n = name.Contains("::") ? name.Split(new[] { "::" }, StringSplitOptions.None).Last() : name;
            return n switch
            {
                "Day" => 1,
                "Night" => 2,
                _ => 0
            };
        }
    }

    public class SpawnGroupEdit
    {
        public string OriginalRowName { get; set; } = "None";
        public string OriginalSpawnerName { get; set; } = "None";
        public int Weight { get; set; }
        public int OnlyTime { get; set; }
        public int OnlyWeather { get; set; }
        public bool HasWorldTreeAura { get; set; }
        public List<SpawnTribeEdit> Pals { get; set; } = new List<SpawnTribeEdit>();

        /// <summary>读入时的 CDO object-header 原始字节，写回时原样保留。</summary>
        public byte[] ObjectHeaderBytes { get; set; }
        /// <summary>SpawnGroupList 之后的其它 CDO 属性原始字节。</summary>
        public byte[] TrailingBytes { get; set; }
    }

    public class SpawnTribeEdit
    {
        public string PalId { get; set; } = "None";
        public string NpcId { get; set; } = "None";
        public int Level { get; set; }
        public int LevelMax { get; set; }
        public int Num { get; set; }
        public int NumMax { get; set; }
    }
}

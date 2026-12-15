using System.IO;
using PalEditor.Util;

namespace PalEditor;

/// <summary>
/// Seed/en 只随程序提供三页启动资源。首次使用其他功能时从用户本机主包提取到 Asset/en。
/// 已保存的 Asset/zh 永远优先，只有明确还原或同步版本才会覆盖它。
/// </summary>
internal sealed class AssetStore(string root)
{
    public static AssetStore Current { get; } = new(AppContext.BaseDirectory);

    private readonly string _editor = Path.Combine(root, "Asset", AssetMask.Roots["Editor"]);
    private readonly string _origin = Path.Combine(root, "Asset", AssetMask.Roots["Origin"]);
    private readonly string _seed = Path.Combine(root, "Seed", AssetMask.Roots["Origin"]);

    // 兼容旧目录的配套映射。干净构建与发布从 Seed 读取，不改旧工作区。
    public string Mapping => File.Exists(Path.Combine(root, AssetCatalog.MapFile))
        ? Path.Combine(root, AssetCatalog.MapFile) : Path.Combine(root, "Seed", AssetCatalog.MapFile);

    private string Physical(string logical) => Path.Combine(root, AssetMask.ToPhysicalRelative(logical));
    private string Original(string key)
    {
        string local = Path.Combine(_origin, key);
        return HasPart(local) ? local : Path.Combine(_seed, key);
    }

    public string ReadPath(string logical)
    {
        string path = Physical(logical);
        if (!path.StartsWith(_editor + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            return path;
        // 切勿将残缺编辑的一半与原版的另一半拼接，避免导出错误文件。
        if (!HasPart(path)) path = Original(Path.GetRelativePath(_editor, path));
        if (HasPart(path) && !IsComplete(path))
            throw new InvalidDataException($"资源不成对，请备份并检查同名 .uasset 和 .uexp：{path}");
        return path;
    }

    private static bool HasPart(string path) => File.Exists(Path.ChangeExtension(path, ".uasset"))
                                             || File.Exists(Path.ChangeExtension(path, ".uexp"));
    private static bool IsComplete(string path) => new FileInfo(Path.ChangeExtension(path, ".uasset")) is { Exists: true, Length: > 0 }
                                               && new FileInfo(Path.ChangeExtension(path, ".uexp")) is { Exists: true, Length: > 0 };

    public string OriginPath(string logical) =>
        Path.Combine(_origin, Path.GetRelativePath(_editor, Physical(logical)));

    public bool IsCached(string logical) => File.Exists(ReadPath(logical));

    /// <summary>对生成的本地缓存只补缺，不覆盖工作副本。两部分都读到后才开始写。</summary>
    public void CachePair(string logical, byte[] header, byte[] data)
    {
        if (header.Length == 0 || data.Length == 0) throw new InvalidDataException($"主包条目为空：{logical}");
        if (IsCached(logical)) return;
        WritePair(OriginPath(logical), header, data);
    }

    // 临时文件与目标同卷，读取或写盘失败时不留下空的 uasset。
    internal static void WritePair(string path, byte[] header, byte[] data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        string pending = path + "." + Guid.NewGuid().ToString("N");
        try
        {
            File.WriteAllBytes(pending, header);
            File.WriteAllBytes(pending + ".uexp", data);
            File.Move(pending + ".uexp", Path.ChangeExtension(path, ".uexp"), true);
            File.Move(pending, path, true);
        }
        finally
        {
            File.Delete(pending);
            File.Delete(pending + ".uexp");
        }
    }

    /// <summary>只还原已有的编辑，不为从未使用的模块创建任何副本。</summary>
    public void RestoreEdits(string? subdirectory = null)
    {
        string folder = subdirectory == null ? _editor : Path.Combine(_editor, subdirectory);
        if (!Directory.Exists(folder)) return;
        foreach (var file in Directory.EnumerateFiles(folder, "*.uasset", SearchOption.AllDirectories).ToArray())
            RestorePair(file);
    }

    public void RestorePair(string physical)
    {
        if (!HasPart(physical)) return;
        string origin = Original(Path.GetRelativePath(_editor, physical));
        if (!IsComplete(origin)) throw new FileNotFoundException($"缺少配套原版资源：{origin}");
        WritePair(physical, File.ReadAllBytes(origin), File.ReadAllBytes(Path.ChangeExtension(origin, ".uexp")));
    }
}

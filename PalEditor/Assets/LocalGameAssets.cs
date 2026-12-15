using System.IO;
using PalEditor.Util;

namespace PalEditor;

/// <summary>
/// 冷启动和缓存命中时不识别 Steam 路径，也不读游戏主包。只在缺少所需资源时打开本机主包。
/// 每次初始化完成即关闭主包，不长期锁定 Steam 文件。
/// </summary>
internal sealed class LocalGameAssets(AssetStore store, Func<string> resolvePaks) : IDisposable
{
    private GamePakSync.Source? _source;
    private GamePakSync.Source Source => _source ??= new GamePakSync.Source(resolvePaks());

    public void Ensure(IEnumerable<string> paths)
    {
        foreach (string path in paths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            if (store.IsCached(path)) continue;
            var (header, export) = Source.ReadPair(path);
            store.CachePair(path, header, export);
        }
    }

    /// <summary>只处理刷怪表实际引用的蓝图。部分行只有表数据，主包中没有同名蓝图。</summary>
    public void EnsureSpawnerSheets(IEnumerable<string> names)
    {
        string[] paths = names.Where(n => !string.IsNullOrWhiteSpace(n))
            .Select(SpawnerSheetsBpIO.BpAssetPath).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        if (paths.All(store.IsCached)) return;
        string index = store.OriginPath(AssetCatalog.SpawnerFile) + ".sheets";
        var tableOnly = File.Exists(index)
            ? File.ReadAllLines(index).ToHashSet(StringComparer.OrdinalIgnoreCase)
            : new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        bool changed = false;
        foreach (string path in paths)
        {
            if (store.IsCached(path) || tableOnly.Contains(path)) continue;
            if (!Source.Contains(path))
            {
                changed |= tableOnly.Add(path);
                continue;
            }
            Ensure([path]);
        }
        if (changed)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(index)!);
            File.WriteAllLines(index, tableOnly);
        }
    }

    public void Dispose() => _source?.Dispose();
}

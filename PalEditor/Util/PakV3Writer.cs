using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace PalEditor.Util;

/// <summary>写出本项目使用的未压缩、未加密 Pak v3。SHA-1 是文件格式规定的校验字段。</summary>
internal static class PakV3Writer
{
    private sealed record Entry(string Name, long Offset, long Size, byte[] Hash);

    internal static void Pack(string root, string destination)
    {
        var files = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .Select(path => (Path: path, Name: Path.GetRelativePath(root, path).Replace('\\', '/')))
            .OrderBy(f => f.Name, StringComparer.Ordinal).ToArray();
        if (files.Length == 0) throw new InvalidDataException("没有可以打包的资源。");

        // 挂载点取公共目录，索引只存相对于它的路径。单模块和合并导出共用。
        string prefix = files[0].Name;
        prefix = prefix[..(prefix.LastIndexOf('/') + 1)];
        while (!files[^1].Name.StartsWith(prefix, StringComparison.Ordinal))
            prefix = prefix[..(prefix[..^1].LastIndexOf('/') + 1)];

        string target = Path.GetFullPath(destination);
        string temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var output = new BinaryWriter(new FileStream(temp, FileMode.CreateNew, FileAccess.Write)))
            {
                var entries = new List<Entry>();
                foreach (var file in files)
                {
                    using var input = File.OpenRead(file.Path);
                    if (input.Length == 0) throw new InvalidDataException($"空资源文件：{file.Name}");
                    var entry = new Entry(file.Name[prefix.Length..], output.BaseStream.Position,
                        input.Length, SHA1.HashData(input));
                    input.Position = 0;
                    WriteEntry(output, entry, 0);
                    input.CopyTo(output.BaseStream);
                    entries.Add(entry);
                }

                using var index = new MemoryStream();
                using var writer = new BinaryWriter(index, Encoding.UTF8, leaveOpen: true);
                WriteString(writer, "../../../" + prefix);
                writer.Write(entries.Count);
                foreach (var entry in entries)
                {
                    WriteString(writer, entry.Name);
                    WriteEntry(writer, entry, entry.Offset);
                }
                writer.Flush();
                long offset = output.BaseStream.Position;
                byte[] data = index.ToArray();
                output.Write(data);
                output.Write(0x5A6F12E1u);
                output.Write(3);
                output.Write(offset);
                output.Write(index.Length);
                output.Write(SHA1.HashData(data));
            }
            File.Move(temp, target, overwrite: true);
        }
        finally { File.Delete(temp); }
    }

    // 数据区的偏移为零，索引中记录对应文件头的绝对偏移。
    private static void WriteEntry(BinaryWriter writer, Entry entry, long offset)
    {
        writer.Write(offset);
        writer.Write(entry.Size);
        writer.Write(entry.Size);
        writer.Write(0); // 无压缩
        writer.Write(entry.Hash);
        writer.Write((byte)0); // 无加密
        writer.Write(0); // 无压缩块
    }

    private static void WriteString(BinaryWriter writer, string text)
    {
        // FString 长度含末尾零。负值表示 UTF-16 码元数。
        bool ascii = text.All(char.IsAscii);
        writer.Write(ascii ? text.Length + 1 : -(text.Length + 1));
        writer.Write((ascii ? Encoding.ASCII : Encoding.Unicode).GetBytes(text + "\0"));
    }
}

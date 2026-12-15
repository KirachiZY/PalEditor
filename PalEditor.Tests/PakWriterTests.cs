using System.IO;
using CUE4Parse.UE4.Pak;
using CUE4Parse.UE4.Versions;
using PalEditor.Util;
using Xunit;

namespace PalEditor.Tests;

public class PakWriterTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RoundTripPakWithoutExternalTools(bool merged)
    {
        string work = Directory.CreateTempSubdirectory("PalEditor-测试-").FullName;
        try
        {
            string root = Directory.CreateDirectory(Path.Combine(work, "内容")).FullName;
            string target = Path.Combine(work, "test_P.pak");
            Assert.Throws<InvalidDataException>(() => PakV3Writer.Pack(root, target));
            var files = new Dictionary<string, byte[]>();
            void Add(string name)
            {
                string path = Path.Combine(root, name);
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                files[name] = System.Text.Encoding.UTF8.GetBytes(name);
                File.WriteAllBytes(path, files[name]);
            }
            Add("Pal/Content/Pal/DataTable/Waza/A.uasset");
            Add("Pal/Content/Pal/DataTable/Waza/A.uexp");
            if (merged)
            {
                Add("Pal/Content/L10N/zh-Hans/测试.uasset");
                Add("Pal/Content/L10N/zh-Hans/测试.uexp");
            }
            PakV3Writer.Pack(root, target);
            using var pak = new PakFileReader(target, new VersionContainer(EGame.GAME_UE5_1));
            pak.Mount(StringComparer.OrdinalIgnoreCase);
            Assert.Equal(files.Count, pak.Files.Count);
            foreach (var file in files)
                Assert.Equal(file.Value, pak.Files[file.Key].Read());
        }
        finally { Directory.Delete(work, true); }
    }
}

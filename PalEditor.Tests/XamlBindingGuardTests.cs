using System.IO;
using System.Text.RegularExpressions;
using Xunit;

namespace PalEditor.Tests;

/// <summary>
/// 静态检查 XAML：WPF 的 Run.Text 默认 TwoWay，绑到只读属性会在选中时抛 InvalidOperationException。
/// </summary>
public class XamlBindingGuardTests
{
    private static readonly string[] ReadonlyPropertyHints =
    {
        "DisplayText",
        "DisplaySkillLabel",
        "SubDisplayText",
        "VariantBadge",
        "HasActiveSkill",
        "HasVariantBadge",
        "HasMainValues",
        "HasCoolTimes",
        "HasEffectTimes",
        "Passives.Count",
        "SelectedEditDisplayText",
    };

    // 从测试源码定位视图，兼容 Visual Studio 和自定义的 --artifacts-path。
    private static string FindMainWindowXaml(
        [System.Runtime.CompilerServices.CallerFilePath] string testSource = "")
    {
        string project = Path.GetDirectoryName(testSource)!;
        return Path.GetFullPath(Path.Combine(project, "..", "PalEditor", "MainWindow.xaml"));
    }

    [Fact]
    public void Run_Text_Bindings_To_Readonly_Must_Be_OneWay()
    {
        string main = FindMainWindowXaml();
        string root = Path.GetDirectoryName(main)!;
        var views = new[] { "Features", "Workspace", "Themes" }
            .SelectMany(folder => Directory.GetFiles(Path.Combine(root, folder), "*.xaml", SearchOption.AllDirectories))
            .Prepend(main);
        string xaml = string.Join("\n", views.Select(File.ReadAllText));
        // <Run Text="{Binding Something.DisplayText ...}"/> 或带属性顺序变化
        var runBindings = Regex.Matches(
            xaml,
            @"<Run\b[^>]*\bText\s*=\s*""\{Binding\s+([^""]+)\}""",
            RegexOptions.IgnoreCase);

        var offenders = new List<string>();
        foreach (Match m in runBindings)
        {
            string binding = m.Groups[1].Value;
            bool hitsReadonly = ReadonlyPropertyHints.Any(h =>
                binding.Contains(h, StringComparison.OrdinalIgnoreCase));
            if (!hitsReadonly) continue;

            bool hasOneWay = binding.Contains("Mode=OneWay", StringComparison.OrdinalIgnoreCase)
                             || binding.Contains("Mode=OneTime", StringComparison.OrdinalIgnoreCase);
            if (!hasOneWay)
                offenders.Add(binding.Trim());
        }

        Assert.True(offenders.Count == 0,
            "以下 Run.Text 绑定指向只读属性但未声明 Mode=OneWay（WPF 默认 TwoWay 会在运行时崩）：\n"
            + string.Join("\n", offenders.Distinct()));
    }

    [Fact]
    public void TopLevelTabsPreserveOrderAndEachHasItsOwnView()
    {
        string main = FindMainWindowXaml();
        string[] expected = ["Passive", "Partner", "Waza", "Monster", "Npc", "Breeding", "Spawner",
            "BaseCamp", "Shop", "Items", "Progress", "Arena", "Settings", "Help"];
        var tabs = Regex.Matches(File.ReadAllText(main), @"<app:(\w+)Tab\s*/>")
            .Select(m => m.Groups[1].Value).ToArray();
        Assert.Equal(expected, tabs);
        foreach (string tab in tabs)
        {
            Type type = typeof(MainWindow).Assembly.GetType($"PalEditor.{tab}Tab", throwOnError: true)!;
            Assert.True(typeof(EditorTab).IsAssignableFrom(type));
        }
    }

    [Fact]
    public void PartnerPalEntry_DisplayText_Is_Readonly()
    {
        var prop = typeof(PartnerPalEntry).GetProperty(nameof(PartnerPalEntry.DisplayText));
        Assert.NotNull(prop);
        Assert.True(prop!.CanRead);
        Assert.False(prop.CanWrite);
    }

    [Fact]
    public void PartnerActiveSkillData_DisplaySkillLabel_Is_Readonly()
    {
        var prop = typeof(PartnerActiveSkillData).GetProperty(nameof(PartnerActiveSkillData.DisplaySkillLabel));
        Assert.NotNull(prop);
        Assert.True(prop!.CanRead);
        Assert.False(prop.CanWrite);
    }
}

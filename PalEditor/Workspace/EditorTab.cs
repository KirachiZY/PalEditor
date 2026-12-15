using System.Windows.Controls;
using System.Windows;

namespace PalEditor;

/// <summary>
/// 页签在接入窗口的逻辑树之前就需要解析 StaticResource。所有页面和主窗口在同一个
/// UI 线程上共用一份字典，弹窗仍保留各自的资源作用域。
/// </summary>
public class EditorTab : TabItem
{
    internal static ResourceDictionary Theme { get; } = new()
    {
        Source = new Uri("/PalEditor;component/Themes/EditorResources.xaml", UriKind.Relative)
    };

    public EditorTab()
    {
        Resources.MergedDictionaries.Add(Theme);

        // 派生的 TabItem 不会自动匹配原来以 TabItem 为键的隐式样式。
        SetResourceReference(StyleProperty, typeof(TabItem));
    }
}

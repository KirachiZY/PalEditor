using System.Windows.Controls;
using System.Windows;

namespace PalEditor;

public partial class ProgressTab : EditorTab
{
    public ProgressTab() => InitializeComponent();

    /// <summary>
    /// 亲密度“需要的亲密值”文本框失去焦点时，校验是否小于上一项；若是，自动改为上一项 + 1。
    /// </summary>
    private void FriendshipRequiredPoint_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox tb && tb.DataContext is FriendshipItem item &&
            DataContext is MainViewModel vm)
        {
            vm.CorrectFriendshipRequiredPoint(item);
        }
    }
}

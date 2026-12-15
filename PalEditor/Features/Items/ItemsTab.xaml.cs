using System.Windows;

namespace PalEditor;

public partial class ItemsTab : EditorTab
{
    public ItemsTab() => InitializeComponent();

    /// <summary>物品检索框失焦：按当前关键字重新筛选（改名过程中不筛，避免丢选中）。</summary>
    private void EquipmentSearch_LostFocus(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.ApplyEquipmentSearchFilter();
    }
}

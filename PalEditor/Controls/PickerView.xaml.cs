using System.Windows.Controls;

namespace PalEditor;

/// <summary>所有选择器共用一个可搜索、虚拟化的弹出列表。选中值的绑定仍由外层控件持有。</summary>
internal partial class PickerView : UserControl
{
    internal PickerView(bool compact)
    {
        InitializeComponent();
        if (!compact) return;
        DropDownToggle.MinHeight = 30;
        DropDownToggle.Height = double.NaN;
        ItemListBox.DisplayMemberPath = "NameText";
        ItemListBox.SelectedValuePath = "RowName";
    }
}

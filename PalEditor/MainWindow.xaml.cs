using System.Text.RegularExpressions;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows;
using System;

namespace PalEditor
{
    public partial class MainWindow : Window
    {
        // 数量类输入框仅允许：数字、小数点、负号（中间态也允许，如 "-"、"1."）
        private static readonly Regex _numericPattern = new Regex(@"^-?\d*\.?\d*$");

        public MainWindow()
        {
            Resources.MergedDictionaries.Add(EditorTab.Theme);
            InitializeComponent();
            var viewModel = new MainViewModel();
            DataContext = viewModel;

            // 在窗口级别拦截所有 TextBox 的输入/粘贴，限制数量栏只能输入数字
            this.AddHandler(TextBox.PreviewTextInputEvent, new TextCompositionEventHandler(TextBox_PreviewTextInput), true);
            this.AddHandler(TextBox.PreviewKeyDownEvent, new KeyEventHandler(TextBox_PreviewKeyDown), true);
            DataObject.AddPastingHandler(this, TextBox_Pasting);

            viewModel.OnTabChanged(0);
        }

        private void TextBox_PreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (e.OriginalSource is TextBox tb && IsNumericRestricted(tb))
            {
                var proposed = tb.Text.Insert(tb.CaretIndex, e.Text);
                if (!_numericPattern.IsMatch(proposed))
                    e.Handled = true;
            }
        }

        private void TextBox_PreviewKeyDown(object sender, KeyEventArgs e)
        {
            // PreviewTextInput 拦不到空格；数值框禁止空格
            if (e.Key == Key.Space
                && e.OriginalSource is TextBox tb
                && IsNumericRestricted(tb))
            {
                e.Handled = true;
            }
        }

        private void TextBox_Pasting(object sender, DataObjectPastingEventArgs e)
        {
            var tb = (e.Source as TextBox)
                ?? (Keyboard.FocusedElement as TextBox);
            if (tb == null || !IsNumericRestricted(tb) || !e.DataObject.GetDataPresent(DataFormats.Text))
                return;

            var paste = (string)e.DataObject.GetData(DataFormats.Text);
            var proposed = tb.Text.Substring(0, tb.SelectionStart)
                + paste
                + tb.Text.Substring(tb.SelectionStart + tb.SelectionLength);
            if (!_numericPattern.IsMatch(proposed))
                e.CancelCommand();
        }

        /// <summary>
        /// 默认对可编辑 TextBox 做数量限制（仅 -?.数字）。
        /// 危险点：漏标会拦中文/字母。排除：Tag=FreeText、多行、只读、ComboBox 编辑框。
        /// </summary>
        private static bool IsNumericRestricted(TextBox tb)
        {
            if (tb == null) return false;
            // 只读无需拦截（也避免误伤展示用 ID/名称框）
            if (tb.IsReadOnly) return false;
            // 多行描述类一律自由文本
            if (tb.AcceptsReturn) return false;
            // 显式自由文本（名称、搜索、路径、ID 字符串等）
            if (tb.Tag is string tag && tag == "FreeText")
                return false;
            // ComboBox 可编辑框（IsEditable）：允许模糊输入
            if (string.Equals(tb.Name, "PART_EditableTextBox", StringComparison.Ordinal))
                return false;
            return true;
        }

        private void TabControl_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
            // 子列表也会冒泡 SelectionChanged。只在顶层页面真正切换时触发提取。
            if (sender is not TabControl tabs || e.OriginalSource != tabs || DataContext is not MainViewModel vm)
                return;
            if (!vm.TrySelectTab(tabs.SelectedIndex))
                tabs.SelectedIndex = 12; // 缺少主包时转到路径设置，修复后可重新进入。

        }

        // 标题栏拖拽移动窗口
        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                this.DragMove();
            }
        }

        // 最小化按钮
        private void BtnMinimize_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = WindowState.Minimized;
        }

        // 最大化/还原按钮
        private void BtnMaximize_Click(object sender, RoutedEventArgs e)
        {
            this.WindowState = this.WindowState == WindowState.Maximized
                ? WindowState.Normal : WindowState.Maximized;
        }

        // 关闭按钮
        private void BtnClose_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}

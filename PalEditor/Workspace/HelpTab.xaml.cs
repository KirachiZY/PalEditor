using System.ComponentModel;
using System.Windows.Threading;
using System.Windows;

namespace PalEditor;

public partial class HelpTab : EditorTab
{
    public HelpTab()
    {
        InitializeComponent();
        DataContextChanged += OnContextChanged;
    }

    private void OnContextChanged(object sender, DependencyPropertyChangedEventArgs args)
    {
        if (args.OldValue is MainViewModel previous)
            previous.PropertyChanged -= ViewModel_PropertyChanged;
        if (args.NewValue is MainViewModel current)
            current.PropertyChanged += ViewModel_PropertyChanged;
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MainViewModel.SelectedHelpModule)
            && e.PropertyName != nameof(MainViewModel.HasExpandedHelpModule))
            return;

        if (sender is not MainViewModel vm || !vm.HasExpandedHelpModule)
            return;

        // 等布局 / 展开动画后再滚到说明区
        Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(ScrollHelpDetailIntoView));
        Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(ScrollHelpDetailIntoView));
    }

    private void ScrollHelpDetailIntoView()
    {
        if (HelpDetailPanel == null || HelpGuideScrollViewer == null)
            return;
        if (HelpDetailPanel.Visibility != Visibility.Visible)
            return;

        HelpDetailPanel.UpdateLayout();
        HelpGuideScrollViewer.UpdateLayout();
        HelpDetailPanel.BringIntoView();

        // BringIntoView 有时偏上一点；再保证说明面板顶部进入可视区
        try
        {
            var transform = HelpDetailPanel.TransformToAncestor(HelpGuideScrollViewer);
            var point = transform.Transform(new Point(0, 0));
            double target = HelpGuideScrollViewer.VerticalOffset + point.Y - 8;
            if (target < 0) target = 0;
            HelpGuideScrollViewer.ScrollToVerticalOffset(target);
        }
        catch
        {
            // 祖先尚未就绪时忽略，Loaded 二次回调会再试
        }
    }
}

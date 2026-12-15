using System;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace PalEditor
{
    /// <summary>
    /// 协调所有下拉选择控件：
    /// 1) 同一时刻仅允许一个展开（Opened 广播）；
    /// 2) 点击外部或窗口失活时自动收起。
    /// </summary>
    public static class DropdownCoordinator
    {
        public static event EventHandler<object>? Opened;

        public static void RaiseOpened(object sender)
        {
            Opened?.Invoke(null, sender);
        }

        /// <summary>
        /// 挂接互斥收起 + 外部点击/失活收起。在控件 Unloaded 时调用返回的 Action 解除挂接。
        /// </summary>
        public static Action AttachAutoDismiss(
            FrameworkElement host,
            Popup popup,
            Func<bool> getIsOpen,
            Action close)
        {
            if (host == null) throw new ArgumentNullException(nameof(host));
            if (popup == null) throw new ArgumentNullException(nameof(popup));
            if (getIsOpen == null) throw new ArgumentNullException(nameof(getIsOpen));
            if (close == null) throw new ArgumentNullException(nameof(close));

            void OnOtherOpened(object? sender, object who)
            {
                if (!ReferenceEquals(who, host) && getIsOpen())
                    close();
            }

            Opened += OnOtherOpened;

            Window? window = null;

            void HookWindow()
            {
                UnhookWindow();
                window = Window.GetWindow(host);
                if (window == null) return;
                window.PreviewMouseDown += OnPreviewMouseDown;
                window.Deactivated += OnDeactivated;
            }

            void UnhookWindow()
            {
                if (window == null) return;
                window.PreviewMouseDown -= OnPreviewMouseDown;
                window.Deactivated -= OnDeactivated;
                window = null;
            }

            void OnPreviewMouseDown(object sender, MouseButtonEventArgs e)
            {
                if (!getIsOpen()) return;
                if (e.OriginalSource is not DependencyObject src) return;
                // 点在本控件（含开关按钮）上：交给 Toggle 自己切换，不要抢先关掉再被点开。
                if (IsInside(host, src)) return;
                // Popup 内容不在 host 视觉树内，需单独判断。
                if (popup.Child is DependencyObject child && IsInside(child, src)) return;
                close();
            }

            void OnDeactivated(object? sender, EventArgs e)
            {
                if (getIsOpen())
                    close();
            }

            void OnLoaded(object sender, RoutedEventArgs e) => HookWindow();
            void OnUnloaded(object sender, RoutedEventArgs e) => UnhookWindow();

            host.Loaded += OnLoaded;
            host.Unloaded += OnUnloaded;
            if (host.IsLoaded)
                HookWindow();

            return () =>
            {
                Opened -= OnOtherOpened;
                host.Loaded -= OnLoaded;
                host.Unloaded -= OnUnloaded;
                UnhookWindow();
            };
        }

        private static bool IsInside(DependencyObject root, DependencyObject? node)
        {
            while (node != null)
            {
                if (ReferenceEquals(node, root))
                    return true;
                if (node is Visual || node is Visual3D)
                    node = VisualTreeHelper.GetParent(node);
                else
                    node = LogicalTreeHelper.GetParent(node);
            }
            return false;
        }
    }
}

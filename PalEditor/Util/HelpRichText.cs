using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;

namespace PalEditor.Util
{
    /// <summary>把 HelpParagraph 列表渲染成单个 TextBlock 的富文本 Inlines。</summary>
    public static class HelpRichText
    {
        public static readonly DependencyProperty ParagraphsProperty =
            DependencyProperty.RegisterAttached(
                "Paragraphs",
                typeof(System.Collections.IEnumerable),
                typeof(HelpRichText),
                new PropertyMetadata(null, OnParagraphsChanged));

        public static void SetParagraphs(DependencyObject d, System.Collections.IEnumerable value)
            => d.SetValue(ParagraphsProperty, value);

        public static System.Collections.IEnumerable GetParagraphs(DependencyObject d)
            => (System.Collections.IEnumerable)d.GetValue(ParagraphsProperty);

        private static readonly Brush BodyBrush = Brush("#EEF2F7");
        private static readonly Brush TipBrush = Brush("#00D4AA");
        private static readonly Brush WarnBrush = Brush("#FF6B6B");
        private static readonly Brush PathBrush = Brush("#FECA57");
        private static readonly Brush StrongBrush = Brush("#B388FF");

        private static Brush Brush(string hex)
            => (Brush)new BrushConverter().ConvertFromString(hex);

        private static void OnParagraphsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is not TextBlock tb) return;
            tb.Inlines.Clear();
            if (e.NewValue is not System.Collections.IEnumerable paragraphs) return;

            bool first = true;
            foreach (var item in paragraphs)
            {
                if (item is not HelpParagraph para) continue;

                bool isBlank = para.Runs.Count == 0
                    || (para.Runs.Count == 1 && string.IsNullOrEmpty(para.Runs[0].Text));
                bool isStrongOnly = para.Runs.Count == 1 && para.Runs[0].Kind == HelpLineKind.Strong;

                if (!first)
                {
                    tb.Inlines.Add(new LineBreak());
                    // 小节标题 / 空段：多空一行，层次更清楚
                    if (isBlank || isStrongOnly)
                        tb.Inlines.Add(new LineBreak());
                }
                first = false;

                if (isBlank) continue;

                // 每行开头加「·」，提高可读性（小节标题同样带点）
                tb.Inlines.Add(new Run("· ")
                {
                    Foreground = isStrongOnly ? StrongBrush : BodyBrush,
                    FontWeight = isStrongOnly ? FontWeights.Bold : FontWeights.Normal
                });

                foreach (var runData in para.Runs)
                {
                    if (string.IsNullOrEmpty(runData.Text) && runData.Kind == HelpLineKind.Body)
                        continue;
                    tb.Inlines.Add(CreateRun(runData));
                }
            }
        }

        private static Run CreateRun(HelpRun data)
        {
            var run = new Run(data.Text ?? string.Empty);
            switch (data.Kind)
            {
                case HelpLineKind.Tip:
                    run.Foreground = TipBrush;
                    break;
                case HelpLineKind.Warn:
                    run.Foreground = WarnBrush;
                    run.FontWeight = FontWeights.SemiBold;
                    break;
                case HelpLineKind.Path:
                    run.Foreground = PathBrush;
                    run.FontFamily = new FontFamily("Consolas, Cascadia Mono, Microsoft YaHei UI");
                    break;
                case HelpLineKind.Strong:
                    run.Foreground = StrongBrush;
                    run.FontWeight = FontWeights.Bold;
                    run.FontSize = 15;
                    break;
                default:
                    run.Foreground = BodyBrush;
                    break;
            }
            return run;
        }
    }
}

using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Media;

namespace PalEditor
{
    public enum HelpLineKind
    {
        Body,
        Tip,
        Warn,
        Path,
        Strong
    }

    /// <summary>富文本中的一段着色文字。</summary>
    public class HelpRun
    {
        public HelpLineKind Kind { get; set; } = HelpLineKind.Body;
        public string Text { get; set; } = string.Empty;

        public static HelpRun Body(string text) => new HelpRun { Kind = HelpLineKind.Body, Text = text };
        public static HelpRun Tip(string text) => new HelpRun { Kind = HelpLineKind.Tip, Text = text };
        public static HelpRun Warn(string text) => new HelpRun { Kind = HelpLineKind.Warn, Text = text };
        public static HelpRun Path(string text) => new HelpRun { Kind = HelpLineKind.Path, Text = text };
        public static HelpRun Strong(string text) => new HelpRun { Kind = HelpLineKind.Strong, Text = text };
    }

    /// <summary>一段说明（可由多种着色 Run 组成）。</summary>
    public class HelpParagraph
    {
        public ObservableCollection<HelpRun> Runs { get; } = new ObservableCollection<HelpRun>();

        public static HelpParagraph Of(params HelpRun[] runs)
        {
            var p = new HelpParagraph();
            foreach (var r in runs)
                p.Runs.Add(r);
            return p;
        }

        public static HelpParagraph Body(string text) => Of(HelpRun.Body(text));
        public static HelpParagraph Tip(string text) => Of(HelpRun.Tip(text));
        public static HelpParagraph Warn(string text) => Of(HelpRun.Warn(text));
        public static HelpParagraph Path(string text) => Of(HelpRun.Path(text));
        public static HelpParagraph Strong(string text) => Of(HelpRun.Strong(text));
        public static HelpParagraph Blank() => Of(HelpRun.Body(""));
    }

    /// <summary>使用说明页的可折叠模块卡片。</summary>
    public class HelpModuleItem : INotifyPropertyChanged
    {
        public string Id { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        /// <summary>卡片折叠态一句话说明。</summary>
        public string Tagline { get; set; } = string.Empty;
        public string ImagePath { get; set; } = "/photo/疑惑.png";
        public string AccentHex { get; set; } = "#00D4AA";
        public ObservableCollection<HelpParagraph> Paragraphs { get; set; } = new ObservableCollection<HelpParagraph>();

        public Brush AccentBrush
        {
            get
            {
                try { return (Brush)new BrushConverter().ConvertFromString(AccentHex); }
                catch { return Brushes.Teal; }
            }
        }

        private bool _isExpanded;
        public bool IsExpanded
        {
            get => _isExpanded;
            set
            {
                if (_isExpanded == value) return;
                _isExpanded = value;
                OnPropertyChanged();
                OnPropertyChanged(nameof(ExpandHint));
            }
        }

        public string ExpandHint => IsExpanded ? "收起 ▲" : "展开 ▼";

        public event PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged([CallerMemberName] string name = null)
            => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

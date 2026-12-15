using System.Collections;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;

namespace PalEditor;

/// <summary>
/// 公共选择器管理弹窗、搜索、当前项定位和数据源的生命周期。
/// 子类只处理显示文本和存档 ID 的对应关系。关闭时不复制整张数据表。
/// </summary>
public abstract class SearchPicker<T> : UserControl, INotifyPropertyChanged where T : class
{
    private readonly PickerView _view;
    private readonly DependencyProperty _selection;
    private Action? _detach;
    private string _search = "";
    private bool _open;
    private bool _selecting;

    protected SearchPicker(DependencyProperty selection, bool compact = false)
    {
        _selection = selection;
        Content = _view = new PickerView(compact) { DataContext = this };
        // Popup 的内容属于另一棵可视树，显式共享绑定源，便于切页后定位当前项。
        ((FrameworkElement)_view.DropPopup.Child).DataContext = this;
        _view.DropDownToggle.Click += (_, _) => IsPopupOpen = !IsPopupOpen;
        _view.ItemListBox.SelectionChanged += OnSelectionChanged;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    public static readonly DependencyProperty ItemsSourceProperty = DependencyProperty.Register(
        nameof(ItemsSource), typeof(IEnumerable), typeof(SearchPicker<T>),
        new PropertyMetadata(null, (d, e) => ((SearchPicker<T>)d).SourceChanged(e)));

    public IEnumerable? ItemsSource
    {
        get => (IEnumerable?)GetValue(ItemsSourceProperty);
        set => SetValue(ItemsSourceProperty, value);
    }

    protected static DependencyProperty RegisterId<TOwner>(string name) where TOwner : SearchPicker<T> =>
        DependencyProperty.Register(name, typeof(string), typeof(TOwner),
            new FrameworkPropertyMetadata("None", FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                (d, _) => ((TOwner)d).Notify(nameof(SelectedDisplayName))));

    protected IEnumerable<T> Options => ItemsSource?.Cast<T>() ?? Enumerable.Empty<T>();
    protected virtual string SelectedKey => (string?)GetValue(_selection) ?? "None";
    protected abstract string Key(T item);
    protected abstract string? Label(T item);
    protected virtual T? ClearOption => null;

    public virtual string SelectedDisplayName
    {
        get
        {
            string id = SelectedKey;
            if (string.IsNullOrEmpty(id) || id == "None") return "无";
            var match = Options.FirstOrDefault(item => Key(item) == id);
            return match == null ? id : Label(match) ?? id;
        }
    }

    protected static bool Contains(string? text, string search) =>
        text?.Contains(search, StringComparison.OrdinalIgnoreCase) == true;

    protected virtual bool Matches(T item, string query) =>
        Contains(Label(item), query) || Contains(Key(item), query);

    public string SearchText
    {
        get => _search;
        set
        {
            if (_search == value) return;
            _search = value ?? "";
            Notify();
            RefreshList();
        }
    }

    public bool IsPopupOpen
    {
        get => _open;
        set
        {
            if (_open == value) return;
            _open = value;
            if (value)
            {
                DropdownCoordinator.RaiseOpened(this);
                _search = "";
                Notify(nameof(SearchText));
                RefreshList();
            }
            Notify();
            if (!value) FilteredItems = [];
        }
    }

    private IReadOnlyList<T> _filtered = [];
    public IReadOnlyList<T> FilteredItems
    {
        get => _filtered;
        private set { _filtered = value; Notify(); }
    }

    private void OnLoaded(object sender, RoutedEventArgs args)
    {
        if (_detach != null) return;
        _detach = DropdownCoordinator.AttachAutoDismiss(this, _view.DropPopup,
            () => IsPopupOpen, () => IsPopupOpen = false);
        Subscribe(ItemsSource);
        RefreshDisplay();
    }

    private void OnUnloaded(object sender, RoutedEventArgs args)
    {
        IsPopupOpen = false;
        Unsubscribe(ItemsSource);
        _detach?.Invoke();
        _detach = null;
    }

    private void SourceChanged(DependencyPropertyChangedEventArgs change)
    {
        if (_detach != null)
        {
            Unsubscribe(change.OldValue);
            Subscribe(change.NewValue);
        }
        RefreshDisplay();
    }

    private void Subscribe(object? items)
    {
        if (items is INotifyCollectionChanged source) source.CollectionChanged += OnSourceChanged;
    }

    private void Unsubscribe(object? items)
    {
        if (items is INotifyCollectionChanged source) source.CollectionChanged -= OnSourceChanged;
    }

    private void OnSourceChanged(object? sender, NotifyCollectionChangedEventArgs args) => RefreshDisplay();

    protected void RefreshDisplay()
    {
        Notify(nameof(SelectedDisplayName));
        RefreshList();
    }

    private void RefreshList()
    {
        if (!_open) return;
        _selecting = true;
        try
        {
            var list = string.IsNullOrWhiteSpace(_search)
                ? Options.ToList()
                : Options.Where(item => Matches(item, _search)).ToList();
            if (ClearOption is { } clear) list.Insert(0, clear);
            FilteredItems = list;
            string id = SelectedKey;
            var current = list.FirstOrDefault(item => Key(item) == id);
            // 定位当前值不代表用户重新选择，不能关闭弹窗或写回枚举。
            _view.ItemListBox.SelectedItem = current;
            if (current != null) _view.ItemListBox.ScrollIntoView(current);
        }
        finally { _selecting = false; }
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs args)
    {
        if (_selecting || !_open || _view.ItemListBox.SelectedItem is not T option) return;
        SetCurrentValue(_selection, Key(option));
        IsPopupOpen = false;
    }

    public event PropertyChangedEventHandler? PropertyChanged;
    protected void Notify([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

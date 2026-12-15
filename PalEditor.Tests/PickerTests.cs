using System.Collections.ObjectModel;
using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Data;
using Xunit;

namespace PalEditor.Tests;

/// <summary>WPF 控件在独立 STA 线程内运行。测试不需要连接游戏，也不显示主窗口。</summary>
public sealed class PickerTests
{
    private static void OnSta(Action action)
    {
        ExceptionDispatchInfo? error = null;
        var worker = new Thread(() =>
        {
            try { action(); }
            catch (Exception ex) { error = ExceptionDispatchInfo.Capture(ex); }
        });
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
        Assert.True(worker.Join(TimeSpan.FromSeconds(20)));
        error?.Throw();
    }

    [Fact]
    public void IdAndLocalizedSearchWorkInAllFiveStandardPickers() => OnSta(() =>
    {
        static void Check<T>(SearchPicker<T> picker, T option) where T : class
        {
            picker.ItemsSource = new[] { option };
            Assert.Empty(picker.FilteredItems);
            picker.IsPopupOpen = true;
            foreach (string term in new[] { "木材", "wood" })
            {
                picker.SearchText = term;
                Assert.Same(option, Assert.Single(picker.FilteredItems));
            }
            picker.SearchText = "no-match";
            Assert.Empty(picker.FilteredItems);
            picker.IsPopupOpen = false;
        }
        Check(new ItemPicker(), new ItemOption { ItemId = "Wood", DisplayName = "木材" });
        Check(new PalPicker(), new PalOption { PalId = "Wood", DisplayName = "木材" });
        Check(new NpcPicker(), new NpcOption { NpcId = "Wood", DisplayName = "木材" });
        Check(new BuildingPicker(), new BuildingOption { MapObjectId = "Wood", DisplayName = "木材" });
        Check(new TechPicker(), new TechOption { TechId = "Wood", DisplayName = "木材" });
    });

    [Fact]
    public void WazaSelectionPreservesBindingAndUsesWazaType() => OnSta(() =>
    {
        var source = new ItemOption { ItemId = "EPalWazaID::Water" };
        var fire = new WazaItem { WazaType = "Fire", RowName = "NewRow_2", NameText = "火" };
        var picker = new WazaPicker
        {
            ItemsSource = new[] { new WazaItem { WazaType = "Water", NameText = "水", RowName = "A" }, fire }
        };
        picker.SetBinding(WazaPicker.SelectedWazaIdProperty, new Binding(nameof(ItemOption.ItemId)) { Source = source });
        picker.IsPopupOpen = true;
        Assert.True(picker.IsPopupOpen);
        Assert.Equal("水", picker.SelectedDisplayName);
        Assert.Equal("EPalWazaID::Water", source.ItemId);
        picker.SearchText = "NewRow_2";
        Assert.Same(fire, Assert.Single(picker.FilteredItems));
        var view = Assert.IsType<PickerView>(picker.Content);
        view.Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ContextIdle);
        Assert.Same(fire, Assert.Single(view.ItemListBox.Items.Cast<WazaItem>()));
        view.ItemListBox.SelectedItem = fire;
        Assert.False(picker.IsPopupOpen);
        Assert.True(BindingOperations.IsDataBound(picker, WazaPicker.SelectedWazaIdProperty));
        Assert.Equal("Fire", source.ItemId);
        Assert.Equal("火", picker.SelectedDisplayName);
    });

    [Fact]
    public void PassivePickerRetainsClearOptionAndResubscribesAfterReload() => OnSta(() =>
    {
        var list = new ObservableCollection<PassiveItem>();
        var picker = new PassivePicker { ItemsSource = list, SelectedPassiveId = "Test" };
        for (int i = 0; i < 2; i++)
        {
            picker.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
            picker.IsPopupOpen = true;
            Assert.Single(picker.FilteredItems);
            list.Add(new PassiveItem { RowName = "Test", NameText = "测试" });
            Assert.Equal(2, picker.FilteredItems.Count);
            picker.SearchText = "missing";
            Assert.Equal("None", Assert.Single(picker.FilteredItems).RowName);
            picker.RaiseEvent(new RoutedEventArgs(FrameworkElement.UnloadedEvent));
            Assert.False(picker.IsPopupOpen);
            list.Clear();
        }
    });
}

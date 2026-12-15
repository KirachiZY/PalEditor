using System.Windows;

namespace PalEditor;

// 保留各页面的依赖属性名。ID、显示名和搜索别名可独立扩展。
public sealed class ItemPicker : SearchPicker<ItemOption>
{
    public static readonly DependencyProperty SelectedItemIdProperty = RegisterId<ItemPicker>(nameof(SelectedItemId));

    public ItemPicker() : base(SelectedItemIdProperty) { }

    public string SelectedItemId
    {
        get => (string)GetValue(SelectedItemIdProperty);
        set => SetValue(SelectedItemIdProperty, value);
    }

    protected override string Key(ItemOption option) => option.ItemId;
    protected override string? Label(ItemOption option) => option.DisplayName;
    public override string SelectedDisplayName => ItemInfo.GetDisplayName(SelectedItemId);
}

public sealed class NpcPicker : SearchPicker<NpcOption>
{
    public static readonly DependencyProperty SelectedNpcIdProperty = RegisterId<NpcPicker>(nameof(SelectedNpcId));

    public NpcPicker() : base(SelectedNpcIdProperty) { }

    public string SelectedNpcId
    {
        get => (string)GetValue(SelectedNpcIdProperty);
        set => SetValue(SelectedNpcIdProperty, value);
    }

    protected override string Key(NpcOption option) => option.NpcId;
    protected override string? Label(NpcOption option) => option.DisplayName;
    public override string SelectedDisplayName => NpcInfo.GetDisplayName(SelectedNpcId);
}

public sealed class BuildingPicker : SearchPicker<BuildingOption>
{
    public static readonly DependencyProperty SelectedMapObjectIdProperty = RegisterId<BuildingPicker>(nameof(SelectedMapObjectId));

    public BuildingPicker() : base(SelectedMapObjectIdProperty) { }

    public string SelectedMapObjectId
    {
        get => (string)GetValue(SelectedMapObjectIdProperty);
        set => SetValue(SelectedMapObjectIdProperty, value);
    }

    protected override string Key(BuildingOption option) => option.MapObjectId;
    protected override string? Label(BuildingOption option) => option.DisplayName;
    public override string SelectedDisplayName => MapObjectInfo.GetDisplayName(SelectedMapObjectId);
}

public sealed class TechPicker : SearchPicker<TechOption>
{
    public static readonly DependencyProperty SelectedTechIdProperty = RegisterId<TechPicker>(nameof(SelectedTechId));

    public TechPicker() : base(SelectedTechIdProperty) { }

    public string SelectedTechId
    {
        get => (string)GetValue(SelectedTechIdProperty);
        set => SetValue(SelectedTechIdProperty, value);
    }

    protected override string Key(TechOption option) => option.TechId;
    protected override string? Label(TechOption option) => option.DisplayName;
    public override string SelectedDisplayName => TechInfo.GetDisplayName(SelectedTechId);
}

public sealed class PalPicker : SearchPicker<PalOption>
{
    public static readonly DependencyProperty SelectedPalIdProperty = RegisterId<PalPicker>(nameof(SelectedPalId));

    public PalPicker() : base(SelectedPalIdProperty)
    {
        Loaded += (_, _) => PalInfo.NamesChanged += RefreshDisplay;
        Unloaded += (_, _) => PalInfo.NamesChanged -= RefreshDisplay;
    }

    public string SelectedPalId
    {
        get => (string)GetValue(SelectedPalIdProperty);
        set => SetValue(SelectedPalIdProperty, value);
    }

    protected override string Key(PalOption option) => option.PalId;
    protected override string? Label(PalOption option) => option.DisplayName;
    public override string SelectedDisplayName => PalInfo.GetDisplayText(SelectedPalId);
    protected override bool Matches(PalOption option, string query) =>
        base.Matches(option, query) || Contains(option.DisplayText, query);
}

public sealed class PassivePicker : SearchPicker<PassiveItem>
{
    public static readonly DependencyProperty SelectedPassiveIdProperty = RegisterId<PassivePicker>(nameof(SelectedPassiveId));

    public PassivePicker() : base(SelectedPassiveIdProperty, compact: true) { }

    public string SelectedPassiveId
    {
        get => (string)GetValue(SelectedPassiveIdProperty);
        set => SetValue(SelectedPassiveIdProperty, value);
    }

    protected override string Key(PassiveItem option) => option.RowName;
    protected override string? Label(PassiveItem option) => option.NameText;
    protected override PassiveItem ClearOption { get; } = new() { RowName = "None", NameText = "无（无词条）" };
}

public sealed class WazaPicker : SearchPicker<WazaItem>
{
    public static readonly DependencyProperty SelectedWazaIdProperty = RegisterId<WazaPicker>(nameof(SelectedWazaId));

    public WazaPicker() : base(SelectedWazaIdProperty, compact: true) { }

    public string SelectedWazaId
    {
        get => (string)GetValue(SelectedWazaIdProperty);
        set => SetValue(SelectedWazaIdProperty, value);
    }

    protected override string Key(WazaItem option) => option.WazaType;
    protected override string? Label(WazaItem option) => option.NameText;
    // WazaType 是技能 ID。RowName 只有检索用途，竞技场传入的 ID 可能含枚举前缀。
    protected override string SelectedKey
    {
        get
        {
            string value = base.SelectedKey;
            int split = value.LastIndexOf("::", StringComparison.Ordinal);
            return split < 0 ? value : value[(split + 2)..];
        }
    }
    protected override bool Matches(WazaItem option, string query) =>
        base.Matches(option, query) || Contains(option.RowName, query);
}

using Godot;
using Gwota.Core.Cards;
using Gwota.Core.Common;
using Gwota.Core.DeckBuilding;
using Gwota.Core.Presentation;

namespace Gwota.Game.Ui;

/// <summary>
/// The deck builder's card book: faction tabs, chapter bookmarks (units, specials) under them, row filters for units,
/// a 5 x 2 card grid and a pager running through every chapter. The owner decides what each slot offers (<see cref="Open"/>).
/// </summary>
public sealed partial class BookView : VBoxContainer
{
    private const float CounterHeight = 30;
    private const int TabRadius = 8;

    private readonly HBoxContainer _tabs = new();
    private readonly Dictionary<Faction, Button> _tabButtons = [];
    private readonly Dictionary<BookFilter, Button> _filters = [];
    private readonly Dictionary<BookSection, Button> _sectionButtons = [];
    private readonly StyleBoxFlat _pageStyle = Widgets.Box(Palette.Panel, Palette.PanelBorder, 1, radius: 10, margin: 16);
    private readonly Control _grid = new() { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Pass, ClipContents = false };
    private readonly Label _hint = Widgets.Label(string.Empty, 18, Palette.Muted, HorizontalAlignment.Center);
    private readonly PagerBar _pager;
    private readonly List<BookSlot> _slots = [];
    private readonly Dictionary<(Color Background, bool IsOpen), StyleBoxFlat> _tabBoxes = [];
    private readonly Dictionary<(Color Background, bool IsOpen), StyleBoxFlat> _sectionBoxes = [];

    private CardBook? _book;
    private Func<CardDefinition, SlotState> _stateOf = _ => new SlotState(0, false);
    private BookGrid? _layout;
    private int _nextInstanceId = 1;

    public BookView()
    {
        SizeFlagsHorizontal = SizeFlags.ExpandFill;
        this.WithGap(0);
        _pageStyle.CornerRadiusTopLeft = 0;

        _pager = new PagerBar(() => Flip(_book?.PreviousPage() ?? false), () => Flip(_book?.NextPage() ?? false), 64, Palette.Text, buttonSize: 40).WithGap(4);

        var header = new HBoxContainer();
        _tabs.WithGap(4);
        header.AddChild(_tabs);
        header.AddChild(Widgets.Spacer(vertical: false));
        header.AddChild(BuildFilters());
        AddChild(header);

        _grid.Resized += OnGridResized;
        var page = new VBoxContainer().WithGap(10);
        page.AddChild(BuildSections());
        page.AddChild(_grid);
        page.AddChild(BuildFooter());
        var frame = Widgets.Panel(page, _pageStyle);
        frame.SizeFlagsVertical = SizeFlags.ExpandFill;
        AddChild(frame);
    }

    /// <summary>A slot was clicked (the owner decides: add a copy, or explain why not).</summary>
    public event Action<BookSlot>? SlotClicked;

    public event Action? BackPressed;

    public CardBook? Book => _book;

    /// <summary>Shows <paramref name="book"/>; <paramref name="stateOf"/> says how many copies each card offers.</summary>
    public void Open(CardBook book, Func<CardDefinition, SlotState> stateOf)
    {
        _book = book ?? throw new ArgumentNullException(nameof(book));
        _stateOf = stateOf ?? throw new ArgumentNullException(nameof(stateOf));
        _hint.Text = string.Empty;
        BuildTabs(book);
        Render();
    }

    /// <summary>Re-reads every visible slot's copies (after a card was added or removed).</summary>
    public void RefreshSlots()
    {
        foreach (var slot in _slots.Where(slot => !slot.IsHeld))
        {
            slot.Show(_stateOf(slot.Card));
        }
    }

    /// <summary>Ends a hold on <paramref name="slot"/> (see <see cref="BookSlot.IsHeld"/>), showing its current state once free.</summary>
    public void Release(BookSlot slot)
    {
        ArgumentNullException.ThrowIfNull(slot);
        if (slot.Release() && _slots.Contains(slot))
        {
            slot.Show(_stateOf(slot.Card));
        }
    }

    /// <summary>The slot of <paramref name="cardId"/> on the open page, or null when the card is on another page.</summary>
    public BookSlot? SlotFor(string cardId) => _slots.Find(slot => slot.Card.Id == cardId);

    /// <summary>A line under the page: guidance in muted text, refusals in red. Cleared when the page changes.</summary>
    public void ShowHint(string text, bool isError = false)
    {
        _hint.Text = text;
        _hint.AddThemeColorOverride("font_color", isError ? Palette.Error : Palette.Muted);
    }

    /// <summary>The mouse wheel turns pages anywhere over the page, cards included (they stop mouse events).</summary>
    public override void _Input(InputEvent @event)
    {
        if (@event is not InputEventMouseButton { Pressed: true } wheel
            || (wheel.ButtonIndex != MouseButton.WheelDown && wheel.ButtonIndex != MouseButton.WheelUp)
            || GetViewport().GuiGetHoveredControl() is not { } hovered
            || (hovered != _grid && !_grid.IsAncestorOf(hovered)))
        {
            return;
        }

        Flip(wheel.ButtonIndex == MouseButton.WheelDown ? _book?.NextPage() ?? false : _book?.PreviousPage() ?? false);
        GetViewport().SetInputAsHandled();
    }

    private HBoxContainer BuildFilters()
    {
        var filters = new HBoxContainer { SizeFlagsVertical = SizeFlags.ShrinkEnd }.WithGap(6);
        var group = new ButtonGroup();
        foreach (var filter in Enum.GetValues<BookFilter>())
        {
            var button = FilterButton(filter);
            button.ToggleMode = true;
            button.ButtonGroup = group;
            _filters[filter] = button;
            filters.AddChild(button);
        }

        var margin = Widgets.Margins(filters, left: 0, top: 0, right: 0, bottom: 6, fillParent: false);
        margin.SizeFlagsVertical = SizeFlags.ShrinkEnd;
        var wrapper = new HBoxContainer { SizeFlagsVertical = SizeFlags.Fill };
        wrapper.AddChild(margin);
        return wrapper;
    }

    private Button FilterButton(BookFilter filter)
    {
        Button button;
        if (filter == BookFilter.All)
        {
            button = Widgets.Button("All", () => SetFilter(filter), 18);
        }
        else
        {
            var icon = Icons.ForRow(filter switch
            {
                BookFilter.Melee => RowType.Melee,
                BookFilter.Ranged => RowType.Ranged,
                _ => RowType.Siege,
            });
            button = new Button { Icon = icon, ExpandIcon = true, FocusMode = FocusModeEnum.None, IconAlignment = HorizontalAlignment.Center };
            button.Pressed += () => SetFilter(filter);
        }

        button.CustomMinimumSize = new Vector2(52, 38);
        return button;
    }

    /// <summary>Small bookmarks under the faction tabs, one per chapter; paging also crosses from one to the next.</summary>
    private HBoxContainer BuildSections()
    {
        var sections = new HBoxContainer().WithGap(4);
        foreach (var section in Enum.GetValues<BookSection>())
        {
            var button = Widgets.Button(SectionName(section), () => OpenSection(section), 16);
            button.CustomMinimumSize = new Vector2(120, 32);
            button.TooltipText = section == BookSection.Units ? "Unit cards" : "Special cards";
            _sectionButtons[section] = button;
            sections.AddChild(button);
        }

        return sections;
    }

    private static string SectionName(BookSection section) => section == BookSection.Units ? "Units" : "Specials";

    private HBoxContainer BuildFooter()
    {
        var back = Widgets.Button("Back", () => BackPressed?.Invoke(), 21);
        back.CustomMinimumSize = new Vector2(130, 40);
        back.TooltipText = "Back (Esc). Changes are saved automatically.";

        _hint.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _hint.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;

        var footer = new HBoxContainer().WithGap(12);
        footer.AddChild(back);
        footer.AddChild(_hint);
        footer.AddChild(_pager);
        return footer;
    }

    private void SetTab(Faction tab)
    {
        if (_book is null)
        {
            return;
        }

        _book.Tab = tab;
        _hint.Text = string.Empty;
        Render();
    }

    private void SetFilter(BookFilter filter)
    {
        if (_book is null)
        {
            return;
        }

        _book.Filter = filter;
        _hint.Text = string.Empty;
        Render();
    }

    private void OpenSection(BookSection section)
    {
        if (_book is null)
        {
            return;
        }

        Flip(_book.OpenSection(section));
    }

    private void Flip(bool moved)
    {
        if (moved)
        {
            _hint.Text = string.Empty;
            Render();
        }
    }

    private void Render()
    {
        if (_book is null)
        {
            return;
        }

        foreach (var (faction, button) in _tabButtons)
        {
            StyleTab(button, faction, faction == _book.Tab);
        }

        var onUnits = _book.Section == BookSection.Units;
        foreach (var (filter, button) in _filters)
        {
            // Set every button: SetPressedNoSignal does not release the other buttons of a ButtonGroup.
            button.SetPressedNoSignal(filter == _book.Filter);
            button.Disabled = !onUnits;
            button.TooltipText = !onUnits ? "Row filters apply to units" : filter == BookFilter.All ? "All units" : $"{filter} units";
        }

        foreach (var (section, button) in _sectionButtons)
        {
            StyleSection(button, _book.Tab, section == _book.Section);
        }

        _pageStyle.BgColor = Palette.PageTint(_book.Tab);
        _pager.Show($"{_book.Page + 1}/{_book.PageCount}", _book.HasPreviousPage, _book.HasNextPage);

        RenderSlots();
    }

    private void BuildTabs(CardBook book)
    {
        _tabs.ClearChildren();
        _tabButtons.Clear();
        foreach (var faction in book.Tabs)
        {
            var button = Widgets.Button(FactionInfo.ShortName(faction), () => SetTab(faction)).AsDisplay(18);
            button.SizeFlagsVertical = SizeFlags.ShrinkEnd;
            button.TooltipText = faction == Faction.Neutral ? "Neutral cards, usable in any deck" : $"{FactionInfo.Name(faction)} cards";
            _tabButtons[faction] = button;
            _tabs.AddChild(button);
        }
    }

    /// <summary>Faction tabs in their page color; the open tab is taller and merges into the page.</summary>
    private void StyleTab(Button button, Faction faction, bool isOpen)
    {
        var color = Palette.PageTint(faction);
        button.CustomMinimumSize = new Vector2(150, isOpen ? 46 : 40);
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed" })
        {
            var background = isOpen ? color : state == "hover" ? color.Darkened(0.15f) : color.Darkened(0.4f);
            button.AddThemeStyleboxOverride(state, TabBox(background, isOpen));
        }

        button.AddThemeColorOverride("font_color", isOpen ? Palette.Highlight : Palette.Muted);
        button.AddThemeColorOverride("font_hover_color", isOpen ? Palette.Highlight : Palette.Text);
        button.AddThemeColorOverride("font_pressed_color", isOpen ? Palette.Highlight : Palette.Text);
    }

    private StyleBoxFlat TabBox(Color background, bool isOpen)
    {
        if (_tabBoxes.TryGetValue((background, isOpen), out var cached))
        {
            return cached;
        }

        var box = Widgets.Box(background, Palette.PanelBorder, 1, radius: 0, margin: 8);
        box.CornerRadiusTopLeft = box.CornerRadiusTopRight = TabRadius;
        box.BorderWidthBottom = isOpen ? 0 : 1;
        box.ContentMarginLeft = box.ContentMarginRight = 18;
        box.BorderColor = isOpen ? Palette.PanelBorder.Lightened(0.15f) : Palette.PanelBorder;
        _tabBoxes[(background, isOpen)] = box;
        return box;
    }

    /// <summary>Chapter bookmarks: the open one is lighter with a gold underline, the others recede.</summary>
    private void StyleSection(Button button, Faction faction, bool isOpen)
    {
        var color = Palette.PageTint(faction);
        foreach (var state in new[] { "normal", "hover", "pressed", "hover_pressed", "focus" })
        {
            var background = isOpen ? color.Lightened(0.12f) : state == "hover" ? color.Darkened(0.1f) : color.Darkened(0.3f);
            button.AddThemeStyleboxOverride(state, SectionBox(background, isOpen));
        }

        button.AddThemeColorOverride("font_color", isOpen ? Palette.Highlight : Palette.Muted);
        button.AddThemeColorOverride("font_hover_color", isOpen ? Palette.Highlight : Palette.Text);
        button.AddThemeColorOverride("font_pressed_color", isOpen ? Palette.Highlight : Palette.Text);
    }

    private StyleBoxFlat SectionBox(Color background, bool isOpen)
    {
        if (_sectionBoxes.TryGetValue((background, isOpen), out var cached))
        {
            return cached;
        }

        var box = Widgets.Box(background, isOpen ? Palette.Highlight : Palette.PanelBorder, 1, radius: 6, margin: 4);
        box.BorderWidthLeft = box.BorderWidthRight = box.BorderWidthTop = isOpen ? 0 : 1;
        box.BorderWidthBottom = 2;
        box.ContentMarginLeft = box.ContentMarginRight = 14;
        _sectionBoxes[(background, isOpen)] = box;
        return box;
    }

    private void OnGridResized()
    {
        var layout = BookLayout.Fit(_grid.Size.X, _grid.Size.Y, CounterHeight);
        if (_layout is { } current && current.CardWidth == layout.CardWidth && current.Left == layout.Left)
        {
            return;
        }

        _layout = layout;
        RenderSlots();
    }

    private void RenderSlots()
    {
        _grid.ClearChildren();
        _slots.Clear();
        if (_book is null || _layout is not { } layout)
        {
            return;
        }

        var cards = _book.CurrentPage;
        for (var i = 0; i < cards.Count; i++)
        {
            var slot = new BookSlot(new CardInstance(_nextInstanceId++, cards[i], Seat.One), layout);
            var (x, y) = layout.SlotPosition(i);
            slot.Position = new Vector2(x, y);
            slot.Clicked += s => SlotClicked?.Invoke(s);
            slot.Show(_stateOf(cards[i]));
            _slots.Add(slot);
            _grid.AddChild(slot);
        }

        if (cards.Count == 0)
        {
            var empty = Widgets.Label(EmptyPageText(_book), 20, Palette.Muted, HorizontalAlignment.Center);
            empty.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterTop);
            empty.GrowHorizontal = GrowDirection.Both;
            empty.OffsetTop = 40;
            _grid.AddChild(empty);
        }
    }

    private static string EmptyPageText(CardBook book) => book.Section switch
    {
        BookSection.Specials => "No special cards yet.",
        _ when book.Filter != BookFilter.All => "No unit matches this filter.",
        _ => "No unit cards yet.",
    };
}

using Godot;
using Gwota.Core.Cards;
using Gwota.Core.Common;
using Gwota.Core.Data;
using Gwota.Core.DeckBuilding;
using Gwota.Game.Infrastructure;

namespace Gwota.Game.Ui;

/// <summary>
/// Card collection and deck builder: the book on the left, the decks or the open deck on the right. An open deck
/// narrows the book to its faction and Neutral; clicking cards and deck lines adds and removes copies.
/// </summary>
public sealed partial class CollectionScreen : Control
{
    private const float PaneWidth = 360;
    private const double AddFlightDuration = 0.38;
    private const double PulseDuration = 0.35;

    /// <summary>Size a removed copy shrinks to as it fades into the book when its card is on another page.</summary>
    private const float OffPageScale = 0.7f;

    private readonly GameData _data;
    private readonly DeckStore _store;
    private readonly SettingsStore _settings;
    private readonly INavigator _navigator;
    private readonly BookView _book = new();
    private readonly CardBook _collection;
    private readonly PanelContainer _pane;
    private readonly Control _effects = new() { MouseFilter = MouseFilterEnum.Ignore };

    private DeckEditPane? _editing;

    public CollectionScreen(AppServices services, INavigator navigator)
    {
        ArgumentNullException.ThrowIfNull(services);
        _data = services.Data;
        _store = services.Decks;
        _settings = services.Settings;
        _navigator = navigator ?? throw new ArgumentNullException(nameof(navigator));
        _collection = CardBook.ForCollection(_data.Cards.Values);

        SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(new ColorRect { Color = Palette.Background, AnchorRight = 1, AnchorBottom = 1, MouseFilter = MouseFilterEnum.Ignore });

        _book.SlotClicked += OnSlotClicked;
        _book.BackPressed += Back;
        _pane = Widgets.Panel(new Control(), Widgets.Box(Palette.Panel, Palette.PanelBorder, 1, radius: 10, margin: 14));
        _pane.CustomMinimumSize = new Vector2(PaneWidth, 0);

        var body = new HBoxContainer();
        body.SetAnchorsPreset(LayoutPreset.FullRect);
        body.WithGap(18);
        body.AddChild(_book);
        body.AddChild(_pane);

        AddChild(Widgets.Margins(body, 18));

        _effects.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(_effects);

        Browse();
    }

    private double DurationScale => _settings.Current.Gameplay.DurationScale;

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Back();
        }
    }

    /// <summary>One level up: an open deck closes, otherwise back to the main menu.</summary>
    private void Back()
    {
        if (_editing is null)
        {
            _navigator.ShowMainMenu();
        }
        else
        {
            Browse();
        }
    }

    /// <summary>The whole collection, with the deck list on the right. Slots show how many copies a deck may hold.</summary>
    private void Browse()
    {
        if (_editing is { } closing)
        {
            // Land on the closed deck's faction rather than wherever the collection was left.
            _collection.Tab = closing.Editor.Faction;
        }

        _editing = null;
        var list = new DeckListPane(_data, _store);
        list.EditRequested += Edit;
        list.NewDeckRequested += NewDeck;
        SetPane(list);
        _book.Open(_collection, card => new SlotState(DeckRules.Classic.MaxCopiesOf(card), CanAdd: true));
    }

    /// <summary>Opens a deck: the pane shows it and the book narrows to its faction and Neutral.</summary>
    private void Edit(string deckId)
    {
        if (_store.Collection.Find(deckId) is not { } deck)
        {
            return;
        }

        var pane = new DeckEditPane(_data, _store, deck, () => DurationScale);
        pane.DoneRequested += Browse;
        pane.Deleted += () =>
        {
            _editing = null;
            Browse();
        };
        pane.CardsChanged += _book.RefreshSlots;
        pane.CardLeaving += row => FlyToBook(pane, row);
        _editing = pane;
        SetPane(pane);

        var editor = pane.Editor;
        _book.Open(CardBook.ForDeck(_data.Cards.Values, deck.Faction), card => new SlotState(editor.Remaining(card), editor.AddRefusal(card) is null, editor.NextCopy(card)));
        _book.ShowHint("Click a card to add it to the deck.");
    }

    private void SetPane(Control content)
    {
        _pane.ClearChildren();
        _pane.AddChild(content);
    }

    private void NewDeck() => FactionLeaderDialog.ShowNew(this, _data, (faction, leaderId) => Edit(_store.Create(faction, _data, leaderId).Id));

    private void OnSlotClicked(BookSlot slot)
    {
        if (_editing is not { } pane)
        {
            _book.ShowHint("Open or create a deck to add cards.");
            return;
        }

        var card = slot.Card;
        if (pane.Editor.AddRefusal(card) is { } refusal)
        {
            _book.ShowHint(refusal, isError: true);
            return;
        }

        pane.Editor.TryAdd(card.Id);
        pane.Save();
        pane.Render();
        _book.ShowHint(string.Empty);
        FlyToDeck(pane, slot.View, card.Id);
        _book.RefreshSlots();
    }

    /// <summary>A copy of the card shrinks from the book into its line of the deck list, which then pulses.</summary>
    private void FlyToDeck(DeckEditPane pane, CardView source, string cardId)
    {
        var scale = DurationScale;
        if (scale <= 0 || pane.RowFor(cardId) is not { } row)
        {
            return;
        }

        pane.LinesScroll.EnsureControlVisible(row);
        var ghost = new CardView(source.Card, source.Size) { ShowsPreview = false, MouseFilter = MouseFilterEnum.Ignore };
        _effects.AddChild(ghost);
        ghost.GlobalPosition = source.GlobalPosition;

        // The deck list lays its new line out at the end of this frame (and may scroll): aim once that is done.
        GetTree().Connect(SceneTree.SignalName.ProcessFrame, Callable.From(() =>
        {
            if (!IsInstanceValid(ghost))
            {
                return;
            }

            var duration = AddFlightDuration * scale;
            var end = IsInstanceValid(row) && row.IsInsideTree() ? row.GetGlobalRect() : pane.LinesScroll.GetGlobalRect();
            var shrink = Math.Max(0.12f, end.Size.Y / ghost.Size.Y);
            var target = new Vector2(end.Position.X, end.GetCenter().Y - (ghost.Size.Y * shrink / 2));

            var tween = ghost.CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.In);
            tween.TweenProperty(ghost, "global_position", target, duration);
            tween.TweenProperty(ghost, "scale", new Vector2(shrink, shrink), duration);
            tween.TweenProperty(ghost, "modulate:a", 0.2f, duration);
            tween.Chain().TweenCallback(Callable.From(() =>
            {
                ghost.QueueFree();
                if (IsInstanceValid(row))
                {
                    row.Pulse(PulseDuration * scale);
                }
            }));
        }), (uint)ConnectFlags.OneShot);
    }

    /// <summary>
    /// The add animation in reverse: the leaving copy grows from its deck line onto its book slot, or fades into the book
    /// when the card is on another page.
    /// </summary>
    private void FlyToBook(DeckEditPane pane, DeckLineRow row)
    {
        var scale = DurationScale;
        var card = row.Line.Card;
        if (scale <= 0 || pane.Editor.LastCopy(card) is not { } copy)
        {
            return;
        }

        var slot = _book.SlotFor(card.Id);
        var size = slot?.View.Size ?? CardView.HandSize;
        var ghost = new CardView(new CardInstance(0, card, Seat.One) { Copy = copy }, size) { ShowsPreview = false, MouseFilter = MouseFilterEnum.Ignore };
        _effects.AddChild(ghost);

        var start = row.GetGlobalRect();
        var shrink = Math.Max(0.12f, start.Size.Y / size.Y);
        ghost.Scale = new Vector2(shrink, shrink);
        ghost.GlobalPosition = new Vector2(start.Position.X, start.GetCenter().Y - (size.Y * shrink / 2));
        ghost.Modulate = new Color(1, 1, 1, 0.2f);
        var endScale = slot is null ? OffPageScale : 1f;
        var landing = slot is null ? _book.GetGlobalRect().GetCenter() - (size * endScale / 2) : slot.View.GlobalPosition;

        var duration = AddFlightDuration * scale;
        slot?.Hold();
        var tween = ghost.CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        tween.TweenProperty(ghost, "global_position", landing, duration);
        tween.TweenProperty(ghost, "scale", new Vector2(endScale, endScale), duration);
        tween.TweenProperty(ghost, "modulate:a", 1f, duration * (slot is null ? 0.5 : 1));
        if (slot is null)
        {
            tween.TweenProperty(ghost, "modulate:a", 0f, duration * 0.5).SetDelay(duration * 0.5);
        }

        tween.Chain().TweenCallback(Callable.From(() =>
        {
            ghost.QueueFree();
            if (slot is not null && IsInstanceValid(slot))
            {
                _book.Release(slot);
            }
        }));
    }
}

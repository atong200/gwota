using Godot;
using Gwota.Core.Cards;
using Gwota.Core.Presentation;
using Gwota.Game.Infrastructure;

namespace Gwota.Game.Ui;

public enum CardHighlight
{
    None,
    Selected,
    Target,

    /// <summary>Marked to be sent back to the deck during the draft phase.</summary>
    Redraw,
}

/// <summary>
/// One card face: art (or a faction-colored placeholder with initials), strength badge top-left (effect icon for specials)
/// with the ability icons in a column below it, row icons above the name banner. Heroes get a gold, glowing frame, a double badge ring and a gilded banner with a gem;
/// others are silver. All scales with the card width.
/// </summary>
public sealed partial class CardView : PanelContainer
{
    public static readonly Vector2 HandSize = OfHeight(122);
    public static readonly Vector2 BoardSize = OfHeight(90);

    /// <summary>Opacity of the dark pills behind the ability and row icons, low enough to let the art show through.</summary>
    private const float IconPillAlpha = 0.65f;

    private readonly StyleBoxFlat _frame;
    private readonly float _scale;
    private Control _art;
    private ColorRect? _redrawMark;

    public CardView(CardInstance card, Vector2 size, int? currentStrength = null, bool showName = true)
    {
        ArgumentNullException.ThrowIfNull(card);

        Card = card;
        CurrentStrength = currentStrength;
        var definition = card.Definition;
        CustomMinimumSize = size;
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = CursorShape.PointingHand;
        _scale = size.X / HandSize.X;

        _frame = Widgets.Box(Palette.ForFaction(definition.Faction).Darkened(0.25f), radius: Px(6), margin: 0);
        _frame.AntiAliasing = true;
        ApplyFrame(CardHighlight.None);
        AddThemeStyleboxOverride("panel", _frame);

        _art = CreateArt(card);
        AddChild(_art);

        var overlay = new Control { MouseFilter = MouseFilterEnum.Ignore };
        overlay.AddChild(Badge(definition, currentStrength));
        if (definition.IsUnit)
        {
            overlay.AddChild(RowIcons(definition, showName));
            if (AbilityIcons(definition) is { } abilities)
            {
                overlay.AddChild(abilities);
            }
        }

        if (showName)
        {
            overlay.AddChild(NameBanner(definition.Name));
            // Below hand size the gem would cover the name.
            if (IsHero && _scale >= 1f)
            {
                overlay.AddChild(CardFace.HeroGemAt(Px(9, min: 6), BannerHeight + HeroLineWidth));
            }
        }

        AddChild(overlay);

        MouseEntered += OnMouseEntered;
        MouseExited += OnMouseExited;
    }
    public event Action<CardView>? Clicked;

    public event Action<CardView>? Hovered;

    public event Action<CardView>? Unhovered;

    public CardInstance Card { get; private set; }

    /// <summary>A card-face size of the given height at the shared card aspect (see <see cref="BookLayout.CardAspect"/>).</summary>
    public static Vector2 OfHeight(float height) => new(MathF.Round(height * BookLayout.CardAspect), height);

    /// <summary>The strength displayed on the badge (null shows the base strength).</summary>
    public int? CurrentStrength { get; }

    /// <summary>Whether hovering shows the floating <see cref="CardPreview"/> (off for the preview's own card).</summary>
    public bool ShowsPreview { get; set; } = true;

    private bool IsHero => Card.Definition.IsHero;

    private Color RarityColor => IsHero ? Palette.Hero : Palette.Common;

    /// <summary>Shows another copy of the same card (its art variant), refreshing the preview if it shows this card.</summary>
    public void ShowCopy(int copy)
    {
        if (copy == Card.Copy)
        {
            return;
        }

        Card = Card with { Copy = copy };
        var art = CreateArt(Card);
        AddChild(art);
        MoveChild(art, _art.GetIndex());
        _art.QueueFree();
        _art = art;

        if (CardPreview.Find(this) is { } preview && preview.IsShowingFor(this))
        {
            preview.ShowFor(this);
        }
    }

    public void SetHighlight(CardHighlight highlight)
    {
        ApplyFrame(highlight);

        if (highlight == CardHighlight.Redraw)
        {
            _redrawMark ??= CreateRedrawMark();
        }

        if (_redrawMark is not null)
        {
            _redrawMark.Visible = highlight == CardHighlight.Redraw;
        }
    }

    /// <summary>Frame border and glow: rarity colored at rest, replaced by the highlight color when highlighted.</summary>
    private void ApplyFrame(CardHighlight highlight)
    {
        var (color, width, glow) = highlight switch
        {
            CardHighlight.Selected => (Palette.Highlight, 3f, 6f),
            CardHighlight.Target => (Palette.Target, 3f, 6f),
            CardHighlight.Redraw => (Palette.Debuff, 3f, 0f),
            _ => (RarityColor, IsHero ? 2.5f : 1.5f, IsHero ? 4f : 0f),
        };

        _frame.BorderColor = color;
        _frame.SetBorderWidthAll(Math.Max(1, (int)MathF.Round(width * Math.Min(_scale, 1.6f))));
        _frame.ShadowColor = new Color(color, 0.55f);
        _frame.ShadowSize = (int)MathF.Round(glow * Math.Min(_scale, 1.6f));
    }
    /// <summary>A dimming layer with a centered "REDRAW" tag, stacked over the card by the PanelContainer.</summary>
    private ColorRect CreateRedrawMark()
    {
        var label = Widgets.Label("REDRAW", 14, Colors.White, HorizontalAlignment.Center).Outlined();
        var tag = Widgets.Panel(label, Widgets.Box(new Color(Palette.Debuff, 0.85f), radius: 3, margin: 2));
        tag.MouseFilter = MouseFilterEnum.Ignore;

        var mark = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore };
        mark.AddChild(tag);

        var layer = new ColorRect { Color = new Color(0, 0, 0, 0.45f), MouseFilter = MouseFilterEnum.Ignore };
        layer.AddChild(mark);
        mark.SetAnchorsPreset(LayoutPreset.FullRect);
        AddChild(layer);
        return layer;
    }

    public override void _ExitTree() => CardPreview.Find(this)?.HideFor(this);

    private void OnMouseEntered()
    {
        if (ShowsPreview)
        {
            CardPreview.Find(this)?.ShowFor(this);
        }

        Hovered?.Invoke(this);
    }

    private void OnMouseExited()
    {
        CardPreview.Find(this)?.HideFor(this);
        Unhovered?.Invoke(this);
    }

    public override void _GuiInput(InputEvent @event)
    {
        if (@event is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left })
        {
            Clicked?.Invoke(this);
            AcceptEvent();
        }
    }

    private Control CreateArt(CardInstance card) => CardFace.Art(CardArt.ForCard(card), card.Definition.Name, Px(28, min: 16), Px(6));

    /// <summary>A length designed for <see cref="HandSize"/>, scaled to this card's width.</summary>
    private int Px(float baseSize, int min = 1) => Math.Max(min, (int)MathF.Round(baseSize * _scale));

    private PanelContainer Badge(CardDefinition definition, int? currentStrength)
    {
        var diameter = Px(30, min: 18);
        var ringWidth = IsHero ? Px(3) : Px(2);
        var ring = Widgets.Box(new Color(Palette.BadgeBackground, 0.94f), RarityColor, ringWidth, radius: diameter, margin: 0);
        ring.AntiAliasing = true;

        Control content;
        if (definition.IsUnit)
        {
            var strength = currentStrength ?? definition.Strength;
            var color = strength > definition.Strength ? Palette.Buff
                : strength < definition.Strength ? Palette.Debuff
                : IsHero ? Palette.Hero : Palette.Text;
            var label = Widgets.Label(strength.ToString(System.Globalization.CultureInfo.InvariantCulture), 0, color, HorizontalAlignment.Center)
                .WithDisplayFont(Px(17, min: 11));
            label.VerticalAlignment = VerticalAlignment.Center;
            content = label;
        }
        else
        {
            content = Icons.Rect(Icons.ForSpecial(definition), diameter * 0.74f, Palette.Highlight);
        }

        if (IsHero)
        {
            // A thin dark gold ring just inside the gold one.
            var inner = Widgets.Box(Colors.Transparent, Palette.HeroShade, Px(1), radius: diameter, margin: 0);
            inner.AntiAliasing = true;
            inner.ExpandMarginLeft = inner.ExpandMarginTop = inner.ExpandMarginRight = inner.ExpandMarginBottom = -(ringWidth + Px(1));
            content = Widgets.Panel(content, inner);
            content.MouseFilter = MouseFilterEnum.Ignore;
        }

        var badge = Widgets.Panel(content, ring);
        badge.MouseFilter = MouseFilterEnum.Ignore;
        badge.Position = new Vector2(Px(3), Px(3));
        badge.Size = badge.CustomMinimumSize = new Vector2(diameter, diameter);
        return badge;
    }

    /// <summary>
    /// One icon per ability (see <see cref="CardGlyphs"/>), stacked on a dark pill like the row icons, under the strength badge.
    /// Null for a unit without abilities.
    /// </summary>
    private PanelContainer? AbilityIcons(CardDefinition definition)
    {
        var glyphs = CardGlyphs.For(definition);
        if (glyphs.Count == 0)
        {
            return null;
        }

        var badgeDiameter = Px(30, min: 18);
        var iconSize = Px(22, min: 13);
        var tint = IsHero ? Palette.Hero : Palette.Text;
        var icons = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }.WithGap(Px(1));
        foreach (var glyph in glyphs)
        {
            icons.AddChild(Icons.Rect(Icons.ForAbility(glyph), iconSize, tint));
        }

        var pill = Widgets.Panel(icons, Widgets.Box(new Color(Palette.BadgeBackground, IconPillAlpha), radius: iconSize, margin: 0));
        pill.MouseFilter = MouseFilterEnum.Ignore;
        pill.Position = new Vector2(Px(3) + ((badgeDiameter - iconSize) / 2f), Px(3) + badgeDiameter + Px(2));
        return pill;
    }

    /// <summary>The playable rows' icons on a dark pill, in the bottom-right corner just above the name banner.</summary>
    private PanelContainer RowIcons(CardDefinition definition, bool aboveBanner)
    {
        var icons = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }.WithGap(Px(1));
        foreach (var row in definition.Rows)
        {
            icons.AddChild(Icons.Rect(Icons.ForRow(row), Px(13, min: 9), Palette.Text));
        }

        var pill = Widgets.Panel(icons, Widgets.Box(new Color(Palette.BadgeBackground, IconPillAlpha), radius: Px(8), margin: Px(2)));
        pill.MouseFilter = MouseFilterEnum.Ignore;
        pill.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomRight);
        pill.GrowHorizontal = GrowDirection.Begin;
        pill.GrowVertical = GrowDirection.Begin;
        var bottom = aboveBanner ? BannerHeight + Px(2) : Px(3);
        pill.OffsetLeft = pill.OffsetRight = -Px(3);
        pill.OffsetTop = pill.OffsetBottom = -bottom;
        return pill;
    }

    private int BannerFontSize => Px(10, min: 8);

    /// <summary>Height of the name banner: one line of its font plus its margins.</summary>
    private int BannerHeight => (int)MathF.Ceiling(BannerFontSize * 1.45f) + (2 * Px(2));

    private PanelContainer NameBanner(string name) => IsHero
        ? CardFace.HeroNameBanner(name, BannerFontSize, Px(2), HeroLineWidth, Px(6))
        : CardFace.NameBanner(name, BannerFontSize, Px(2), Px(6));

    private int HeroLineWidth => Px(1);

}

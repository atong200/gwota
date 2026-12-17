using Godot;

namespace Gwota.Game.Ui;

/// <summary>Pieces shared by card-shaped faces (<see cref="CardView"/>, <see cref="LeaderView"/>).</summary>
public static class CardFace
{
    /// <summary>
    /// The name on a dark strip along the bottom edge of the face (anchored, so add it to a plain Control),
    /// its bottom corners following the face's <paramref name="cornerRadius"/>.
    /// </summary>
    public static PanelContainer NameBanner(string name, int fontSize, int margin, int cornerRadius)
    {
        var strip = Widgets.Box(new Color(Palette.BadgeBackground, 0.82f), radius: 0, margin: margin);
        strip.CornerRadiusBottomLeft = strip.CornerRadiusBottomRight = cornerRadius;
        strip.AntiAliasing = true;
        return Anchored(Widgets.Panel(BannerLabel(name, fontSize, Palette.Text), strip));
    }

    /// <summary>
    /// A hero's name banner: light gold name on a dark gold gradient under a gold top line, with a gold gem
    /// (<see cref="HeroGem"/>) centred on that line.
    /// </summary>
    public static PanelContainer HeroNameBanner(string name, int fontSize, int margin, int lineWidth, int cornerRadius)
    {
        var gradient = new Gradient
        {
            Offsets = [0f, 1f],
            Colors = [new Color(Palette.HeroBannerTop, 0.94f), new Color(Palette.HeroBannerBottom, 0.94f)],
        };
        var fill = RoundedMask.ApplyBottom(
            new TextureRect
            {
                Texture = new GradientTexture2D { Gradient = gradient, FillFrom = Vector2.Zero, FillTo = Vector2.Down, Width = 4, Height = 32 },
                ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode = TextureRect.StretchModeEnum.Scale,
                MouseFilter = Control.MouseFilterEnum.Ignore,
            },
            cornerRadius);

        var text = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        foreach (var side in new[] { "left", "top", "right", "bottom" })
        {
            text.AddThemeConstantOverride($"margin_{side}", margin);
        }

        text.AddChild(BannerLabel(name, fontSize, Palette.HeroName));

        // Transparent body with only a gold top border: the border width becomes the top content margin.
        var line = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = Palette.Hero, BorderWidthTop = lineWidth };
        var banner = Widgets.Panel(fill, line);
        banner.AddChild(text);
        return Anchored(banner);
    }

    /// <summary>The hero gem, sized <paramref name="size"/> and centred <paramref name="fromBottom"/> above the face's bottom edge.</summary>
    public static HeroGem HeroGemAt(float size, float fromBottom)
    {
        var gem = new HeroGem { MouseFilter = Control.MouseFilterEnum.Ignore };
        gem.AnchorLeft = gem.AnchorRight = 0.5f;
        gem.AnchorTop = gem.AnchorBottom = 1f;
        gem.OffsetLeft = -size / 2;
        gem.OffsetRight = size / 2;
        gem.OffsetTop = -fromBottom - (size / 2);
        gem.OffsetBottom = -fromBottom + (size / 2);
        return gem;
    }

    private static Label BannerLabel(string name, int fontSize, Color color)
    {
        var label = Widgets.Label(name, fontSize, color, HorizontalAlignment.Center).Outlined(3);
        label.ClipText = true;
        label.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        return label;
    }

    private static PanelContainer Anchored(PanelContainer banner)
    {
        banner.MouseFilter = Control.MouseFilterEnum.Ignore;
        banner.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.BottomWide);
        banner.GrowVertical = Control.GrowDirection.Begin;
        return banner;
    }

    /// <summary>Art placeholder: up to two faint initials, centered (e.g. "WR" for Windranger).</summary>
    public static Label Initials(string name, int fontSize)
    {
        var initials = string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => char.ToUpperInvariant(w[0])));
        var label = Widgets.Label(initials, 0, new Color(1, 1, 1, 0.22f), HorizontalAlignment.Center).WithDisplayFont(fontSize);
        label.VerticalAlignment = VerticalAlignment.Center;
        return label;
    }

    /// <summary>The art when the image exists (corners rounded to <paramref name="cornerRadius"/>), the initials otherwise.</summary>
    public static Control Art(Texture2D? art, string name, int initialsSize, int cornerRadius = 0) => art is null
        ? Initials(name, initialsSize)
        : ArtImage(art, cornerRadius);

    /// <summary>The image covering its rect (cropped to keep its aspect), corners rounded to <paramref name="cornerRadius"/>.</summary>
    public static TextureRect ArtImage(Texture2D? art, int cornerRadius) => RoundedMask.Apply(
        new TextureRect
        {
            Texture = art,
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCovered,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        },
        cornerRadius);
}

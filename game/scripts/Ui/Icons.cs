using Godot;
using Gwota.Core.Cards;
using Gwota.Core.Presentation;

namespace Gwota.Game.Ui;

/// <summary>
/// Small UI icons kept as inline SVG and rasterized at runtime, so they need no editor import step.
/// Drawn in white; buttons tint them through the theme's icon colors.
/// </summary>
public static class Icons
{
    private const string Copy = """
        <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 20 20" fill="none" stroke="#ffffff" stroke-width="1.6" stroke-linejoin="round">
          <rect x="7" y="7" width="10" height="11" rx="1.5"/>
          <path d="M13 4.5V3.5A1.5 1.5 0 0 0 11.5 2h-7A1.5 1.5 0 0 0 3 3.5v8A1.5 1.5 0 0 0 4.5 13H5"/>
        </svg>
        """;

    private const string Check = """
        <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 20 20" fill="none" stroke="#ffffff" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
          <path d="M4 10.5l4 4 8-9"/>
        </svg>
        """;

    /// <summary>Settings: an eight-tooth gear.</summary>
    private const string Gear = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <g fill="#ffffff">
            <rect x="10.2" y="1.5" width="3.6" height="5" rx="0.8"/>
            <rect x="10.2" y="1.5" width="3.6" height="5" rx="0.8" transform="rotate(45 12 12)"/>
            <rect x="10.2" y="1.5" width="3.6" height="5" rx="0.8" transform="rotate(90 12 12)"/>
            <rect x="10.2" y="1.5" width="3.6" height="5" rx="0.8" transform="rotate(135 12 12)"/>
            <rect x="10.2" y="1.5" width="3.6" height="5" rx="0.8" transform="rotate(180 12 12)"/>
            <rect x="10.2" y="1.5" width="3.6" height="5" rx="0.8" transform="rotate(225 12 12)"/>
            <rect x="10.2" y="1.5" width="3.6" height="5" rx="0.8" transform="rotate(270 12 12)"/>
            <rect x="10.2" y="1.5" width="3.6" height="5" rx="0.8" transform="rotate(315 12 12)"/>
          </g>
          <circle cx="12" cy="12" r="6.6" fill="none" stroke="#ffffff" stroke-width="3.4"/>
        </svg>
        """;

    /// <summary>Melee row: a sword.</summary>
    private const string Sword = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <g fill="#ffffff" transform="rotate(45 12 12)">
            <path d="M12 1.5l2 3v10.5h-4V4.5z"/>
            <rect x="6.5" y="15" width="11" height="2" rx="1"/>
            <rect x="11" y="17" width="2" height="4"/>
            <circle cx="12" cy="22" r="1.4"/>
          </g>
        </svg>
        """;

    /// <summary>Ranged row: a drawn bow with an arrow.</summary>
    private const string Bow = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <g fill="none" stroke="#ffffff" stroke-linecap="round">
            <path d="M8 2Q20 12 8 22" stroke-width="2.2"/>
            <path d="M8 2L5 12L8 22" stroke-width="1"/>
            <path d="M4 12H19" stroke-width="1.8"/>
            <path d="M4 12L2 10M4 12L2 14" stroke-width="1.4"/>
          </g>
          <path d="M23 12l-4.5-3v6z" fill="#ffffff"/>
        </svg>
        """;

    /// <summary>Siege row: a catapult.</summary>
    private const string Catapult = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <g fill="#ffffff">
            <rect x="2" y="15.5" width="18" height="2.6" rx="1"/>
            <path d="M9.5 15.5L13 8.5L16.5 15.5h-2L13 12.2L11.5 15.5z"/>
            <circle cx="20" cy="4.6" r="2.6"/>
          </g>
          <g fill="none" stroke="#ffffff" stroke-linecap="round">
            <path d="M4.5 15L19 5.5" stroke-width="2.2"/>
            <circle cx="5.5" cy="20" r="2.2" stroke-width="1.6"/>
            <circle cx="16.5" cy="20" r="2.2" stroke-width="1.6"/>
          </g>
        </svg>
        """;

    /// <summary>Special cards: a four-pointed star.</summary>
    private const string Star = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <path d="M12 1.5L14.6 9.4L22.5 12L14.6 14.6L12 22.5L9.4 14.6L1.5 12L9.4 9.4z" fill="#ffffff"/>
        </svg>
        """;

    /// <summary>Spy: an eye.</summary>
    private const string Eye = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <path d="M3.6 12Q12 3 20.4 12Q12 21 3.6 12z" fill="none" stroke="#fff" stroke-width="1.9" stroke-linejoin="round"/>
          <circle cx="12" cy="12" r="3.9" fill="#fff"/>
          <circle cx="12" cy="12" r="1.6" fill="#000"/>
        </svg>
        """;

    /// <summary>Medic: a cross in a ring drawn on the edge of its backdrop (the one glyph allowed outside <see cref="GlyphSafeRadius"/>).</summary>
    private const string MedicCross = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <circle cx="12" cy="12" r="11" fill="none" stroke="#fff" stroke-width="2"/>
          <path d="M9.8 5.4h4.4v4.4h4.4v4.4h-4.4v4.4H9.8v-4.4H5.4V9.8h4.4z" fill="#fff"/>
        </svg>
        """;

    /// <summary>Muster: three helmets, one in front.</summary>
    private const string Helmets = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <g transform="translate(12 12) scale(0.82) translate(-12 -12)">
            <g transform="translate(5.4 9.5) scale(0.72)">
              <path d="M-5 8V0a5 5 0 0 1 10 0v8z" fill="#fff"/>
              <path d="M-4 1h8v1.6H0.8V7.4h-1.6V2.6H-4z" fill="#000"/>
              <path d="M0 -5v3.6" stroke="#000" stroke-width="0.7"/>
            </g>
            <g transform="translate(18.6 9.5) scale(0.72)">
              <path d="M-5 8V0a5 5 0 0 1 10 0v8z" fill="#fff"/>
              <path d="M-4 1h8v1.6H0.8V7.4h-1.6V2.6H-4z" fill="#000"/>
              <path d="M0 -5v3.6" stroke="#000" stroke-width="0.7"/>
            </g>
            <g transform="translate(12 12.5) scale(1)">
              <path d="M-5 8V0a5 5 0 0 1 10 0v8z" fill="#fff" stroke="#000" stroke-width="1.4"/>
              <path d="M-4 1h8v1.6H0.8V7.4h-1.6V2.6H-4z" fill="#000"/>
              <path d="M0 -5v3.6" stroke="#000" stroke-width="0.7"/>
            </g>
          </g>
        </svg>
        """;

    /// <summary>Tight bond: a rank chevron.</summary>
    private const string Chevron = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <path d="M4.8 7.2L12 13.1L19.2 7.2V11.6L12 17.5L4.8 11.6z" fill="#fff" stroke="#fff" stroke-width="0.9" stroke-linejoin="round"/>
        </svg>
        """;

    /// <summary>Morale boost: a military cross.</summary>
    private const string MilitaryCross = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <g fill="#fff">
            <g transform="rotate(0 12 12)">
              <path d="M10 12V10L8.2 3.8Q12 5.2 15.8 3.8L14 10V12z"/>
            </g>
            <g transform="rotate(90 12 12)">
              <path d="M10 12V10L8.2 3.8Q12 5.2 15.8 3.8L14 10V12z"/>
            </g>
            <g transform="rotate(180 12 12)">
              <path d="M10 12V10L8.2 3.8Q12 5.2 15.8 3.8L14 10V12z"/>
            </g>
            <g transform="rotate(270 12 12)">
              <path d="M10 12V10L8.2 3.8Q12 5.2 15.8 3.8L14 10V12z"/>
            </g>
          </g>
        </svg>
        """;

    /// <summary>Horn: a war horn.</summary>
    private const string Horn = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <g transform="translate(12 12) scale(0.8) translate(-12 -12)">
            <path d="M2 11.2Q11 12.5 17.6 4.2L20.6 4.6Q23.4 11.5 20.6 19.6L17.6 19.9Q12 14.3 2 14.2z" fill="#fff"/>
            <ellipse cx="2.4" cy="12.7" rx="0.9" ry="1.9" fill="#fff"/>
            <path d="M7.5 11.6l.4 2.8M12.6 9.6l.8 4.8" fill="none" stroke="#000" stroke-width="1"/>
            <ellipse cx="19.4" cy="12.1" rx="1.6" ry="6.2" fill="#000" fill-opacity="0.45"/>
          </g>
        </svg>
        """;

    /// <summary>Scorch: a skull.</summary>
    private const string Skull = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <path d="M12 2.9C7.7 2.9 4.8 5.9 4.8 9.9C4.8 12.6 6 14.4 7.7 15.4L8.4 15.8V19.1Q8.4 20.6 9.9 20.6H14.1Q15.6 20.6 15.6 19.1V15.8L16.3 15.4C18 14.4 19.2 12.6 19.2 9.9C19.2 5.9 16.3 2.9 12 2.9z" fill="#fff"/>
          <circle cx="8.9" cy="11.1" r="2.3" fill="#000"/>
          <circle cx="15.1" cy="11.1" r="2.3" fill="#000"/>
          <path d="M12 17.4C11.1 16.6 10.6 16 10.7 15.3C10.8 14.6 11.6 14.5 12 15.1C12.4 14.5 13.2 14.6 13.3 15.3C13.4 16 12.9 16.6 12 17.4z" fill="#000"/>
        </svg>
        """;

    /// <summary>Concord: a wine cup.</summary>
    private const string Cup = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <path d="M7.2 4.4H16.8C16.8 8.9 14.9 11.5 13 12.1V16.4H15.9V19.4H8.1V16.4H11V12.1C9.1 11.5 7.2 8.9 7.2 4.4z" fill="#fff"/>
          <path d="M7.6 6.9H16.4" stroke="#000" stroke-width="0.9"/>
        </svg>
        """;

    /// <summary>Cull: a scythe.</summary>
    private const string Scythe = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <path d="M12.6 20Q16.4 12.6 15.2 4.6" fill="none" stroke="#fff" stroke-width="2.2" stroke-linecap="round"/>
          <path d="M16.4 4.6C10.4 2.4 4 5.6 3.6 14C6 9.2 10.6 7.6 15.8 9z" fill="#fff"/>
        </svg>
        """;

    /// <summary>Turncoat: a mask, half white, half black with a thin white outline so it reads on dark art.</summary>
    private const string TwoFacedMask = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <path d="M12 3.8C7.9 3.8 5.6 6.6 5.6 10.4C5.6 15.4 8.7 19.4 12 20.2z" fill="#fff"/>
          <path d="M12 3.8C16.1 3.8 18.4 6.6 18.4 10.4C18.4 15.4 15.3 19.4 12 20.2z" fill="#000" stroke="#fff" stroke-width="0.8" stroke-linejoin="round"/>
          <ellipse cx="8.7" cy="10" rx="1.9" ry="1.2" fill="#000"/>
          <ellipse cx="15.3" cy="10" rx="1.9" ry="1.2" fill="#fff"/>
          <path d="M8.2 14.6Q10 16.9 12 16.9V15.6Q10.2 15.6 8.2 14.6z" fill="#000"/>
          <path d="M15.8 14.6Q14 16.9 12 16.9V15.6Q13.8 15.6 15.8 14.6z" fill="#fff"/>
        </svg>
        """;

    /// <summary>Rarer abilities: sparkles, read the card details.</summary>
    private const string Sparkles = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <g fill="#fff">
            <path d="M11 5.4L12.7 11.3L18.6 13L12.7 14.7L11 20.6L9.3 14.7L3.4 13L9.3 11.3z"/>
            <path d="M16.6 4.1L17.3 5.9L19.1 6.6L17.3 7.3L16.6 9.1L15.9 7.3L14.1 6.6L15.9 5.9z"/>
          </g>
        </svg>
        """;

    /// <summary>Decoy: a scarecrow.</summary>
    private const string Scarecrow = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <g fill="#fff">
            <circle cx="12" cy="6.6" r="2.6"/>
            <rect x="3.6" y="10" width="16.8" height="2.1" rx="1.05"/>
            <path d="M9.1 10.4H14.9L16.1 17.4H7.9z"/>
            <rect x="11" y="17" width="2" height="4"/>
          </g>
        </svg>
        """;

    /// <summary>Clear weather: the sun.</summary>
    private const string Sun = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <circle cx="12" cy="12" r="4.3" fill="#fff"/>
          <g stroke="#fff" stroke-width="1.8" stroke-linecap="round">
            <path d="M18.60 12.00L20.40 12.00"/>
            <path d="M16.67 16.67L17.94 17.94"/>
            <path d="M12.00 18.60L12.00 20.40"/>
            <path d="M7.33 16.67L6.06 17.94"/>
            <path d="M5.40 12.00L3.60 12.00"/>
            <path d="M7.33 7.33L6.06 6.06"/>
            <path d="M12.00 5.40L12.00 3.60"/>
            <path d="M16.67 7.33L17.94 6.06"/>
          </g>
        </svg>
        """;

    /// <summary>Melee weather: a snowflake.</summary>
    private const string Snowflake = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <g transform="translate(12 12) scale(0.8) translate(-12 -12)">
            <g stroke="#fff" stroke-width="1.8" stroke-linecap="round" fill="none">
              <g>
                <path d="M12 1.5v21M9 3.8l3 2.6 3-2.6M9 20.2l3-2.6 3 2.6"/>
              </g>
              <g transform="rotate(60 12 12)">
                <path d="M12 1.5v21M9 3.8l3 2.6 3-2.6M9 20.2l3-2.6 3 2.6"/>
              </g>
              <g transform="rotate(120 12 12)">
                <path d="M12 1.5v21M9 3.8l3 2.6 3-2.6M9 20.2l3-2.6 3 2.6"/>
              </g>
            </g>
          </g>
        </svg>
        """;

    /// <summary>Ranged weather: fog.</summary>
    private const string FogWaves = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <g transform="translate(12 12) scale(0.76) translate(-12 -12)">
            <g stroke="#fff" stroke-width="2.2" stroke-linecap="round" fill="none">
              <path d="M3 6.5q2.25-2 4.5 0t4.5 0 4.5 0 4.5 0"/>
              <path d="M1.5 12q2.25-2 4.5 0t4.5 0 4.5 0 4.5 0"/>
              <path d="M3 17.5q2.25-2 4.5 0t4.5 0 4.5 0 4.5 0"/>
            </g>
          </g>
        </svg>
        """;

    /// <summary>Siege weather: a rain cloud.</summary>
    private const string RainCloud = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <g transform="translate(12 12) scale(0.8) translate(-12 -12)">
            <path d="M6.5 14.5a4 4 0 0 1-.3-8 5.6 5.6 0 0 1 10.8-1.4 4.4 4.4 0 0 1 .5 9.4z" fill="#fff"/>
            <path d="M7.5 17l-1.2 3.2M12 17l-1.2 3.2M16.5 17l-1.2 3.2" stroke="#fff" stroke-width="1.8" stroke-linecap="round"/>
          </g>
        </svg>
        """;

    /// <summary>Several rows of weather: a storm cloud.</summary>
    private const string StormCloud = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24">
          <g transform="translate(12 12) scale(0.8) translate(-12 -12)">
            <path d="M6.5 14.5a4 4 0 0 1-.3-8 5.6 5.6 0 0 1 10.8-1.4 4.4 4.4 0 0 1 .5 9.4z" fill="#fff"/>
            <path d="M13.5 10.5l-4.5 6.5h3.4l-2 6 6-8h-3.5l2.2-4.5z" fill="#fff" stroke="#000" stroke-width="1"/>
          </g>
        </svg>
        """;

    /// <summary>Rename: a pencil.</summary>
    private const string Pen = """
        <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 20 20" fill="none" stroke="#ffffff" stroke-width="1.7" stroke-linejoin="round" stroke-linecap="round">
          <path d="M3 17l1-4.2L13.6 3.2a1.6 1.6 0 0 1 2.2 0l1 1a1.6 1.6 0 0 1 0 2.2L7.2 16z"/>
          <path d="M12 4.8l3.2 3.2"/>
        </svg>
        """;

    /// <summary>Delete: a cross.</summary>
    private const string Cross = """
        <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 20 20" fill="none" stroke="#ffffff" stroke-width="2.4" stroke-linecap="round">
          <path d="M5 5l10 10M15 5L5 15"/>
        </svg>
        """;

    /// <summary>Previous page: a left chevron with a faint inner echo.</summary>
    private const string ChevronLeft = """
        <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 20 20" fill="none" stroke="#ffffff" stroke-linecap="round" stroke-linejoin="round">
          <path d="M12.5 3.5L6 10l6.5 6.5" stroke-width="2.6"/>
          <path d="M16 6.5L12.5 10L16 13.5" stroke-width="1.6" stroke-opacity="0.55"/>
        </svg>
        """;

    /// <summary>Next page: a right chevron with a faint inner echo.</summary>
    private const string ChevronRight = """
        <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 20 20" fill="none" stroke="#ffffff" stroke-linecap="round" stroke-linejoin="round">
          <path d="M7.5 3.5L14 10l-6.5 6.5" stroke-width="2.6"/>
          <path d="M4 6.5L7.5 10L4 13.5" stroke-width="1.6" stroke-opacity="0.55"/>
        </svg>
        """;

    /// <summary>Local network: three linked computers.</summary>
    private const string Network = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="#ffffff" stroke-width="1.6" stroke-linejoin="round" stroke-linecap="round">
          <rect x="8.5" y="2.5" width="7" height="5" rx="1"/>
          <rect x="2" y="16.5" width="7" height="5" rx="1"/>
          <rect x="15" y="16.5" width="7" height="5" rx="1"/>
          <path d="M12 7.5v5M5.5 16.5v-4h13v4"/>
        </svg>
        """;

    /// <summary>Online: a globe with meridians.</summary>
    private const string Globe = """
        <svg xmlns="http://www.w3.org/2000/svg" width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="#ffffff" stroke-width="1.6" stroke-linecap="round">
          <circle cx="12" cy="12" r="9.5"/>
          <ellipse cx="12" cy="12" rx="4.2" ry="9.5"/>
          <path d="M2.5 12h19M4.2 6.8h15.6M4.2 17.2h15.6"/>
        </svg>
        """;

    /// <summary>Refresh: a circular arrow.</summary>
    private const string Refresh = """
        <svg xmlns="http://www.w3.org/2000/svg" width="20" height="20" viewBox="0 0 20 20">
          <path d="M16.2 7.2A6.8 6.8 0 1 0 16.8 12" fill="none" stroke="#ffffff" stroke-width="2.2" stroke-linecap="round"/>
          <path d="M17.6 2.6v5.6H12z" fill="#ffffff"/>
        </svg>
        """;

    /// <summary>Rasterization scale: icons are drawn at 3x their nominal size so they stay crisp when enlarged.</summary>
    private const float RasterScale = 3f;

    /// <summary>Ability and effect glyphs stay inside this circle (a fraction of the icon size) around the center, to fit their round backdrop.</summary>
    public const float GlyphSafeRadius = 9.5f / 24f;

    private static readonly Dictionary<string, Texture2D> Cache = [];

    public static Texture2D CopyIcon => Load(Copy);

    public static Texture2D CheckIcon => Load(Check);

    public static Texture2D GearIcon => Load(Gear, 1.5f);

    public static Texture2D PenIcon => Load(Pen, 1.5f);

    public static Texture2D CrossIcon => Load(Cross, 1.5f);

    public static Texture2D PreviousIcon => Load(ChevronLeft, 1.5f);

    public static Texture2D NextIcon => Load(ChevronRight, 1.5f);

    public static Texture2D SpecialIcon => Load(Star, RasterScale);

    public static Texture2D NetworkIcon => Load(Network, RasterScale);

    public static Texture2D GlobeIcon => Load(Globe, RasterScale);

    public static Texture2D RefreshIcon => Load(Refresh, 1.5f);

    /// <summary>The row symbol: sword (melee), bow (ranged) or catapult (siege).</summary>
    public static Texture2D ForRow(RowType row) => Load(
        row switch
        {
            RowType.Melee => Sword,
            RowType.Ranged => Bow,
            RowType.Siege => Catapult,
            _ => throw new ArgumentOutOfRangeException(nameof(row), row, null),
        },
        RasterScale);

    /// <summary>The icon of a unit ability, shown on cards and before its keyword in the rules text.</summary>
    public static Texture2D ForAbility(AbilityGlyph glyph) => Load(
        glyph switch
        {
            AbilityGlyph.Spy => Eye,
            AbilityGlyph.Medic => MedicCross,
            AbilityGlyph.Muster => Helmets,
            AbilityGlyph.TightBond => Chevron,
            AbilityGlyph.MoraleBoost => MilitaryCross,
            AbilityGlyph.Horn => Horn,
            AbilityGlyph.Scorch => Skull,
            AbilityGlyph.Concord => Cup,
            AbilityGlyph.Cull => Scythe,
            AbilityGlyph.Turncoat => TwoFacedMask,
            AbilityGlyph.Special => Sparkles,
            _ => throw new ArgumentOutOfRangeException(nameof(glyph), glyph, null),
        },
        RasterScale);

    /// <summary>The effect icon of a special card, shown in its badge.</summary>
    public static Texture2D ForSpecial(SpecialGlyph glyph) => Load(
        glyph switch
        {
            SpecialGlyph.Horn => Horn,
            SpecialGlyph.Scorch => Skull,
            SpecialGlyph.Decoy => Scarecrow,
            SpecialGlyph.ClearWeather => Sun,
            SpecialGlyph.Frost => Snowflake,
            SpecialGlyph.Fog => FogWaves,
            SpecialGlyph.Rain => RainCloud,
            SpecialGlyph.Storm => StormCloud,
            _ => throw new ArgumentOutOfRangeException(nameof(glyph), glyph, null),
        },
        RasterScale);

    /// <summary>The effect icon of a special card, or the generic star when it has none.</summary>
    public static Texture2D ForSpecial(CardDefinition card) =>
        CardGlyphs.ForSpecial(card) is { } glyph ? ForSpecial(glyph) : SpecialIcon;

    /// <summary>
    /// The ability and effect glyphs drawn outside the circle of <see cref="GlyphSafeRadius"/> (with a small antialiasing
    /// margin), so they would spill over their round backdrop. Empty when every glyph fits. Medic is skipped: its ring is meant to sit on the backdrop's edge.
    /// </summary>
    public static IReadOnlyList<string> GlyphsOutsideSafeCircle()
    {
        var glyphs = Enum.GetValues<AbilityGlyph>().Where(g => g != AbilityGlyph.Medic).Select(g => ($"ability {g}", ForAbility(g)))
            .Concat(Enum.GetValues<SpecialGlyph>().Select(g => ($"effect {g}", ForSpecial(g))));
        return glyphs.Where(g => Overflows(g.Item2.GetImage())).Select(g => g.Item1).ToList();
    }

    private static bool Overflows(Image image)
    {
        var size = image.GetWidth();
        var center = size / 2f;
        var limit = (GlyphSafeRadius * size) + RasterScale;
        for (var y = 0; y < image.GetHeight(); y++)
        {
            for (var x = 0; x < size; x++)
            {
                var distance = new Vector2(x + 0.5f - center, y + 0.5f - center).Length();
                if (distance > limit && image.GetPixel(x, y).A > 0.25f)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>A small icon control (aspect kept, scaled to <paramref name="size"/>), tinted with <paramref name="color"/>.</summary>
    public static TextureRect Rect(Texture2D texture, float size, Color? color = null) => new()
    {
        Texture = texture,
        CustomMinimumSize = new Vector2(size, size),
        ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
        StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
        SelfModulate = color ?? Colors.White,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    private static Texture2D Load(string svg, float scale = 1f)
    {
        if (!Cache.TryGetValue(svg, out var texture))
        {
            var image = new Image();
            image.LoadSvgFromString(svg, scale);
            texture = ImageTexture.CreateFromImage(image);
            Cache[svg] = texture;
        }

        return texture;
    }
}

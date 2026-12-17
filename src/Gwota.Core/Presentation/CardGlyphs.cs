namespace Gwota.Core.Presentation;

/// <summary>The icon shown on a card for one of its unit abilities.</summary>
public enum AbilityGlyph
{
    Spy,
    Medic,
    Muster,
    TightBond,
    MoraleBoost,
    Horn,
    Scorch,
    Concord,
    Cull,
    Turncoat,

    /// <summary>Shared by abilities without an icon of their own: the player reads the card text.</summary>
    Special,
}

/// <summary>The icon shown in a special card's badge for its effect.</summary>
public enum SpecialGlyph
{
    Horn,
    Scorch,
    Decoy,
    ClearWeather,
    Frost,
    Fog,
    Rain,

    /// <summary>Weather hitting more than one row.</summary>
    Storm,
}

/// <summary>Maps cards to the icons the UI draws on them, so every view shows the same symbols.</summary>
public static class CardGlyphs
{
    public static AbilityGlyph Of(UnitAbility ability) => ability switch
    {
        UnitAbility.Spy => AbilityGlyph.Spy,
        UnitAbility.Medic => AbilityGlyph.Medic,
        UnitAbility.Muster => AbilityGlyph.Muster,
        UnitAbility.TightBond => AbilityGlyph.TightBond,
        UnitAbility.MoraleBoost => AbilityGlyph.MoraleBoost,
        UnitAbility.Horn => AbilityGlyph.Horn,
        UnitAbility.Scorch => AbilityGlyph.Scorch,
        UnitAbility.Concord => AbilityGlyph.Concord,
        UnitAbility.Cull => AbilityGlyph.Cull,
        UnitAbility.Turncoat => AbilityGlyph.Turncoat,
        UnitAbility.Summon or UnitAbility.Duplicate or UnitAbility.ThundergodsWrath or UnitAbility.SpellSteal => AbilityGlyph.Special,
        _ => throw new ArgumentOutOfRangeException(nameof(ability), ability, null),
    };

    /// <summary>The ability icons of a unit, in ability order and without repeats; none for special cards.</summary>
    public static IReadOnlyList<AbilityGlyph> For(CardDefinition card) =>
        card.IsUnit ? card.Abilities.Select(Of).Distinct().ToList() : [];

    /// <summary>The effect icon of a special card, or null for a unit.</summary>
    public static SpecialGlyph? ForSpecial(CardDefinition card) => card.Effect switch
    {
        null => null,
        SpecialEffect.Horn => SpecialGlyph.Horn,
        SpecialEffect.Scorch => SpecialGlyph.Scorch,
        SpecialEffect.Decoy => SpecialGlyph.Decoy,
        SpecialEffect.ClearWeather => SpecialGlyph.ClearWeather,
        SpecialEffect.Weather => Weather(card.Rows),
        _ => throw new ArgumentOutOfRangeException(nameof(card), card.Effect, null),
    };

    private static SpecialGlyph Weather(IReadOnlyList<RowType> rows) => rows.Distinct().Count() switch
    {
        1 => rows[0] switch
        {
            RowType.Melee => SpecialGlyph.Frost,
            RowType.Ranged => SpecialGlyph.Fog,
            _ => SpecialGlyph.Rain,
        },
        _ => SpecialGlyph.Storm,
    };
}

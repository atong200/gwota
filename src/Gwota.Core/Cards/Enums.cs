namespace Gwota.Core.Cards;

public enum Faction
{
    Neutral,
    Realms,
    Abyss,
    Horde,
}

/// <summary>The three combat rows.</summary>
public enum RowType
{
    Melee,
    Ranged,
    Siege,
}

public enum CardKind
{
    /// <summary>A unit placed on a combat row, contributing its strength.</summary>
    Unit,

    /// <summary>A one-shot or row effect (horn, scorch, decoy, weather, clear weather).</summary>
    Special,
}

/// <summary>Abilities carried by unit cards.</summary>
public enum UnitAbility
{
    /// <summary>Placed on the opponent's side; its player draws two cards.</summary>
    Spy,

    /// <summary>Revives a non-hero unit from its player's discard pile.</summary>
    Medic,

    /// <summary>Plays every card of the same muster group from the deck.</summary>
    Muster,

    /// <summary>Strength is multiplied by the number of copies of this card in the row.</summary>
    TightBond,

    /// <summary>Adds +1 strength to every other unit in its row.</summary>
    MoraleBoost,

    /// <summary>Doubles the strength of every other unit in its row (does not stack with a horn).</summary>
    Horn,

    /// <summary>Destroys the strongest non-hero unit(s) on the whole battlefield, like the Scorch special.</summary>
    Scorch,

    /// <summary>Both players draw <see cref="CardDefinition.ConcordDraw"/> cards, its player first.</summary>
    Concord,

    /// <summary>Plays every <see cref="CardDefinition.Summons"/> card from the deck onto the board.</summary>
    Summon,

    /// <summary>Puts a copy of itself in the same row; the copy does not trigger its abilities.</summary>
    Duplicate,

    /// <summary>Destroys every non-hero unit on both sides whose strength is at most <see cref="CardDefinition.WrathThreshold"/>.</summary>
    ThundergodsWrath,

    /// <summary>
    /// Destroys every non-hero enemy unit tied for the weakest strength, if that strength is at most
    /// <see cref="CardDefinition.CullLimit"/> (no limit when null).
    /// </summary>
    Cull,

    /// <summary>At round end the unit switches sides (and owner) instead of being discarded; no ability triggers again.</summary>
    Turncoat,

    /// <summary>Takes the top card of the opponent's deck into its player's hand; the card changes owner for the match.</summary>
    SpellSteal,
}

/// <summary>Effects carried by special cards.</summary>
public enum SpecialEffect
{
    /// <summary>Doubles the strength of non-hero units in one of its player's rows.</summary>
    Horn,

    /// <summary>Destroys the strongest non-hero unit(s) on the whole battlefield.</summary>
    Scorch,

    /// <summary>Swaps with a non-hero unit on its player's side, returning that unit to hand.</summary>
    Decoy,

    /// <summary>Reduces non-hero units in the affected rows (both sides) to 1 strength.</summary>
    Weather,

    /// <summary>Removes every active weather effect.</summary>
    ClearWeather,
}

public enum LeaderAbility
{
    /// <summary>Removes every active weather effect.</summary>
    ClearWeather,

    /// <summary>Plays a weather card affecting the leader's row straight from the deck.</summary>
    PlayWeatherFromDeck,

    /// <summary>Applies a commander's horn to the leader's row (if it has none).</summary>
    HornRow,

    /// <summary>Scorches the opponent's matching row if it totals at least the scorch threshold.</summary>
    ScorchRow,

    /// <summary>Returns a chosen card from the discard pile to the hand.</summary>
    ReturnFromDiscard,

    /// <summary>Destroys the strongest non-hero unit(s) on the whole board, both sides (like the scorch card).</summary>
    Scorch,

    /// <summary>Returns a non-hero unit from the player's own side of the board to the hand (like a decoy, without a card).</summary>
    ReturnFromBoard,
}

public static class LeaderAbilityExtensions
{
    /// <summary>True when the ability acts on a single row, given by the leader's <c>row</c>.</summary>
    public static bool UsesRow(this LeaderAbility ability) =>
        ability is LeaderAbility.HornRow or LeaderAbility.ScorchRow or LeaderAbility.PlayWeatherFromDeck;
}

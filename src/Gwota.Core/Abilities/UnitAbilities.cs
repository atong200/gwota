namespace Gwota.Core.Abilities;

/// <summary>
/// An ability that triggers when its unit enters play. Passive abilities (tight bond, morale boost,
/// horn) have no handler: they live in the <see cref="StrengthCalculator"/> pipeline.
/// </summary>
internal interface IUnitAbilityHandler
{
    UnitAbility Ability { get; }

    void OnPlay(MatchContext context, Seat player, CardInstance card, RowType row);
}

internal static class UnitAbilities
{
    private static readonly Dictionary<UnitAbility, IUnitAbilityHandler> Handlers = new IUnitAbilityHandler[]
    {
        new SpyAbility(),
        new MedicAbility(),
        new MusterAbility(),
        new ScorchAbility(),
        new ConcordAbility(),
        new SummonAbility(),
        new DuplicateAbility(),
        new ThundergodsWrathAbility(),
        new CullAbility(),
        new SpellStealAbility(),
    }.ToDictionary(h => h.Ability);

    public static IUnitAbilityHandler? Find(UnitAbility ability) => Handlers.GetValueOrDefault(ability);
}

internal sealed class SpyAbility : IUnitAbilityHandler
{
    public UnitAbility Ability => UnitAbility.Spy;

    public void OnPlay(MatchContext context, Seat player, CardInstance card, RowType row) =>
        context.Draw(player, context.Rules.SpyDrawCount);
}

internal sealed class MedicAbility : IUnitAbilityHandler
{
    public UnitAbility Ability => UnitAbility.Medic;

    public void OnPlay(MatchContext context, Seat player, CardInstance card, RowType row)
    {
        var options = context.Player(player).DiscardList.Where(c => c.Definition.IsNonHeroUnit).Select(c => c.Id).ToList();
        if (options.Count > 0)
        {
            context.RequestChoice(player, ChoiceKind.MedicRevive, options);
        }
    }
}

internal sealed class MusterAbility : IUnitAbilityHandler
{
    public UnitAbility Ability => UnitAbility.Muster;

    public void OnPlay(MatchContext context, Seat player, CardInstance card, RowType row)
    {
        var group = card.Definition.MusterGroup;
        if (string.IsNullOrEmpty(group))
        {
            return;
        }

        var mustered = context.Player(player).DeckList.Where(c => c.Definition.MusterGroup == group).ToList();
        if (mustered.Count == 0)
        {
            return;
        }

        foreach (var musteredCard in mustered)
        {
            context.MoveDeckToRow(player, musteredCard, RowFor(musteredCard, row));
        }

        context.Emit(new CardsMustered(player, mustered));
    }

    /// <summary>The row a card pulled from the deck lands on: the trigger's row when allowed, else its first row.</summary>
    internal static RowType RowFor(CardInstance card, RowType row) => card.Definition.Rows.Contains(row) ? row : card.Definition.Rows[0];
}

internal sealed class SummonAbility : IUnitAbilityHandler
{
    public UnitAbility Ability => UnitAbility.Summon;

    public void OnPlay(MatchContext context, Seat player, CardInstance card, RowType row)
    {
        var summoned = context.Player(player).DeckList.Where(c => c.Definition.Id == card.Definition.Summons).ToList();
        if (summoned.Count == 0)
        {
            return;
        }

        foreach (var summonedCard in summoned)
        {
            context.MoveDeckToRow(player, summonedCard, MusterAbility.RowFor(summonedCard, row));
        }

        context.Emit(new CardsSummoned(player, card, summoned));
    }
}

/// <summary>Puts a new copy of the card next to it; the copy skips its abilities, so it never duplicates again.</summary>
internal sealed class DuplicateAbility : IUnitAbilityHandler
{
    public UnitAbility Ability => UnitAbility.Duplicate;

    public void OnPlay(MatchContext context, Seat player, CardInstance card, RowType row)
    {
        var side = card.Definition.PlacementSide(player);
        var copy = new CardInstance(context.State.NextInstanceId++, card.Definition, card.Owner) { Copy = card.Copy + 1 };
        context.Player(side).Row(row).CardList.Add(copy);
        context.Emit(new CardDuplicated(player, card, copy));
    }
}

internal sealed class ScorchAbility : IUnitAbilityHandler
{
    public UnitAbility Ability => UnitAbility.Scorch;

    public void OnPlay(MatchContext context, Seat player, CardInstance card, RowType row) => context.ScorchBattlefield();
}

internal sealed class ThundergodsWrathAbility : IUnitAbilityHandler
{
    public UnitAbility Ability => UnitAbility.ThundergodsWrath;

    public void OnPlay(MatchContext context, Seat player, CardInstance card, RowType row) =>
        context.DestroyWeakUnits(card.Definition.WrathThreshold);
}

/// <summary>Culls the weakest non-hero units on the opponent's side.</summary>
internal sealed class CullAbility : IUnitAbilityHandler
{
    public UnitAbility Ability => UnitAbility.Cull;

    public void OnPlay(MatchContext context, Seat player, CardInstance card, RowType row) =>
        context.CullWeakest(player.Opponent(), card.Definition.CullLimit);
}

internal sealed class SpellStealAbility : IUnitAbilityHandler
{
    public UnitAbility Ability => UnitAbility.SpellSteal;

    public void OnPlay(MatchContext context, Seat player, CardInstance card, RowType row) => context.StealTopCard(player, card);
}

internal sealed class ConcordAbility : IUnitAbilityHandler
{
    public UnitAbility Ability => UnitAbility.Concord;

    public void OnPlay(MatchContext context, Seat player, CardInstance card, RowType row)
    {
        context.Draw(player, card.Definition.ConcordDraw);
        context.Draw(player.Opponent(), card.Definition.ConcordDraw);
    }
}

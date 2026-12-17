namespace Gwota.Core.Tests.Abilities;

public class TurncoatTests
{
    /// <summary>Both players pass, the active one first; returns the events of the round end.</summary>
    private static IReadOnlyList<GameEvent> PassRound(MatchEngine engine)
    {
        var first = engine.State.ActiveSeat;
        engine.Pass(first);
        return engine.Pass(first.Opponent());
    }

    private static CardInstance? OnRow(PlayerState player, RowType row, int id) => player.Row(row).Cards.SingleOrDefault(c => c.Id == id);

    [Fact]
    public void A_turncoat_switches_to_the_same_row_on_the_other_side_and_changes_owner()
    {
        var scenario = new Scenario();
        var turncoat = scenario.AddToBoard(Seat.One, RowType.Ranged, TestCards.Turncoat(1, RowType.Ranged));
        var other = scenario.AddToBoard(Seat.One, RowType.Melee, TestCards.Unit(5));
        var engine = scenario.Build();

        var events = PassRound(engine);

        var defector = OnRow(scenario.Two, RowType.Ranged, turncoat.Id).ShouldNotBeNull();
        defector.Owner.ShouldBe(Seat.Two);
        scenario.One.BoardCards.ShouldBeEmpty();
        scenario.One.Discard.ShouldBe([other]);
        events.OfType<UnitsSwitchedSides>().ShouldHaveSingleItem().Cards.ShouldBe([defector]);
    }

    [Fact]
    public void A_turncoat_scores_for_its_side_before_switching()
    {
        var scenario = new Scenario();
        scenario.AddToBoard(Seat.One, RowType.Melee, TestCards.Turncoat(3));
        var engine = scenario.Build();

        PassRound(engine);

        engine.State.RoundResults.ShouldHaveSingleItem().ScoreOne.ShouldBe(3);
        engine.Score(Seat.Two).ShouldBe(3);
    }

    [Fact]
    public void A_turncoat_switches_again_every_round()
    {
        var scenario = new Scenario();
        var turncoat = scenario.AddToBoard(Seat.One, RowType.Melee, TestCards.Turncoat(1));
        scenario.AddToBoard(Seat.One, RowType.Melee, TestCards.Unit(5));
        var engine = scenario.Build();

        PassRound(engine);
        PassRound(engine);

        engine.State.Round.ShouldBe(3);
        OnRow(scenario.One, RowType.Melee, turncoat.Id).ShouldNotBeNull().Owner.ShouldBe(Seat.One);
        scenario.Two.BoardCards.ShouldBeEmpty();
    }

    [Fact]
    public void A_turncoat_destroyed_after_switching_goes_to_its_new_owner_discard_pile()
    {
        var scenario = new Scenario();
        var turncoat = scenario.AddToBoard(Seat.One, RowType.Melee, TestCards.Turncoat(5));
        var scorches = new Dictionary<Seat, CardInstance>
        {
            [Seat.One] = scenario.AddToHand(Seat.One, TestCards.Scorch()),
            [Seat.Two] = scenario.AddToHand(Seat.Two, TestCards.Scorch()),
        };
        var engine = scenario.Build();

        PassRound(engine);
        engine.Play(scorches[engine.State.ActiveSeat]);

        scenario.Two.Discard.ShouldContain(c => c.Id == turncoat.Id);
        scenario.One.Discard.ShouldNotContain(c => c.Id == turncoat.Id);
    }

    [Fact]
    public void Turncoats_do_not_switch_when_the_match_ends()
    {
        var scenario = new Scenario();
        scenario.Two.Gems = 1;
        var turncoat = scenario.AddToBoard(Seat.One, RowType.Melee, TestCards.Turncoat(3));
        var engine = scenario.Build();

        var events = PassRound(engine);

        engine.State.Phase.ShouldBe(MatchPhase.Finished);
        events.OfType<UnitsSwitchedSides>().ShouldBeEmpty();
        scenario.One.Discard.ShouldContain(turncoat);
        scenario.Two.BoardCards.ShouldBeEmpty();
    }

    [Fact]
    public void A_spy_turncoat_switches_without_triggering_its_draw_again()
    {
        var scenario = new Scenario();
        var spy = scenario.AddToHand(Seat.One, TestCards.Turncoat(4, id: "spy_turncoat", extra: UnitAbility.Spy));
        for (var i = 0; i < 4; i++)
        {
            scenario.AddToDeck(Seat.One, TestCards.Unit(2));
            scenario.AddToDeck(Seat.Two, TestCards.Unit(2));
        }

        var engine = scenario.Build();
        engine.Play(spy);
        var handOne = scenario.One.Hand.Count;
        var handTwo = scenario.Two.Hand.Count;

        PassRound(engine);

        var defector = OnRow(scenario.One, RowType.Melee, spy.Id).ShouldNotBeNull();
        defector.Owner.ShouldBe(Seat.Two);
        scenario.Two.BoardCards.ShouldBeEmpty();
        scenario.One.Hand.Count.ShouldBe(handOne);
        scenario.Two.Hand.Count.ShouldBe(handTwo);
        engine.Score(Seat.One).ShouldBe(4);
    }

    [Fact]
    public void A_mustering_turncoat_does_not_muster_again_when_switching()
    {
        var scenario = new Scenario();
        var kobold = TestCards.Turncoat(1, id: "kobold", extra: UnitAbility.Muster) with { MusterGroup = "kobold" };
        scenario.AddToBoard(Seat.One, RowType.Melee, kobold);
        scenario.AddToDeck(Seat.Two, kobold);
        var engine = scenario.Build();

        PassRound(engine);

        scenario.Two.BoardCards.ShouldHaveSingleItem();
        scenario.Two.Deck.ShouldHaveSingleItem();
    }

    [Fact]
    public void Abyss_never_keeps_a_turncoat()
    {
        for (ulong seed = 1; seed <= 20; seed++)
        {
            var scenario = new Scenario(factionOne: Faction.Abyss);
            var turncoat = scenario.AddToBoard(Seat.One, RowType.Melee, TestCards.Turncoat(1));
            var unit = scenario.AddToBoard(Seat.One, RowType.Siege, TestCards.Unit(2, RowType.Siege));
            scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Unit(20));

            PassRound(scenario.Build(seed));

            scenario.One.BoardCards.ShouldBe([unit]);
            OnRow(scenario.Two, RowType.Melee, turncoat.Id).ShouldNotBeNull();
        }
    }

    [Fact]
    public void Abyss_keeps_nothing_when_its_only_unit_is_a_turncoat()
    {
        var scenario = new Scenario(factionOne: Faction.Abyss);
        scenario.AddToBoard(Seat.One, RowType.Melee, TestCards.Turncoat(1));
        scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Unit(20));
        var engine = scenario.Build();

        var events = PassRound(engine);

        events.OfType<PerkTriggered>().ShouldBeEmpty();
        scenario.One.BoardCards.ShouldBeEmpty();
    }

    [Fact]
    public void Switching_sides_is_deterministic_across_engine_clones()
    {
        var scenario = new Scenario();
        scenario.AddToBoard(Seat.One, RowType.Melee, TestCards.Turncoat(1));
        scenario.AddToBoard(Seat.Two, RowType.Ranged, TestCards.Turncoat(2, RowType.Ranged));
        var engine = scenario.Build();
        var clone = engine.Clone();

        PassRound(engine);
        PassRound(clone);

        StateChecksum.Compute(engine.State).ShouldBe(StateChecksum.Compute(clone.State));
    }
}

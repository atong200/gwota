namespace Gwota.Core.Tests.Abilities;

public class UnitAbilityTests
{
    private readonly Scenario _scenario = new();

    [Fact]
    public void Plain_unit_goes_to_the_chosen_row_and_ends_the_turn()
    {
        var card = _scenario.AddToHand(Seat.One, TestCards.Agile(5));
        var engine = _scenario.Build();

        engine.Play(card, RowType.Ranged);

        _scenario.One.Row(RowType.Ranged).Cards.ShouldContain(card);
        _scenario.One.Hand.ShouldNotContain(card);
        engine.State.ActiveSeat.ShouldBe(Seat.Two);
    }

    [Fact]
    public void Agile_unit_can_be_played_in_each_of_its_rows_only()
    {
        var card = _scenario.AddToHand(Seat.One, TestCards.Agile(5));
        var engine = _scenario.Build();

        engine.GetLegalCommands(Seat.One).OfType<PlayCardCommand>().Where(c => c.CardId == card.Id)
            .Select(c => c.Row).ShouldBe([RowType.Melee, RowType.Ranged], ignoreOrder: true);
        engine.Apply(new PlayCardCommand(Seat.One, card.Id, RowType.Siege)).IsSuccess.ShouldBeFalse();
    }

    [Fact]
    public void Spy_goes_to_the_opponent_side_and_draws_two()
    {
        var spy = _scenario.AddToHand(Seat.One, TestCards.Spy(4));
        var deckCards = Enumerable.Range(0, 3).Select(_ => _scenario.AddToDeck(Seat.One, TestCards.Unit(2))).ToList();
        var engine = _scenario.Build();

        engine.Play(spy);

        _scenario.Two.Row(RowType.Melee).Cards.ShouldContain(spy);
        _scenario.One.Row(RowType.Melee).Cards.ShouldBeEmpty();
        _scenario.One.Hand.ShouldContain(deckCards[0]);
        _scenario.One.Hand.ShouldContain(deckCards[1]);
        _scenario.One.Deck.ShouldBe([deckCards[2]]);
        engine.Score(Seat.Two).ShouldBe(4);
    }

    [Fact]
    public void Spy_with_short_deck_draws_what_is_left()
    {
        var spy = _scenario.AddToHand(Seat.One, TestCards.Spy());
        var last = _scenario.AddToDeck(Seat.One, TestCards.Unit(2));
        var engine = _scenario.Build();

        engine.Play(spy);

        _scenario.One.Hand.ShouldContain(last);
        _scenario.One.Deck.ShouldBeEmpty();
    }

    private CardInstance Filler(Seat seat) => _scenario.State.Player(seat).Hand.First(c => c.Definition == Scenario.FillerCard);

    [Fact]
    public void Concord_makes_its_player_then_the_opponent_draw()
    {
        var concord = _scenario.AddToHand(Seat.One, TestCards.Concord(2, strength: 3));
        var mine = Enumerable.Range(0, 3).Select(_ => _scenario.AddToDeck(Seat.One, TestCards.Unit(2))).ToList();
        var theirs = Enumerable.Range(0, 3).Select(_ => _scenario.AddToDeck(Seat.Two, TestCards.Unit(4))).ToList();
        var engine = _scenario.Build();

        var events = engine.Play(concord);

        _scenario.One.Row(RowType.Melee).Cards.ShouldBe([concord]);
        _scenario.One.Hand.ShouldBe([Filler(Seat.One), mine[0], mine[1]]);
        _scenario.Two.Hand.ShouldBe([Filler(Seat.Two), theirs[0], theirs[1]]);
        events.OfType<CardsDrawn>().Select(e => e.Seat).ShouldBe([Seat.One, Seat.Two]);
        engine.Score(Seat.One).ShouldBe(3);
        engine.State.ActiveSeat.ShouldBe(Seat.Two);
    }

    [Fact]
    public void Concord_draws_only_what_each_deck_has_left()
    {
        var concord = _scenario.AddToHand(Seat.One, TestCards.Concord(2));
        _scenario.AddToDeck(Seat.One, TestCards.Unit(2));
        var engine = _scenario.Build();

        engine.Play(concord);

        _scenario.One.Hand.Count.ShouldBe(2);
        _scenario.One.Deck.ShouldBeEmpty();
        _scenario.Two.Hand.ShouldBe([Filler(Seat.Two)]);
    }

    [Fact]
    public void Concord_revived_by_a_medic_draws_again()
    {
        var medic = _scenario.AddToHand(Seat.One, TestCards.Medic());
        var concord = _scenario.AddToDiscard(Seat.One, TestCards.Concord(1));
        _scenario.AddToDeck(Seat.One, TestCards.Unit(2));
        _scenario.AddToDeck(Seat.Two, TestCards.Unit(2));
        var engine = _scenario.Build();

        engine.Play(medic);
        engine.Choose(Seat.One, concord);

        _scenario.One.Hand.Count.ShouldBe(2);
        _scenario.Two.Hand.Count.ShouldBe(2);
    }

    [Fact]
    public void Medic_requests_a_choice_among_non_hero_units_in_discard()
    {
        var medic = _scenario.AddToHand(Seat.One, TestCards.Medic());
        var unit = _scenario.AddToDiscard(Seat.One, TestCards.Unit(5));
        _scenario.AddToDiscard(Seat.One, TestCards.Hero(10));
        _scenario.AddToDiscard(Seat.One, TestCards.Scorch());
        var engine = _scenario.Build();

        engine.Play(medic);

        engine.State.PendingChoice.ShouldNotBeNull().Options.ShouldBe([unit.Id]);
        engine.State.ActiveSeat.ShouldBe(Seat.One);
        engine.GetLegalCommands(Seat.One).ShouldBe([new ResolveChoiceCommand(Seat.One, unit.Id)]);
        engine.GetLegalCommands(Seat.Two).ShouldBeEmpty();
    }

    [Fact]
    public void Resolving_medic_choice_revives_the_unit_and_ends_the_turn()
    {
        var medic = _scenario.AddToHand(Seat.One, TestCards.Medic());
        var unit = _scenario.AddToDiscard(Seat.One, TestCards.Unit(5, RowType.Siege));
        var engine = _scenario.Build();

        engine.Play(medic);
        var events = engine.Choose(Seat.One, unit);

        _scenario.One.Row(RowType.Siege).Cards.ShouldContain(unit);
        _scenario.One.Discard.ShouldBeEmpty();
        engine.State.PendingChoice.ShouldBeNull();
        engine.State.ActiveSeat.ShouldBe(Seat.Two);
        events.OfType<CardRevived>().ShouldHaveSingleItem().Card.ShouldBe(unit);
    }

    [Fact]
    public void Medic_with_nothing_to_revive_just_ends_the_turn()
    {
        var medic = _scenario.AddToHand(Seat.One, TestCards.Medic());
        var engine = _scenario.Build();

        engine.Play(medic);

        engine.State.PendingChoice.ShouldBeNull();
        engine.State.ActiveSeat.ShouldBe(Seat.Two);
    }

    [Fact]
    public void Revived_medic_chains_into_another_choice()
    {
        var medic = _scenario.AddToHand(Seat.One, TestCards.Medic());
        var secondMedic = _scenario.AddToDiscard(Seat.One, TestCards.Medic());
        var unit = _scenario.AddToDiscard(Seat.One, TestCards.Unit(5));
        var engine = _scenario.Build();

        engine.Play(medic);
        engine.Choose(Seat.One, secondMedic);

        engine.State.PendingChoice.ShouldNotBeNull().Options.ShouldBe([unit.Id]);
        engine.Choose(Seat.One, unit);
        engine.Score(Seat.One).ShouldBe(7);
        engine.State.ActiveSeat.ShouldBe(Seat.Two);
    }

    [Fact]
    public void Revived_spy_goes_to_the_opponent_and_draws()
    {
        var medic = _scenario.AddToHand(Seat.One, TestCards.Medic());
        var spy = _scenario.AddToDiscard(Seat.One, TestCards.Spy());
        _scenario.AddToDeck(Seat.One, TestCards.Unit(2));
        _scenario.AddToDeck(Seat.One, TestCards.Unit(3));
        var engine = _scenario.Build();

        engine.Play(medic);
        engine.Choose(Seat.One, spy);

        _scenario.Two.Row(RowType.Melee).Cards.ShouldContain(spy);
        _scenario.One.Hand.Count.ShouldBe(3);
    }

    [Fact]
    public void Muster_pulls_every_group_member_from_the_deck()
    {
        var first = _scenario.AddToHand(Seat.One, TestCards.Muster(2, "creeps"));
        var meleeCopy = _scenario.AddToDeck(Seat.One, TestCards.Muster(2, "creeps"));
        var rangedCopy = _scenario.AddToDeck(Seat.One, TestCards.Muster(3, "creeps", RowType.Ranged));
        var unrelated = _scenario.AddToDeck(Seat.One, TestCards.Unit(9));
        var engine = _scenario.Build();

        var events = engine.Play(first);

        _scenario.One.Row(RowType.Melee).Cards.ShouldBe([first, meleeCopy]);
        _scenario.One.Row(RowType.Ranged).Cards.ShouldBe([rangedCopy]);
        _scenario.One.Deck.ShouldBe([unrelated]);
        events.OfType<CardsMustered>().ShouldHaveSingleItem().Cards.Count.ShouldBe(2);
    }

    [Fact]
    public void Muster_does_not_pull_from_hand()
    {
        var first = _scenario.AddToHand(Seat.One, TestCards.Muster(2, "creeps"));
        var inHand = _scenario.AddToHand(Seat.One, TestCards.Muster(2, "creeps"));
        var engine = _scenario.Build();

        engine.Play(first);

        _scenario.One.Hand.ShouldContain(inHand);
    }

    [Fact]
    public void Mustered_agile_card_follows_the_played_row_when_possible()
    {
        var first = _scenario.AddToHand(Seat.One, TestCards.Muster(2, "pack", RowType.Ranged));
        var agile = _scenario.AddToDeck(Seat.One, TestCards.Muster(2, "pack") with { Id = "pack_agile", Rows = [RowType.Melee, RowType.Ranged] });
        var engine = _scenario.Build();

        engine.Play(first);

        _scenario.One.Row(RowType.Ranged).Cards.ShouldContain(agile);
    }

    [Fact]
    public void Scorch_destroys_the_strongest_units_on_both_sides_including_ties()
    {
        var scorcher = _scenario.AddToHand(Seat.One, TestCards.WithAbility(4, UnitAbility.Scorch));
        var enemyStrong = _scenario.AddToBoard(Seat.Two, RowType.Ranged, TestCards.Unit(7, RowType.Ranged));
        var ownStrong = _scenario.AddToBoard(Seat.One, RowType.Siege, TestCards.Unit(7, RowType.Siege));
        var weak = _scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Unit(2));
        var hero = _scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Hero(9));
        var engine = _scenario.Build();

        engine.Play(scorcher);

        _scenario.Two.Discard.ShouldBe([enemyStrong]);
        _scenario.One.Discard.ShouldBe([ownStrong]);
        _scenario.Two.Row(RowType.Melee).Cards.ShouldBe([weak, hero]);
        _scenario.One.Row(RowType.Melee).Cards.ShouldBe([scorcher]);
    }

    [Fact]
    public void Scorch_has_no_row_threshold()
    {
        var scorcher = _scenario.AddToHand(Seat.One, TestCards.WithAbility(1, UnitAbility.Scorch));
        var lone = _scenario.AddToBoard(Seat.Two, RowType.Siege, TestCards.Unit(3, RowType.Siege));
        var engine = _scenario.Build();

        engine.Play(scorcher);

        _scenario.Two.Discard.ShouldBe([lone]);
    }

    [Fact]
    public void Scorch_destroys_its_own_card_when_it_is_the_strongest()
    {
        var scorcher = _scenario.AddToHand(Seat.One, TestCards.WithAbility(8, UnitAbility.Scorch));
        var other = _scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Unit(5));
        var engine = _scenario.Build();

        engine.Play(scorcher);

        _scenario.One.Discard.ShouldBe([scorcher]);
        _scenario.Two.Row(RowType.Melee).Cards.ShouldBe([other]);
    }

    [Fact]
    public void Thundergods_wrath_destroys_every_weak_non_hero_unit_on_both_sides()
    {
        var zeus = _scenario.AddToHand(Seat.One, TestCards.Thundergod(threshold: 2));
        var ownWeak = _scenario.AddToBoard(Seat.One, RowType.Melee, TestCards.Unit(2));
        var ownStrong = _scenario.AddToBoard(Seat.One, RowType.Melee, TestCards.Unit(3));
        var enemyWeak = _scenario.AddToBoard(Seat.Two, RowType.Siege, TestCards.Unit(1, RowType.Siege));
        var enemyZero = _scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Unit(0));
        var weakHero = _scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Hero(1));
        var engine = _scenario.Build();

        var events = engine.Play(zeus);

        _scenario.One.Discard.ShouldBe([ownWeak]);
        _scenario.Two.Discard.ShouldBe([enemyZero, enemyWeak], ignoreOrder: true);
        _scenario.One.Row(RowType.Melee).Cards.ShouldBe([ownStrong]);
        _scenario.One.Row(RowType.Ranged).Cards.ShouldBe([zeus]);
        _scenario.Two.Row(RowType.Melee).Cards.ShouldBe([weakHero]);
        events.OfType<CardsDestroyed>().Single().Cards.Count.ShouldBe(3);
    }

    [Fact]
    public void Thundergods_wrath_uses_current_strength()
    {
        var zeus = _scenario.AddToHand(Seat.One, TestCards.Thundergod(threshold: 2));
        _scenario.AddWeather(TestCards.Weather(RowType.Siege));
        var frozen = _scenario.AddToBoard(Seat.Two, RowType.Siege, TestCards.Unit(8, RowType.Siege));
        _scenario.SetHorn(Seat.Two, RowType.Melee);
        var horned = _scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Unit(2));
        var engine = _scenario.Build();

        engine.Play(zeus);

        _scenario.Two.Discard.ShouldBe([frozen]);
        _scenario.Two.Row(RowType.Melee).Cards.ShouldBe([horned]);
    }

    [Fact]
    public void Thundergods_wrath_does_nothing_without_weak_units()
    {
        var zeus = _scenario.AddToHand(Seat.One, TestCards.Thundergod(threshold: 2));
        _scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Unit(5));
        var engine = _scenario.Build();

        var events = engine.Play(zeus);

        events.OfType<CardsDestroyed>().ShouldBeEmpty();
        _scenario.Two.Discard.ShouldBeEmpty();
    }

    [Fact]
    public void Spy_draws_only_up_to_the_hand_limit()
    {
        _scenario.FillHand(Seat.One, MatchRules.Classic.MaxHandSize - 1);

        var spy = _scenario.AddToHand(Seat.One, TestCards.Spy());
        var deckCards = Enumerable.Range(0, 3).Select(_ => _scenario.AddToDeck(Seat.One, TestCards.Unit(2))).ToList();
        var engine = _scenario.Build();

        engine.Play(spy);

        _scenario.One.Hand.Count.ShouldBe(MatchRules.Classic.MaxHandSize);
        _scenario.One.Deck.ShouldBe([deckCards[1], deckCards[2]]);
    }

    [Fact]
    public void Spell_steal_takes_the_top_card_of_the_opponent_deck_and_makes_it_yours()
    {
        var stealer = _scenario.AddToHand(Seat.One, TestCards.Stealer());
        var top = _scenario.AddToDeck(Seat.Two, TestCards.Unit(6));
        var next = _scenario.AddToDeck(Seat.Two, TestCards.Unit(2));
        var engine = _scenario.Build();

        var events = engine.Play(stealer);

        var stolen = _scenario.One.Hand.Where(c => c.Id == top.Id).ShouldHaveSingleItem();
        stolen.Owner.ShouldBe(Seat.One);
        stolen.Definition.ShouldBe(top.Definition);
        _scenario.Two.Deck.ShouldBe([next]);
        _scenario.Two.Hand.ShouldBe([Filler(Seat.Two)]);
        events.OfType<CardStolen>().ShouldHaveSingleItem().ShouldBe(new CardStolen(Seat.One, stealer, top.Id));
        events.OfType<CardsDrawn>().ShouldBeEmpty();
        engine.State.ActiveSeat.ShouldBe(Seat.Two);
    }

    [Fact]
    public void A_stolen_card_goes_to_the_thief_discard_pile()
    {
        var stealer = _scenario.AddToHand(Seat.One, TestCards.Stealer());
        var top = _scenario.AddToDeck(Seat.Two, TestCards.Unit(6));
        var engine = _scenario.Build();

        engine.Play(stealer);
        engine.Pass(Seat.Two);
        engine.Play(_scenario.One.Hand.Single(c => c.Id == top.Id));
        engine.Pass(Seat.One);

        _scenario.One.Discard.Select(c => c.Id).ShouldContain(top.Id);
        _scenario.Two.Discard.Select(c => c.Id).ShouldNotContain(top.Id);
    }

    [Fact]
    public void Spell_steal_does_nothing_when_the_opponent_deck_is_empty()
    {
        var stealer = _scenario.AddToHand(Seat.One, TestCards.Stealer());
        var engine = _scenario.Build();

        var events = engine.Play(stealer);

        events.OfType<CardStolen>().ShouldBeEmpty();
        _scenario.One.Hand.ShouldBe([Filler(Seat.One)]);
    }

    [Fact]
    public void Spell_steal_does_nothing_when_the_hand_is_full()
    {
        _scenario.FillHand(Seat.One, MatchRules.Classic.MaxHandSize);
        var stealer = _scenario.AddToHand(Seat.One, TestCards.Stealer());
        var top = _scenario.AddToDeck(Seat.Two, TestCards.Unit(6));
        var engine = _scenario.Build();

        var events = engine.Play(stealer);

        events.OfType<CardStolen>().ShouldBeEmpty();
        _scenario.Two.Deck.ShouldBe([top]);
        _scenario.One.Hand.Count.ShouldBe(MatchRules.Classic.MaxHandSize);
    }

    [Fact]
    public void Summon_plays_every_copy_of_its_target_from_the_deck_only()
    {
        var ward = TestCards.Unit(2, RowType.Ranged, "ward");
        var summoner = _scenario.AddToHand(Seat.One, TestCards.Summoner(ward));
        var wards = Enumerable.Range(0, 3).Select(_ => _scenario.AddToDeck(Seat.One, ward)).ToList();
        var unrelated = _scenario.AddToDeck(Seat.One, TestCards.Unit(2, RowType.Ranged));
        var inHand = _scenario.AddToHand(Seat.One, ward);
        var engine = _scenario.Build();

        var events = engine.Play(summoner);

        _scenario.One.Row(RowType.Ranged).Cards.ShouldBe([summoner, .. wards]);
        _scenario.One.Deck.ShouldBe([unrelated]);
        _scenario.One.Hand.ShouldContain(inHand);
        var summoned = events.OfType<CardsSummoned>().ShouldHaveSingleItem();
        summoned.Summoner.ShouldBe(summoner);
        summoned.Cards.ShouldBe(wards);
        engine.Score(Seat.One).ShouldBe(4 + (3 * 2));
        engine.State.ActiveSeat.ShouldBe(Seat.Two);
    }

    [Fact]
    public void Summon_with_no_target_left_in_the_deck_does_nothing_more()
    {
        var ward = TestCards.Unit(2, RowType.Ranged, "ward");
        var summoner = _scenario.AddToHand(Seat.One, TestCards.Summoner(ward));
        _scenario.AddToDiscard(Seat.One, ward);
        var engine = _scenario.Build();

        var events = engine.Play(summoner);

        _scenario.One.Row(RowType.Ranged).Cards.ShouldBe([summoner]);
        events.OfType<CardsSummoned>().ShouldBeEmpty();
    }

    [Fact]
    public void Summoned_cards_land_on_their_own_row_when_the_summoner_row_is_not_theirs()
    {
        var catapult = TestCards.Unit(3, RowType.Siege, "catapult");
        var summoner = _scenario.AddToHand(Seat.One, TestCards.Summoner(catapult));
        var summoned = _scenario.AddToDeck(Seat.One, catapult);
        var engine = _scenario.Build();

        engine.Play(summoner);

        _scenario.One.Row(RowType.Siege).Cards.ShouldBe([summoned]);
    }

    [Fact]
    public void Duplicate_adds_a_new_copy_in_the_same_row_that_does_not_duplicate_again()
    {
        var duplicator = _scenario.AddToHand(Seat.One, TestCards.Duplicator());
        var nextId = _scenario.State.NextInstanceId;
        var engine = _scenario.Build();

        var events = engine.Play(duplicator);

        var row = _scenario.One.Row(RowType.Ranged).Cards;
        row.Count.ShouldBe(2);
        var copy = row[1];
        copy.Id.ShouldBe(nextId);
        copy.Definition.ShouldBe(duplicator.Definition);
        copy.Owner.ShouldBe(Seat.One);
        copy.Copy.ShouldBe(duplicator.Copy + 1);
        events.OfType<CardDuplicated>().ShouldHaveSingleItem().ShouldBe(new CardDuplicated(Seat.One, duplicator, copy));
        engine.State.FindCard(copy.Id).ShouldBe(copy);
        engine.Score(Seat.One).ShouldBe(8);
        engine.State.ActiveSeat.ShouldBe(Seat.Two);
    }

    [Fact]
    public void Duplicated_copies_go_to_the_discard_pile_at_round_end()
    {
        var duplicator = _scenario.AddToHand(Seat.One, TestCards.Duplicator());
        var engine = _scenario.Build();

        engine.Play(duplicator);
        engine.Pass(Seat.Two);
        engine.Pass(Seat.One);

        _scenario.One.Discard.Count(c => c.Definition == duplicator.Definition).ShouldBe(2);
        _scenario.One.Rows.ShouldAllBe(r => r.Cards.Count == 0);
    }

    [Fact]
    public void A_non_hero_duplicator_revived_by_a_medic_duplicates_again()
    {
        var medic = _scenario.AddToHand(Seat.One, TestCards.Medic());
        var duplicator = _scenario.AddToDiscard(Seat.One, TestCards.Duplicator(hero: false));
        var engine = _scenario.Build();

        engine.Play(medic);
        engine.Choose(Seat.One, duplicator);

        _scenario.One.Row(RowType.Ranged).Cards.Count(c => c.Definition == duplicator.Definition).ShouldBe(2);
    }

    [Fact]
    public void Duplicate_is_deterministic_across_engine_clones()
    {
        var duplicator = _scenario.AddToHand(Seat.One, TestCards.Duplicator());
        var engine = _scenario.Build();
        var clone = engine.Clone();

        engine.Play(duplicator);
        clone.Play(duplicator);

        StateChecksum.Compute(clone.State).ShouldBe(StateChecksum.Compute(engine.State));
        clone.State.Player(Seat.One).Row(RowType.Ranged).Cards.Select(c => c.Id)
            .ShouldBe(engine.State.Player(Seat.One).Row(RowType.Ranged).Cards.Select(c => c.Id));
    }
}

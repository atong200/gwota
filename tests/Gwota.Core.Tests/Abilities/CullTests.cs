namespace Gwota.Core.Tests.Abilities;

public class CullTests
{
    private readonly Scenario _scenario = new();

    [Fact]
    public void Cull_destroys_every_enemy_unit_tied_for_the_weakest_strength_within_the_limit()
    {
        var culler = _scenario.AddToHand(Seat.One, TestCards.Culler(limit: 2));
        var ownWeak = _scenario.AddToBoard(Seat.One, RowType.Melee, TestCards.Unit(1));
        var weakA = _scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Unit(2));
        var weakB = _scenario.AddToBoard(Seat.Two, RowType.Siege, TestCards.Unit(2, RowType.Siege));
        var strong = _scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Unit(3));
        var weakerHero = _scenario.AddToBoard(Seat.Two, RowType.Ranged, TestCards.Hero(1, RowType.Ranged));
        var engine = _scenario.Build();

        var events = engine.Play(culler);

        _scenario.Two.Discard.ShouldBe([weakA, weakB], ignoreOrder: true);
        _scenario.Two.BoardCards.ShouldBe([strong, weakerHero], ignoreOrder: true);
        _scenario.One.BoardCards.ShouldBe([ownWeak, culler], ignoreOrder: true);
        events.OfType<CardsDestroyed>().ShouldHaveSingleItem().Cards.ShouldBe([weakA, weakB], ignoreOrder: true);
    }

    [Fact]
    public void Cull_does_nothing_when_the_weakest_enemy_is_above_the_limit()
    {
        var culler = _scenario.AddToHand(Seat.One, TestCards.Culler(limit: 2));
        _scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Unit(3));
        var engine = _scenario.Build();

        var events = engine.Play(culler);

        events.OfType<CardsDestroyed>().ShouldBeEmpty();
        _scenario.Two.Discard.ShouldBeEmpty();
    }

    [Fact]
    public void Cull_without_a_limit_destroys_the_weakest_enemy_whatever_its_strength()
    {
        var culler = _scenario.AddToHand(Seat.One, TestCards.Culler());
        var weakest = _scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Unit(8));
        _scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Unit(9));
        var engine = _scenario.Build();

        engine.Play(culler);

        _scenario.Two.Discard.ShouldBe([weakest]);
    }

    [Fact]
    public void Cull_uses_current_strength()
    {
        var culler = _scenario.AddToHand(Seat.One, TestCards.Culler(limit: 2));
        _scenario.AddWeather(TestCards.Weather(RowType.Siege));
        var frozen = _scenario.AddToBoard(Seat.Two, RowType.Siege, TestCards.Unit(8, RowType.Siege));
        _scenario.SetHorn(Seat.Two, RowType.Melee);
        _scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Unit(1));
        var engine = _scenario.Build();

        engine.Play(culler);

        _scenario.Two.Discard.ShouldBe([frozen]);
    }

    [Fact]
    public void Cull_does_nothing_against_an_empty_board_or_heroes_only()
    {
        var culler = _scenario.AddToHand(Seat.One, TestCards.Culler());
        var hero = _scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Hero(1));
        var engine = _scenario.Build();

        var events = engine.Play(culler);

        events.OfType<CardsDestroyed>().ShouldBeEmpty();
        _scenario.Two.BoardCards.ShouldBe([hero]);
    }

    [Fact]
    public void Cull_can_hit_your_own_spy_on_the_enemy_side()
    {
        var culler = _scenario.AddToHand(Seat.One, TestCards.Culler(limit: 2));
        var ownSpy = _scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Spy(1), owner: Seat.One);
        _scenario.AddToBoard(Seat.Two, RowType.Melee, TestCards.Unit(4));
        var engine = _scenario.Build();

        engine.Play(culler);

        _scenario.One.Discard.ShouldBe([ownSpy]);
    }
}

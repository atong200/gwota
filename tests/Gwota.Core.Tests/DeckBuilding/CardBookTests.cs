using Gwota.Core.DeckBuilding;

namespace Gwota.Core.Tests.DeckBuilding;

public class CardBookTests
{
    private static CardBook Book(int realmsUnits = 3, int pageSize = CardBook.DefaultPageSize) =>
        CardBook.ForDeck(DeckBuildingData.Create(realmsUnits).Cards.Values, Faction.Realms, pageSize);

    [Fact]
    public void Faction_tab_shows_only_the_deck_faction_heroes_then_strongest_first()
    {
        var book = Book();

        book.Tabs.ShouldBe([Faction.Realms, Faction.Neutral]);
        book.Tab.ShouldBe(Faction.Realms);
        book.CurrentPage.Select(c => c.Id).ShouldBe(["realms_hero", "realms_3", "realms_2", "realms_1"]);
    }

    [Fact]
    public void Units_and_specials_are_separate_chapters_each_starting_on_a_new_page()
    {
        var book = Book();

        book.Tab = Faction.Neutral;

        book.PageCount.ShouldBe(2);
        book.Section.ShouldBe(BookSection.Units);
        book.CurrentPage.Select(c => c.Id).ShouldBe(["neutral_agile", "neutral_2", "neutral_1"]);
        book.NextPage().ShouldBeTrue();
        book.Section.ShouldBe(BookSection.Specials);
        book.CurrentPage.Select(c => c.Id).ShouldBe(["horn", "scorch"]);
        book.Matching.Select(c => c.Id).ShouldBe(["neutral_agile", "neutral_2", "neutral_1", "horn", "scorch"]);
    }

    [Fact]
    public void Paging_runs_from_the_last_unit_page_into_the_specials_and_back()
    {
        var book = Book(realmsUnits: 10, pageSize: 4);
        book.Tab = Faction.Neutral;
        book.Tab = Faction.Realms;

        book.FirstPageOf(BookSection.Units).ShouldBe(0);
        book.FirstPageOf(BookSection.Specials).ShouldBe(3);
        book.GoTo(2).ShouldBeTrue();
        book.Section.ShouldBe(BookSection.Units);
        book.CurrentPage.Count.ShouldBe(3);

        book.NextPage().ShouldBeTrue();
        book.Section.ShouldBe(BookSection.Specials);
        book.HasNextPage.ShouldBeFalse();
        book.PreviousPage().ShouldBeTrue();
        book.Page.ShouldBe(2);
        book.Section.ShouldBe(BookSection.Units);
    }

    [Fact]
    public void An_empty_chapter_still_has_one_empty_page()
    {
        var book = Book();

        book.CardsIn(BookSection.Specials).ShouldBeEmpty();
        book.PageCount.ShouldBe(2);
        book.OpenSection(BookSection.Specials).ShouldBeTrue();

        book.Page.ShouldBe(1);
        book.Section.ShouldBe(BookSection.Specials);
        book.CurrentPage.ShouldBeEmpty();
        book.NextPage().ShouldBeFalse();
    }

    [Fact]
    public void Opening_a_chapter_jumps_to_its_first_page_and_reports_when_already_there()
    {
        var book = Book(realmsUnits: 10, pageSize: 4);
        book.Tab = Faction.Neutral;

        book.OpenSection(BookSection.Specials).ShouldBeTrue();
        book.OpenSection(BookSection.Specials).ShouldBeFalse();
        book.OpenSection(BookSection.Units).ShouldBeTrue();
        book.Page.ShouldBe(0);
    }

    [Fact]
    public void Other_faction_cards_never_appear()
    {
        var book = Book();

        book.Matching.ShouldNotContain(c => c.Faction == Faction.Abyss);
        book.Tab = Faction.Neutral;
        book.Matching.ShouldNotContain(c => c.Faction == Faction.Abyss);
    }

    [Theory]
    [InlineData(BookFilter.Melee, new[] { "neutral_agile" })]
    [InlineData(BookFilter.Ranged, new[] { "neutral_2", "neutral_1" })]
    [InlineData(BookFilter.Siege, new[] { "neutral_agile" })]
    [InlineData(BookFilter.All, new[] { "neutral_agile", "neutral_2", "neutral_1" })]
    public void Filters_narrow_units_to_a_row_and_agile_cards_show_under_each_of_their_rows(BookFilter filter, string[] expected)
    {
        var book = Book();
        book.Tab = Faction.Neutral;

        book.Filter = filter;

        book.CardsIn(BookSection.Units).Select(c => c.Id).ShouldBe(expected);
        book.CardsIn(BookSection.Specials).Select(c => c.Id).ShouldBe(["horn", "scorch"]);
    }

    [Theory]
    [InlineData(BookFilter.Melee)]
    [InlineData(BookFilter.Ranged)]
    [InlineData(BookFilter.Siege)]
    public void Specials_match_every_filter(BookFilter filter) =>
        CardBook.Matches(DeckBuildingData.Create().Cards["horn"], filter).ShouldBeTrue();

    [Fact]
    public void Section_of_a_card_is_units_or_specials()
    {
        var cards = DeckBuildingData.Create().Cards;

        CardBook.SectionOf(cards["neutral_1"]).ShouldBe(BookSection.Units);
        CardBook.SectionOf(cards["scorch"]).ShouldBe(BookSection.Specials);
    }

    [Fact]
    public void Cards_are_split_into_pages()
    {
        var book = Book(realmsUnits: 10);

        book.PageCount.ShouldBe(3);
        book.CurrentPage.Count.ShouldBe(10);
        book.HasPreviousPage.ShouldBeFalse();
        book.NextPage().ShouldBeTrue();
        book.Page.ShouldBe(1);
        book.CurrentPage.Count.ShouldBe(1);
        book.NextPage().ShouldBeTrue();
        book.HasNextPage.ShouldBeFalse();
        book.NextPage().ShouldBeFalse();
        book.Page.ShouldBe(2);
    }

    [Fact]
    public void Changing_tab_or_filter_returns_to_the_first_page()
    {
        var book = Book(realmsUnits: 10);
        book.NextPage();

        book.Filter = BookFilter.Melee;

        book.Page.ShouldBe(0);
        book.NextPage();
        book.Tab = Faction.Neutral;
        book.Page.ShouldBe(0);
    }

    [Fact]
    public void A_filter_matching_no_unit_still_leaves_one_empty_unit_page()
    {
        var book = Book();

        book.Filter = BookFilter.Ranged;

        book.CardsIn(BookSection.Units).ShouldBeEmpty();
        book.PageCount.ShouldBe(2);
        book.CurrentPage.ShouldBeEmpty();
        book.PreviousPage().ShouldBeFalse();
    }

    [Fact]
    public void Neutral_is_not_a_deck_faction() =>
        Should.Throw<ArgumentException>(() => CardBook.ForDeck([], Faction.Neutral));

    [Fact]
    public void The_collection_has_a_tab_per_faction_then_neutral()
    {
        var book = CardBook.ForCollection(DeckBuildingData.Create().Cards.Values);

        book.Tabs.ShouldBe([Faction.Realms, Faction.Abyss, Faction.Horde, Faction.Neutral]);
        book.Tab.ShouldBe(Faction.Realms);
        book.Tab = Faction.Abyss;
        book.Matching.Select(c => c.Id).ShouldBe(["abyss_1"]);
    }

    [Fact]
    public void Heroes_come_before_stronger_regular_units()
    {
        var cards = new[]
        {
            TestCards.Unit(12, RowType.Melee, "big", Faction.Realms),
            TestCards.Unit(8, RowType.Melee, "hero", Faction.Realms, hero: true),
        };

        CardBook.ForDeck(cards, Faction.Realms).Matching.Select(c => c.Id).ShouldBe(["hero", "big"]);
    }

    [Fact]
    public void A_deck_book_cannot_open_another_faction_tab()
    {
        var book = Book();

        Should.Throw<ArgumentOutOfRangeException>(() => book.Tab = Faction.Abyss);
        book.Tab.ShouldBe(Faction.Realms);
    }

    [Theory]
    [InlineData(new Faction[0])]
    [InlineData(new[] { Faction.Realms, Faction.Realms })]
    public void Tabs_must_be_non_empty_and_distinct(Faction[] tabs) =>
        Should.Throw<ArgumentException>(() => new CardBook([], tabs));
}

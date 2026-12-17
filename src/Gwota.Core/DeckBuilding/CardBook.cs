namespace Gwota.Core.DeckBuilding;

/// <summary>Narrows the units chapter to one combat row (agile cards appear under each of their rows).</summary>
public enum BookFilter
{
    All,
    Melee,
    Ranged,
    Siege,
}

/// <summary>A chapter of a faction tab; each one starts on a new page, in this order.</summary>
public enum BookSection
{
    Units,
    Specials,
}

/// <summary>
/// The deck builder's paged collection: one tab per faction, split into chapters (<see cref="BookSection"/>) paged
/// continuously; an empty chapter still has one page. The row filter applies to units only. Changing tab or filter
/// goes back to page one. Order within a chapter: heroes, then other units, each strongest first; ties by name.
/// </summary>
public sealed class CardBook
{
    public const int DefaultPageSize = 10;

    private readonly List<CardDefinition> _cards;
    private readonly Dictionary<BookSection, List<CardDefinition>> _sections = [];
    private readonly Dictionary<BookSection, int> _sectionStarts = [];
    private Faction _tab;
    private BookFilter _filter;

    public CardBook(IEnumerable<CardDefinition> cards, IReadOnlyList<Faction> tabs, int pageSize = DefaultPageSize)
    {
        ArgumentNullException.ThrowIfNull(cards);
        ArgumentNullException.ThrowIfNull(tabs);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);
        if (tabs.Count == 0 || tabs.Distinct().Count() != tabs.Count)
        {
            throw new ArgumentException("A book needs at least one tab, without duplicates.", nameof(tabs));
        }

        Tabs = tabs.ToList();
        PageSize = pageSize;
        _tab = Tabs[0];
        _cards = cards
            .Where(c => Tabs.Contains(c.Faction))
            .OrderByDescending(c => c.IsHero)
            .ThenByDescending(c => c.IsUnit ? c.Strength : 0)
            .ThenBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(c => c.Id, StringComparer.Ordinal)
            .ToList();
        Refresh();
    }

    /// <summary>The whole collection: every playable faction, then Neutral.</summary>
    public static CardBook ForCollection(IEnumerable<CardDefinition> cards, int pageSize = DefaultPageSize) =>
        new(cards, [.. Enum.GetValues<Faction>().Where(f => f != Faction.Neutral), Faction.Neutral], pageSize);

    /// <summary>The cards a deck of <paramref name="faction"/> may use: its faction, then Neutral.</summary>
    public static CardBook ForDeck(IEnumerable<CardDefinition> cards, Faction faction, int pageSize = DefaultPageSize)
    {
        if (faction == Faction.Neutral)
        {
            throw new ArgumentException("A deck faction cannot be Neutral.", nameof(faction));
        }

        return new(cards, [faction, Faction.Neutral], pageSize);
    }

    /// <summary>The bookmark tabs, in display order.</summary>
    public IReadOnlyList<Faction> Tabs { get; }
    public int PageSize { get; }

    /// <summary>The open tab; must be one of <see cref="Tabs"/>.</summary>
    public Faction Tab
    {
        get => _tab;
        set
        {
            if (!Tabs.Contains(value))
            {
                throw new ArgumentOutOfRangeException(nameof(value), value, "This book has no such tab.");
            }

            _tab = value;
            Refresh();
        }
    }

    public BookFilter Filter
    {
        get => _filter;
        set
        {
            _filter = value;
            Refresh();
        }
    }

    /// <summary>Zero-based index of the current page across every chapter, always within <c>[0, PageCount - 1]</c>.</summary>
    public int Page { get; private set; }

    /// <summary>Number of pages of the current tab, every chapter included (each chapter has at least one page).</summary>
    public int PageCount { get; private set; }

    /// <summary>The chapter the current page belongs to.</summary>
    public BookSection Section => SectionAt(Page);

    /// <summary>Every card of the current tab matching the filter, chapter by chapter, in book order.</summary>
    public IReadOnlyList<CardDefinition> Matching => Sections.SelectMany(s => _sections[s]).ToList();

    public IReadOnlyList<CardDefinition> CurrentPage =>
        _sections[Section].Skip((Page - _sectionStarts[Section]) * PageSize).Take(PageSize).ToList();

    public bool HasPreviousPage => Page > 0;

    public bool HasNextPage => Page < PageCount - 1;

    private static IReadOnlyList<BookSection> Sections { get; } = Enum.GetValues<BookSection>();

    /// <summary>The cards <paramref name="section"/> shows for the current tab and filter.</summary>
    public IReadOnlyList<CardDefinition> CardsIn(BookSection section) => _sections[section];

    /// <summary>Index of the first page of <paramref name="section"/>.</summary>
    public int FirstPageOf(BookSection section) => _sectionStarts[section];

    public bool NextPage() => GoTo(Page + 1);

    public bool PreviousPage() => GoTo(Page - 1);

    /// <summary>Jumps to the first page of <paramref name="section"/>; false if already there.</summary>
    public bool OpenSection(BookSection section) => GoTo(FirstPageOf(section));

    /// <summary>Moves to <paramref name="page"/> if it exists; returns false (and stays put) otherwise.</summary>
    public bool GoTo(int page)
    {
        if (page < 0 || page >= PageCount || page == Page)
        {
            return false;
        }

        Page = page;
        return true;
    }

    public static BookSection SectionOf(CardDefinition card)
    {
        ArgumentNullException.ThrowIfNull(card);
        return card.IsUnit ? BookSection.Units : BookSection.Specials;
    }

    /// <summary>Whether a unit belongs under <paramref name="filter"/>; specials are never filtered.</summary>
    public static bool Matches(CardDefinition card, BookFilter filter)
    {
        ArgumentNullException.ThrowIfNull(card);
        return !card.IsUnit || filter switch
        {
            BookFilter.All => true,
            BookFilter.Melee => card.Rows.Contains(RowType.Melee),
            BookFilter.Ranged => card.Rows.Contains(RowType.Ranged),
            BookFilter.Siege => card.Rows.Contains(RowType.Siege),
            _ => throw new ArgumentOutOfRangeException(nameof(filter), filter, null),
        };
    }

    private BookSection SectionAt(int page) => Sections.Last(s => _sectionStarts[s] <= page);

    private void Refresh()
    {
        var start = 0;
        foreach (var section in Sections)
        {
            var cards = _cards.Where(c => c.Faction == _tab && SectionOf(c) == section && Matches(c, _filter)).ToList();
            _sections[section] = cards;
            _sectionStarts[section] = start;
            start += Math.Max(1, (cards.Count + PageSize - 1) / PageSize);
        }

        PageCount = start;
        Page = 0;
    }
}

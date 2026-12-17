using Gwota.Core.Data;
using Gwota.Core.Presentation;

namespace Gwota.Core.Tests.Presentation;

public class CardGlyphsTests
{
    [Fact]
    public void Every_unit_ability_has_a_glyph()
    {
        foreach (var ability in Enum.GetValues<UnitAbility>())
        {
            Enum.IsDefined(CardGlyphs.Of(ability)).ShouldBeTrue();
        }
    }

    [Theory]
    [InlineData(UnitAbility.Summon)]
    [InlineData(UnitAbility.Duplicate)]
    [InlineData(UnitAbility.ThundergodsWrath)]
    [InlineData(UnitAbility.SpellSteal)]
    public void Rare_abilities_share_the_special_glyph(UnitAbility ability) =>
        CardGlyphs.Of(ability).ShouldBe(AbilityGlyph.Special);

    [Fact]
    public void Common_abilities_each_have_their_own_glyph()
    {
        var common = Enum.GetValues<UnitAbility>().Where(a => CardGlyphs.Of(a) != AbilityGlyph.Special).ToList();

        common.Select(CardGlyphs.Of).Distinct().Count().ShouldBe(common.Count);
    }

    [Fact]
    public void A_unit_lists_its_glyphs_in_ability_order() =>
        CardGlyphs.For(TestCards.Turncoat(extra: UnitAbility.Spy)).ShouldBe([AbilityGlyph.Turncoat, AbilityGlyph.Spy]);

    [Fact]
    public void Two_rare_abilities_show_one_special_glyph()
    {
        var card = TestCards.Unit(3) with { Abilities = [UnitAbility.Duplicate, UnitAbility.Medic, UnitAbility.ThundergodsWrath] };

        CardGlyphs.For(card).ShouldBe([AbilityGlyph.Special, AbilityGlyph.Medic]);
    }

    [Fact]
    public void Heroes_show_their_ability_glyphs_and_plain_units_none()
    {
        CardGlyphs.For(TestCards.Summoner(TestCards.Unit(2))).ShouldBe([AbilityGlyph.Special]);
        CardGlyphs.For(TestCards.Unit(5)).ShouldBeEmpty();
    }

    [Fact]
    public void Special_cards_have_no_ability_glyphs_and_units_no_effect_glyph()
    {
        CardGlyphs.For(TestCards.Scorch()).ShouldBeEmpty();
        CardGlyphs.ForSpecial(TestCards.Unit(5)).ShouldBeNull();
    }

    [Fact]
    public void Every_special_card_has_an_effect_glyph()
    {
        CardGlyphs.ForSpecial(TestCards.Horn()).ShouldBe(SpecialGlyph.Horn);
        CardGlyphs.ForSpecial(TestCards.Scorch()).ShouldBe(SpecialGlyph.Scorch);
        CardGlyphs.ForSpecial(TestCards.Decoy()).ShouldBe(SpecialGlyph.Decoy);
        CardGlyphs.ForSpecial(TestCards.ClearWeather()).ShouldBe(SpecialGlyph.ClearWeather);
    }

    [Theory]
    [InlineData(SpecialGlyph.Frost, RowType.Melee)]
    [InlineData(SpecialGlyph.Fog, RowType.Ranged)]
    [InlineData(SpecialGlyph.Rain, RowType.Siege)]
    [InlineData(SpecialGlyph.Storm, RowType.Ranged, RowType.Siege)]
    [InlineData(SpecialGlyph.Storm, RowType.Melee, RowType.Ranged, RowType.Siege)]
    public void Weather_glyph_follows_its_rows(SpecialGlyph expected, params RowType[] rows) =>
        CardGlyphs.ForSpecial(TestCards.Weather(rows)).ShouldBe(expected);

    [Fact]
    public void Every_shipped_card_maps_to_glyphs()
    {
        foreach (var card in GameDataLoader.Load(new FileSystemDataSource(RepoPaths.GameData)).Cards.Values)
        {
            if (card.IsSpecial)
            {
                CardGlyphs.ForSpecial(card).ShouldNotBeNull(card.Id);
            }
            else
            {
                CardGlyphs.For(card).Count.ShouldBe(card.Abilities.Select(CardGlyphs.Of).Distinct().Count(), card.Id);
            }
        }
    }
}

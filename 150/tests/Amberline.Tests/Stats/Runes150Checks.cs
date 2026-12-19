using Amberline.Core;
using Amberline.Data;
using Amberline.Tests.Core;

namespace Amberline.Tests;

/// <summary>The rune records 1.0.0.150 adds to the 1.0.0.132 set (150/src/Amberline/Data/RuneData.cs).</summary>
public static class Runes150Checks
{
    /// <summary>
    /// DATA/Items 5400-5418 ship in the 1.0.0.150 game and the 2012 wiki lists them with the ordinary runes (pages "Quintessence" and
    /// "Mark (runes)"): they are regular runes on this line. 8035 (Greater Quintessence of Studio Rumble) is an event record.
    /// </summary>
    [Check("runes.150-records-5400-to-5418-are-regular-runes")]
    public static void LateRecordsAreRegular()
    {
        var catalog = new RuneCatalog();
        var late = Enumerable.Range(RuneCatalog.FirstLateRuneId, 19).ToArray();
        TestAssert.Equal(5418, RuneCatalog.LastLateRuneId);
        TestAssert.True(late.All(catalog.IsRegular), "the 19 records are regular runes");
        TestAssert.Equal(late, catalog.All.Select(rune => rune.Id).Where(id => id >= 5400).ToArray(), "they are listed after the 132 ones");
        TestAssert.True(Enumerable.Range(5375, 25).All(id => !catalog.Contains(id)), "nothing ships between 5375 and 5399");
        TestAssert.Equal("Greater Mark of Destruction", catalog.Get(5402)!.DisplayName);
        TestAssert.Equal((RuneColor.Red, RuneTier.Three), (catalog.Get(5402)!.Color, catalog.Get(5402)!.Tier));
        TestAssert.Equal((RuneColor.Yellow, RuneTier.Three), (catalog.Get(5403)!.Color, catalog.Get(5403)!.Tier));
        TestAssert.Equal((RuneColor.Yellow, RuneTier.One), (catalog.Get(5413)!.Color, catalog.Get(5413)!.Tier));
        foreach (var id in new[] { 5404, 5405, 5406, 5407, 5408, 5409, 5410, 5411, 5412, 5416, 5417, 5418 })
            TestAssert.Equal(RuneColor.Black, catalog.Get(id)!.Color, $"{id} is a quintessence");
        TestAssert.True(catalog.Contains(8035) && !catalog.IsRegular(8035), "8035 resolves as an event rune, not a regular one");
        TestAssert.Equal("Greater Quintessence of Studio Rumble", catalog.Get(8035)!.DisplayName);
    }

}

/// <summary>The same records in a match, on the harness of the live champion checks.</summary>
public static partial class ChampionLiveRegressionChecks
{
    /// <summary>
    /// The client's own texts: Greater Mark of Destruction "+1.0 Armor Penetration / +.57 Magic Penetration", Greater Seal of Avarice
    /// "+0.25 gold / 10 sec.", Greater Seal of Endurance "+0.5% Health.", Greater Quintessences of Endurance "+1.5% increased health.",
    /// of Transmutation "+2% Spellvamp.", of Vampirism "+2% Lifesteal.", of Destruction "+2.0 Armor Penetration / +1.3 Magic Penetration".
    /// </summary>
    [Check("runes.150-late-runes-give-their-stats-in-a-match")]
    public static void LateRunesGiveTheirStats()
    {
        using var match = new Match("Annie", Team.Order);
        var runtime = match.Runtime;
        var hero = match.Hero(0);
        var catalog = new RuneCatalog(runtime.GameData.Paths);
        hero.Masteries = MasteryPage.Empty;
        hero.Runes = RunePage.Empty;
        runtime.HeroStats.Refresh(hero);
        var plain = (hero.MaxHealth, hero.ArmorPenetrationFlat, hero.MagicPenetrationFlat, hero.LifeSteal, hero.SpellVamp, hero.LoadoutGoldPer10);

        void Page(int[]? red = null, int[]? yellow = null, int[]? black = null)
        {
            hero.Runes = RunePage.Create(catalog, red: red, yellow: yellow, black: black);
            runtime.HeroStats.Refresh(hero);
        }

        Page(red: Enumerable.Repeat(5402, 9).ToArray());
        TestAssert.Near(9.0, hero.ArmorPenetrationFlat - plain.ArmorPenetrationFlat, 1e-4, "nine Greater Marks of Destruction: 9 armor penetration");
        TestAssert.Near(9 * 0.57, hero.MagicPenetrationFlat - plain.MagicPenetrationFlat, 1e-4, "and 5.13 magic penetration");

        Page(yellow: Enumerable.Repeat(5403, 9).ToArray());
        TestAssert.Near(2.25, hero.LoadoutGoldPer10 - plain.LoadoutGoldPer10, 1e-4, "nine Greater Seals of Avarice: 2.25 gold per 10 s");

        Page(yellow: Enumerable.Repeat(5415, 9).ToArray(), black: [5406, 5406, 5406]);
        TestAssert.Near(plain.MaxHealth * (1.0 + 9 * 0.005 + 3 * 0.015), hero.MaxHealth, 1e-2, "Endurance seals and quintessences: 9 % more health");

        Page(black: [5409, 5412, 5418]);
        TestAssert.Near(0.02, hero.SpellVamp - plain.SpellVamp, 1e-6, "Greater Quintessence of Transmutation: 2 % spell vamp");
        TestAssert.Near(0.02, hero.LifeSteal - plain.LifeSteal, 1e-6, "Greater Quintessence of Vampirism: 2 % life steal");
        TestAssert.Near(2.0, hero.ArmorPenetrationFlat - plain.ArmorPenetrationFlat, 1e-4, "Greater Quintessence of Destruction: 2 armor penetration");
        TestAssert.Near(1.3, hero.MagicPenetrationFlat - plain.MagicPenetrationFlat, 1e-4, "and 1.3 magic penetration");
    }
}

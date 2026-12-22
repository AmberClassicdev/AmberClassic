using Amberline.Core;

namespace Amberline.Tests;

public static partial class ChampionLiveRegressionChecks
{
    /// <summary>
    /// 1.0.0.132, as in Riot's replays (counts in ProductionGameplayDispatcher, case 0xA3): an instant spell pressed before the cast frame of
    /// another spell goes off after that frame, and a click given meanwhile does not replace it.
    /// </summary>
    [Check("spells-instant-pressed-inside-a-windup-is-cast-after-the-cast-frame")]
    public static void InstantSpellWaitsForTheCastFrame()
    {
        using var match = new Match("Katarina", Team.Order);
        var hero = match.Hero(0);
        match.Cast(0, 0, match.Hero(1));
        TestAssert.True(hero.CastWindupRemaining > 0.2, "Bouncing Blades winds up");
        match.Runtime.Tick(0.1);
        match.Cast(0, 1, hero);
        match.Move(0, hero.Position + new Position2(0, 300));
        TestAssert.Equal(0.0, hero.SpellCooldowns[1], "Sinister Steel is held, not cast");
        match.Runtime.Tick(0.1);
        TestAssert.Equal(0.0, hero.SpellCooldowns[1], "and still held before the cast frame");
        match.Runtime.Tick(0.1);
        TestAssert.True(hero.SpellCooldowns[1] > 0.0, "Sinister Steel is cast on the first step past the cast frame");
        TestAssert.True(hero.Waypoints.Count > 0 || hero.Target is not null, "and the click is applied too");
    }

    [Check("spells-instants-pressed-inside-a-windup-all-go-off-together")]
    public static void TwoInstantSpellsAreBothKept()
    {
        using var match = new Match("Katarina", Team.Order);
        var hero = match.Hero(0);
        match.Cast(0, 0, match.Hero(1));
        match.Runtime.Tick(0.05);
        match.Cast(0, 1, hero);
        match.Cast(0, 2, match.Hero(1));
        TestAssert.True(hero.SpellCooldowns[1] == 0.0 && hero.SpellCooldowns[2] == 0.0, "both are held");
        match.Runtime.Tick(0.3);
        TestAssert.True(hero.SpellCooldowns[1] > 0.0 && hero.SpellCooldowns[2] > 0.0, "both are cast after the cast frame");
    }

    [Check("spells-summoner-spell-pressed-inside-a-windup-goes-off-at-once")]
    public static void SummonerSpellIgnoresTheWindup()
    {
        using var match = new Match("Katarina", Team.Order);
        var hero = match.Hero(0);
        match.Cast(0, 0, match.Hero(1));
        TestAssert.True(hero.CastWindupRemaining > 0.2, "Bouncing Blades winds up");
        var slot = hero.SummonerSpells.FindIndex(name => name.Contains("Flash", StringComparison.OrdinalIgnoreCase));
        TestAssert.True(slot >= 0, "the hero has Flash: " + string.Join(", ", hero.SummonerSpells));
        var before = hero.Position;
        TestAssert.True(match.TryCast(0, slot, match.Hero(1), summoner: true) && hero.CastWindupRemaining > 0.0, "Flash is accepted inside the windup");
        TestAssert.True(hero.SummonerCooldowns[slot] > 0.0, $"Flash is on cooldown at once ({before} to {hero.Position})");
    }
}

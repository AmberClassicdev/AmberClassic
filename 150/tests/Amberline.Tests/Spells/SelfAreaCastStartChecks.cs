using Amberline.Core;

namespace Amberline.Tests;

public static partial class ChampionLiveRegressionChecks
{
    /// <summary>
    /// Riot's 1.0.0.150/151 replays (22 December 2026, BbChampionModule.StartAndEnd150): these self-centred areas hit a foe that was in them
    /// at the press or is in them when the windup ends, and not one outside at both. Malphite's Ground Slam, Taric's Radiance and Amumu's
    /// Curse of the Sad Mummy (no foe left it in those replays) take the end only. Soraka's Starcall comes from
    /// replays of 1.0.0.149, 151 and 152. The foe is moved by hand right after the press.
    /// </summary>
    [Check("spells-live-self-area-hits-the-units-of-the-start-and-of-the-end")]
    public static void SelfAreasHitTheUnitsOfTheStartAndOfTheEnd()
    {
        foreach (var (champion, slot, spell, start) in new[]
                 {
                     ("Amumu", 2, "Tantrum", true), ("Amumu", 3, "CurseoftheSadMummy", false), ("Akali", 2, "AkaliShadowSwipe", true),
                     ("Taric", 1, "Shatter", true), ("Morgana", 3, "SoulShackles", true), ("Blitzcrank", 3, "StaticField", true),
                     ("Malphite", 2, "Landslide", false), ("Taric", 3, "TaricHammerSmash", false),
                     ("Soraka", 0, "Starcall", true),
                 })
        foreach (var (insideAtPress, insideAtEnd) in new[] { (true, false), (false, true), (false, false) })
        {
            // Soul Shackles and Starcall are refused with nobody in reach.
            if (champion is "Morgana" or "Soraka" && !insideAtPress) continue;
            using var match = new Match(champion, Team.Order, enemyChampion: "Vayne");
            var caster = match.Hero(0);
            var foe = match.Hero(1);
            var inside = caster.Position + new Position2(200, 0);
            var outside = caster.Position + new Position2(200, 1300);
            foe.Position = insideAtPress ? inside : outside;
            // The first tick puts the hero's own maximum health back over the 5000 the match starts with.
            match.Runtime.Tick(0.05);
            var health = foe.Health;
            match.CastDirected(0, slot, caster.Position, caster.Position + new Position2(200, 0));
            var instant = foe.Health;
            foe.Position = insideAtEnd ? inside : outside;
            match.Runtime.Tick(0.6);
            // Starcall's star falls 0.4 s after the cast frame.
            if (champion == "Soraka") match.Runtime.Tick(0.4);
            var who = $"{champion} {spell}, foe {(insideAtPress ? "inside" : "outside")} at the press, {(insideAtEnd ? "inside" : "outside")} at the end";
            TestAssert.Equal(health, instant, $"{who}: nothing at the press");
            var hit = insideAtEnd || (start && insideAtPress);
            TestAssert.True(hit ? foe.Health < health : foe.Health >= health, $"{who}: {(hit ? "hit" : "not hit")} (health {health:0.#} -> {foe.Health:0.#})");
        }
    }
}

using Amberline.Core;

namespace Amberline.Tests;

public static partial class ChampionLiveRegressionChecks
{
    /// <summary>
    /// Owner report, 18 December 2026 (Karma's Heavenly Wave "feels off"): a cone spell with no unit loop of its own hits the units found in
    /// the cone at the start of the cast, wherever they are when the windup ends (Cone.StillHit). A unit inside at the press that leaves
    /// during the windup is hit; a unit that walks in during the windup is not. The hero is moved by hand right after the press: the windup
    /// of these spells (0.25 s) has not ended yet.
    /// </summary>
    [Check("spells-live-cone-hits-the-units-found-at-the-start-of-the-cast")]
    public static void ConeSpellsHitTheUnitsFoundAtTheStartOfTheCast()
    {
        foreach (var (champion, slot, spell) in new[]
                 {
                     ("Annie", 1, "Incinerate"), ("Karma", 0, "KarmaHeavenlyWave"),
                     ("Chogath", 1, "FeralScream"), ("Mordekaiser", 2, "MordekaiserSyphonOfDestruction"),
                 })
        foreach (var insideAtPress in new[] { true, false })
        {
            using var match = new Match(champion, Team.Order, enemyChampion: "Vayne");
            var caster = match.Hero(0);
            var foe = match.Hero(1);
            var inside = caster.Position + new Position2(250, 0);
            var outside = caster.Position + new Position2(250, 900);
            foe.Position = insideAtPress ? inside : outside;
            var health = foe.Health;
            match.CastDirected(0, slot, caster.Position, caster.Position + new Position2(400, 0));
            foe.Position = insideAtPress ? outside : inside;
            match.Runtime.Tick(0.5);
            var who = $"{champion} {spell}, foe {(insideAtPress ? "inside at the press, outside at the end" : "outside at the press, inside at the end")}";
            TestAssert.True(insideAtPress ? foe.Health < health : foe.Health == health,
                $"{who}: {(insideAtPress ? "hit" : "not hit")} (health {health:0.#} -> {foe.Health:0.#})");
        }
    }
}

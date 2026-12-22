using Amberline.Core;

namespace Amberline.Tests;

public static partial class ChampionLiveRegressionChecks
{
    /// <summary>
    /// Owner report, 18 December 2026 (Karma's Heavenly Wave "feels off"): a cone spell with no unit loop of its own hits the units found in
    /// the cone at the start of the cast, wherever they are when the windup ends (Cone.StillHit). Recorded 1.0.0.132 games (22 December 2026):
    /// it hits the units in the cone when the windup ends too, and a self-centred area takes both lists the same way (StartAndEnd). So a unit
    /// inside at the press that leaves during the windup is hit, and so is one that walks in; one outside at both moments is not. The hero is
    /// moved by hand right after the press: the windup of these spells (0.25 s) has not ended yet.
    /// </summary>
    [Check("spells-live-cone-and-self-area-hit-the-units-of-the-start-and-of-the-end")]
    public static void ConesAndSelfAreasHitTheUnitsOfTheStartAndOfTheEnd()
    {
        foreach (var (champion, slot, spell) in new[]
                 {
                     ("Annie", 1, "Incinerate"), ("Karma", 0, "KarmaHeavenlyWave"),
                     ("Chogath", 1, "FeralScream"), ("Mordekaiser", 2, "MordekaiserSyphonOfDestruction"),
                     ("Amumu", 2, "Tantrum"), ("Akali", 2, "AkaliShadowSwipe"),
                 })
        foreach (var (insideAtPress, insideAtEnd) in new[] { (true, false), (false, true), (false, false) })
        {
            using var match = new Match(champion, Team.Order, enemyChampion: "Vayne");
            var caster = match.Hero(0);
            var foe = match.Hero(1);
            var inside = caster.Position + new Position2(250, 0);
            var outside = caster.Position + new Position2(250, 900);
            foe.Position = insideAtPress ? inside : outside;
            // The first tick puts the hero's own maximum health back over the 5000 the match starts with.
            match.Runtime.Tick(0.05);
            var health = foe.Health;
            match.CastDirected(0, slot, caster.Position, caster.Position + new Position2(400, 0));
            foe.Position = insideAtEnd ? inside : outside;
            match.Runtime.Tick(0.5);
            var who = $"{champion} {spell}, foe {(insideAtPress ? "inside" : "outside")} at the press, {(insideAtEnd ? "inside" : "outside")} at the end";
            var hit = insideAtPress || insideAtEnd;
            TestAssert.True(hit ? foe.Health < health : foe.Health == health,
                $"{who}: {(hit ? "hit" : "not hit")} (health {health:0.#} -> {foe.Health:0.#})");
        }
    }

    /// <summary>
    /// The recorded games hold too few casts of a cone that also takes allies (KarmaHeavenlyWaveC, the Mantra form), so it keeps the start list
    /// alone: a foe that leaves the cone during the windup is hit, one that walks in is not.
    /// </summary>
    [Check("spells-live-cone-that-takes-allies-hits-the-units-of-the-start-only")]
    public static void AConeThatTakesAlliesHitsTheUnitsOfTheStartOnly()
    {
        foreach (var insideAtPress in new[] { true, false })
        {
            using var match = new Match("Karma", Team.Order, enemyChampion: "Vayne");
            var caster = match.Hero(0);
            var foe = match.Hero(1);
            var inside = caster.Position + new Position2(250, 0);
            var outside = caster.Position + new Position2(250, 900);
            foe.Position = insideAtPress ? inside : outside;
            match.Runtime.Tick(0.5);
            match.CastDirected(0, 3, caster.Position, caster.Position + new Position2(400, 0));
            match.Runtime.Tick(0.3);
            caster.SpellCooldowns[0] = 0;
            TestAssert.Equal("KarmaHeavenlyWaveC", match.Runtime.Spells.SpellDataOf(caster, 0).Name, "Mantra swaps Q");
            var health = foe.Health;
            match.CastDirected(0, 0, caster.Position, caster.Position + new Position2(400, 0));
            foe.Position = insideAtPress ? outside : inside;
            match.Runtime.Tick(0.5);
            TestAssert.True(insideAtPress ? foe.Health < health : foe.Health >= health,
                $"foe {(insideAtPress ? "leaving" : "entering")}: health {health:0.#} -> {foe.Health:0.#}");
        }
    }
}

using Amberline.Core;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>Values of the champions S to Z changed between 1.0.0.133 and 1.0.0.150, as Riot's server replicates them in the replays (0xC1, set 3).</summary>
public static class ReplayStoZValueChecks
{
    // V1.0.0.143 "movement speed bonus now decays over time"; replay 77d78e84: +37.5 %, then half of it on every pass, none after a second.
    [Check("scripting.line150-vladimir-sanguine-pool-speed-halves-every-quarter-second")]
    public static void SanguinePoolSpeedDecays()
    {
        using var match = new Match("Vladimir", foeChampion: "Orianna");
        var hero = match.Hero;
        match.Learn(1);
        match.Refill();
        TestAssert.True(match.Cast(1, hero), "Sanguine Pool casts");
        var values = new List<double>();
        for (var step = 0; step < 50; step++)
        {
            if (Buff(hero, "VladimirSanguinePool") is { } pool && (values.Count == 0 || Math.Abs(values[^1] - pool.Payload.MoveSpeedPercent) > 1e-9))
                values.Add(pool.Payload.MoveSpeedPercent);
            match.Advance(Step);
        }
        TestAssert.Equal("0.375, 0.1875, 0.09375, 0.046875, 0", string.Join(", ", values.SkipWhile(value => value == 0.0)), "the bonus over the pool");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // V1.0.0.136 "each autoattack now extends the duration of Burnout to a maximum of 4 seconds": 3 s and four extensions.
    [Check("scripting.line150-shyvana-burnout-is-extended-four-times-at-most")]
    public static void BurnoutLastsSevenSeconds()
    {
        using var match = new Match("Shyvana", foeChampion: "Orianna");
        var hero = match.Hero;
        match.Learn(1);
        match.Refill();
        match.Foe.Position = hero.Position + new Position2(150, 0);
        match.Foe.MaxHealth = match.Foe.Health = 100000;
        hero.Inventory = [new InventorySlot(3046), new InventorySlot(3046), null, null, null, null];
        TestAssert.True(match.Cast(1), "Burnout is cast");
        match.Runtime.Spells.HeroOrders!.StartAttack(hero, match.Foe);
        var held = 0.0;
        for (var step = 0; step < 400 && Buff(hero, "ShyvanaImmolationAura") is not null; step++) { match.Advance(Step); held += Step; }
        TestAssert.True(held is > 6.7 and < 7.5, $"3 s and four extensions of 1 s, held {held:0.00}");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }

    // V1.0.0.134 and 139 "could reduce minion movement speed to 0"; Riot's replays, a lane minion of 325: 130.5 / 125.6 / 120.7 / 115.8 / 111.0.
    [Check("scripting.line150-volibear-majestic-roar-slows-a-minion-as-riot-by-rank")]
    public static void MajesticRoarMinionSpeed()
    {
        double[] riot = [130.5, 125.6, 120.7, 115.8, 111.0];
        for (var rank = 1; rank <= 5; rank++)
        {
            using var match = new Match("Volibear", foeChampion: "Orianna");
            match.Runtime.Waves!.AutomaticSpawningEnabled = false;
            var minion = LaneMinion(match, match.Hero.Position + new Position2(200, 0));
            match.Advance(0.2);
            match.Learn(rank);
            match.Refill();
            TestAssert.Near(325.0, minion.Speed, 1e-6, "fixture: a lane minion of 325");
            TestAssert.True(match.Cast(2), "Majestic Roar is cast");
            match.Advance(0.3);
            TestAssert.Near(riot[rank - 1], minion.Speed, 0.1, $"the minion's speed under the rank {rank} roar; buffs {Names(minion)}");
        }
    }
}

using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>
/// Amber Classic (owner, 19 December 2026, game b700a281 at 4:19: "Annie bot is ahead of me in health and mana, and runs instead of killing
/// me"): Annie at 41% drank, turned back and flashed away from Udyr (a person) at 19%. A straight lane from (0, 0) to (10000, 0), Order's
/// fountain at (-500, 0).
/// </summary>
public static class DuelChecks
{
    private const uint Me = 0x40000001;
    private static readonly BotTuning NoHand = BotTuning.Normal with { Human = false };

    private static Observation Duel(double foeHealth, bool second = false)
    {
        var o = new Observation
        {
            Time = 259.0,
            OwnFountain = new Position2(-500, 0),
            EnemyFountain = new Position2(10500, 0),
            LaneId = 1,
            Lane = { new Position2(0, 0), new Position2(5000, 0), new Position2(10000, 0) },
        };
        var me = o.Self.Unit;
        me.Id = Me; me.Kind = UnitKind.Hero; me.Team = Team.Order; me.Position = new Position2(5000, 0);
        me.MaxHealth = 700; me.Health = 0.41 * 700; me.AttackRange = 625; me.AttackDamage = 100; me.Radius = 65; me.MoveSpeed = 335; me.Level = 4;
        o.Self.RecallReady = true;
        o.Self.Actives.Add(new ItemView { Slot = 4, Item = 2003 });
        o.Self.Summoners[0].Name = "SummonerFlash";
        o.Self.Summoners[0].Ready = true;
        var udyr = new UnitView
        {
            Id = 77, Kind = UnitKind.Hero, Team = Team.Chaos, Human = true, Champion = "Udyr", Position = new Position2(6000, 0),
            MaxHealth = 800, Health = foeHealth * 800, HealthAtAttack = foeHealth * 800, AttackRange = 125, AttackDamage = 50, Radius = 65,
            MoveSpeed = 345, Level = 4, AttackTarget = Me,
        };
        o.Enemies.Add(udyr);
        if (second)
            o.Enemies.Add(new UnitView
            {
                Id = 78, Kind = UnitKind.Hero, Team = Team.Chaos, Position = new Position2(5500, 300), MaxHealth = 600, Health = 600,
                HealthAtAttack = 600, AttackRange = 550, AttackDamage = 55, Radius = 65, MoveSpeed = 330, Level = 4,
            });
        return o;
    }

    private static List<BrainAction> Decide(UtilityBrain brain, Observation o)
    {
        var acts = new List<BrainAction>();
        brain.Decide(o, acts);
        return acts;
    }

    [Check("brain.duel-won-is-not-left")]
    public static void DuelWonIsNotLeft()
    {
        // At 41% against a person at 22% 1000 away (out of the finishing reach), whose hits would take its health, alone: it fights on (a potion may go out), no retreat and no Flash away.
        var annie = new UtilityBrain(0, NoHand);
        var acts = Decide(annie, Duel(0.22));
        TestAssert.True(annie.Task != "retreat", $"no retreat from a duel it wins ({annie.Task}, {annie.RetreatWhy})");
        // (A Flash onto it for the kill is its own rule.)
        TestAssert.False(acts.Any(a => a.Kind == BrainActionKind.Summoner && a.Slot == 0 && a.Point.X < 5000), "no Flash away: " + annie.Task + " " + string.Join("; ", acts.Select(a => $"{a.Kind} {a.Slot} {a.Point.X:0}")));

        // A second enemy hero near: no duel, the usual rules.
        var two = new UtilityBrain(0, NoHand);
        var duel = Duel(0.22, second: true);
        var won = typeof(UtilityBrain).GetMethod("WinsDuel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        TestAssert.False((bool)won.Invoke(two, [duel])!, "two enemies: not a duel");
        // The person healthier than it: not a duel it wins.
        TestAssert.False((bool)won.Invoke(new UtilityBrain(0, NoHand), [Duel(0.6)])!, "a healthier person: not won");
    }
}

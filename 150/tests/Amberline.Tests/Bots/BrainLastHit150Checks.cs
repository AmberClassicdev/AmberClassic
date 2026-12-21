using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>Owner, 21 December 2026: "make them smarter": last hits lost to a swing made a moment too early, a jungler dead to the Dragon alone.</summary>
public static partial class BrainChecks
{
    [Check("brain.utility-150-last-hit-looks-ahead")]
    public static void LanerKeepsItsSwingForTheLastHit()
    {
        // The lane hero hits for 50 before armour; its next swing is 1.5 s after this one.
        Observation Wave(double health, params (double At, double Damage)[] hits)
        {
            var o = Lane(hp: 1.0, at: 3000);
            o.Self.Unit.AttackDamage = 50;
            o.Self.Unit.AttackPeriod = 1.5;
            o.Minions.Add(Minion(10, Team.Order, 3300));
            var m = Minion(20, Team.Chaos, 3400, health);
            m.LandsIn = 0.3;
            m.Incoming.AddRange(hits);
            m.HealthAtAttack = m.HealthAt(m.LandsIn);
            o.Minions.Add(m);
            return o;
        }
        bool Swings(Observation o) => Run(new UtilityBrain(0, NoHand), o).Any(a => a is { Kind: BrainActionKind.Attack, Target: 20 });

        TestAssert.False(Swings(Wave(110, (0.8, 40), (1.6, 60))), "it would be dead before the next swing: the swing is kept");
        TestAssert.True(Swings(Wave(110)), "nothing else hits it: struck now, finished next");
        TestAssert.True(Swings(Wave(40, (0.8, 40))), "one swing kills it now");
        TestAssert.False(Swings(Wave(40, (0.1, 40))), "it is dead before the swing lands");

        // Left on its target, the champion would swing by itself: it presses stop.
        var held = Wave(110, (0.8, 40), (1.6, 60));
        held.Self.Unit.AttackTarget = 20;
        TestAssert.True(Run(new UtilityBrain(0, NoHand), held).Any(a => a.Kind == BrainActionKind.Stop), "its own auto-attack is stopped");
    }

    [Check("brain.utility-150-leaves-the-dragon")]
    public static void BotLeavesABossItIsNotThereFor()
    {
        Observation Pit(uint target)
        {
            var o = Rift(hp: 0.7, at: 1000);
            o.Map = GameMaps.TwistedTreeline;
            o.DragonCamp = 7;
            o.Self.Unit.AttackTarget = target;
            o.Monsters.Add(new UnitView
            {
                Id = 540, Kind = UnitKind.Monster, Team = Team.Neutral, Lane = 7, Position = new Position2(1200, 0), Health = 3000, MaxHealth = 3500,
                AttackDamage = 120, AttackPeriod = 1.6, Radius = 100, Targetable = true,
            });
            return o;
        }
        string Task(Observation o) { var brain = new UtilityBrain(0, NoHand); Run(brain, o); return brain.Task; }
        TestAssert.Equal("leave-boss", Task(Pit(540)), "its idle champion struck the Dragon: it walks away");
        TestAssert.False(Task(Pit(0)) == "leave-boss", "not when it fights nothing");
        var team = Pit(540);
        var mate = Ally(5, 1100, 0);
        mate.AttackTarget = 540;
        team.Allies.Add(mate);
        TestAssert.False(Task(team) == "leave-boss", "not with a teammate on the Dragon");
    }
}

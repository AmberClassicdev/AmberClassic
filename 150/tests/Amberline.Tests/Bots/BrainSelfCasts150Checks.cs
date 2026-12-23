using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>Owner, 23 December 2026: Master Yi's robot meditated for nothing, Diana's cast Moonfall with no enemy in its range.</summary>
public static partial class BrainChecks
{
    private static BrainAction? SelfCast(Observation o, string name, int targeting, UnitView target)
    {
        var s = o.Self.Spells[1];
        s.Name = name; s.Rank = 1; s.Ready = true; s.Targeting = targeting; s.Flags = 0x1C400; s.Range = 450; s.Radius = 450;
        return (BrainAction?)Call(new UtilityBrain(0, NoHand), "Aim", o, s, target);
    }

    [Check("brain.utility-150-meditate-only-when-hurt")]
    public static void MeditateOnlyWhenHurt()
    {
        bool Casts(double hp)
        {
            var o = Rift(hp: hp, at: 1000);
            var foe = Hero(88, 1100, 600);
            o.Enemies.Add(foe);
            return SelfCast(o, "Meditate", 0, foe) is not null;
        }
        TestAssert.False(Casts(1.0), "full health, an enemy next to him: no");
        TestAssert.False(Casts(0.8), "80% health: no");
        TestAssert.True(Casts(0.5), "half health: yes");
    }

    [Check("brain.utility-150-moonfall-only-when-it-catches")]
    public static void MoonfallOnlyWhenItCatches()
    {
        bool Casts(double x, params double[] path)
        {
            var o = Rift(hp: 0.9, at: 1000);
            var foe = Hero(88, x, 600);
            foreach (var p in path) foe.Path.Add(new Position2(p, 0));
            o.Enemies.Add(foe);
            return SelfCast(o, "DianaVortex", 4, foe) is not null;
        }
        TestAssert.True(Casts(1380), "a champion 380 away is caught");
        TestAssert.False(Casts(1480), "480 away: out of its 450, though within 450 plus its radius");
        TestAssert.False(Casts(1430), "430 away: inside its 450 by too little to count on");
        TestAssert.False(Casts(1350, 3000), "350 away and walking out: gone before it lands");
        var alone = Rift(hp: 0.9, at: 1000);
        var minion = Minion(300, Team.Chaos, 1100);
        alone.Minions.Add(minion);
        TestAssert.True(SelfCast(alone, "DianaVortex", 4, minion) is null, "minions only: kept");
    }
}

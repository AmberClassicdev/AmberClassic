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

    private static List<BrainAction> Toggled(Observation o)
    {
        var acts = new List<BrainAction>();
        Call(new UtilityBrain(0, NoHand), "Toggle", o, acts);
        return acts;
    }

    [Check("brain.utility-150-blood-scent-stays-on")]
    public static void BloodScentStaysOn()
    {
        bool Presses(bool on)
        {
            var o = Rift(hp: 0.9, at: 1000);
            o.Self.Spells[2] = new SpellView { Slot = 2, Name = "BloodScent", Rank = 1, Ready = true, Targeting = 0, Flags = 0x10000 };
            if (on) o.Self.Buffs.Add("BloodScent_internal");
            return Toggled(o).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 2 });
        }
        TestAssert.True(Presses(false), "off: switched on");
        TestAssert.False(Presses(true), "on: left on, with nothing around");
    }

    [Check("brain.utility-150-locus-left-when-no-champion")]
    public static void LocusLeftWhenNoChampion()
    {
        bool Leaves(double? champion)
        {
            var o = Rift(hp: 0.9, at: 1000);
            o.Self.Spells[1] = new SpellView { Slot = 1, Name = "XerathLocusOfPowerToggle", Rank = 1, Ready = true, Targeting = 0, Flags = 0x10000 };
            if (champion is double x) o.Enemies.Add(Hero(88, x, 600));
            return Toggled(o).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 1 });
        }
        TestAssert.True(Leaves(null), "no champion in sight: out of the Locus");
        TestAssert.True(Leaves(3000), "a champion 2000 away: out");
        TestAssert.False(Leaves(2200), "a champion 1200 away: stays");
    }

    [Check("brain.utility-150-spins-run-their-course")]
    public static void SpinsRunTheirCourse()
    {
        foreach (var name in new[] { "GarenBladestormLeave", "MonkeyKingSpinToWinLeave" })
        {
            var o = Rift(hp: 0.9, at: 1000);
            var s = o.Self.Spells[2];
            s.Name = name; s.Rank = 1; s.Ready = true; s.Targeting = 0;
            TestAssert.False((bool)Call(new UtilityBrain(0, NoHand), "RecastNow", o, s, false)!, name + " is not pressed");
        }
    }

    [Check("brain.utility-150-resonating-strike-onto-what-is-marked")]
    public static void ResonatingStrikeOntoWhatIsMarked()
    {
        bool Casts(Action<Observation> scene, bool escaping = false)
        {
            var o = Rift(hp: 0.9, at: 1000);
            o.Self.Spells[0] = new SpellView { Slot = 0, Name = "BlindMonkQTwo", Rank = 1, Ready = true, Targeting = 4, Range = 1300, Flags = 0x1EC04 };
            scene(o);
            var acts = new List<BrainAction>();
            Call(new UtilityBrain(0, NoHand), "Resonate", o, o.Self.Spells[0], 0, escaping, acts);
            return acts.Count > 0;
        }
        static UnitView Marked(UnitView u, string mark = "BlindMonkQOne") { u.Buffs.Add(mark); return u; }
        TestAssert.True(Casts(o => o.Enemies.Add(Marked(Hero(88, 1800, 600)))), "a marked champion");
        TestAssert.True(Casts(o => o.Enemies.Add(Marked(Hero(88, 1800, 600), "BlindMonkQOneChaos"))), "the Chaos mark");
        TestAssert.True(Casts(o => o.Minions.Add(Marked(Minion(300, Team.Chaos, 1800)))), "a marked minion");
        TestAssert.False(Casts(o => o.Minions.Add(Marked(Minion(300, Team.Chaos, 1800))), escaping: true), "not while retreating");
        TestAssert.False(Casts(o => o.Minions.Add(Minion(300, Team.Chaos, 1800))), "nothing marked");
        TestAssert.False(Casts(o =>
        {
            o.Minions.Add(Marked(Minion(300, Team.Chaos, 1800)));
            o.Enemies.Add(Hero(88, 1850, 600)); o.Enemies.Add(Hero(89, 1900, 600));
        }), "not into two champions alone");
    }

    [Check("brain.utility-150-self-centred-spells-only-in-reach")]
    public static void SelfCentredSpellsOnlyInReach()
    {
        bool Casts(string name, double x)
        {
            var o = Rift(hp: 0.9, at: 1000);
            var foe = Hero(88, x, 600);
            o.Enemies.Add(foe);
            return SelfCast(o, name, 4, foe) is not null;
        }
        TestAssert.True(Casts("Pulverize", 1360), "360 away: inside its 375");
        TestAssert.False(Casts("Pulverize", 1420), "420 away: outside, though within its data radius plus the target's");
        TestAssert.False(Casts("VladimirSanguinePool", 1600), "a pool 600 from the nearest champion touches nobody");
        TestAssert.True(Casts("VladimirSanguinePool", 1300), "300 away: in it");
    }
}


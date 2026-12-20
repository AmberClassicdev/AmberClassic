using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>
/// Amber Classic (owner, 19 December 2026, Crystal Scar: Lee Sin, chased and low, turned back toward his base through the enemies on the
/// way): a hurt bot flees to the safest refuge, not straight home through the enemies. Open ground (every point walkable), Order's fountain
/// at (-500, 0), the bot at (4000, 0).
/// </summary>
public static class FleeChecks
{
    private const uint Me = 0x40000001;
    private static readonly BotTuning NoHand = BotTuning.Normal with { Human = false };

    private static Observation Field(int map, bool walkable = true)
    {
        var o = new Observation
        {
            Time = 400.0,
            Map = map,
            OwnFountain = new Position2(-500, 0),
            EnemyFountain = new Position2(10500, 0),
            LaneId = 1,
            Lane = { new Position2(-500, 0), new Position2(7000, 0) },
            Walkable = walkable ? _ => true : null,
        };
        var me = o.Self.Unit;
        me.Id = Me;
        me.Kind = UnitKind.Hero;
        me.Team = Team.Order;
        me.Position = new Position2(4000, 0);
        me.MaxHealth = 600;
        me.Health = 0.15 * 600;
        me.AttackRange = 125;
        me.AttackDamage = 60;
        me.Radius = 65;
        me.MoveSpeed = 345;
        o.Self.RecallReady = true;
        return o;
    }

    private static UnitView Enemy(uint id, double x, double z) => new()
    {
        Id = id, Kind = UnitKind.Hero, Team = Team.Chaos, Position = new Position2(x, z), Health = 500, MaxHealth = 600, HealthAtAttack = 500,
        AttackRange = 125, AttackDamage = 70, Radius = 65, Level = 6, MoveSpeed = 345,
    };

    private static UnitView Friend(uint id, double x, double z) => new()
    {
        Id = id, Kind = UnitKind.Hero, Team = Team.Order, Position = new Position2(x, z), Health = 550, MaxHealth = 600, HealthAtAttack = 550,
        AttackRange = 550, AttackDamage = 60, Radius = 65, Level = 6, MoveSpeed = 335,
    };

    private static BrainAction? FirstMove(UtilityBrain brain, Observation o)
    {
        var acts = new List<BrainAction>();
        brain.Decide(o, acts);
        return acts.FirstOrDefault(a => a.Kind == BrainActionKind.Move);
    }

    [Check("brain.flee-around-enemies-on-the-way-home")]
    public static void FleesAroundEnemiesOnTheWayHome()
    {
        // A chaser 400 behind it (east) and two enemy heroes 1500 ahead on the way home (west); a healthy ally to the north.
        Observation Cut(bool blockers, bool ally, bool walkable = true, double chaser = 4400, int map = 8)
        {
            var o = Field(map, walkable);
            o.Enemies.Add(Enemy(77, chaser, 0));
            if (blockers) { o.Enemies.Add(Enemy(78, 2500, 0)); o.Enemies.Add(Enemy(79, 2500, 250)); }
            if (ally) o.Allies.Add(Friend(901, 4000, 2400));
            return o;
        }

        // The way home is clear: it still walks west, as before, also with a faster chaser 250 behind it (bench, 19 December 2026: a chaser
        // close behind had made every way look cut).
        var clear = new UtilityBrain(0, NoHand);
        var home = FirstMove(clear, Cut(blockers: false, ally: true));
        TestAssert.True(home is not null, $"a move ({clear.Task})");
        TestAssert.True(home!.Value.Point.X < 4000 && Math.Abs(home.Value.Point.Z) < 400, $"clear way: home (to {home.Value.Point.X:0}, {home.Value.Point.Z:0})");
        var close = Cut(blockers: false, ally: true, chaser: 4250);
        close.Enemies[0].MoveSpeed = 380;
        var behind = new UtilityBrain(0, NoHand);
        var still = FirstMove(behind, close);
        TestAssert.True(still is not null && still.Value.Point.X < 4000 && Math.Abs(still.Value.Point.Z) < 400 && behind.FleeWhy.Length == 0,
            $"a chaser close behind: home ({behind.FleeWhy})");

        // Standing by its ally already (within 600): that refuge is reached, it goes on to the next one.
        var there = Cut(blockers: true, ally: false);
        there.Allies.Add(Friend(902, 4000, 400));
        var at = new UtilityBrain(0, NoHand);
        FirstMove(at, there);
        TestAssert.True(at.FleeWhy != "allies", $"the ally it stands at is no refuge ({at.FleeWhy})");

        // Enemies on the way home and a healthy ally to the north: it runs to the ally, not into them.
        var cut = new UtilityBrain(0, NoHand);
        var north = FirstMove(cut, Cut(blockers: true, ally: true));
        TestAssert.True(north is not null, $"a move ({cut.Task})");
        TestAssert.True(north!.Value.Point.Z > 300, $"cut off: toward its ally (to {north.Value.Point.X:0}, {north.Value.Point.Z:0}, {cut.FleeWhy})");
        TestAssert.Equal("allies", cut.FleeWhy, "the refuge");

        // No refuge but its fountain: it goes round the enemies (off the straight line), not through them.
        var round = new UtilityBrain(0, NoHand);
        var detour = FirstMove(round, Cut(blockers: true, ally: false));
        TestAssert.True(detour is not null, $"a move ({round.Task})");
        var gap = Math.Min(MinimalBrain.Distance(detour!.Value.Point, new Position2(2500, 0)), MinimalBrain.Distance(detour.Value.Point, new Position2(2500, 250)));
        TestAssert.True(Math.Abs(detour.Value.Point.Z) > 250 && gap > 900, $"a detour (to {detour.Value.Point.X:0}, {detour.Value.Point.Z:0}, {gap:0} from them)");

        // At half health or more: the usual way (owner: "when low").
        var healthy = Cut(blockers: true, ally: true);
        healthy.Self.Unit.Health = 0.55 * 600;
        var fine = new UtilityBrain(0, NoHand);
        FirstMove(fine, healthy);
        TestAssert.Equal("", fine.FleeWhy, "no flee at 55%");

        // Summoner's Rift: the usual retreat (the flee is the Crystal Scar's).
        var rift = new UtilityBrain(0, NoHand);
        FirstMove(rift, Cut(blockers: true, ally: true, map: 1));
        TestAssert.Equal("", rift.FleeWhy, "no flee on the Rift");

        // The map's grid unknown: the old way (home).
        var blind = new UtilityBrain(0, NoHand);
        var old = FirstMove(blind, Cut(blockers: true, ally: true, walkable: false));
        TestAssert.True(old is not null && old.Value.Point.X < 4000 && Math.Abs(old.Value.Point.Z) < 400, "no grid: unchanged");
    }

    [Check("brain.flee-flash-toward-the-refuge")]
    public static void FlashesTowardTheRefuge()
    {
        // Doomed and chased on a retreat, with its way home cut: Flash goes toward the refuge, not home.
        var o = Field(8);
        o.Self.Unit.Health = 0.1 * 600;
        var chaser = Enemy(77, 4300, 0);
        chaser.AttackTarget = Me;
        o.Enemies.Add(chaser);
        o.Enemies.Add(Enemy(78, 2500, 0));
        o.Enemies.Add(Enemy(79, 2500, 250));
        o.Allies.Add(Friend(901, 4000, 2400));
        o.Self.Summoners[0].Name = "SummonerFlash";
        o.Self.Summoners[0].Ready = true;
        var brain = new UtilityBrain(0, NoHand);
        var acts = new List<BrainAction>();
        brain.Decide(o, acts);
        // The first decision picks the refuge; Flash may need the second (its own rules).
        if (!acts.Any(a => a.Kind == BrainActionKind.Summoner)) { o.Time += 0.25; acts.Clear(); brain.Decide(o, acts); }
        var flash = acts.FirstOrDefault(a => a.Kind == BrainActionKind.Summoner);
        TestAssert.True(acts.Any(a => a.Kind == BrainActionKind.Summoner), "Flash: " + string.Join(", ", acts.Select(a => a.Kind)) + " " + brain.Task);
        TestAssert.True(flash.Point.Z > 200, $"toward its ally (to {flash.Point.X:0}, {flash.Point.Z:0})");
    }
}

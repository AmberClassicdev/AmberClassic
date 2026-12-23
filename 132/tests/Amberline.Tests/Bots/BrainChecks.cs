using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;
using Amberline.Simulation.Bots.Brains;
using Amberline.Simulation.Spells;

namespace Amberline.Tests.Bots;

/// <summary>
/// NOT RETAIL (Sundial port, step 1): the minimal brain on hand-built observations, and its acts as the packets the 132 client sends,
/// read back by the server's own parsers. No game data: a straight lane from (0, 0) to (10000, 0), Order's fountain at (-500, 0).
/// </summary>
public static class BrainChecks
{
    private const uint Me = 0x40000001;
    /// <summary>The utility brain alone: its decisions as acts, without the human brain's hand (checked on its own below).</summary>
    private static readonly BotTuning NoHand = BotTuning.Normal with { Human = false };
    /// <summary>The human hand without the difficulty's mistakes (the checks of a decision stay exact).</summary>
    private static readonly BotTuning Exact = BotTuning.Normal with { CalcError = 0, Misjudge = 0, AimError = 0, MoveSlop = 0, LastHitSlip = 0 };

    [Check("brain.packets-parse")]
    public static void ActsAreTheClientPackets()
    {
        var move = BrainPackets.Encode(Me, BrainAction.Move(new Position2(1200, 3400)), _ => 0.0)!;
        TestAssert.Equal(0x76, move[0], "a move is IssueOrderReq");
        TestAssert.Equal(Me, BinaryPrimitives.ReadUInt32LittleEndian(move.AsSpan(1)), "from the hero");
        TestAssert.Equal(2, move[5], "order 2, move");
        TestAssert.Near(1200, BinaryPrimitives.ReadSingleLittleEndian(move.AsSpan(6)), 1e-3, "x");
        TestAssert.Near(3400, BinaryPrimitives.ReadSingleLittleEndian(move.AsSpan(14)), 1e-3, "z");

        var attack = BrainPackets.Encode(Me, BrainAction.Attack(0x40000099, new Position2(10, 20)), _ => 0.0)!;
        TestAssert.Equal(3, attack[5], "order 3, attack");
        TestAssert.Equal(0x40000099u, BinaryPrimitives.ReadUInt32LittleEndian(attack.AsSpan(18)), "the target");

        var recall = BrainPackets.Encode(Me, BrainAction.Cast(BrainPackets.RecallSlot, new Position2(5, 6)), _ => 42.0)!;
        TestAssert.Equal(0xA3, recall[0], "a cast is the 132 CastSpellReq, which DuelSession admits");
        var parsed = SpellSystem.ParseCastRequest(recall);
        TestAssert.True(parsed is not null, "SpellSystem reads it");
        TestAssert.Equal(SpellSystem.RecallSlot, parsed!.Value.Slot, "Recall's slot");
        TestAssert.False(parsed.Value.IsSummoner, "in the champion book");

        var upgrade = BrainPackets.Encode(Me, BrainAction.Upgrade(3), _ => 0.0)!;
        TestAssert.Equal(6, upgrade.Length, "NPC_UpgradeSpellReq is 6 bytes");
        TestAssert.Equal(0x3E, upgrade[0], "opcode");
        TestAssert.Equal(3, upgrade[5], "slot");

        var buy = BrainPackets.Encode(Me, BrainAction.Buy(1001), _ => 0.0)!;
        var request = ItemsPackets.ParseBuyItem(buy);
        TestAssert.Equal(1001u, request.ItemId, "the shop reads the item");
    }

    [Check("brain.lanes-shared-out")]
    public static void LanesAreSharedOutPerTeam()
    {
        // A jungler (no role lane), two marksmen and two supports (all bottom): two bottom, one mid, two top.
        var lanes = BrainSeats.AssignLanes([-1, 2, 2, 2, 2], threeLanes: true);
        TestAssert.Equal(2, lanes.Count(lane => lane == 2), $"two bottom ({string.Join(",", lanes)})");
        TestAssert.Equal(1, lanes.Count(lane => lane == 1), "one mid");
        TestAssert.Equal(2, lanes.Count(lane => lane == 0), "two top");
        // A spread roster keeps its role lanes.
        TestAssert.Equal("1,0,0,2,2", string.Join(",", BrainSeats.AssignLanes([1, 1, 0, 2, 2], threeLanes: true)), "two mids: the second goes top");
        var spread = BrainSeats.AssignLanes([1, 0, 0, 2, 2], threeLanes: true);
        TestAssert.Equal("1,0,0,2,2", string.Join(",", spread), "already spread: unchanged");
        // Another map: role lanes as they are.
        TestAssert.Equal("2,2", string.Join(",", BrainSeats.AssignLanes([2, 2], threeLanes: false)), "no balancing off the Rift");
    }

    [Check("brain.structure-lanes")]
    public static void StructuresBelongToTheirLanes()
    {
        TestAssert.Equal(0, BrainSeats.LaneOfStructure(EntityKind.Turret, "Turret_T2_L_03_A"), "top outer");
        TestAssert.Equal(0, BrainSeats.LaneOfStructure(EntityKind.Turret, "Turret_T2_C_06_A"), "top inhibitor turret");
        TestAssert.Equal(2, BrainSeats.LaneOfStructure(EntityKind.Turret, "Turret_T1_C_07_A"), "bottom inhibitor turret");
        TestAssert.Equal(1, BrainSeats.LaneOfStructure(EntityKind.Turret, "Turret_T1_C_05_A"), "mid outer");
        TestAssert.Equal(-1, BrainSeats.LaneOfStructure(EntityKind.Turret, "Turret_T2_C_01_A"), "a nexus turret is the base's");
        TestAssert.Equal(2, BrainSeats.LaneOfStructure(EntityKind.Inhibitor, "Barracks_T1_R1"), "bottom inhibitor");
        TestAssert.Equal(0, BrainSeats.LaneOfStructure(EntityKind.Inhibitor, "Inhibitor_T2_Top"), "top inhibitor, other naming");
        TestAssert.Equal(-1, BrainSeats.LaneOfStructure(EntityKind.Nexus, "Nexus_T1"), "the nexus");
    }

    [Check("brain.minimal-learns")]
    public static void SpendsSkillPoints()
    {
        var brain = new MinimalBrain();
        var o = Lane(hp: 1.0, at: 3000);
        o.Self.SkillPoints = 1;
        foreach (var spell in o.Self.Spells) spell.Upgradeable = spell.Slot < 3;
        var acts = Decide(brain, o);
        TestAssert.True(acts.Contains(BrainAction.Upgrade(0)), "first point: Q");

        // Q refused (the server said no): the next decision tries W.
        o.Time += 0.5;
        o.Results.Add(new BrainActionResult(BrainAction.Upgrade(0), false));
        acts = Decide(brain, o);
        TestAssert.True(acts.Contains(BrainAction.Upgrade(1)), "after a refusal: W");

        o.Time += 0.5;
        o.Results.Clear();
        o.Self.Spells[3].Upgradeable = true;
        acts = Decide(brain, o);
        TestAssert.True(acts.Contains(BrainAction.Upgrade(3)), "the ultimate first when it may rank");
    }

    [Check("brain.minimal-last-hit")]
    public static void TakesTheLastHit()
    {
        var o = Lane(hp: 1.0, at: 3000);
        o.Minions.Add(Minion(10, Team.Order, 3300));
        var weak = Minion(20, Team.Chaos, 3500, health: 30);
        var full = Minion(21, Team.Chaos, 3450, health: 400);
        o.Minions.Add(weak);
        o.Minions.Add(full);
        var acts = Decide(new MinimalBrain(), o);
        TestAssert.True(acts.Any(act => act is { Kind: BrainActionKind.Attack, Target: 20 }), "attacks the minion its hit kills");
        TestAssert.False(acts.Any(act => act is { Kind: BrainActionKind.Attack, Target: 21 }), "not the full one");

        // The forecast: a minion its allies will have brought low when the attack lands.
        var o2 = Lane(hp: 1.0, at: 3000);
        o2.Minions.Add(Minion(10, Team.Order, 3300));
        var soon = Minion(22, Team.Chaos, 3500, health: 120);
        soon.HealthAtAttack = 40;
        o2.Minions.Add(soon);
        TestAssert.True(Decide(new MinimalBrain(), o2).Any(act => act is { Kind: BrainActionKind.Attack, Target: 22 }), "forecast last hit");
    }

    [Check("brain.minimal-pushes")]
    public static void PushesTheWaveWhenNoHeroIsNear()
    {
        // No last hit to take: it hits the weakest enemy minion in reach, as Sundial's farm option does, so its wave moves on.
        var o = Lane(hp: 1.0, at: 4500);
        o.Minions.Add(Minion(10, Team.Order, 4800));
        o.Minions.Add(Minion(20, Team.Chaos, 4900, health: 400));
        o.Minions.Add(Minion(21, Team.Chaos, 4950, health: 300));
        var brain = new MinimalBrain();
        TestAssert.True(Decide(brain, o).Any(act => act is { Kind: BrainActionKind.Attack, Target: 21 }), "attacks the weakest minion");
        TestAssert.Equal("push", brain.Task, "task");

        // An enemy hero near: it keeps its attack for last hits and holds.
        o.Enemies.Add(new UnitView { Id = 77, Kind = UnitKind.Hero, Team = Team.Chaos, Position = new Position2(5200, 0), Health = 500, MaxHealth = 500 });
        var held = new MinimalBrain();
        TestAssert.False(Decide(held, o).Any(act => act.Kind == BrainActionKind.Attack), "no push with an enemy hero near");
    }

    [Check("brain.minimal-holds-behind-wave")]
    public static void HoldsBehindItsWaveOutOfTurretReach()
    {
        var o = Lane(hp: 1.0, at: 4500);
        o.Minions.Add(Minion(10, Team.Order, 5000));
        var acts = Decide(new MinimalBrain(), o);
        var move = acts.Single(act => act.Kind == BrainActionKind.Move);
        TestAssert.True(move.Point.X < 5000 && move.Point.X > 4000, $"holds just behind its front (x {move.Point.X:0})");

        // Its wave under an enemy turret it does not tank: it holds outside the turret's reach.
        var t = Lane(hp: 1.0, at: 6500);
        t.Structures.Add(Turret(900, Team.Chaos, 7500));
        t.Minions.Add(Minion(10, Team.Order, 7000));
        var goal = Decide(new MinimalBrain(), t).Single(act => act.Kind == BrainActionKind.Move).Point;
        TestAssert.True(MinimalBrain.Distance(goal, new Position2(7500, 0)) > 775 + 88 + 65,
            $"out of the turret's reach (x {goal.X:0})");

        // Three of its minions tank it: it may go in.
        for (var i = 0; i < 3; i++) t.Minions.Add(Minion((uint)(11 + i), Team.Order, 7100 + i * 10));
        var tanked = MinimalBrain.KeepOutOfTurrets(t, new Position2(7000, 0));
        TestAssert.Near(7000, tanked.X, 1.0, "a tanked turret does not push the point back");
    }

    [Check("brain.minimal-turret-aggro")]
    public static void BacksOffATurretShootingIt()
    {
        var o = Lane(hp: 0.8, at: 7000);
        var turret = Turret(900, Team.Chaos, 7500);
        turret.AttackTarget = Me;
        o.Structures.Add(turret);
        var acts = Decide(new MinimalBrain(), o);
        var move = acts.Single(act => act.Kind == BrainActionKind.Move);
        TestAssert.True(move.Point.X < 7000, $"steps back toward its side (x {move.Point.X:0})");
    }

    [Check("brain.minimal-retreats")]
    public static void GoesHomeWhenHurtAndComesBack()
    {
        // Hurt with an enemy minion close: no Recall (it would be broken), a walk back along the lane.
        var brain = new MinimalBrain();
        var o = Lane(hp: 0.2, at: 5000);
        o.Minions.Add(Minion(20, Team.Chaos, 5300));
        var acts = Decide(brain, o);
        TestAssert.False(acts.Any(act => act.Kind == BrainActionKind.Cast), "no Recall with a minion close");
        var walk = acts.Single(act => act.Kind == BrainActionKind.Move);
        TestAssert.True(walk.Point.X < 5000, $"walks home (x {walk.Point.X:0})");
        TestAssert.Equal("retreat", brain.Task, "task");

        // Out of reach of everything: Recall.
        o.Time += 1.0;
        o.Minions.Clear();
        acts = Decide(brain, o);
        TestAssert.True(acts.Contains(BrainAction.Cast(BrainPackets.RecallSlot, o.Self.Unit.Position)), "Recall when safe");

        // Channelling: nothing that would break it.
        o.Time += 0.1;
        o.Self.Unit.Recalling = true;
        TestAssert.Equal(0, Decide(brain, o).Count, "no act while it channels");

        // Home but not yet healed: it stays.
        o.Time += 8.0;
        o.Self.Unit.Recalling = false;
        o.Self.Unit.Position = o.OwnFountain;
        o.Self.Unit.Health = 0.6 * o.Self.Unit.MaxHealth;
        Decide(brain, o);
        TestAssert.Equal("heal", brain.Task, "heals at its fountain");

        // Healed: back to its lane.
        o.Time += 5.0;
        o.Self.Unit.Health = o.Self.Unit.MaxHealth;
        acts = Decide(brain, o);
        TestAssert.Equal("walk", brain.Task, "walks back to its lane once healed");
        TestAssert.True(acts.Single(act => act.Kind == BrainActionKind.Move).Point.X > o.OwnFountain.X, "toward the lane");
    }

    [Check("brain.minimal-click-rate")]
    public static void ClicksNoFasterThanAHand()
    {
        var brain = new MinimalBrain();
        var o = Lane(hp: 1.0, at: 4500);
        o.Minions.Add(Minion(10, Team.Order, 5000));
        var first = Decide(brain, o).Count(act => act.Kind == BrainActionKind.Move);
        o.Time += 0.1;
        o.Self.Unit.Path.Add(new Position2(4800, 0));
        var second = Decide(brain, o).Count(act => act.Kind == BrainActionKind.Move);
        TestAssert.Equal(1, first, "one click");
        TestAssert.Equal(0, second, "no new click 0.1 s later toward the same spot");
    }

    [Check("brain.minimal-deterministic")]
    public static void SameObservationsSameActs()
    {
        string Run()
        {
            var brain = new MinimalBrain();
            var log = new List<string>();
            for (var step = 0; step < 50; step++)
            {
                var o = Lane(hp: 1.0 - step * 0.018, at: 4000 + step * 20);
                o.Time = step * 0.1;
                o.Minions.Add(Minion(10, Team.Order, 4600));
                o.Minions.Add(Minion(20, Team.Chaos, 4800, health: 300 - step * 6));
                log.AddRange(Decide(brain, o).Select(act => act.ToString()));
            }
            return string.Join('\n', log);
        }
        TestAssert.Equal(Run(), Run(), "deterministic");
    }

    // --- the utility brain (Sundial port, step 2) ---

    [Check("brain.utility-trades")]
    public static void UtilityTradesWithAHeroInReach()
    {
        var o = Lane(hp: 1.0, at: 4500);
        o.Self.Unit.Level = 3;   // its level: a hero two levels up is no trade (Amber Classic, 17 December 2026)
        o.Minions.Add(Minion(10, Team.Order, 4700));
        o.Enemies.Add(Hero(77, 5100, health: 500));
        var brain = new UtilityBrain(0, NoHand);
        var acts = Run(brain, o);
        TestAssert.True(acts.Any(act => act is { Kind: BrainActionKind.Attack, Target: 77 }), $"attacks the hero ({brain.Task})");
    }

    [Check("brain.utility-allin-ignite")]
    public static void UtilityGoesAllInAndIgnitesALowHero()
    {
        var o = Lane(hp: 0.9, at: 4500);
        o.Self.Summoners[1].Name = "SummonerDot";
        o.Self.Summoners[1].Ready = true;
        o.Enemies.Add(Hero(77, 4900, health: 60));
        var brain = new UtilityBrain(0, NoHand);
        var acts = Run(brain, o);
        TestAssert.True(acts.Any(act => act is { Kind: BrainActionKind.Summoner, Slot: 1, Target: 77 }), $"Ignite on the low hero ({brain.Task})");
        TestAssert.True(brain.SummonerNotes.Any(n => n.StartsWith("SummonerDot") && n.Contains("hp 0.90")), $"noted for the report ({string.Join(" | ", brain.SummonerNotes)})");
    }

    [Check("brain.utility-flash-kill-worth")]
    public static void UtilityFlashesForAKillOnlyWhenWalkingWouldNotDo()
    {
        // Owner (18 December 2026): "the bots sometimes flash for nothing", the kill case.
        bool Worth(Action<Observation, UnitView> set)
        {
            var o = Lane(hp: 0.8, at: 4500);
            o.Self.Unit.AttackRange = 125; o.Self.Unit.Radius = 65; o.Self.Unit.MoveSpeed = 330;
            var e = Hero(77, 4900, health: 80); e.Radius = 65; e.MoveSpeed = 330; e.Path.Add(new Position2(6500, 0));
            o.Enemies.Add(e);
            set(o, e);
            var method = typeof(UtilityBrain).GetMethod("FlashKillWorth", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
            return (bool)method.Invoke(new UtilityBrain(0, NoHand), [o, e])!;
        }
        TestAssert.True(Worth((_, _) => { }), "a low hero running away as fast as it, just out of reach: worth a Flash");
        TestAssert.False(Worth((_, e) => e.Path.Clear()), "standing still: it walks there");
        TestAssert.False(Worth((_, e) => { e.Path.Clear(); e.Path.Add(new Position2(4600, 0)); }), "coming toward it: no Flash");
        TestAssert.False(Worth((_, e) => e.MoveSpeed = 280), "slower than it: it catches it walking");
        TestAssert.False(Worth((_, e) => e.Immobile = true), "stunned: it walks there");
        TestAssert.False(Worth((o, _) => o.Allies.Add(Ally(60, 4950, 0))), "an ally already in reach finishes it");
        TestAssert.False(Worth((_, e) => e.Health = 2500), "its burst does not take it: no Flash");
    }

    [Check("brain.utility-garrison-and-revive")]
    public static void UtilityUsesGarrisonAndRevive()
    {
        // Owner (18 December 2026): Garrison on an enemy point to dive, on its own point against a capture or when dived; Revive on a long death.
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        Observation Scar(double hp)
        {
            var o = Lane(hp: hp, at: 4000);
            o.Map = 8;
            o.Self.Summoners[1].Name = "SummonerOdinGarrison";
            o.Self.Summoners[1].Ready = true;
            return o;
        }
        UnitView Point(uint id, Team team, double x) =>
            new() { Id = id, Kind = UnitKind.Turret, Team = team, Position = new Position2(x, 0), Guardian = true, AttackRange = 435, Radius = 100,
                    Health = 1000, MaxHealth = 1000, Targetable = false };
        List<BrainAction> Summon(UtilityBrain brain, Observation o, int option, uint focus)
        {
            var field = typeof(UtilityBrain).GetField("_option", Hidden)!;
            field.SetValue(brain, Enum.ToObject(field.FieldType, option));
            typeof(UtilityBrain).GetField("_focus", Hidden)!.SetValue(brain, focus);
            var acts = new List<BrainAction>();
            typeof(UtilityBrain).GetMethod("CastSummoners", Hidden)!.Invoke(brain, [o, acts]);
            return acts;
        }
        // Dive: the all-in's hero stands under a Chaos point 900 away.
        var dive = Scar(0.8);
        var enemyPoint = Point(900, Team.Chaos, 4900);
        dive.Structures.Add(enemyPoint); dive.Points.Add(enemyPoint);
        dive.Enemies.Add(Hero(77, 4800, health: 200));
        TestAssert.True(Summon(new UtilityBrain(0, NoHand), dive, 3, 77).Any(a => a is { Kind: BrainActionKind.Summoner, Slot: 1, Target: 900 }), "Garrison on the enemy point to dive");
        var helper = typeof(UtilityBrain).GetMethod("GarrisonDive", Hidden)!;
        TestAssert.True(helper.Invoke(new UtilityBrain(0, NoHand), [dive, dive.Enemies[0]]) is not null, "a Garrison dive opens the all-in under the point");
        enemyPoint.GarrisonDebuffed = true;
        TestAssert.False(MinimalBrain.UnderEnemyTurret(dive, new Position2(4800, 0), 0.0), "a point under the enemy's Garrison covers nothing");
        // Defend: an enemy hero channels on its own point.
        var defend = Scar(0.9);
        defend.Points.Add(Point(901, Team.Order, 4600));
        var capper = Hero(78, 4700, health: 500); capper.Capturing = 901; defend.Enemies.Add(capper);
        // Owner (19 December 2026: "only when enemies dive"): a capture alone is no dive.
        TestAssert.False(Summon(new UtilityBrain(0, NoHand), defend, 0, 0).Any(a => a.Kind == BrainActionKind.Summoner), "no Garrison on a capture alone");
        // An enemy hero under its point hitting an ally there: Garrison.
        var ally = Ally(60, 4650, 0, health: 400); defend.Allies.Add(ally); capper.AttackTarget = 60;
        TestAssert.True(Summon(new UtilityBrain(0, NoHand), defend, 0, 0).Any(a => a is { Kind: BrainActionKind.Summoner, Slot: 1, Target: 901 }), "Garrison on its point dived");
        // The point's reach is 600 centre to centre (bench, 19 December 2026: a hero at 630 counted as under it): 620 away is no dive.
        capper.Position = new Position2(4600 + 620, 0);
        TestAssert.False(Summon(new UtilityBrain(0, NoHand), defend, 0, 0).Any(a => a.Kind == BrainActionKind.Summoner), "no Garrison when the hero is just past its point's 600");
        capper.Position = new Position2(4600 + 590, 0);
        TestAssert.True(Summon(new UtilityBrain(0, NoHand), defend, 0, 0).Any(a => a is { Kind: BrainActionKind.Summoner, Slot: 1, Target: 901 }), "Garrison when the hero is just inside its point's 600");
        capper.Position = new Position2(4700, 0);
        // Hit from outside its point's reach: no dive.
        var outside = Scar(0.4);
        outside.Points.Add(Point(904, Team.Order, 3200));
        var poker = Hero(80, 4500, health: 500); poker.AttackTarget = outside.Self.Unit.Id; outside.Enemies.Add(poker);
        TestAssert.False(Summon(new UtilityBrain(0, NoHand), outside, 4, 0).Any(a => a.Kind == BrainActionKind.Summoner), "no Garrison when the hero hitting it is outside its point's reach");
        // Dived beside its own point (the hero under the point, hitting it).
        var safe = Scar(0.4);
        safe.Points.Add(Point(902, Team.Order, 4300));
        var diver = Hero(79, 4200, health: 500); diver.AttackTarget = safe.Self.Unit.Id; safe.Enemies.Add(diver);
        TestAssert.True(Summon(new UtilityBrain(0, NoHand), safe, 4, 0).Any(a => a is { Kind: BrainActionKind.Summoner, Slot: 1, Target: 902 }), "Garrison on its point when dived");
        // Nothing to do: no cast.
        var calm = Scar(0.9);
        calm.Points.Add(Point(903, Team.Order, 4300));
        TestAssert.False(Summon(new UtilityBrain(0, NoHand), calm, 0, 0).Any(a => a.Kind == BrainActionKind.Summoner), "no Garrison for nothing");
        // Revive: dead with 20 s to wait, not with 6.
        Observation Dead(double wait)
        {
            var o = Scar(0.0);
            o.Self.Unit.Dead = true;
            o.Self.RespawnIn = wait;
            o.Self.Summoners[0].Name = "SummonerRevive";
            o.Self.Summoners[0].Ready = true;
            return o;
        }
        var revived = new UtilityBrain(0, NoHand);
        TestAssert.True(Run(revived, Dead(20)).Any(a => a is { Kind: BrainActionKind.Summoner, Slot: 0 }), $"Revive on a 20 s wait ({revived.Task})");
        TestAssert.False(Run(new UtilityBrain(0, NoHand), Dead(6)).Any(a => a.Kind == BrainActionKind.Summoner), "no Revive on a 6 s wait");
    }

    [Check("brain.dominion-takes-a-point-on-the-way")]
    public static void DominionTakesAnOpenPointItPasses()
    {
        // Owner (18 December 2026, game 589): Skarner walked past an open point (about 9800, 2900) toward another.
        var me = new Position2(10300, 3000);
        var target = new Position2(6900, 1900);
        var open = new List<(uint, Position2)> { (1, new Position2(9800, 2900)), (2, target) };
        TestAssert.Equal(1u, BrainSeats.PassingPoint(me, target, open, [], []), "takes the open point it passes");
        TestAssert.True(BrainSeats.PassingPoint(me, target, open, [new Position2(9700, 2800)], []) is null, "not one a teammate stands at");
        TestAssert.True(BrainSeats.PassingPoint(me, target, open, [], [new Position2(9500, 3300)]) is null, "not one an enemy hero is near");
        TestAssert.True(BrainSeats.PassingPoint(new Position2(12000, 3000), target, open, [], []) is null, "not one more than 1000 away");
    }

    [Check("brain.utility-no-kite-on-a-kill")]
    public static void UtilityDoesNotKiteAHeroItIsFinishing()
    {
        // Owner (18 December 2026, game 590): Teemo flashed onto a Garen at 13%, stepped about between attacks and lost him.
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        List<BrainAction> Swing(double health, bool fleeing)
        {
            var o = Lane(hp: 0.8, at: 4500);
            o.Self.Unit.AttackRange = 500; o.Self.Unit.Melee = false;
            o.Self.Unit.AttackTarget = 77;
            o.Self.AttackWait = 0.6;
            var e = Hero(77, 4900, health: health);
            e.Melee = true;
            if (fleeing) e.Path.Add(new Position2(6500, 0));
            o.Enemies.Add(e);
            var brain = new UtilityBrain(0, NoHand);
            typeof(UtilityBrain).GetField("_attacking", Hidden)!.SetValue(brain, 77u);
            var acts = new List<BrainAction>();
            typeof(UtilityBrain).GetMethod("Orbwalk", Hidden)!.Invoke(brain, [o, e, acts]);
            return acts;
        }
        TestAssert.True(Swing(500, fleeing: false).Any(a => a.Kind == BrainActionKind.Move), "kites a healthy hero standing in front of it");
        TestAssert.False(Swing(70, fleeing: false).Any(a => a.Kind == BrainActionKind.Move), "no step on a hero at 12%");
        TestAssert.False(Swing(500, fleeing: true).Any(a => a.Kind == BrainActionKind.Move), "no step on a hero walking away");
    }

    [Check("brain.utility-turns-on-a-nearer-hero")]
    public static void UtilityTurnsOnANearerHeroWhenItsTargetGetsAway()
    {
        // Owner (18 December 2026, game 590 at 8:00): Ashe flashed out of a gank; they kept chasing her instead of Sona.
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var o = Lane(hp: 0.9, at: 4500);
        o.Self.Unit.AttackRange = 125; o.Self.Unit.Melee = true; o.Self.Unit.MoveSpeed = 340;
        var ashe = Hero(77, 5100, health: 200); ashe.MoveSpeed = 340; ashe.Path.Add(new Position2(7000, 0));
        var sona = Hero(78, 4750, health: 500);
        o.Enemies.Add(ashe); o.Enemies.Add(sona);
        o.Allies.Add(Ally(2, 4400, 0));
        var brain = new UtilityBrain(0, NoHand);
        var option = typeof(UtilityBrain).GetField("_option", Hidden)!;
        option.SetValue(brain, Enum.ToObject(option.FieldType, 3));
        typeof(UtilityBrain).GetField("_focus", Hidden)!.SetValue(brain, 77u);
        typeof(UtilityBrain).GetField("_allinTarget", Hidden)!.SetValue(brain, 77u);
        var acts = Run(brain, o);
        TestAssert.True(acts.Any(a => a is { Kind: BrainActionKind.Attack, Target: 78 }), $"turns on Sona ({brain.Task})");
    }

    [Check("brain.utility-skillshot-chance")]
    public static void UtilityThrowsLineMissilesWhenTheyCanHit()
    {
        // Owner (18 December 2026, game 590: Nidalee's spears): half lead, and no long throw at a hero that can step out.
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var aim = typeof(UtilityBrain).GetMethod("Aim", Hidden)!;
        BrainAction? Throw(double x, bool moving, bool held = false)
        {
            var spear = new SpellView { Slot = 0, Name = "JavelinToss", Rank = 1, Ready = true, Targeting = 7, CastType = 1, MissileSpeed = 1300,
                                        LineWidth = 40, Range = 1500, CastTime = 0.25, Flags = 0x400 };
            var o = Lane(hp: 0.9, at: 4000);
            o.Self.Spells[0] = spear;
            var e = Hero(77, x, health: 500); e.MoveSpeed = 340; e.Immobile = held;
            if (moving) e.Path.Add(new Position2(x, 2000));
            o.Enemies.Add(e);
            return (BrainAction?)aim.Invoke(new UtilityBrain(0, NoHand), [o, spear, e]);
        }
        TestAssert.True(Throw(5200, moving: false) is not null, "a standing hero at 1200: thrown");
        TestAssert.True(Throw(5200, moving: true) is null, "a hero walking across at 1200: held");
        TestAssert.True(Throw(5200, moving: true, held: true) is not null, "a held hero at 1200: thrown");
        var close = Throw(4500, moving: true);
        TestAssert.True(close is not null, "a hero walking across at 500: thrown");
        // Half lead: at 500 the full lead is about 0.63 s of walking (about 215 up); half of it is about 107.
        TestAssert.True(close!.Value.Point.Z is > 60 and < 160, $"aimed halfway along its path ({close.Value.Point.Z:0})");
    }

    [Check("brain.utility-last-stand")]
    public static void UtilityKeepsItsSurvivalUltimateForSurvival()
    {
        // Owner, 18 December 2026: "Tryndamere does not use his ult when he is about to die"; Kayle and Zilean too, on an ally.
        Observation Fight(string ult, double hp, bool struck, double allyHp = 1.0)
        {
            var o = Lane(hp: hp, at: 3000);
            o.Self.Spells[3] = new SpellView { Slot = 3, Name = ult, Rank = 1, Ready = true, Targeting = ult == "UndyingRage" ? 0 : 1,
                                               Flags = 0x800, Range = 900, CastTime = 0 };
            var e = Hero(77, 3300, health: 600); e.AttackDamage = 90; e.Level = 9; e.AttackTarget = struck ? Me : 0u;
            o.Enemies.Add(e);
            var ally = Ally(2, 3200, 0, 600 * allyHp, 600);
            if (allyHp < 1.0) { var f = Hero(78, 3400, health: 600); f.AttackTarget = 2; f.AttackDamage = 90; o.Enemies.Add(f); }
            o.Allies.Add(ally);
            return o;
        }
        static bool Ult(List<BrainAction> acts, uint on) => acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3 } && a.Target == on);
        TestAssert.True(Ult(Run(new UtilityBrain(0, NoHand), Fight("UndyingRage", 0.2, struck: true)), Me), "Undying Rage when the blows reach its health");
        TestAssert.True(Ult(Run(new UtilityBrain(0, NoHand), Fight("UndyingRage", 0.08, struck: true)), Me), "Undying Rage at 8% when struck");
        TestAssert.False(Run(new UtilityBrain(0, NoHand), Fight("UndyingRage", 0.9, struck: true)).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3 }),
            "not at 90%, not even in the fight");
        TestAssert.False(Run(new UtilityBrain(0, NoHand), Fight("UndyingRage", 0.2, struck: false)).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3 }),
            "not when nothing strikes it");
        TestAssert.True(Ult(Run(new UtilityBrain(0, NoHand), Fight("JudicatorIntervention", 1.0, struck: false, allyHp: 0.08)), 2), "Kayle saves the dying ally");
        TestAssert.True(Ult(Run(new UtilityBrain(0, NoHand), Fight("ChronoShift", 0.08, struck: true)), Me), "Zilean on itself");
    }

    [Check("brain.utility-support-gold")]
    public static void UtilitySupportsLeaveTheWaveAndBuyAGoldItem()
    {
        // Owner, 18 December 2026: "supports should avoid CS and build gold items early"; one gold item by champion; Alistar and Leona
        // with a marksman are supports; with its partner near (1200) it leaves the wave, alone it farms.
        Observation Bot(double partnerAt, ChampionClass mine = ChampionClass.Support, ChampionClass partner = ChampionClass.Marksman)
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Time = 200.0;
            o.Self.Class = mine;
            var mate = Ally(2, partnerAt, 0); mate.RoleLane = o.LaneId; mate.Class = partner;
            o.Allies.Add(mate);
            o.Minions.Add(Minion(10, Team.Order, 3300));
            o.Minions.Add(Minion(20, Team.Chaos, 3500, health: 30));
            return o;
        }
        static bool LastHit(List<BrainAction> acts) => acts.Any(a => a is { Kind: BrainActionKind.Attack, Target: 20 });
        TestAssert.False(LastHit(Run(new UtilityBrain(0, NoHand), Bot(3100))), "a support leaves the last hit to its carry beside it");
        TestAssert.True(LastHit(Run(new UtilityBrain(0, NoHand), Bot(6000))), "alone, it takes it");
        TestAssert.False(LastHit(Run(new UtilityBrain(0, NoHand), Bot(3100, ChampionClass.Tank))), "Alistar beside a marksman is a support");
        TestAssert.True(LastHit(Run(new UtilityBrain(0, NoHand), Bot(3100, ChampionClass.Tank, ChampionClass.Mage))), "a tank beside a mage is not");
        TestAssert.True(LastHit(Run(new UtilityBrain(0, NoHand), Bot(3100, ChampionClass.Marksman, ChampionClass.Support))), "the carry takes it");

        TestAssert.Equal(3132, UtilityBrain.GoldItemFor("Taric"), "Taric: Heart of Gold");
        TestAssert.Equal(3098, UtilityBrain.GoldItemFor("Janna"), "Janna: Kage's Lucky Pick");
        TestAssert.Equal(3096, UtilityBrain.GoldItemFor("Soraka"), "Soraka: Philosopher's Stone");
        Observation Shop(string champion, ChampionClass c)
        {
            var o = Bot(3100, c);
            o.Self.Unit.Position = o.OwnFountain;
            o.Minions.Clear();
            o.Self.Champion = champion;
            o.Self.CanShop = true;
            o.Self.Gold = 475;
            var shop = new FakeShop();
            shop.Items[3096] = (700, [1004, 1006]); shop.Items[1004] = (180, []); shop.Items[1006] = (180, []);
            shop.Items[3132] = (825, [1028]); shop.Items[1028] = (475, []);
            shop.Items[3098] = (765, [1052]); shop.Items[1052] = (435, []);
            o.Shop = shop;
            return o;
        }
        TestAssert.True(Run(new UtilityBrain(0, NoHand), Shop("Soraka", ChampionClass.Support)).Contains(BrainAction.Buy(1004)) ||
            Run(new UtilityBrain(0, NoHand), Shop("Soraka", ChampionClass.Support)).Contains(BrainAction.Buy(1006)), "Soraka starts on the Philosopher's Stone");
        TestAssert.True(Run(new UtilityBrain(0, NoHand), Shop("Janna", ChampionClass.Support)).Contains(BrainAction.Buy(1052)), "Janna on the Kage's Lucky Pick");
        TestAssert.True(Run(new UtilityBrain(0, NoHand), Shop("Alistar", ChampionClass.Tank)).Contains(BrainAction.Buy(1028)), "Alistar on the Heart of Gold");
        TestAssert.False(Run(new UtilityBrain(0, NoHand), Shop("Annie", ChampionClass.Mage)).Any(a => a.Kind == BrainActionKind.Buy && a.Item is 1004 or 1006 or 1028 or 1052),
            "a mage buys no gold item");
    }

    [Check("brain.utility-expunge-waits-for-venom")]
    public static void UtilityExpungeWaitsForVenom()
    {
        // Owner, 18 December 2026: Twitch's Expunge only hurts poisoned units; it waits for stacks.
        List<BrainAction> Fight(int venom, double hp = 1.0, bool leaving = false, double at = 3400)
        {
            var o = Lane(hp: 0.9, at: 3000);
            o.Self.Spells[2] = new SpellView { Slot = 2, Name = "Expunge", Rank = 1, Ready = true, Targeting = 4, Flags = 0x400, Range = 1200, CastTime = 0 };
            var e = Hero(77, at, health: 600 * hp); e.Venom = venom;
            if (leaving) e.Path.Add(new Position2(6000, 0));
            o.Enemies.Add(e);
            var brain = new UtilityBrain(0, NoHand);
            const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var option = typeof(UtilityBrain).GetField("_option", Hidden)!;
            option.SetValue(brain, Enum.ToObject(option.FieldType, 3));
            typeof(UtilityBrain).GetField("_focus", Hidden)!.SetValue(brain, 77u);
            typeof(UtilityBrain).GetField("_allinTarget", Hidden)!.SetValue(brain, 77u);
            return Run(brain, o);
        }
        static bool E(List<BrainAction> acts) => acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 2 });
        TestAssert.False(E(Fight(0)), "no venom: no Expunge");
        TestAssert.False(E(Fight(1)), "one stack on a healthy hero: it waits");
        TestAssert.True(E(Fight(3)), "three stacks: Expunge");
        TestAssert.True(E(Fight(1, hp: 0.2)), "one stack on a hero under 25%");
        TestAssert.True(E(Fight(2, leaving: true, at: 4100)), "two stacks on a hero leaving the area");
    }

    private static string _lastTask = "";

    [Check("brain.utility-spell-conditions")]
    public static void UtilityCastsSpellsOnlyWhereTheyWork()
    {
        // Owner, 18 December 2026: "check every spell of that kind and every scenario like it, for every champion".
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        List<BrainAction> Fight(SpellView spell, double hp = 0.9, Func<Position2, bool>? walkable = null, Action<Observation>? more = null, bool allin = true)
        {
            var o = Lane(hp: hp, at: 3000);
            o.Self.Spells[spell.Slot] = spell;
            o.Walkable = walkable;
            var e = Hero(77, 3300, health: 500);
            o.Enemies.Add(e);
            more?.Invoke(o);
            var brain = new UtilityBrain(0, NoHand);
            if (allin)
            {
                var option = typeof(UtilityBrain).GetField("_option", Hidden)!;
                option.SetValue(brain, Enum.ToObject(option.FieldType, 3));
                typeof(UtilityBrain).GetField("_focus", Hidden)!.SetValue(brain, 77u);
                typeof(UtilityBrain).GetField("_allinTarget", Hidden)!.SetValue(brain, 77u);
            }
            var r = Run(brain, o);
            _lastTask = brain.Task;
            return r;
        }
        static bool Cast(List<BrainAction> acts, int slot) => acts.Any(a => a is { Kind: BrainActionKind.Cast } && a.Slot == slot);

        // Nunu's Consume reaches enemies, neutral units and minions, not champions.
        var consume = new SpellView { Slot = 0, Name = "Consume", Rank = 1, Ready = true, Targeting = 1, Flags = 0x400 | 0x4000 | 0x8000, Range = 600 };
        TestAssert.False(Cast(Fight(consume), 0), "Consume is not cast at a champion");
        var smite = new SpellView { Slot = 0, Name = "TestNuke", Rank = 1, Ready = true, Targeting = 1, Flags = 0x400 | 0x4000 | 0x8000 | 0x10000, Range = 600 };
        TestAssert.True(Cast(Fight(smite), 0), "a unit nuke that reaches champions is");

        // Second casts that undo the first.
        var curl = new SpellView { Slot = 1, Name = "DefensiveBallCurlCancel", Rank = 1, Ready = true, Targeting = 0, Flags = 0x800 | 0x10000 };
        TestAssert.False(Cast(Fight(curl), 1), "Rammus does not end his Defensive Ball Curl");
        var locus = new SpellView { Slot = 1, Name = "XerathLocusOfPowerToggle", Rank = 1, Ready = true, Targeting = 0, Flags = 0x400 | 0x10000 };
        TestAssert.False(Cast(Fight(locus), 1), "Xerath stays in Locus of Power with a champion near");
        var back = new SpellView { Slot = 1, Name = "leblancslidereturn", Rank = 1, Ready = true, Targeting = 0, Flags = 0x400 | 0x10000 };
        TestAssert.False(Cast(Fight(back), 1), "LeBlanc stays in the fight healthy");
        var fleeing = Fight(back, hp: 0.25, allin: false, more: o => o.Enemies.Add(Hero(78, 3250, health: 500)));
        TestAssert.True(Cast(fleeing, 1), "LeBlanc goes back on her way out: " + _lastTask + " " + string.Join(",", fleeing.Select(a => a.Kind + ":" + a.Slot)));

        // Vayne's Condemn stuns only against a wall.
        var condemn = new SpellView { Slot = 2, Name = "VayneCondemn", Rank = 1, Ready = true, Targeting = 1, Flags = 0x400 | 0x10000, Range = 450,
                                      Effect = new SpellEffect(0.6, 0, 0, 0, 0, 0, 0) };
        TestAssert.False(Cast(Fight(condemn, walkable: _ => true), 2), "no Condemn in open ground");
        TestAssert.True(Cast(Fight(condemn, walkable: p => p.X < 3500), 2), "Condemn with a wall 200 behind the champion");
        TestAssert.True(Cast(Fight(condemn, hp: 0.35, walkable: _ => true, more: o => o.Enemies[0].AttackTarget = Me), 2),
            "Condemn to peel a champion on her at low health: " + _lastTask);
    }

    [Check("brain.utility-escape-combos")]
    public static void UtilityEscapesWithItsCombos()
    {
        // Owner, 18 December 2026: "Champions could use some combos to escape. Like J4 E + Q."
        Observation Chased()
        {
            var o = Lane(hp: 0.25, at: 3000);
            o.Enemies.Add(Hero(77, 3300, health: 600));
            return o;
        }
        var j4 = Chased();
        j4.Self.Spells[0] = new SpellView { Slot = 0, Name = "JarvanIVDragonStrike", Rank = 1, Ready = true, Targeting = 6, Range = 770, Flags = 0x400 };
        j4.Self.Spells[2] = new SpellView { Slot = 2, Name = "JarvanIVDemacianStandard", Rank = 1, Ready = true, Targeting = 6, Range = 830, Flags = 0x400 };
        var brain = new UtilityBrain(0, NoHand);
        var first = Run(brain, j4);
        TestAssert.True(first.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 2 } && a.Point.X < 3000), "J4 plants his standard toward home");
        j4.Time += 0.3;
        var second = Run(brain, j4);
        TestAssert.True(second.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 } && a.Point.X < 3000), "then Dragon Strikes onto it");

        var kata = Chased();
        kata.Self.Spells[2] = new SpellView { Slot = 2, Name = "ShadowStep", Rank = 1, Ready = true, Targeting = 1, Range = 700, Flags = 0x400 | 0x800 };
        kata.Minions.Add(Minion(30, Team.Order, 2500));
        TestAssert.True(Run(new UtilityBrain(0, NoHand), kata).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 2, Target: 30 }), "Katarina steps onto her minion toward home");
        var healthy = Chased();
        healthy.Self.Unit.Health = 540;
        healthy.Self.Spells[2] = kata.Self.Spells[2];
        healthy.Minions.Add(Minion(30, Team.Order, 2500));
        TestAssert.False(Run(new UtilityBrain(0, NoHand), healthy).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 2, Target: 30 }), "not when healthy");
    }

    [Check("brain.utility-farm-stack-spells")]
    public static void UtilityFarmsWithItsStackingSpellsAndSparesDoomedMinions()
    {
        // Owner, 18 December 2026: "really improve the farming".
        var veigar = Lane(hp: 1.0, at: 3000);
        veigar.Self.Unit.MaxMana = 400; veigar.Self.Unit.Mana = 160; // 40%: under the 50% the ordinary spell farm keeps
        veigar.Self.UsesMana = true;
        veigar.Self.Spells[0] = new SpellView { Slot = 0, Name = "VeigarBalefulStrike", Rank = 1, Ready = true, Targeting = 1, Range = 650, Flags = 0x400 | 0x8000 | 0x10000,
                                                Amount = 80, Coefficient = 0.6 };
        veigar.Minions.Add(Minion(10, Team.Order, 3300));
        veigar.Minions.Add(Minion(20, Team.Chaos, 3500, health: 70));
        TestAssert.True(Run(new UtilityBrain(0, NoHand), veigar).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0, Target: 20 }), "Veigar takes the minion with Baleful Strike");

        // A minion the hits on their way kill first is not swung at.
        var doomed = Lane(hp: 1.0, at: 3000);
        doomed.Minions.Add(Minion(10, Team.Order, 3300));
        var m = Minion(20, Team.Chaos, 3500, health: 30); m.HealthAtAttack = -5;
        doomed.Minions.Add(m);
        TestAssert.False(Run(new UtilityBrain(0, NoHand), doomed).Any(a => a is { Kind: BrainActionKind.Attack, Target: 20 }), "no swing at a minion already dying");
    }

    [Check("brain.utility-running-spells")]
    public static void UtilityKeepsItsRunningSpellsAndTogglesEnrage()
    {
        // Bots-report review, 18 December 2026: Sion's E 654 casts in 22 minutes; Anivia's R on and off about once a minute.
        var anivia = Lane(hp: 0.9, at: 3000);
        anivia.Self.Spells[3] = new SpellView { Slot = 3, Name = "GlacialStorm", Rank = 1, Ready = true, Targeting = 0, Flags = 0x400 | 0x10000, Range = 625 };
        anivia.Self.Buffs.Add("GlacialStorm");
        anivia.Enemies.Add(Hero(77, 3300, health: 200));
        TestAssert.False(Run(new UtilityBrain(0, NoHand), anivia).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3 }), "the storm stays on with a champion near");
        var empty = Lane(hp: 0.9, at: 3000);
        empty.Self.Spells[3] = anivia.Self.Spells[3];
        empty.Self.Buffs.Add("GlacialStorm");
        var brain = new UtilityBrain(0, NoHand);
        Run(brain, empty);
        empty.Time += 2.5;
        TestAssert.True(Run(brain, empty).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3 }), "and goes off 2 s after the last champion left");

        var sion = Lane(hp: 0.9, at: 3000);
        sion.Self.Spells[2] = new SpellView { Slot = 2, Name = "Enrage", Rank = 1, Ready = true, Targeting = 0, Flags = 0x800 };
        sion.Self.Buffs.Add("Enrage");
        sion.Enemies.Add(Hero(77, 3300, health: 500));
        var sb = new UtilityBrain(0, NoHand);
        var casts = 0;
        for (var i = 0; i < 20; i++) { casts += Run(sb, sion).Count(a => a is { Kind: BrainActionKind.Cast, Slot: 2 }); sion.Time += 0.25; }
        TestAssert.Equal(0, casts, "Enrage on beside a champion: not switched");
    }

    [Check("brain.utility-ultimates-by-kind")]
    public static void UtilityCastsUltimatesByTheirKind()
    {
        // Owner, 18 December 2026: executions when they kill, channels on two or a held one, Karthus and Soraka across the map.
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        List<BrainAction> Fight(SpellView r, double targetHealth, Action<Observation>? more = null)
        {
            var o = Lane(hp: 0.9, at: 3000);
            o.Self.Spells[3] = r;
            var e = Hero(77, 3300, health: targetHealth);
            e.MaxHealth = 1000;
            o.Enemies.Add(e);
            more?.Invoke(o);
            var brain = new UtilityBrain(0, NoHand);
            var option = typeof(UtilityBrain).GetField("_option", Hidden)!;
            option.SetValue(brain, Enum.ToObject(option.FieldType, 3));
            typeof(UtilityBrain).GetField("_focus", Hidden)!.SetValue(brain, 77u);
            typeof(UtilityBrain).GetField("_allinTarget", Hidden)!.SetValue(brain, 77u);
            return Run(brain, o);
        }
        static bool R(List<BrainAction> acts) => acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3 });
        var garen = new SpellView { Slot = 3, Name = "GarenJustice", Rank = 1, Ready = true, Targeting = 1, Range = 400, Flags = 0x400 | 0x10000,
                                    Amount = 175, Amount2 = 3.5 };
        TestAssert.True(R(Fight(garen, 300)), "Judgment on a champion it kills (175 + 700/3.5 = 375 > 300)");
        TestAssert.False(R(Fight(garen, 600)), "not on one it does not");
        // Owner, 20 December 2026 ("Cho'Gath never casts his ultimate, 0 times in 3 games out of 3"): Feast (1.0.0.132 data: range 100,
        // CastRangeUseBoundingBoxes, Effect2 300-650 + 0.7 AP, true damage). Cho'Gath (radius 80, attack range 130) fights from 275 of a
        // radius-65 champion's centre; the server takes Feast within 245 and walks in from farther.
        List<BrainAction> Feast(double gap, double targetHealth)
        {
            var feast = new SpellView { Slot = 3, Name = "Feast", Rank = 1, Ready = true, Targeting = 1, Range = 100, BoundingBoxes = true,
                                        Flags = 0x1C400, Amount = 100, Amount2 = 300, Coefficient = 0.7 };
            return Fight(feast, targetHealth, o =>
            {
                o.Self.Unit.Radius = 80; o.Self.Unit.AttackRange = 130;
                o.Enemies[^1].Position = new Position2(o.Self.Unit.Position.X + gap, 0);
            });
        }
        TestAssert.True(R(Feast(240, 250)), "Feast at 240 on a champion it kills (edge to edge: 100 + 80 + 65 = 245)");
        TestAssert.True(R(Feast(275, 250)), "Feast from its attack reach (275): cast, the server walks it in");
        TestAssert.False(R(Feast(240, 400)), "not on one it does not kill (300 true damage)");
        TestAssert.False(R(Feast(700, 250)), "not from 700: out of its reach and of the walk-in");
        var mf = new SpellView { Slot = 3, Name = "MissFortuneBulletTime", Rank = 1, Ready = true, Targeting = 3, Range = 1400, Radius = 400, Flags = 0x400 | 0x10000 };
        TestAssert.False(R(Fight(mf, 300)), "Bullet Time not on one lone champion");
        TestAssert.True(R(Fight(mf, 300, o => o.Enemies.Add(Hero(78, 3400, health: 500)))), "Bullet Time on two");

        var karthus = Lane(hp: 0.9, at: 0);
        karthus.Self.Unit.Position = new Position2(-200, 0);
        karthus.Self.Spells[3] = new SpellView { Slot = 3, Name = "FallenOne", Rank = 1, Ready = true, Targeting = 0, Range = 10000, Flags = 0x400 | 0x10000,
                                                 Amount = 250, Coefficient = 0.6 };
        var far = Hero(77, 9000, health: 150); karthus.Enemies.Add(far);
        TestAssert.True(R(Run(new UtilityBrain(0, NoHand), karthus)), "Requiem on a champion it kills across the map");
        var soraka = Lane(hp: 0.9, at: 3000);
        soraka.Self.Spells[3] = new SpellView { Slot = 3, Name = "Wish", Rank = 1, Ready = true, Targeting = 4, Range = 25000, Flags = 0x800 | 0x10000 };
        var hurt = Ally(2, 8000, 0, 100, 600); soraka.Allies.Add(hurt);
        soraka.Enemies.Add(Hero(77, 8300, health: 500));
        TestAssert.True(R(Run(new UtilityBrain(0, NoHand), soraka)), "Wish for an ally under 25% in a fight far away");
    }

    [Check("brain.utility-feast-stacks-and-hawkshot-sight")]
    public static void UtilityFeastsForStacksAndHawksForSight()
    {
        // Owner, 20 December 2026 ("1 Oui. 2 Oui."): Cho'Gath's Feast on the big minions and monsters for stacks (Feast.luaobj: 1000 + 0.7 AP
        // off heroes, 6 stacks at most), kept for champions in sight; Ashe's Hawkshot (a 1000 sight bubble for 8 s, no damage) for sight,
        // not at a champion already seen.
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        static bool R(List<BrainAction> acts, uint target) => acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3 } && a.Target == target);
        Observation Cho(double minionHealth, bool big, int stacks = 0, bool heroNear = false)
        {
            var o = Rift(hp: 1.0, at: 4000);
            o.Time = 700.0; o.Self.Unit.Level = 6; o.Self.Unit.Radius = 80; o.Self.Unit.AttackRange = 130;
            o.Self.Spells[3] = new SpellView { Slot = 3, Name = "Feast", Rank = 1, Ready = true, Targeting = 1, Range = 100, BoundingBoxes = true,
                                               Flags = 0x1C400, Amount = 100, Amount2 = 300, Coefficient = 0.7 };
            if (stacks > 0) o.Self.BuffStacks["Feast"] = stacks;
            var cannon = Minion(501, Team.Chaos, 4250, health: minionHealth);
            cannon.MaxHealth = 700; cannon.Big = big;
            o.Minions.Add(cannon);
            if (heroNear) o.Enemies.Add(Hero(77, 5000, health: 600));
            return o;
        }
        TestAssert.True(R(Run(new UtilityBrain(0, NoHand), Cho(600, big: true)), 501), "Feast on a cannon minion it kills (1000 off heroes)");
        TestAssert.False(R(Run(new UtilityBrain(0, NoHand), Cho(600, big: false)), 501), "not on a small minion");
        TestAssert.False(R(Run(new UtilityBrain(0, NoHand), Cho(1200, big: true)), 501), "not on one it does not kill");
        TestAssert.False(R(Run(new UtilityBrain(0, NoHand), Cho(600, big: true, stacks: 6)), 501), "not with six stacks");
        TestAssert.False(R(Run(new UtilityBrain(0, NoHand), Cho(600, big: true, heroNear: true)), 501), "kept with an enemy champion in sight within 1500");
        var dragon = Rift(hp: 1.0, at: 4000);
        dragon.Time = 1200.0; dragon.Self.Unit.Level = 9; dragon.Self.Unit.Radius = 80;
        dragon.Self.Spells[3] = new SpellView { Slot = 3, Name = "Feast", Rank = 2, Ready = true, Targeting = 1, Range = 100, BoundingBoxes = true, Flags = 0x1C400 };
        dragon.Monsters.Add(new UnitView { Id = 601, Kind = UnitKind.Monster, Team = Team.Neutral, Position = new Position2(4300, 0), Health = 900,
                                           MaxHealth = 3500, HealthAtAttack = 900, Radius = 100, Big = true, Lane = 6 });
        TestAssert.True(R(Run(new UtilityBrain(0, NoHand), dragon), 601), "Feast finishes a Dragon under 1000");

        // Hawkshot: not at a champion in sight; at the place one was seen 1.0 s ago within 1500.
        Observation Ashe(double time, bool seen)
        {
            var o = Rift(hp: 1.0, at: 4000);
            o.Time = time; o.Self.Unit.Level = 6;
            var hawk = o.Self.Spells[2];
            hawk.Rank = 1; hawk.Ready = true; hawk.Name = "AsheSpiritOfTheHawk"; hawk.Targeting = 6; hawk.Flags = 0x14000; hawk.Range = 2500;
            hawk.Radius = 299.3; hawk.MissileSpeed = 1400; hawk.CastType = 3; hawk.CastTime = 0.25;
            if (seen) o.Enemies.Add(Hero(77, 4900, health: 500));
            return o;
        }
        static bool E(List<BrainAction> acts) => acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 2 });
        var ashe = new UtilityBrain(0, NoHand);
        var option = typeof(UtilityBrain).GetField("_option", Hidden)!;
        option.SetValue(ashe, Enum.ToObject(option.FieldType, 3));
        typeof(UtilityBrain).GetField("_focus", Hidden)!.SetValue(ashe, 77u);
        typeof(UtilityBrain).GetField("_allinTarget", Hidden)!.SetValue(ashe, 77u);
        TestAssert.False(E(Run(ashe, Ashe(600.0, seen: true))), "not at a champion in sight");
        var vanished = Run(ashe, Ashe(601.0, seen: false));
        TestAssert.True(vanished.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 2 } && Math.Abs(a.Point.X - 4900) < 1.0),
            $"at the place it vanished ({ashe.Task})");
        var once = new UtilityBrain(0, NoHand);
        Run(once, Ashe(600.0, seen: true));
        TestAssert.False(E(Run(once, Ashe(605.0, seen: false))), "not 5 s after it vanished");

        // On the way to Dragon: at the pit from 800 to its range, without a ward or an ally there.
        var pit = Rift(hp: 1.0, at: 4000);
        pit.Time = 900.0;
        pit.DragonCamp = 6;
        pit.Camps.Add(new CampView { Index = 6, Position = new Position2(6000, 0) });
        var pitHawk = pit.Self.Spells[2];
        pitHawk.Rank = 1; pitHawk.Ready = true; pitHawk.Name = "AsheSpiritOfTheHawk"; pitHawk.Targeting = 6; pitHawk.Flags = 0x14000; pitHawk.Range = 2500;
        var hawkPit = typeof(UtilityBrain).GetMethod("HawkPit", Hidden)!;
        var pitActs = new List<BrainAction>();
        TestAssert.True((bool)hawkPit.Invoke(new UtilityBrain(0, NoHand), [pit, 6, pitActs])! &&
            pitActs.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 2 } && Math.Abs(a.Point.X - 6000) < 1.0), "Hawkshot at the Dragon pit from 2000");
        pit.Wards.Add(new Position2(5800, 0));
        TestAssert.False((bool)hawkPit.Invoke(new UtilityBrain(0, NoHand), [pit, 6, new List<BrainAction>()])!, "not with a ward of its team at the pit");
    }

    [Check("brain.utility-spell-conditions-2")]
    public static void UtilityCastsConditionalSpellsWhereTheyWork()
    {
        // Owner, 18 December 2026: Cassiopeia's E on poison, Annie's stun kept, Lee Sin's second Q onto a lone champion, spell shields,
        // traps dropped in flight, nukes for last hits, Sight Wards.
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        List<BrainAction> Allin(Observation o)
        {
            var brain = new UtilityBrain(0, NoHand);
            var option = typeof(UtilityBrain).GetField("_option", Hidden)!;
            option.SetValue(brain, Enum.ToObject(option.FieldType, 3));
            typeof(UtilityBrain).GetField("_focus", Hidden)!.SetValue(brain, 77u);
            typeof(UtilityBrain).GetField("_allinTarget", Hidden)!.SetValue(brain, 77u);
            return Run(brain, o);
        }
        Observation Cass(bool poisoned)
        {
            var o = Lane(hp: 0.9, at: 3000);
            o.Self.Spells[2] = new SpellView { Slot = 2, Name = "CassiopeiaTwinFang", Rank = 1, Ready = true, Targeting = 1, Range = 700, Flags = 0x400 | 0x10000 };
            var e = Hero(77, 3400, health: 500); if (poisoned) e.Buffs.Add("CassiopeiaNoxiousBlastPoison");
            o.Enemies.Add(e);
            return o;
        }
        TestAssert.False(Allin(Cass(false)).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 2 }), "no Twin Fang on a clean champion");
        TestAssert.True(Allin(Cass(true)).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 2 }), "Twin Fang on a poisoned one");

        // Owner, 19 December 2026 ("Lee Sin bot does not use his Q2"): the mark is the script's BlindMonkQOne (BlindMonkQOneChaos on the
        // Chaos side); the check looked for BlindMonkSonicWave, which no script gives.
        Observation Lee(int around, string mark = "BlindMonkQOne")
        {
            var o = Lane(hp: 0.9, at: 3000);
            o.Self.Spells[0] = new SpellView { Slot = 0, Name = "BlindMonkQTwo", Rank = 1, Ready = true, Targeting = 4, Range = 1300, Flags = 0x400 | 0x10000 };
            var e = Hero(77, 3800, health: 400); e.Buffs.Add(mark); o.Enemies.Add(e);
            for (var i = 0; i < around; i++) o.Enemies.Add(Hero((uint)(80 + i), 3900 + 50 * i, health: 600));
            return o;
        }
        TestAssert.True(Allin(Lee(0)).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "Resonating Strike onto a lone champion");
        TestAssert.True(Allin(Lee(0, "BlindMonkQOneChaos")).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "the Chaos side's mark too");
        TestAssert.False(Allin(Lee(0, "BlindMonkSonicWave")).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "not on a buff no script gives");
        TestAssert.False(Allin(Lee(1)).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "not into two");
        {
            // On a camp: the monster views carry no buffs, so with no champion marked the mark is on the camp.
            var o = Lane(hp: 0.9, at: 3000);
            o.Self.Spells[0] = new SpellView { Slot = 0, Name = "BlindMonkQTwo", Rank = 1, Ready = true, Targeting = 4, Range = 1300, Flags = 0x400 | 0x10000 };
            var wolf = Camp(600, 6, 3400, 0);
            o.Monsters.Add(wolf);
            var acts = new List<BrainAction>();
            Call(new UtilityBrain(0, NoHand), "CastSpells", o, acts, wolf);
            TestAssert.True(acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "Resonating Strike onto the camp it marked");
            var lane = Lane(hp: 0.9, at: 3000);
            lane.Self.Spells[0] = new SpellView { Slot = 0, Name = "BlindMonkQTwo", Rank = 1, Ready = true, Targeting = 4, Range = 1300, Flags = 0x400 | 0x10000 };
            lane.Enemies.Add(Hero(77, 3800, health: 400));
            TestAssert.False(Allin(lane).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "not on lane onto a champion it did not mark");
        }

        var sivir = Lane(hp: 0.9, at: 3000);
        sivir.Self.Spells[2] = new SpellView { Slot = 2, Name = "SpellShield", Rank = 1, Ready = true, Targeting = 0, Flags = 0x800 };
        sivir.Shots.Add(new ShotView(5, new Position2(3200, 0), new Position2(-1, 0), 1600, 60, 900));
        TestAssert.True(Run(new UtilityBrain(0, NoHand), sivir).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 2 }), "Spell Shield against the bolt about to land");

        var teemo = Lane(hp: 0.3, at: 3000);
        teemo.Self.Spells[3] = new SpellView { Slot = 3, Name = "BantamTrap", Rank = 1, Ready = true, Targeting = 6, Range = 230, Flags = 0x400 };
        teemo.Enemies.Add(Hero(77, 3300, health: 600));
        TestAssert.True(Run(new UtilityBrain(0, NoHand), teemo).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3 }), "a mushroom where it stands as it flees");

        var annie = Lane(hp: 1.0, at: 3000);
        annie.Self.Unit.MaxMana = 400; annie.Self.Unit.Mana = 180; annie.Self.UsesMana = true;
        annie.Self.AttackWait = 0.8;
        annie.Self.Spells[0] = new SpellView { Slot = 0, Name = "Disintegrate", Rank = 1, Ready = true, Targeting = 1, Range = 625, Flags = 0x400 | 0x8000 | 0x10000,
                                               Amount = 85, Coefficient = 0.7 };
        annie.Minions.Add(Minion(10, Team.Order, 3300));
        annie.Minions.Add(Minion(20, Team.Chaos, 3500, health: 70));
        TestAssert.True(Run(new UtilityBrain(0, NoHand), annie).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0, Target: 20 }), "Annie takes the last hit with Q while her attack cools");
        annie.Self.Buffs.Add("Pyromania_particle");
        TestAssert.False(Run(new UtilityBrain(0, NoHand), annie).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "not with her stun ready");
    }

    [Check("brain.utility-spells-audit")]
    public static void UtilityCastsTheSpellsTheAuditFoundUnused()
    {
        // Spells audit, 18 December 2026 (every champion's four spells on the 1.0.0.132 data, in lane, trade, all-in, flight and ally scenes):
        // the empowered attacks, the friends-only fight buffs, Soraka's heal, Yorick's Omen, the drag casts and Orianna's ball commands.
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        List<BrainAction> Fight(Observation o, int option = 3)
        {
            var brain = new UtilityBrain(0, NoHand);
            var field = typeof(UtilityBrain).GetField("_option", Hidden)!;
            field.SetValue(brain, Enum.ToObject(field.FieldType, option));
            typeof(UtilityBrain).GetField("_focus", Hidden)!.SetValue(brain, 77u);
            typeof(UtilityBrain).GetField("_allinTarget", Hidden)!.SetValue(brain, 77u);
            return Run(brain, o);
        }
        static bool Cast(List<BrainAction> acts, int slot) => acts.Any(a => a.Kind == BrainActionKind.Cast && a.Slot == slot);
        Observation With(SpellView s, double enemyAt = 3300, double enemyHealth = 500)
        {
            var o = Lane(hp: 0.9, at: 3000);
            o.Self.Spells[s.Slot] = s;
            o.Enemies.Add(Hero(77, enemyAt, health: enemyHealth));
            return o;
        }
        // Garen's Decisive Strike: cast on himself, its data scanning minions and neutrals (0x6D404), not heroes.
        var garen = new SpellView { Slot = 0, Name = "GarenSlash3", Rank = 1, Ready = true, Targeting = 0, Range = 300, Radius = 210, Flags = 0x6D404 };
        TestAssert.True(Cast(Fight(With(garen)), 0), "Decisive Strike in an all-in");
        // Nunu's Blood Boil: on the ally hitting the champion, else on himself.
        var nunu = new SpellView { Slot = 1, Name = "BloodBoil", Rank = 1, Ready = true, Targeting = 1, Range = 700, Flags = 0x18804 };
        var buddy = With(nunu, 3500, 700);
        var carry = Ally(2, 3200, 0, 900, 1000); carry.AttackDamage = 120; carry.AttackTarget = 77; buddy.Allies.Add(carry);
        TestAssert.True(Fight(buddy).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 1, Target: 2 }), "Blood Boil on the ally hitting the champion");
        TestAssert.True(Fight(With(nunu)).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 1, Target: Me }), "Blood Boil on himself alone");
        TestAssert.False(Cast(Fight(With(nunu), option: 0), 1), "not out of a fight");
        // Soraka's Astral Blessing heals the hurt ally.
        var soraka = new SpellView { Slot = 1, Name = "AstralBlessing", Rank = 1, Ready = true, Targeting = 1, Range = 750, Flags = 0x18800,
                                     Effect = SpellEffects.Of("AstralBlessing") };
        var hurt = With(soraka, 3500, 900);
        var friend = Ally(2, 3200, 0, 250, 1000); hurt.Allies.Add(friend); hurt.Enemies[0].AttackTarget = 2;
        TestAssert.True(Fight(hurt, 2).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 1, Target: 2 }), "Astral Blessing on the hurt ally");
        // Yorick's Omen of Death: on a dying ally in a fight, never on a healthy one.
        var yorick = new SpellView { Slot = 3, Name = "YorickReviveAlly", Rank = 1, Ready = true, Targeting = 1, Range = 850, Flags = 0x10800 };
        var dying = With(yorick, 3500, 900);
        dying.Allies.Add(Ally(2, 3200, 0, 150, 1000));
        TestAssert.True(Fight(dying, 2).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3, Target: 2 }), "Omen of Death on the dying ally");
        var fine = With(yorick, 3500, 900);
        fine.Allies.Add(Ally(2, 3200, 0, 900, 1000));
        TestAssert.False(Cast(Fight(fine), 3), "not on a healthy one");
        // Viktor's Death Ray: a drag from short of the champion to past it.
        var viktor = new SpellView { Slot = 2, Name = "ViktorDeathRay", Rank = 1, Ready = true, Targeting = 8, Range = 550, Radius = 300, Flags = 0x54C0C };
        var ray = Fight(With(viktor, 3400)).FirstOrDefault(a => a is { Kind: BrainActionKind.Cast, Slot: 2 });
        TestAssert.True(ray.Kind == BrainActionKind.Cast && ray.End.X > 3400 && ray.Point.X < 3400 && ray.Point.X - 3000 <= 550,
            $"Death Ray dragged through the champion ({ray.Point.X:F0} -> {ray.End.X:F0})");
        TestAssert.False(Cast(Fight(With(viktor, 4400)), 2), "not at one beyond the start's reach and the ray's length");
        // Orianna's Dissonance around the ball.
        var orianna = new SpellView { Slot = 1, Name = "OrianaDissonanceCommand", Rank = 1, Ready = true, Targeting = 9, Range = 10000, Radius = 20, Flags = 0x54C04 };
        var near = With(orianna, 3600); near.Self.Ball = new Position2(3550, 0);
        TestAssert.True(Cast(Fight(near), 1), "Dissonance with the champion by the ball");
        var away = With(orianna, 3600); away.Self.Ball = new Position2(2500, 0);
        TestAssert.False(Cast(Fight(away), 1), "not with the ball elsewhere");
    }

    [Check("brain.utility-team-plan")]
    public static void UtilityTeamPlansAndCalls()
    {
        // Owner (18 December 2026): useful team talk (focus, Flash, recalls, essentials only), grouping to end the game (after an advantage,
        // by lead, by time) and defending together; by map (no plan on the Crystal Scar, groups of two on the Twisted Treeline).
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        static string Plan(UtilityBrain b) => typeof(UtilityBrain).GetField("_plan", Hidden)!.GetValue(b)!.ToString()!;
        static int PlanLane(UtilityBrain b) => (int)typeof(UtilityBrain).GetField("_planLane", Hidden)!.GetValue(b)!;
        Observation Mid(double time)
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Time = time;
            o.Self.Unit.Level = 12;
            o.Allies.Add(Ally(2, 2800, 0)); o.Allies.Add(Ally(3, 2700, 0)); o.Allies.Add(Ally(4, 2600, 300)); o.Allies.Add(Ally(5, 2500, -300));
            return o;
        }
        // Early: no plan.
        var early = new UtilityBrain(0, NoHand);
        Run(early, Mid(600.0));
        TestAssert.Equal("None", Plan(early), "no plan at 10 minutes");
        // Two enemies dead after the laning phase: group and push, said once.
        var numbers = Mid(1000.0);
        numbers.EnemiesDead = 2; numbers.DeadEnemies.Add(80); numbers.DeadEnemies.Add(81);
        var grouped = new UtilityBrain(0, NoHand);
        Run(grouped, numbers);
        TestAssert.Equal("Group", Plan(grouped), "two enemies dead: group");
        TestAssert.True(grouped.Said.Any(l => l.Contains("dead, push")), $"says it ({string.Join(" | ", grouped.Said)})");
        // The lane where the enemy lost the most.
        var bottom = Mid(1000.0);
        bottom.EnemiesDead = 2;
        var lost = Turret(901, Team.Chaos, 9000); lost.Dead = true; lost.RoleLane = 2; bottom.Structures.Add(lost);
        var chooser = new UtilityBrain(0, NoHand);
        Run(chooser, bottom);
        TestAssert.Equal(2, PlanLane(chooser), "groups on the lane the enemy lost a turret");
        // Baron, a lead and the late game each group the team.
        var baron = Mid(1000.0); baron.Allies[0].Buffs.Add("ExaltedWithBaronNashor");
        var b1 = new UtilityBrain(0, NoHand); Run(b1, baron);
        TestAssert.Equal("Group", Plan(b1), "Baron: group");
        var lead = Mid(1000.0); lead.Self.Unit.Kills = 5; lead.Allies[0].Kills = 4;
        var b2 = new UtilityBrain(0, NoHand); Run(b2, lead);
        TestAssert.Equal("Group", Plan(b2), "nine kills ahead: group");
        var late = Mid(1560.0);
        var b3 = new UtilityBrain(0, NoHand); Run(b3, late);
        TestAssert.Equal("Group", Plan(b3), "26 minutes: group");
        // Three enemy heroes at one of its turrets: everyone defends that lane.
        var siege = Mid(800.0);
        var mine = Turret(950, Team.Order, 2000); mine.RoleLane = 0; mine.Position = new Position2(2000, 20000); siege.Structures.Add(mine);
        siege.Enemies.Add(Hero(77, 2400, health: 500)); siege.Enemies[^1].Position = new Position2(2400, 20000);
        siege.Enemies.Add(Hero(78, 2500, health: 500)); siege.Enemies[^1].Position = new Position2(2500, 20100);
        siege.Enemies.Add(Hero(79, 2600, health: 500)); siege.Enemies[^1].Position = new Position2(2600, 19900);
        var defender = new UtilityBrain(0, NoHand);
        Run(defender, siege);
        TestAssert.True(Plan(defender) == "Defend" && PlanLane(defender) == 0, $"defends top ({Plan(defender)} {PlanLane(defender)})");
        TestAssert.True(defender.Said.Any(l => l.Contains("everyone defend")), "calls the defence");
        // The Crystal Scar has no plan; the Twisted Treeline groups at two.
        var scar = Mid(1600.0); scar.Map = 8;
        var b4 = new UtilityBrain(0, NoHand); Run(b4, scar);
        TestAssert.Equal("None", Plan(b4), "no plan on the Crystal Scar");
        var tt = Lane(hp: 1.0, at: 3000);
        tt.Map = 4; tt.Time = 1250.0; tt.Self.Unit.Level = 12; tt.LaneId = 0;
        tt.SideLanes[0] = [new Position2(0, 0), new Position2(10000, 0)];
        tt.SideLanes[2] = [new Position2(0, -9000), new Position2(10000, -9000)];
        tt.Allies.Add(Ally(2, 2800, 0));
        var b5 = new UtilityBrain(0, NoHand); Run(b5, tt);
        TestAssert.Equal("Group", Plan(b5), "Twisted Treeline, 21 minutes, two of three alive: group");
        TestAssert.Equal(0, tt.LaneId, "on the top lane (tie)");

        // Focus: in a two-on-two it calls the softest carry, and a teammate's call is followed.
        var fight = Rift(hp: 1.0, at: 3000);
        fight.Time = 500.0; fight.Self.Unit.Level = 8;
        fight.Allies.Add(Ally(2, 3050, 0));
        var tank = Hero(77, 3400, health: 350); tank.Class = ChampionClass.Tank; tank.Armor = 80;
        var adc = Hero(78, 3500, health: 380); adc.Class = ChampionClass.Marksman; adc.Armor = 20;
        fight.Enemies.Add(tank); fight.Enemies.Add(adc);
        var caller = new UtilityBrain(0, NoHand);
        var hits = Run(caller, fight);
        TestAssert.True(caller.Said.Any(l => l.Contains("Focus")), $"calls a focus ({string.Join(" | ", caller.Said)})");
        TestAssert.True(caller.Events.Any(e => e.Kind == "focus" && e.Enemy == 78), "on the marksman");
        Observation Called(double adcHealth, double tankAt)
        {
            var f = Rift(hp: 1.0, at: 3000);
            f.Time = 500.0; f.Self.Unit.Level = 8;
            f.Allies.Add(Ally(2, 3050, 0));
            var t = Hero(77, tankAt, health: 350); t.Class = ChampionClass.Tank; t.Armor = 80;
            var m = Hero(78, 3500, health: adcHealth); m.MaxHealth = 1000; m.Class = ChampionClass.Marksman; m.Armor = 20;
            f.Enemies.Add(t); f.Enemies.Add(m);
            return f;
        }
        bool Hits(List<BrainAction> acts, uint id) => acts.Any(a => a is { Kind: BrainActionKind.Attack } && a.Target == id || a is { Kind: BrainActionKind.Cast } && a.Target == id);
        var follower = new UtilityBrain(0, NoHand);
        follower.Hear(new UtilityBrain.TeamEvent("focus", 0, 77, new Position2(3400, 0)), 2, 499.9);
        TestAssert.True(Hits(Run(follower, Called(900, 3400)), 77), $"follows the call on the tank ({follower.Task})");
        // A better chance close by: the called hero out of its reach, a hero in reach its burst kills now. It turns, and calls it.
        var adapter = new UtilityBrain(0, NoHand);
        adapter.Hear(new UtilityBrain.TeamEvent("focus", 0, 77, new Position2(4000, 0)), 2, 499.9);
        var adapted = Run(adapter, Called(60, 4000));
        TestAssert.True(Hits(adapted, 78) && adapter.Events.Any(e => e.Kind == "focus" && e.Enemy == 78), $"turns on the kill in reach ({adapter.Task})");
        // No endless chase: a call out of its reach for 3 s gives way to the hero in reach.
        var chaser = new UtilityBrain(0, NoHand);
        chaser.Hear(new UtilityBrain.TeamEvent("focus", 0, 77, new Position2(4000, 0)), 2, 499.9);
        var first = Called(900, 4000);
        Run(chaser, first);
        var later = Called(900, 4000); later.Time = 503.5;
        chaser.Hear(new UtilityBrain.TeamEvent("focus", 0, 77, new Position2(4000, 0)), 2, 503.4);
        Run(chaser, later);
        TestAssert.True(chaser.Events.Any(e => e.Kind == "focus" && e.Enemy == 78), "after 3 s out of reach, the focus changes");

        // Shen's Stand United never goes on himself (the server refuses it: "cannot target itself"); another ally spell may.
        List<BrainAction> Ult(string name)
        {
            var o = Rift(hp: 0.5, at: 3000);
            o.Time = 700.0; o.Self.Unit.Level = 8;
            var r = o.Self.Spells[3];
            r.Rank = 1; r.Ready = true; r.Name = name; r.Targeting = 1; r.Range = 25000; r.Radius = 400; r.Flags = 0x12800;
            o.Enemies.Add(Hero(77, 3300, health: 200));
            var brain = new UtilityBrain(0, NoHand);
            var option = typeof(UtilityBrain).GetField("_option", Hidden)!;
            option.SetValue(brain, Enum.ToObject(option.FieldType, 3));
            typeof(UtilityBrain).GetField("_focus", Hidden)!.SetValue(brain, 77u);
            typeof(UtilityBrain).GetField("_allinTarget", Hidden)!.SetValue(brain, 77u);
            return Run(brain, o);
        }
        TestAssert.False(Ult("ShenStandUnited").Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3, Target: Me }), "Stand United not on himself");
        TestAssert.True(Ult("SomeAllyUltimate").Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3, Target: Me }), "another ally ultimate may be");

        // Flash: an enemy seen flashing is called once.
        var flash = Rift(hp: 1.0, at: 3000);
        flash.Time = 400.0;
        var flasher = Hero(77, 4800, health: 500); flasher.FlashDown = 280.0;
        flash.Enemies.Add(flasher);
        var watcher = new UtilityBrain(0, NoHand);
        Run(watcher, flash);
        TestAssert.True(watcher.Said.Any(l => l.Contains("no flash")), $"calls the Flash ({string.Join(" | ", watcher.Said)})");
        // Only focus and defence calls (and answers to players) skip the team's 10 s pace; a Flash call waits its turn.
        TestAssert.True(watcher.SaidUrgent.Count == watcher.Said.Count && watcher.SaidUrgent.All(u => !u), "a Flash call is not urgent");
        TestAssert.True(caller.SaidUrgent.Where((u, i) => caller.Said[i].StartsWith("Focus")).All(u => u), "a focus call is urgent");
        TestAssert.True(defender.SaidUrgent.Where((u, i) => defender.Said[i].Contains("everyone defend")).All(u => u), "a defence call is urgent");
    }

    [Check("brain.utility-wards")]
    public static void UtilityBuysAndPlacesSightWards()
    {
        var shop = new FakeShop(); shop.Items[2044] = (75, []);
        var o = Rift(hp: 1.0, at: 0);
        o.Time = 200.0;
        o.Self.Unit.Position = o.OwnFountain;
        o.Self.CanShop = true;
        o.Self.Gold = 80;
        o.Shop = shop;
        o.Brush = [[new Position2(5000, 500), new Position2(5050, 550)]];
        var brain = new UtilityBrain(0, NoHand);
        TestAssert.True(Run(brain, o).Contains(BrainAction.Buy(2044)), "a Sight Ward on the visit");
        var lane = Rift(hp: 1.0, at: 4900);
        lane.Time = 300.0;
        lane.Brush = [[new Position2(5000, 500), new Position2(5050, 550)]];
        lane.Self.Items[1] = 2044;
        lane.Self.Actives.Add(new ItemView { Slot = 5, Item = 2044 });
        lane.Minions.Add(Minion(10, Team.Order, 4800));
        var acts = Run(new UtilityBrain(0, NoHand), lane);
        var wb = new UtilityBrain(0, NoHand);
        acts = Run(wb, lane);
        TestAssert.True(acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 5 } && Math.Abs(a.Point.X - 5025) < 1), $"placed in the river brush by its lane ({wb.Task}: {string.Join(",", acts.Select(x => x.Kind + ":" + x.Slot))})");
        // Owner (18 December 2026): "the bots ward a spot already warded".
        lane.Wards.Add(new Position2(5100, 300));
        var seen = new UtilityBrain(0, NoHand);
        TestAssert.False(Run(seen, lane).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 5 }), "a patch its team has warded is left");
        lane.Wards.Clear();
        // "Strategic spots": with both pits known, a patch off the river and away from the pits is left, one on the river is warded.
        lane.DragonCamp = 6; lane.BaronCamp = 12;
        lane.Camps.Add(new CampView { Index = 6, Position = new Position2(5000, -6000) });
        lane.Camps.Add(new CampView { Index = 12, Position = new Position2(5000, 6000) });
        lane.Brush = [[new Position2(4600, 2400), new Position2(4650, 2450)]];
        lane.Self.Unit.Position = new Position2(4600, 2000);
        TestAssert.True(Run(new UtilityBrain(0, NoHand), lane).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 5 }), "a river patch (on the line between the pits)");
        lane.Camps[0].Position = new Position2(9000, -6000);
        lane.Camps[1].Position = new Position2(9000, 6000);
        TestAssert.False(Run(new UtilityBrain(0, NoHand), lane).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 5 }), "a patch far from the river and the pits is left");
    }

    [Check("brain.utility-race-retreat")]
    public static void UtilityLeavesAFightItLosesTheRace()
    {
        // Owner, 18 December 2026 (175 deaths: retreat from 37% health, dead 3.3 s later): it leaves when the enemies' burst takes it down first.
        var o = Lane(hp: 0.62, at: 3000);
        var e = Hero(77, 3300, health: 300); e.AttackDamage = 120; e.Level = 3; e.AbilityPower = 80;
        o.Self.Unit.Level = 3;
        o.Enemies.Add(e);
        var brain = new UtilityBrain(0, NoHand);
        Run(brain, o);
        TestAssert.Equal("retreat", brain.Task, "it leaves the losing race");
        var fair = Lane(hp: 0.62, at: 3000);
        fair.Enemies.Add(Hero(77, 3300, health: 150));
        var b2 = new UtilityBrain(0, NoHand);
        Run(b2, fair);
        TestAssert.True(b2.Task != "retreat", $"but not one it wins ({b2.Task})");
    }

    [Check("brain.utility-team-fight")]
    public static void UtilityJoinsAnEvenTeamFight()
    {
        // Two against two, nobody low enough for a burst kill: it still fights, on the weaker of the two.
        var o = Lane(hp: 0.8, at: 4500);
        o.Allies.Add(Ally(60, 4400, 0, 450, 600));
        o.Enemies.Add(Hero(77, 5000, health: 500));
        o.Enemies.Add(Hero(78, 5100, health: 350));
        var brain = new UtilityBrain(0, NoHand);
        Run(brain, o);
        TestAssert.Equal("allin", brain.Task, "task");

        // One against three: it does not.
        var outnumbered = Lane(hp: 0.8, at: 4500);
        outnumbered.Enemies.Add(Hero(77, 5000, health: 500));
        outnumbered.Enemies.Add(Hero(78, 5100, health: 500));
        outnumbered.Enemies.Add(Hero(79, 5100, health: 500));
        var alone = new UtilityBrain(0, NoHand);
        Run(alone, outnumbered);
        TestAssert.True(alone.Task != "allin", $"no fight outnumbered ({alone.Task})");
    }

    [Check("brain.tuning-profiles")]
    public static void TuningProfilesChangeTheFightAndReadAFile()
    {
        // Easy (Sundial's own policy) does not join an even fight that normal joins.
        static Observation EvenFight()
        {
            var o = Lane(hp: 0.8, at: 4500);
            o.Allies.Add(Ally(60, 4400, 0, 450, 600));
            o.Enemies.Add(Hero(77, 5000, health: 500));
            o.Enemies.Add(Hero(78, 5100, health: 350));
            return o;
        }
        var easy = new UtilityBrain(0, BotTuning.Easy with { Human = false });
        Run(easy, EvenFight());
        TestAssert.True(easy.Task != "allin", $"easy holds back ({easy.Task})");
        var hard = new UtilityBrain(0, BotTuning.Hard with { Human = false });
        Run(hard, EvenFight());
        TestAssert.Equal("allin", hard.Task, "hard fights");

        var folder = Path.Combine(Path.GetTempPath(), "amber-tuning-" + Guid.NewGuid().ToString("N"));
        var nested = Directory.CreateDirectory(Path.Combine(folder, "games", "x", "logs", "date")).FullName;
        try
        {
            File.WriteAllText(Path.Combine(folder, "bots-tuning.json"),
                """{ "profiles": { "hard": { "FightOdds": 2.0 }, "test": { "base": "easy", "TradePause": 0.5 } } }""");
            var path = BotTuning.Find(nested);
            TestAssert.Equal(Path.Combine(folder, "bots-tuning.json"), path, "file found from the match's log folder");
            var set = BotTuning.Load(path);
            TestAssert.True(set.Error is null, $"loads ({set.Error})");
            TestAssert.Equal(2.0, set["hard"].FightOdds, "hard changed");
            TestAssert.Equal(BotTuning.Hard.TradePause, set["hard"].TradePause, "hard's other values kept");
            TestAssert.Equal(0.5, set["test"].TradePause, "a new profile");
            TestAssert.Equal(BotTuning.Easy.ThinkEvery, set["test"].ThinkEvery, "on its base");
            TestAssert.Equal("normal", set[null].Name, "no profile: normal");
            TestAssert.Equal("normal", set["unknown"].Name, "unknown: normal");
            File.WriteAllText(Path.Combine(folder, "bots-tuning.json"), """{ "profiles": { "hard": { "Nonsense": 1 } } }""");
            var bad = BotTuning.Load(path);
            TestAssert.True(bad.Error is not null && bad["hard"].FightOdds == BotTuning.Hard.FightOdds, "a bad file keeps the built-in profiles");
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Check("brain.utility-turret-retreat")]
    public static void UtilityLeavesATurretShootingIt()
    {
        var o = Lane(hp: 0.9, at: 7000);
        var turret = Turret(900, Team.Chaos, 7500);
        turret.AttackTarget = Me;
        o.Structures.Add(turret);
        var brain = new UtilityBrain(0, NoHand);
        var move = Run(brain, o).Single(act => act.Kind == BrainActionKind.Move);
        TestAssert.Equal("retreat", brain.Task, "task");
        TestAssert.True(move.Point.X < 7000, $"backs off (x {move.Point.X:0})");
    }

    /// <summary>
    /// Amber Classic (owner, 18 December 2026, game 610 at 5:40: Ryze fled from a hurt person who chased him under Ryze's own turret; the
    /// turret took the kill, no gold): a hero under its own turret that it kills now is turned on, at any health of its own.
    /// </summary>
    [Check("brain.utility-turns-on-a-chaser-under-its-turret")]
    public static void UtilityTurnsOnAChaserUnderItsTurret()
    {
        Observation Chased(bool ownTurret, bool second)
        {
            var o = Lane(hp: 0.12, at: 3000);
            var q = o.Self.Spells[0];
            q.Rank = 2; q.Ready = true; q.Name = "TestBolt"; q.Targeting = 1; q.Flags = 0x400; q.Range = 650;
            // A melee chaser at 70 health, 400 away (out of its own reach), under the bot's turret 300 behind it.
            var chaser = Hero(77, 2600, health: 70);
            chaser.AttackRange = 125;
            chaser.AttackDamage = 80;
            o.Enemies.Add(chaser);
            if (ownTurret) o.Structures.Add(Turret(900, Team.Order, 2300));
            if (second) o.Enemies.Add(Hero(78, 2200, health: 600));
            return o;
        }
        var brain = new UtilityBrain(0, NoHand);
        var acts = Run(brain, Chased(ownTurret: true, second: false));
        TestAssert.True(brain.Task is "allin" || brain.Task.StartsWith("cast-", StringComparison.Ordinal), $"turns on the chaser under its turret ({brain.Task})");
        TestAssert.True(acts.Any(a => (a.Kind == BrainActionKind.Attack && a.Target == 77) || (a.Kind == BrainActionKind.Cast && a.Target == 77)),
            "attacks or casts at it: " + string.Join(", ", acts.Select(a => a.Kind)));
        var away = new UtilityBrain(0, NoHand);
        Run(away, Chased(ownTurret: false, second: false));
        TestAssert.True(away.Task is "retreat" or "recall", $"without its turret it does not turn ({away.Task})");
        var two = new UtilityBrain(0, NoHand);
        Run(two, Chased(ownTurret: true, second: true));
        TestAssert.True(two.Task is "retreat" or "recall", $"with a second enemy hero near it does not turn ({two.Task})");
    }

    [Check("brain.utility-recalls")]
    public static void UtilityRecallsWhenHurtAndAlone()
    {
        var o = Lane(hp: 0.2, at: 3000);
        o.Time = 300.0;
        var brain = new UtilityBrain(0, NoHand);
        var acts = Run(brain, o);
        TestAssert.True(acts.Any(act => act is { Kind: BrainActionKind.Cast, Slot: BrainPackets.RecallSlot }), $"Recall ({brain.Task})");

        // An enemy hero in sight: it walks back first.
        var seen = Lane(hp: 0.2, at: 3000);
        seen.Time = 300.0;
        seen.Enemies.Add(Hero(77, 4500, health: 500));
        var walker = new UtilityBrain(0, NoHand);
        var walk = Run(walker, seen);
        TestAssert.False(walk.Any(act => act.Kind == BrainActionKind.Cast), "no Recall in sight of a hero");
        TestAssert.True(walk.Any(act => act.Kind == BrainActionKind.Move && act.Point.X < 3000), "walks home");
    }

    [Check("brain.utility-skillshot")]
    public static void UtilityAimsALineAndKeepsItOffMinions()
    {
        Observation Fight(bool minionInLine)
        {
            var o = Lane(hp: 0.9, at: 4500);
            var q = o.Self.Spells[0];
            q.Rank = 1; q.Ready = true; q.Name = "TestLine"; q.Targeting = 7; q.Flags = 0x400; q.Range = 1000; q.LineWidth = 80;
            q.MissileSpeed = 1200; q.CastType = 1; q.CastTime = 0.25;
            // At 500: within the range where a line missile flies at a walking hero (owner, 18 December 2026: no long throw it can step out of).
            var target = Hero(77, 5000, health: 80);
            target.MoveSpeed = 330;
            target.Path.Add(new Position2(5000, 600));
            o.Enemies.Add(target);
            // On the led line (the hero walks toward z 600; with the half lead the shot leaves toward about z 150).
            if (minionInLine)
            {
                var blocker = Minion(20, Team.Chaos, 4750);
                blocker.Position = new Position2(4750, 75);
                o.Minions.Add(blocker);
            }
            return o;
        }
        var clear = Run(new UtilityBrain(0, NoHand), Fight(false));
        var cast = clear.SingleOrDefault(act => act is { Kind: BrainActionKind.Cast, Slot: 0 });
        TestAssert.True(cast.Kind == BrainActionKind.Cast, "casts the line at the hero");
        TestAssert.True(cast.Point.Z > 50.0, $"leads the walking hero (z {cast.Point.Z:0})");
        TestAssert.False(Run(new UtilityBrain(0, NoHand), Fight(true)).Any(act => act is { Kind: BrainActionKind.Cast, Slot: 0 }), "not through a minion");
    }

    [Check("brain.utility-spell-rules")]
    public static void UtilityKeepsItsUltimateAndManaAndFarmsWithSpells()
    {
        static Observation With(Action<SpellView> spell, double mana = 1.0)
        {
            var o = Lane(hp: 0.9, at: 4500);
            o.Self.Unit.MaxMana = 400;
            o.Self.Unit.Mana = mana * 400;
            var s = o.Self.Spells[3];
            s.Rank = 1; s.Ready = true; s.Name = "TestUlt"; s.Targeting = 1; s.Flags = 0x400 | 0x8000; s.Range = 600; s.ManaCost = 100;
            spell(s);
            return o;
        }
        // An ultimate is never spent on a minion.
        var o1 = With(_ => { });
        o1.Minions.Add(Minion(20, Team.Chaos, 4800));
        TestAssert.False(Run(new UtilityBrain(0, NoHand), o1).Any(act => act is { Kind: BrainActionKind.Cast, Slot: 3 }), "no ultimate on a minion");

        // A unit Q that hits minions farms above half its mana, not below.
        static Observation Farm(double mana)
        {
            var o = With(s => s.Rank = 0, mana);
            var q = o.Self.Spells[0];
            q.Rank = 1; q.Ready = true; q.Name = "TestQ"; q.Targeting = 1; q.Flags = 0x400 | 0x8000; q.Range = 600; q.ManaCost = 50;
            o.Minions.Add(Minion(20, Team.Chaos, 4800, health: 400));
            return o;
        }
        TestAssert.True(Run(new UtilityBrain(0, NoHand), Farm(0.8)).Any(act => act is { Kind: BrainActionKind.Cast, Slot: 0, Target: 20 }), "farms with Q");
        TestAssert.False(Run(new UtilityBrain(0, NoHand), Farm(0.3)).Any(act => act is { Kind: BrainActionKind.Cast, Slot: 0 }), "keeps its mana");

        // Owner, 17 December 2026 (Galio farmed with no spell): a ground area Q farms where it catches three minions, not one.
        static Observation Area(int minions)
        {
            var o = With(s => s.Rank = 0, 0.9);
            var q = o.Self.Spells[0];
            q.Rank = 1; q.Ready = true; q.Name = "TestAreaQ"; q.Targeting = 6; q.Flags = 0x400 | 0x8000; q.Range = 900; q.Radius = 250; q.ManaCost = 50;
            for (var i = 0; i < minions; i++) o.Minions.Add(Minion((uint)(30 + i), Team.Chaos, 5100 + 60 * i, health: 400));
            return o;
        }
        TestAssert.True(Run(new UtilityBrain(0, NoHand), Area(3)).Any(act => act is { Kind: BrainActionKind.Cast, Slot: 0 }), "area Q on three minions");
        TestAssert.False(Run(new UtilityBrain(0, NoHand), Area(1)).Any(act => act is { Kind: BrainActionKind.Cast, Slot: 0 }), "not on one");
    }

    [Check("brain.utility-laning-game-608")]
    public static void UtilityLaningLessonsOfGame608()
    {
        static Observation Mid(double hp, double time = 300.0)
        {
            var o = Lane(hp, at: 4500);
            o.Time = time;
            o.Lanes.Add([new Position2(0, 20000), new Position2(10000, 20000)]);
            o.Lanes.Add([new Position2(0, 0), new Position2(5000, 0), new Position2(10000, 0)]);
            o.Lanes.Add([new Position2(0, -20000), new Position2(10000, -20000)]);
            o.Self.Unit.Level = 3;
            o.Self.Unit.MaxMana = 400;
            o.Self.UsesMana = true;
            return o;
        }
        // Ahri (game 608: "she burns her mana on spells at random / on minions"): in the laning phase her Q goes at a wave only where it
        // kills two minions or more.
        static Observation Wave(double minionHealth)
        {
            var o = Mid(0.9);
            o.Self.Unit.Mana = 300;
            var q = o.Self.Spells[0];
            q.Rank = 5; q.Ready = true; q.Name = "AhriOrbofDeception"; q.Targeting = 6; q.Flags = 0x400 | 0x8000; q.Range = 880; q.Radius = 100;
            q.ManaCost = 70; q.Facts = SpellKnowledge.Of("AhriOrbofDeception");
            for (var i = 0; i < 3; i++) o.Minions.Add(Minion((uint)(30 + i), Team.Chaos, 5100 + 50 * i, health: minionHealth));
            return o;
        }
        TestAssert.False(Run(new UtilityBrain(0, NoHand), Wave(400)).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "no Q on a full wave in lane");
        TestAssert.True(Run(new UtilityBrain(0, NoHand), Wave(120)).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "Q where it kills them");
        // Owner: "crushing a wave to take a tower is welcome" (Talon cleared the lane to finish the nexus): after the laning phase, by an
        // enemy turret, a full wave is cleared from 30% mana.
        var siege = Wave(400);
        siege.Time = 1500.0;
        siege.Self.Unit.Mana = 160;
        var tower = Turret(901, Team.Chaos, 6500);
        tower.RoleLane = 1;
        siege.Structures.Add(tower);
        var crusher = new UtilityBrain(0, NoHand);
        var crushed = Run(crusher, siege);
        TestAssert.True(crushed.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }),
            $"the wave by their turret is crushed ({crusher.Task}: lane {siege.LaneId} {string.Join(" ", crushed.Select(a => a.Kind))})");

        // Ahri at the edge of Cassiopeia's reach (game 608: retreat, farm, retreat every 0.1 s): one step out does not end the retreat.
        static Observation Edge(double gap, double time)
        {
            var o = Mid(0.35, time);
            var cass = Hero(77, 4500 + gap, health: 200);
            cass.Human = true;
            cass.Level = 1;
            o.Enemies.Add(cass);
            o.Minions.Add(Minion(40, Team.Chaos, 4900, health: 300));
            return o;
        }
        var ahri = new UtilityBrain(0, NoHand);
        Run(ahri, Edge(850, 300.0));
        TestAssert.Equal("retreat", ahri.Task, "a person within 900 at 35%: it backs off");
        Run(ahri, Edge(1150, 300.1));
        TestAssert.Equal("retreat", ahri.Task, "one step further: still backing off");

        // Swain (game 602): retreat / farm every 0.1 s for seconds at the 1100 edge of the race rule (their burst on it against its own).
        static Observation Race(double gap, double time)
        {
            var o = Mid(0.44, time);
            o.Self.Unit.Level = 6;
            o.Self.Unit.Mana = 400;
            var foe = Hero(78, 4500 + gap, health: 180);
            foe.Level = 1;
            foe.AttackDamage = 260;
            o.Enemies.Add(foe);
            o.Minions.Add(Minion(41, Team.Chaos, 4900, health: 300));
            return o;
        }
        var swain = new UtilityBrain(0, Exact);
        Run(swain, Race(1050, 400.0));
        // Owner, 18 December 2026: a backing-off laner may hold at the edge of its wave's experience ("xp-hold"), still the retreat.
        TestAssert.True(swain.Task is "retreat" or "xp-hold", $"their burst covers its health: it backs off ({swain.Task}, {swain.RetreatWhy})");
        Run(swain, Race(1180, 400.1));
        TestAssert.True(swain.Task is "retreat" or "xp-hold", $"one step out of 1100: still backing off ({swain.Task}, {swain.RetreatWhy})");
        TestAssert.Equal("race", swain.RetreatWhy, "held by the race rule");

        // Sivir and Fizz (game 608): most of their time backing off at half health in lane, and no trip home. 8 s of the last 20 below
        // 55%: home.
        var sivir = new UtilityBrain(0, NoHand);
        for (var at = 300.0; at < 314.0; at += 0.5)
        {
            var o = Mid(0.5, at);
            var bully = Hero(77, 4500 + 850, health: 600);
            bully.Human = true;
            bully.Level = 6;
            o.Enemies.Add(bully);
            o.Enemies.Add(Hero(78, 4500 + 900, health: 600));
            Run(sivir, o);
        }
        // Nobody near now: the trip home goes on (its walk home is labelled "retreat" while the last hero seen is within 3 s).
        Run(sivir, Mid(0.5, 315.0));
        TestAssert.True(sivir.Task is "recall" or "retreat", $"then home, though nobody is near now ({sivir.Task})");
        var fresh = new UtilityBrain(0, NoHand);
        Run(fresh, Mid(0.5, 315.0));
        TestAssert.False(fresh.Task is "recall" or "retreat", $"half health alone is no trip home ({fresh.Task})");
    }

    [Check("brain.utility-no-farm-behind-their-turret")]
    public static void UtilityDoesNotFarmAWaveBehindTheirTurret()
    {
        // Game 608 at 18:20: Shen walked back and forth between Order's T2 and T3 after their waves, their T1 standing.
        Observation Late(bool turret)
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Time = 1300.0;
            o.Self.Unit.Level = 14;
            o.Self.Unit.Position = new Position2(6500, 2400);
            if (turret)
            {
                var t = Turret(901, Team.Chaos, 5000);
                t.RoleLane = 1;
                o.Structures.Add(t);
            }
            o.Minions.Add(Minion(40, Team.Chaos, 6800, health: 300));
            return o;
        }
        var open = new UtilityBrain(0, NoHand);
        var go = Run(open, Late(turret: false));
        TestAssert.True(go.Any(a => (a.Kind == BrainActionKind.Attack && a.Target == 40) || (a.Kind == BrainActionKind.Move && a.Point.X > 6000)),
            $"a wave in the open is farmed ({open.Task})");
        var held = new UtilityBrain(0, NoHand);
        var stay = Run(held, Late(turret: true));
        TestAssert.False(stay.Any(a => a.Kind == BrainActionKind.Attack && a.Target == 40) || held.Task is "late-farm" or "farm",
            $"not behind their standing turret ({held.Task})");
    }

    [Check("brain.utility-game-608-turret-at-22")]
    public static void UtilityTakesTheTurretAndDefendsTogether()
    {
        // Four bots in front of Order's mid turret at 22 min went push / retreat every second: three of them, one defender, take it.
        Observation Siege()
        {
            var o = Rift(hp: 1.0, at: 4300);
            o.Time = 1320.0;
            o.Self.Unit.Level = 14;
            o.Self.Unit.MaxHealth = o.Self.Unit.Health = 2000;
            var t = Turret(901, Team.Chaos, 5000);
            t.RoleLane = 1;
            t.Targetable = true;
            o.Structures.Add(t);
            o.Allies.Add(Ally(2, 4250, 150, 2000, 2000));
            o.Allies.Add(Ally(3, 4250, -150, 2000, 2000));
            var guard = Hero(77, 5600, health: 600);
            o.Enemies.Add(guard);
            return o;
        }
        var raider = new UtilityBrain(0, NoHand);
        Run(raider, Siege());
        TestAssert.False(raider.Task == "retreat", $"the turret's cover does not send the group back ({raider.Task})");

        // Galio, Talon and Yorick recalled at full health under their mid T3, four enemies there, again and again.
        Observation Defend()
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Time = 1320.0;
            o.Self.Unit.Level = 14;
            o.Self.Unit.MaxHealth = o.Self.Unit.Health = 2000;
            var t = Turret(801, Team.Order, 3500);
            t.RoleLane = 1;
            o.Structures.Add(t);
            for (uint i = 0; i < 4; i++)
            {
                var e = Hero(70 + i, 4200 + 60 * i, health: 1500);
                e.AttackTarget = 801;
                o.Enemies.Add(e);
            }
            o.Allies.Add(Ally(2, 1500, 200, 2000, 2000));
            o.Allies.Add(Ally(3, 1200, -200, 2000, 2000));
            o.Allies.Add(Ally(4, 800, 0, 2000, 2000));
            return o;
        }
        var guardian = new UtilityBrain(0, NoHand);
        Run(guardian, Defend());
        TestAssert.False(guardian.Task is "recall" or "channel" or "retreat", $"no trip home at full health with the team coming ({guardian.Task})");
    }

    [Check("brain.utility-tt-crushes-the-wave-before-the-turret")]
    public static void UtilityCrushesTheWaveBeforeTheTurret()
    {
        // Twisted Treeline game of 18 December at 18:30 (owner: "Ryze and Skarner go forward and back, they don't crush the wave that
        // would take them to the turret / nexus"): two bots, an inhibitor down, an enemy wave in front of the turret and none of theirs.
        var tasks = new List<string>();
        var hits = 0;
        var brain = new UtilityBrain(0, Exact);
        for (var tick = 0; tick < 40; tick++)
        {
            var o = Lane(1.0, 4000);
            o.Map = 4;
            o.Time = 1250.0 + 0.1 * tick;
            o.LaneId = 0;
            o.SideLanes[0] = [new Position2(0, 0), new Position2(10000, 0)];
            o.SideLanes[2] = [new Position2(0, -9000), new Position2(10000, -9000)];
            o.Lane.Clear();
            o.Lane.AddRange(o.SideLanes[0]);
            o.Self.Unit.Level = 14;
            o.Self.Unit.MaxHealth = o.Self.Unit.Health = 2000;
            o.Self.Unit.AttackDamage = 120;
            var t = Turret(901, Team.Chaos, 5200);
            t.RoleLane = 0;
            t.Targetable = true;
            o.Structures.Add(t);
            o.Allies.Add(Ally(2, 3950, 150, 2000, 2000));
            for (uint i = 0; i < 4; i++)
            {
                var m = Minion(500 + i, Team.Chaos, 4500 + 50 * i);
                m.Lane = 0;
                o.Minions.Add(m);
            }
            o.Enemies.Add(Hero(77, 5600, health: 600));
            hits += Run(brain, o).Count(a => a.Kind == BrainActionKind.Attack && a.Target is >= 500 and < 504);
            tasks.Add(brain.Task);
        }
        TestAssert.True(hits > 0, "it attacks the wave");
        Console.WriteLine("tt crush: " + string.Join(",", tasks.Distinct()));
        TestAssert.False(tasks.Contains("push") || tasks.Contains("retreat"),
            $"the wave in front of the turret is cleared first, no walk in under the turret ({string.Join(",", tasks.Distinct())})");
    }

    [Check("brain.utility-engage-plan")]
    public static void UtilityEngagesOnAPlanAndHoldsInExperience()
    {
        // Game 597 (sebsauve34, Renekton against the Jarvan IV bot, 18 December 2026): "scary at level 1, at level 2 a joke: E Q on sight,
        // you kill him in your minions, or bait and dodge"; "zoned, misses experience after one bad trade, level 2 when I hit 5".
        Observation Lane2(double enemyHealth, bool wave, bool walksOff)
        {
            var o = Rift(hp: 1.0, at: 4000);
            o.Time = 200.0;
            var me = o.Self.Unit;
            me.Level = 2; me.AttackRange = 125; me.AttackDamage = 60; me.MaxHealth = me.Health = 640; me.Armor = 20;
            o.Self.Champion = "JarvanIV";
            var q = o.Self.Spells[0];
            q.Rank = 1; q.Ready = true; q.Name = "JarvanIVDragonStrike"; q.Targeting = 7; q.Flags = 0x400 | 0x8000 | 0x10000; q.Range = 770;
            q.Facts = SpellKnowledge.Of("JarvanIVDragonStrike"); q.Effect = SpellEffects.Of("JarvanIVDragonStrike");
            var e = Hero(77, 4650, health: enemyHealth);
            e.Level = 2; e.AttackDamage = 58; e.Armor = 20;
            if (walksOff) e.Path.Add(new Position2(6500, 0));
            o.Enemies.Add(e);
            if (wave)
                for (uint i = 0; i < 4; i++) o.Minions.Add(Minion(300 + i, Team.Chaos, 4700 + 60 * i));
            return o;
        }
        bool Dashes(Observation o, int ticks, bool allin = false)
        {
            var brain = new UtilityBrain(0, Exact);
            if (allin)
            {
                // An all-in already decided (the team-fight rule, a call): the plan still decides the Dragon Strike.
                const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var option = typeof(UtilityBrain).GetField("_option", Hidden)!;
                option.SetValue(brain, Enum.ToObject(option.FieldType, 3));
                typeof(UtilityBrain).GetField("_focus", Hidden)!.SetValue(brain, 77u);
                typeof(UtilityBrain).GetField("_allinTarget", Hidden)!.SetValue(brain, 77u);
            }
            for (var tick = 0; tick < ticks; tick++)
            {
                o.Time += 0.1;
                var acts = Run(brain, o);
                if (acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 })) return true;
            }
            return false;
        }
        // Owner, 18 December 2026 ("the damage is estimated: find a fix"): a spell's damage at its rank from the spell data's own
        // amounts. Dragon Strike reads 298 at rank 5, Effect1 70/115/160/205/250, Effect2 (armour shred) 10-26.
        double[][] dragonStrike = [[70, 115, 160, 205, 250], [10, 14, 18, 22, 26]];
        double Amount(int n, int r) => n <= dragonStrike.Length ? dragonStrike[n - 1][r - 1] : 0.0;
        TestAssert.Equal(118.0, BrainSeats.RankDamage(298, 1, 5, Amount), "Dragon Strike at rank 1: 298 - 250 + 70");
        TestAssert.Equal(298.0, BrainSeats.RankDamage(298, 5, 5, Amount), "and at rank 5 as read");
        TestAssert.Equal(-1.0, BrainSeats.RankDamage(298, 1, 5, (_, _) => 0.0), "no amounts: unknown");
        // "Like a human player would": the combo it can pay (mana for one of its two spells: the harder one) and its critical strikes.
        {
            var o = Rift(hp: 1.0, at: 4000);
            o.Self.UsesMana = true; o.Self.Unit.MaxMana = 300; o.Self.Unit.Mana = 80;
            o.Self.Unit.AttackDamage = 100; o.Self.Unit.AttackPeriod = 1.0;
            for (var slot = 0; slot < 2; slot++)
            {
                var spell = o.Self.Spells[slot];
                spell.Rank = 1; spell.Ready = true; spell.Name = "Test" + slot; spell.ManaCost = 60; spell.Flags = 0x400;
                spell.Facts = SpellKnowledge.Of("BrandBlaze"); spell.RankDamage = slot == 0 ? 100 : 200;
            }
            var foe = Hero(77, 4300, health: 600); foe.Armor = 0; foe.SpellBlock = 0;
            o.Enemies.Add(foe);
            var paid = UtilityBrain.PlanOn(o, foe).Dealt;
            o.Self.Unit.Mana = 200;
            var both = UtilityBrain.PlanOn(o, foe).Dealt;
            TestAssert.True(Math.Abs(both - paid - 100.0) < 1.0, $"one spell more with the mana for both ({paid:0} then {both:0})");
            o.Self.Unit.CritChance = 1.0;
            var crits = UtilityBrain.PlanOn(o, foe).Dealt;
            TestAssert.True(crits - both > 250.0, $"its attacks crit ({both:0} then {crits:0})");
        }
        TestAssert.False(Dashes(Lane2(600, wave: true, walksOff: false), 30), "no Dragon Strike onto a healthy hero in its wave");
        TestAssert.False(Dashes(Lane2(600, wave: false, walksOff: false), 30), "no Dragon Strike to open a trade on a healthy hero");
        // Under half its health but in its wave, not a kill once its minions are counted: no all-in Dragon Strike into them.
        var armoured = Lane2(290, wave: true, walksOff: false);
        armoured.Enemies[0].Armor = 40;
        TestAssert.False(Dashes(armoured, 1, allin: true), "no Dragon Strike into its wave on a hero it does not kill");
        // Owner, 18 December 2026 (memory of good and bad decisions): with all-ins like this one gone well 20 times out of 20 (learned
        // 1.3), the same hero is close enough to a kill.
        var bold = Lane2(290, wave: true, walksOff: false);
        bold.Enemies[0].Armor = 40;
        bold.Enemies[0].Champion = "Renekton";
        bold.Memory = new BotMemory(null);
        foreach (var key in new[] { "JarvanIV|allin|high|even|even|wave|field" })
            for (var i = 0; i < 20; i++) bold.Memory.Judge(key, good: true, bad: false);
        TestAssert.True(Dashes(bold, 1, allin: true), "learned: all-ins like this one went well, it goes");
        TestAssert.True(Dashes(Lane2(150, wave: false, walksOff: true), 30), "Dragon Strike after a hero at a quarter walking off");

        // Hurt (60%) by a hero three levels up in lane: it backs off to the edge of its wave's experience, not to its fountain.
        var zoned = Rift(hp: 0.6, at: 4300);
        zoned.Time = 200.0;
        zoned.Self.Unit.Level = 4;
        for (uint i = 0; i < 3; i++) zoned.Minions.Add(Minion(400 + i, Team.Chaos, 4500 + 50 * i));
        var a = Hero(78, 4700, health: 600); a.Level = 7;
        zoned.Enemies.Add(a);
        var holder = new UtilityBrain(0, Exact);
        var acts = Run(holder, zoned);
        var moves = acts.Where(x => x.Kind is BrainActionKind.Move).ToList();
        var toX = moves.Count > 0 ? moves[0].Point.X : double.NaN;
        Console.WriteLine($"zoned: {holder.Task} why {holder.RetreatWhy} to {toX:0}");
        TestAssert.Equal("xp-hold", holder.Task, $"it holds in experience ({holder.Task}, {holder.RetreatWhy})");
        TestAssert.True(double.IsNaN(toX) || (toX >= 4500 - 1100 && toX <= 4700 - 700), $"within 1100 of the wave, 700 from them ({toX:0})");
    }

    [Check("brain.utility-plan-learns-and-waits")]
    public static void UtilityPlanLearnsItsHitsAndWaitsForItsSpells()
    {
        // Owner, 18 December 2026 ("item effects, and a plan over several seconds, like a human player"). Its attacks on heroes are
        // learned: an attack predicted at 100 that lands with a 50 proc at the same instant (Sheen, Wit's End...) counts 1.5.
        var learner = new BrainSeats.HitLearner();
        for (var i = 0; i < 2; i++) { learner.Add(77, 100, 100, 10.0 + i); learner.Add(77, 50, 0, 10.0 + i + 0.01); }
        TestAssert.Equal(1.0, learner.FactorAt(12.0), "not before three attacks");
        learner.Add(77, 100, 100, 12.5); learner.Add(77, 50, 0, 12.51);
        TestAssert.True(Math.Abs(learner.FactorAt(13.0) - 1.5) < 0.01, $"attack and proc: 1.5 ({learner.FactorAt(13.0):0.00})");

        // Its big spell back in a second makes the kill: it opens no trade that spends its others now; back in 6 s, it trades.
        Observation Poke(double cooldown)
        {
            var o = Rift(hp: 1.0, at: 4000);
            o.Time = 400.0;
            o.Self.Unit.Level = 3;
            var big = o.Self.Spells[0];
            big.Rank = 1; big.Ready = false; big.Cooldown = cooldown; big.Name = "BigOne"; big.Flags = 0x400; big.RankDamage = 300;
            big.Facts = SpellKnowledge.Of("BrandBlaze");
            var foe = Hero(77, 4450, health: 330); foe.Armor = 0; foe.SpellBlock = 0;
            o.Enemies.Add(foe);
            return o;
        }
        var waiter = new UtilityBrain(0, NoHand);
        Run(waiter, Poke(1.0));
        var trader = new UtilityBrain(0, NoHand);
        for (var t = 0; t < 20 && trader.Task != "trade"; t++) { var p = Poke(6.0); p.Time += 0.1 * t; Run(trader, p); }
        TestAssert.True(waiter.Task is not ("trade" or "allin"), $"waits for its spell ({waiter.Task})");
        TestAssert.True(trader.Task is "trade" or "allin", $"no kill coming in a second: it fights now ({trader.Task})");
    }

    [Check("brain.bot-memory-across-games")]
    public static void BotMemoryKeepsWhatAttacksDealAcrossGames()
    {
        // Owner, 18 December 2026: "why does the learning start from zero? a solution?": bots-memory.json in the data folder.
        var data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "botmem-" + Guid.NewGuid().ToString("N"), "data"));
        try
        {
            var logs = Directory.CreateDirectory(Path.Combine(data.FullName, "games", "g1", "logs", "2026-12-18"));
            var path = BotMemory.Find(logs.FullName);
            TestAssert.Equal(Path.Combine(data.FullName, "bots-memory.json"), path, "the data folder above the game's logs");
            var key = BotMemory.Key("Jax", [3057, 2003, 1001, 0]);
            TestAssert.Equal("Jax|1001,3057", key, "champion and items, potions aside");
            var first = new BotMemory(path);
            first.Learn(key, 1.5, 10);
            first.Save();
            first.Learn(key, 1.5, 10);
            first.Save();
            var second = new BotMemory(path);
            TestAssert.True(second.Get(key) is { Factor: 1.5, Samples: 10 }, $"the next game starts from it, saved once ({second.Get(key)})");
            second.Learn(key, 2.0, 10);
            second.Save();
            var third = new BotMemory(path);
            TestAssert.True(third.Get(key) is { Samples: 20 } entry && Math.Abs(entry.Factor - 1.75) < 0.001, $"games merged ({third.Get(key)})");
            TestAssert.True(third.Get(BotMemory.Key("Jax", [3057, 3078])) is null, "other items: nothing learned yet");
        }
        finally { Directory.Delete(data.Parent!.FullName, recursive: true); }
    }

    [Check("brain.bot-memory-decisions")]
    public static void BotMemoryLearnsDecisionsPlacesAndSpacing()
    {
        // Owner, 18 December 2026: memories of engagements, lane duels, the map's deaths and farm placement; bounded (30% at most, from
        // 20 cases); summary in the report.
        var data = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "botmem-" + Guid.NewGuid().ToString("N"), "data"));
        try
        {
            var path = Path.Combine(data.FullName, "bots-memory.json");
            var memory = new BotMemory(path);
            const string Key = "Jax|allin|high|even|even|open|field";
            for (var i = 0; i < 19; i++) memory.Judge(Key, good: i < 15, bad: i >= 15);
            TestAssert.Equal(1.0, memory.EngageFactor(Key), "under 20 cases: nothing changes");
            memory.Judge(Key, good: false, bad: true);
            TestAssert.True(Math.Abs(memory.EngageFactor(Key) - 1.15) < 1e-9, $"15 good, 5 bad of 20: 1 + 0.3 x 0.5 ({memory.EngageFactor(Key)})");
            for (var i = 0; i < 200; i++) memory.Judge("Jax|vs|Renekton", good: false, bad: true);
            TestAssert.True(Math.Abs(memory.EngageFactor("Jax|vs|Renekton") - 0.7) < 1e-9, "always bad: 0.7, no lower");
            memory.Save();
            memory.Save();
            var next = new BotMemory(path);
            TestAssert.True(next.Engagements(Key) is { N: 20, Good: 15, Bad: 5 }, $"kept for the next game, saved once ({next.Engagements(Key)})");

            // The map (avoidable deaths): 30 over 60 minutes for Order on map 1; one square 10 minutes with 10 (6 times the map's rate): 1.3.
            next.Stood(BotMemory.CellKey(1, "Order", 500, 500), 3000.0, 20);
            next.Stood(BotMemory.CellKey(1, "Order", 5500, 5500), 600.0, 10);
            TestAssert.True(Math.Abs(next.Danger(1, "Order", 5600, 5900) - 1.3) < 1e-9, $"a deadly square ({next.Danger(1, "Order", 5600, 5900)})");
            TestAssert.True(next.Danger(1, "Order", 500, 500) < 1.0, "a quiet one counts less");
            TestAssert.Equal(1.0, next.Danger(1, "Chaos", 5600, 5900), "the other team's side learned nothing");

            // The enemies' damage: 20 windows where a level-3 bot fighter dealt 1.5 times the estimate: counted 1.5; kept to 0.5-2.
            var kind = BotMemory.ThreatKey("Fighter", 3, human: false);
            for (var i = 0; i < 19; i++) next.Threatened(kind, 1.5);
            TestAssert.Equal(1.0, next.ThreatFactor(kind), "under 20 windows: the estimate as is");
            next.Threatened(kind, 1.5);
            TestAssert.True(Math.Abs(next.ThreatFactor(kind) - 1.5) < 1e-9, $"learned 1.5 ({next.ThreatFactor(kind)})");
            for (var i = 0; i < 300; i++) next.Threatened(BotMemory.ThreatKey("Mage", 12, human: true), 4.0);
            TestAssert.Equal(2.0, next.ThreatFactor(BotMemory.ThreatKey("Mage", 12, human: true)), "kept to 2 at most");

            // Aimed spells: a hit rate from 20 throws.
            var far = BotMemory.ThrowKey("EzrealMysticShot", 1000, moving: true);
            TestAssert.Equal("EzrealMysticShot|far|moving", far, "spell, distance, moving");
            for (var i = 0; i < 20; i++) next.Thrown(far, hit: i < 3);
            TestAssert.True(Math.Abs(next.HitRate(far)!.Value - 0.15) < 1e-9, $"3 of 20 ({next.HitRate(far)})");
            next.Save();
            var third = new BotMemory(path);
            TestAssert.True(third.Throws(far) is { N: 20, Good: 3 } && Math.Abs(third.ThreatFactor(kind) - 1.5) < 1e-9, "kept for the next game");

            // The minute's save runs away from the match's thread: what is learned while it runs is kept for the next one, nothing is counted twice.
            var busy = Path.Combine(data.FullName, "busy.json");
            var match = new BotMemory(busy);
            var running = new List<Task>();
            for (var i = 0; i < 300; i++)
            {
                match.Judge("Jax|vs|Renekton", good: true, bad: false);
                match.Threatened(kind, 1.5);
                if (i % 10 == 0) running.Add(match.SaveInBackground());
            }
            match.Save();
            Task.WaitAll(running.ToArray());
            var after = new BotMemory(busy);
            TestAssert.True(after.Engagements("Jax|vs|Renekton") is { N: 300, Good: 300, Bad: 0 }, $"each engagement once ({after.Engagements("Jax|vs|Renekton")})");
            TestAssert.True(Math.Abs(after.ThreatFactor(kind) - 1.5) < 1e-9, "and the threat");

            // A save that cannot write (its place is a folder) loses nothing: written once the way is free.
            var blocked = Path.Combine(data.FullName, "blocked.json");
            Directory.CreateDirectory(Path.Combine(blocked, "in-the-way"));
            var kept = new BotMemory(blocked);
            kept.Judge("Jax|vs|Renekton", good: true, bad: false);
            kept.Save();
            kept.Judge("Jax|vs|Renekton", good: false, bad: true);
            Directory.Delete(blocked, recursive: true);
            kept.Save();
            TestAssert.True(new BotMemory(blocked).Engagements("Jax|vs|Renekton") is { N: 2, Good: 1, Bad: 1 }, "both engagements, after the failed save");

            // In the brain: a line spell that missed 20 times out of 20 at this distance on a standing hero is not thrown.
            List<BrainAction> Throw(BotMemory? memory)
            {
                var o = Rift(hp: 1.0, at: 4000);
                o.Time = 400.0; o.Self.Unit.Level = 6;
                o.Memory = memory;
                var line = o.Self.Spells[0];
                line.Rank = 1; line.Ready = true; line.Name = "TestLine"; line.Targeting = 7; line.Flags = 0x400 | 0x10000; line.Range = 1000;
                line.LineWidth = 60; line.MissileSpeed = 1200; line.CastType = 1; line.RankDamage = 100; line.Facts = SpellKnowledge.Of("BrandBlaze");
                o.Enemies.Add(Hero(77, 4500, health: 500));
                var brain = new UtilityBrain(0, NoHand);
                const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var option = typeof(UtilityBrain).GetField("_option", Hidden)!;
                option.SetValue(brain, Enum.ToObject(option.FieldType, 3));
                typeof(UtilityBrain).GetField("_focus", Hidden)!.SetValue(brain, 77u);
                typeof(UtilityBrain).GetField("_allinTarget", Hidden)!.SetValue(brain, 77u);
                return Run(brain, o);
            }
            TestAssert.True(Throw(null).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "thrown with nothing learned");
            var missed = new BotMemory(null);
            for (var i = 0; i < 20; i++) missed.Thrown(BotMemory.ThrowKey("TestLine", 500, moving: false), hit: false);
            TestAssert.False(Throw(missed).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "kept after 20 misses out of 20");

            // Owner, 20 December 2026 ("Ashe's E, a vision spell, is counted as a missed throw"): a hit is the spell's damage on the hero, so a
            // line spell with no enemies bit and no damage (Hawkshot's data: CastType 3, flags 0x14000; here a test spell, as Hawkshot itself
            // now goes only for sight) is not tallied: 20 "misses" from before do not keep it, and a throw leaves nothing to watch.
            List<BrainAction> Sight(BotMemory? memory, UtilityBrain brain)
            {
                var o = Rift(hp: 1.0, at: 4000);
                o.Time = 400.0; o.Self.Unit.Level = 6;
                o.Memory = memory;
                var sight = o.Self.Spells[2];
                sight.Rank = 1; sight.Ready = true; sight.Name = "TestSight"; sight.Targeting = 6; sight.Flags = 0x14000; sight.Range = 2500;
                sight.Radius = 299.3; sight.MissileSpeed = 1400; sight.CastType = 3; sight.CastTime = 0.25;
                o.Enemies.Add(Hero(77, 4500, health: 500));
                const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
                var option = typeof(UtilityBrain).GetField("_option", Hidden)!;
                option.SetValue(brain, Enum.ToObject(option.FieldType, 3));
                typeof(UtilityBrain).GetField("_focus", Hidden)!.SetValue(brain, 77u);
                typeof(UtilityBrain).GetField("_allinTarget", Hidden)!.SetValue(brain, 77u);
                return Run(brain, o);
            }
            var sightMissed = new BotMemory(null);
            for (var i = 0; i < 20; i++) sightMissed.Thrown(BotMemory.ThrowKey("TestSight", 500, moving: false), hit: false);
            var thrower = new UtilityBrain(0, NoHand);
            TestAssert.True(Sight(sightMissed, thrower).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 2 }), "a no-damage line spell still thrown after 20 old misses");
            TestAssert.True(thrower.TakeAim(2) is null, "its throw is not watched as a hit or a miss");
        }
        finally { Directory.Delete(data.Parent!.FullName, recursive: true); }
    }

    [Check("brain.utility-proxy-farmer-and-lone-in-their-base")]
    public static void UtilityAnswersAProxyFarmerAndLeavesTheirBaseAlone()
    {
        // Game 608: Singed farmed Chaos's top waves behind their T1, alone, for minutes, unanswered.
        Observation Proxy(double time, double singedX)
        {
            var o = Rift(hp: 1.0, at: 5500);
            o.Time = time;
            o.Self.Unit.Level = 9;
            o.Self.Unit.Position = new Position2(5500, 2500);
            var t = Turret(801, Team.Order, 3000);
            t.RoleLane = 1;
            o.Structures.Add(t);
            var singed = Hero(77, singedX, health: 600);
            singed.Human = true;
            o.Enemies.Add(singed);
            return o;
        }
        var hunter = new UtilityBrain(0, NoHand);
        Run(hunter, Proxy(900.0, 2000));
        var go = Run(hunter, Proxy(905.0, 2000));
        TestAssert.Equal("intruder", hunter.Task, "a lone hero farming behind its turret is answered");
        TestAssert.True(go.Any(a => a.Kind == BrainActionKind.Move && a.Point.X < 3500), "it walks to him");
        var calm = new UtilityBrain(0, NoHand);
        Run(calm, Proxy(900.0, 4200));
        Run(calm, Proxy(905.0, 4200));
        TestAssert.False(calm.Task == "intruder", $"in front of its turret, ordinary lane play ({calm.Task})");

        // Group / late-farm every second (games 606, 608): a late wave dropped for a hero is not taken again for 4 s.
        Observation Late(double time, double heroX)
        {
            var o = Rift(hp: 1.0, at: 4000);
            o.Time = time;
            o.Self.Unit.Level = 12;
            o.Minions.Add(Minion(40, Team.Chaos, 4900, health: 300));
            o.Enemies.Add(Hero(77, heroX, health: 600));
            return o;
        }
        var farmer = new UtilityBrain(0, NoHand);
        Run(farmer, Late(1300.0, 6800));
        TestAssert.Equal("late-farm", farmer.Task, "takes the wave, the hero far");
        Run(farmer, Late(1300.5, 5800));
        Run(farmer, Late(1301.0, 6700));
        TestAssert.False(farmer.Task == "late-farm", $"not straight back to it ({farmer.Task})");
        Run(farmer, Late(1306.0, 6700));
        TestAssert.Equal("late-farm", farmer.Task, "4 s later, again");

        // Game 608 at 26-28 min: Galio stood a minute alone in the enemy base.
        Observation Deep(double time)
        {
            var o = Rift(hp: 1.0, at: 9000);
            o.Time = time;
            o.Self.Unit.Level = 16;
            o.Self.Unit.Position = new Position2(9000, 0);
            return o;
        }
        var galio = new UtilityBrain(0, NoHand);
        Run(galio, Deep(1640.0));
        Run(galio, Deep(1649.5));
        TestAssert.Equal("back-off", galio.Task, "alone and stuck on their half, it walks back");
    }

    [Check("brain.utility-out-of-mana-goes-home")]
    public static void UtilityGoesHomeOutOfMana()
    {
        // Owner (18 December 2026): "a bot out of mana should go back sometimes; without mana some champions are useless".
        Observation Dry(double time, double mana)
        {
            var o = Rift(hp: 0.9, at: 3000);
            o.Time = time;
            o.Self.UsesMana = true;
            o.Self.Unit.MaxMana = 400;
            o.Self.Unit.Mana = mana;
            var q = o.Self.Spells[0];
            q.Name = "TestQ"; q.Rank = 2; q.Ready = true; q.ManaCost = 70; q.Targeting = 1; q.Flags = 0x400;
            return o;
        }
        var dry = new UtilityBrain(0, Exact);
        Run(dry, Dry(300.0, 40));
        Run(dry, Dry(316.0, 40));
        TestAssert.True(dry.Task is "recall" or "retreat", $"15 s unable to cast, nobody near: home ({dry.Task})");
        var full = new UtilityBrain(0, Exact);
        Run(full, Dry(300.0, 300));
        Run(full, Dry(316.0, 300));
        TestAssert.False(full.Task is "recall" or "retreat", $"with its mana it stays ({full.Task})");
    }

    [Check("brain.utility-skarner-drags-to-his-tower")]
    public static void UtilitySkarnerDragsHisImpaleHome()
    {
        // Owner (18 December 2026): "Skarner ults but stays in place; he should bring me back to his teammates, even under his tower".
        var o = Rift(hp: 0.9, at: 6000);
        o.Time = 900.0;
        o.Self.Champion = "Skarner";
        o.Self.Buffs.Add("SkarnerImpaleBuff");
        var t = Turret(801, Team.Order, 4500);
        t.RoleLane = 1;
        o.Structures.Add(t);
        var held = Hero(77, 6150, health: 400);
        held.Buffs.Add("SkarnerImpale");
        o.Enemies.Add(held);
        var skarner = new UtilityBrain(0, Exact);
        var acts = Run(skarner, o);
        TestAssert.Equal("impale-drag", skarner.Task, "drags his target");
        TestAssert.True(acts.Any(a => a.Kind == BrainActionKind.Move && a.Point.X < 5000) && !acts.Any(a => a.Kind == BrainActionKind.Attack),
            "toward his turret, no attack");
    }

    [Check("brain.utility-spell-effects")]
    public static void UtilityCombosHealsAndShieldsFromTheEffectsTable()
    {
        static SpellView Spell(Observation o, int slot, string name, int targeting, int flags, SpellEffect effect)
        {
            var s = o.Self.Spells[slot];
            s.Rank = 1; s.Ready = true; s.Name = name; s.Targeting = targeting; s.Flags = flags; s.Range = 650; s.Effect = effect;
            return s;
        }
        // Combo: the stun opens before the slow, at a low hero it goes all in on.
        var combo = Lane(hp: 0.9, at: 4500);
        Spell(combo, 0, "TestSlow", 1, 0x400, new SpellEffect(0, 0.4, 0, 0, 0, 0, 0));
        Spell(combo, 2, "TestStun", 1, 0x400, new SpellEffect(1.5, 0, 0, 0, 0, 0, 0));
        combo.Enemies.Add(Hero(77, 4900, health: 90));
        var first = Run(new UtilityBrain(0, NoHand), combo).FirstOrDefault(a => a.Kind == BrainActionKind.Cast);
        TestAssert.True(first is { Slot: 2, Target: 77 }, $"the stun goes first ({first})");

        // Heal: an ally hero at 30% in reach gets the heal, the bot itself being healthy.
        var heal = Lane(hp: 0.95, at: 4500);
        Spell(heal, 1, "TestHeal", 1, 0x800, new SpellEffect(0, 0, 0.1, 0, 0, 0.2, 0));
        heal.Allies.Add(Ally(2, 4700, 100, 180, 600));
        heal.Enemies.Add(Hero(77, 5300, health: 600));
        var healed = Run(new UtilityBrain(0, NoHand), heal).FirstOrDefault(a => a.Kind == BrainActionKind.Cast);
        TestAssert.True(healed is { Slot: 1, Target: 2 }, $"heals the hurt ally ({healed})");

        // Shield: a self shield goes up when an enemy hero attacks it.
        var shield = Lane(hp: 0.8, at: 4500);
        Spell(shield, 1, "TestShield", 0, 0, new SpellEffect(0, 0, 0, 0, 0.15, 0, 0));
        var attacker = Hero(77, 4900, health: 600);
        attacker.AttackTarget = Me;
        shield.Enemies.Add(attacker);
        var shielded = Run(new UtilityBrain(0, NoHand), shield).FirstOrDefault(a => a.Kind == BrainActionKind.Cast);
        TestAssert.True(shielded is { Slot: 1, Target: Me }, $"shields itself under attack ({shielded})");

        // The table knows the 1.0.0.132 names it was made from (Alistar's Pulverize holds, Soraka's Astral Blessing heals an ally).
        // Amber Classic (1.0.0.132 spell knowledge): the 132 script's stun (1 s at rank 5) replaces Sundial's 4.17 reading (2.8 s).
        TestAssert.True(SpellEffects.Of("Pulverize").Hold >= 1.0 && SpellEffects.Of("pulverize").Hold >= 1.0, "Pulverize holds");
        TestAssert.True(SpellEffects.Of("Unknown").Hold == 0.0, "an unlisted spell does nothing");
    }

    [Check("brain.utility-rotates")]
    public static void UtilityKeepsItsLaneThenJoinsTheBrokenLane()
    {
        static Observation Rift(double time, int lane)
        {
            var o = Lane(hp: 1.0, at: 3000);
            o.Time = time;
            o.LaneId = lane;
            for (var i = 0; i < 3; i++)
                o.Lanes.Add([new Position2(0, i * 20000), new Position2(10000, i * 20000)]);
            o.Lane.Clear();
            o.Lane.AddRange(o.Lanes[lane]);
            // A bottom turret of the enemy's has fallen.
            var fallen = Turret(901, Team.Chaos, 7500);
            fallen.Dead = true;
            fallen.RoleLane = 2;
            o.Structures.Add(fallen);
            return o;
        }
        // In the laning phase (before the 12th minute) the bottom laner and the mid laner keep their lanes.
        var early = Rift(300.0, 1);
        Run(new UtilityBrain(0, NoHand), early);
        TestAssert.Equal(1, early.LaneId, "keeps mid while laning");
        // After the 18th minute: a bottom laner joins the broken bottom lane...
        var carry = Rift(1100.0, 0);
        var brain = new UtilityBrain(0, NoHand);
        carry.LaneId = 2; carry.Lane.Clear(); carry.Lane.AddRange(carry.Lanes[2]);
        Run(brain, carry);
        var late = Rift(1150.0, 2);
        Run(brain, late);
        TestAssert.Equal(2, late.LaneId, "the bottom laner pushes the broken lane");
        // ...while the mid laner holds another lane until that push reaches the base (split).
        var mid = new UtilityBrain(0, NoHand);
        var m1 = Rift(1100.0, 1);
        Run(mid, m1);
        var m2 = Rift(1150.0, 1);
        Run(mid, m2);
        TestAssert.Equal(0, m2.LaneId, "the mid laner holds the top lane");
    }

    private sealed class FakeShop : IBrainShop
    {
        public readonly Dictionary<int, (double Cost, int[] Parts)> Items = new()
        {
            [1001] = (350, []), [3020] = (580, [1001]), [1058] = (1600, []), [1026] = (860, []), [3089] = (1645, [1058, 1026]),
            [3157] = (3260, []), [3135] = (2295, []), [3116] = (3100, []), [3003] = (2700, []),
        };
        public double? Cost(int item) => Items.TryGetValue(item, out var data) ? data.Cost : null;
        public IReadOnlyList<int> Components(int item) => Items.TryGetValue(item, out var data) ? data.Parts : [];
        public IReadOnlyList<int> Recommended { get; set; } = [];
    }

    [Check("brain.builds")]
    public static void BuildsBuyWholeElseTheCostliestComponent()
    {
        var shop = new FakeShop();
        var build = BrainBuilds.Build(ChampionClass.Mage, shop);
        TestAssert.Equal("3020,3089,3157,3135,3116,3003", string.Join(",", build), "the first six items the shop sells");
        // Owner, 18 December 2026 (choices: penetration, anti-heal, QSS): after the first core item and the boots.
        {
            var adaptShop = new FakeShop();
            adaptShop.Items[3035] = (2300, []); adaptShop.Items[3123] = (1350, []); adaptShop.Items[3140] = (1500, []); adaptShop.Items[3031] = (3800, []);
            adaptShop.Items[3006] = (1000, [1001]); adaptShop.Items[3072] = (3500, []); adaptShop.Items[3046] = (2800, []);
            List<int> marksman = [3031, 3006, 3072, 3046];
            var versus = BrainBuilds.Adapt(marksman, ChampionClass.Marksman, ["Malphite", "Rammus", "Soraka", "Malzahar", "Annie"], 0, adaptShop).ToList();
            TestAssert.True(versus.Contains(3035) && versus.Contains(3123) && versus.Contains(3140), $"Last Whisper, Executioner's, QSS ({string.Join(",", versus)})");
            TestAssert.True(versus.IndexOf(3035) > versus.IndexOf(3031) && versus.IndexOf(3035) > versus.IndexOf(3006), $"after the first core item and the boots ({string.Join(",", versus)})");
            var plain = BrainBuilds.Adapt(marksman, ChampionClass.Marksman, ["Annie", "Lux", "Ashe", "Garen", "Ezreal"], 0, adaptShop);
            TestAssert.False(plain.Contains(3035) || plain.Contains(3123) || plain.Contains(3140), $"nothing to answer, nothing added ({string.Join(",", plain)})");
        }
        // Owner, 17 December 2026: boots after the first core item; a mage that died four times against mages takes Banshee's Veil next.
        TestAssert.Equal("3089,3020,3157,3135,3116,3003", string.Join(",", BrainBuilds.Adapt(build, ChampionClass.Mage, ["Annie", "Garen"], 0, shop)),
            "boots after the first core item");
        TestAssert.Equal("3020,3089,3157,3135,3116,3003", string.Join(",", BrainBuilds.Adapt(build, ChampionClass.Mage, ["Annie", "Garen"], 0, shop, [1058, 0, 0])),
            "a component of the first core item bought: boots next, then the rest of it");
        shop.Items[3102] = (2600, []);
        TestAssert.Equal("3089,3020,3102,3157,3135,3116", string.Join(",", BrainBuilds.Adapt(build, ChampionClass.Mage, ["Annie", "Lux", "Ryze"], 4, shop)),
            "a mage behind against mages: Banshee's Veil next");
        shop.Items[3047] = (1000, [1001]);
        shop.Items[3143] = (3000, []);
        TestAssert.Equal("3089,3143,3047,3157,3135,3116", string.Join(",", BrainBuilds.Adapt([3020, 3089, 3157, 3135, 3116, 3003], ChampionClass.Tank,
            ["Garen", "Ashe", "Darius"], 0, shop)), "a tank against physical damage: Randuin's Omen after its first item, Ninja Tabi");
        TestAssert.Equal(ChampionClass.Marksman, BrainBuilds.ClassOf("vayne"), "Sundial's class table");
        TestAssert.Equal(ChampionClass.Mage, BrainBuilds.ClassOf("Veigar"), "Veigar, missing from Sundial's table, is a mage");
        var recommended = new FakeShop { Recommended = [3020, 3157] };
        TestAssert.Equal("3020,3157,3089,3135,3116,3003", string.Join(",", BrainBuilds.Build(ChampionClass.Mage, recommended)),
            "the client's recommended items first, a short list filled from the class");
        TestAssert.Equal(3020, BrainBuilds.Next(build, [0, 0, 0, 0, 0, 0, 0], 600, shop), "boots whole");
        TestAssert.Equal(1001, BrainBuilds.Next(build, [0, 0, 0, 0, 0, 0, 0], 400, shop), "short of them: Boots of Speed");
        TestAssert.Equal(1026, BrainBuilds.Next(build, [3020, 0, 0, 0, 0, 0, 0], 1000, shop), "the costliest component it can pay");
        TestAssert.Equal(0, BrainBuilds.Next(build, [3020, 0, 0, 0, 0, 0, 0], 300, shop), "nothing it can pay");

        // The brain buys at its fountain.
        var o = Lane(hp: 1.0, at: 0);
        o.Self.Unit.Position = o.OwnFountain;
        o.Self.CanShop = true;
        o.Self.Gold = 600;
        o.Self.Class = ChampionClass.Mage;
        o.Shop = shop;
        TestAssert.True(Run(new UtilityBrain(0, NoHand), o).Contains(BrainAction.Buy(3020)), "buys its boots");
    }

    [Check("brain.utility-potion")]
    public static void UtilityDrinksAPotionWhenHurt()
    {
        var o = Lane(hp: 0.5, at: 3000);
        o.Self.Items[2] = 2003;
        o.Self.Actives.Add(new ItemView { Slot = 6, Item = 2003 });
        var acts = Run(new UtilityBrain(0, NoHand), o);
        TestAssert.True(acts.Any(act => act is { Kind: BrainActionKind.Cast, Slot: 6 }), "drinks from its item slot");

        // Amber Classic (bilan des bots du 17 décembre 2026: 25 deaths after a potion drunk in place): two enemy heroes on it alone, it
        // drinks and walks home in the same decision.
        var pressed = Lane(hp: 0.5, at: 3000);
        pressed.Self.Items[2] = 2003;
        pressed.Self.Actives.Add(new ItemView { Slot = 6, Item = 2003 });
        pressed.Enemies.Add(Hero(77, 3500, health: 600));
        pressed.Enemies.Add(Hero(78, 3600, health: 600));
        var runner = new UtilityBrain(0, NoHand);
        var fled = Run(runner, pressed);
        TestAssert.True(fled.Any(act => act is { Kind: BrainActionKind.Cast, Slot: 6 }), $"drinks ({runner.Task})");
        TestAssert.True(fled.Any(act => act.Kind == BrainActionKind.Move && act.Point.X < 3000.0),
            $"and walks toward its fountain in the same decision ({runner.Task}: {string.Join(", ", fled)})");
        TestAssert.Equal("retreat", runner.Task, "task");
    }

    [Check("brain.utility-pushes-turret")]
    public static void UtilityHitsATurretItsMinionsTank()
    {
        var o = Lane(hp: 1.0, at: 6900);
        // A mid-game hero (2000 health, 340 speed) outlasts the turret's hits while it walks twice its reach.
        o.Self.Unit.MaxHealth = o.Self.Unit.Health = 2000;
        o.Self.Unit.MoveSpeed = 340;
        o.Structures.Add(Turret(900, Team.Chaos, 7500));
        for (var i = 0; i < 3; i++) o.Minions.Add(Minion((uint)(10 + i), Team.Order, 7100 + i * 20));
        var brain = new UtilityBrain(0, NoHand);
        var acts = Run(brain, o);
        TestAssert.True(acts.Any(act => act is { Kind: BrainActionKind.Attack, Target: 900 }), $"attacks the turret ({brain.Task})");
    }

    [Check("brain.utility-presses-a-won-fight")]
    public static void UtilityTakesATurretWhenTwoEnemiesAreDead()
    {
        Observation Siege(int dead)
        {
            var o = Lane(hp: 1.0, at: 6800);
            o.Structures.Add(Turret(900, Team.Chaos, 7500));
            o.Allies.Add(new UnitView { Id = 50, Kind = UnitKind.Hero, Team = Team.Order, Position = new Position2(6850, 100), Health = 600, MaxHealth = 600, Level = 9 });
            o.EnemiesDead = dead;
            return o;
        }
        TestAssert.False(Run(new UtilityBrain(0, NoHand), Siege(0)).Any(act => act is { Kind: BrainActionKind.Attack, Target: 900 }), "no wave, enemies alive: waits");
        var brain = new UtilityBrain(0, NoHand);
        TestAssert.True(Run(brain, Siege(2)).Any(act => act is { Kind: BrainActionKind.Attack, Target: 900 }), $"two enemies dead: takes it ({brain.Task})");
    }

    [Check("brain.utility-finishes-the-game")]
    public static void UtilityTakesTheBaseLate()
    {
        // Game 569 at 41:42: four bots stacked at the enemy base's entrance, its inner structures out of sight and reach.
        Observation Late(double time)
        {
            var o = Lane(hp: 1.0, at: 4000);
            o.Time = time;
            var nexusTurret = Turret(901, Team.Chaos, 7800);
            nexusTurret.Targetable = false;
            nexusTurret.RoleLane = -1;
            o.Structures.Add(nexusTurret);
            o.Allies.Add(Ally(50, 4050, 100));
            o.Allies.Add(Ally(51, 4050, -100));
            return o;
        }
        var early = new UtilityBrain(0, NoHand);
        Run(early, Late(900));
        TestAssert.True(early.Task != "push", $"before 20 minutes it waits for a wave ({early.Task})");
        var late = new UtilityBrain(0, NoHand);
        var acts = Run(late, Late(1300));
        TestAssert.True(acts.Any(a => a.Kind == BrainActionKind.Move && a.Point.X > 5000), $"from 20 minutes three bots walk to the base's turret ({late.Task})");
    }

    [Check("brain.utility-game-569-fixes")]
    public static void UtilityGame569Fixes()
    {
        // Sells a Doran's item from 25 minutes.
        var sell = Lane(hp: 1.0, at: 0);
        sell.Self.Unit.Position = sell.OwnFountain;
        sell.Time = 1600;
        sell.Self.CanShop = true;
        sell.Shop = new FakeShop();
        sell.Self.Items[0] = 1056;
        TestAssert.True(Run(new UtilityBrain(0, NoHand), sell).Any(a => a is { Kind: BrainActionKind.Sell, Slot: 0 }), "sells its Doran's Ring late");

        // Two more enemies than its side at 1200: back at once, healthy or not.
        var mobbed = Lane(hp: 0.9, at: 4000);
        mobbed.Time = 900;
        foreach (var (id, x) in new[] { (77u, 4500.0), (78u, 4600.0), (79u, 4700.0) }) mobbed.Enemies.Add(Hero(id, x, health: 600));
        var runner = new UtilityBrain(0, NoHand);
        Run(runner, mobbed);
        TestAssert.Equal("retreat", runner.Task, "outnumbered by two: retreats");

        // A ground spell that slows (Graves' W) is aimed at a hero. Its 1.0.0.132 data (read on the server's copy): TargettingType 2,
        // Flags 0x10800 (the friends scan bit and heroes, no enemies bit), range 950, radius 250.
        var aim = typeof(UtilityBrain).GetMethod("Aim", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var o = Lane(hp: 1.0, at: 4000);
        var grenade = new SpellView { Slot = 1, Name = "GravesSmokeGrenade", Rank = 1, Ready = true, Targeting = 2, Flags = 0x10800, Range = 950,
            Radius = 250, Effect = SpellEffects.Of("GravesSmokeGrenade") };
        var target = Hero(77, 4600, health: 600);
        TestAssert.True(aim.Invoke(new UtilityBrain(0, NoHand), [o, grenade, target]) is not null, "Graves' smoke is aimed at a hero");

        // From 20 minutes, grouping with no enemy hero near, it takes a wave it sees.
        var idle = Lane(hp: 1.0, at: 4000);
        idle.Time = 1300;
        idle.Minions.Add(Minion(300, Team.Chaos, 5500));
        var farmer = new UtilityBrain(0, NoHand);
        var acts = Run(farmer, idle);
        TestAssert.True(acts.Any(a => (a.Kind == BrainActionKind.Attack && a.Target == 300) || (a.Kind == BrainActionKind.Move && a.Point.X > 4200)),
            $"late: goes for the wave ({farmer.Task})");
    }

    [Check("brain.utility-132-spells")]
    public static void UtilityCastsThe132SpellsTheBilanFoundUnused()
    {
        // Amber Classic (bilan des bots du 17 décembre 2026). Spell values below are the server's 1.0.0.132 data (DATA/Spells/*.inibin).
        Observation Duel(double enemyHp, double gap)
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Time = 400.0;
            o.Self.Unit.Level = 9;
            o.Self.Unit.MaxHealth = o.Self.Unit.Health = 1200;
            o.Self.Unit.MaxMana = o.Self.Unit.Mana = 600;
            o.Enemies.Add(Hero(77, 3000 + gap, health: 600 * enemyHp));
            return o;
        }
        static SpellView Spell(int slot, string name, int targeting, int flags, double range, double radius) => new()
        {
            Slot = slot, Name = name, Rank = 1, Ready = true, Targeting = targeting, Flags = flags, Range = range, Radius = radius,
            CastTime = 0.25, Effect = SpellEffects.Of(name),
        };
        bool Casts(UtilityBrain brain, Observation o, int slot) => Run(brain, o).Any(a => a.Kind == BrainActionKind.Cast && a.Slot == slot);

        // Ground spells that carry only the friends scan bit (0x10800) though they hit enemies: Caitlyn's trap, Urgot's grenade, Twisted
        // Fate's cards (0x50800, TargettingType 6).
        foreach (var (slot, name, targeting, flags, range, radius) in new[]
        {
            (1, "CaitlynYordleTrap", 2, 0x10800, 800.0, 100.0), (2, "UrgotPlasmaGrenade", 2, 0x10800, 950.0, 250.0),
            (0, "WildCards", 6, 0x50800, 1450.0, 210.0),
        })
        {
            var o = Duel(1.0, 450);
            o.Self.Spells[slot] = Spell(slot, name, targeting, flags, range, radius);
            if (name == "WildCards") o.Self.Spells[slot].DisplayRange = 1450;
            var brain = new UtilityBrain(0, NoHand);
            TestAssert.True(Casts(brain, o, slot), $"{name} is thrown at the hero ({brain.Task})");
        }
        // A ground spell with the same bits that the effects table shows shield allies stays for Protect, never thrown at an enemy.
        var helper = Duel(1.0, 450);
        helper.Self.Spells[1] = Spell(1, "TestGroundShield", 2, 0x10800, 900, 250);
        helper.Self.Spells[1].Effect = new SpellEffect(0, 0, 0, 0, 0.1, 0, 0.1);
        TestAssert.False(Run(new UtilityBrain(0, NoHand), helper).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 1 } && a.Point.X > 3200),
            "a ground shield is not thrown at the enemy");

        // Galio's Bulwark (Unit, 0x10804, range 800): on the ally a hero is hitting in a fight.
        var bulwark = Duel(0.6, 600);
        bulwark.Enemies[0].AttackTarget = 2;
        var mate = Ally(2, 3300, 150, health: 300, maxHealth: 600);
        mate.AttackTarget = 77;
        bulwark.Allies.Add(mate);
        bulwark.Self.Spells[1] = Spell(1, "GalioBulwark", 1, 0x10804, 800, 100);
        TestAssert.True(Run(new UtilityBrain(0, NoHand), bulwark).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 1, Target: 2 }), "Galio shields the ally being hit");

        // Shen's Shadow Dash (TargettingType 6, 0x1C404, drawn range 575) taunts: an all-in opener even on a healthy hero.
        Observation Dash()
        {
            var o = Duel(0.7, 450);
            o.Allies.Add(Ally(2, 3100, 100, health: 600, maxHealth: 600));
            o.Self.Spells[2] = Spell(2, "ShenShadowDash", 6, 0x1C404, 25000, 20);
            o.Self.Spells[2].DisplayRange = 575;
            o.Self.Spells[2].LineWidth = 50;
            return o;
        }
        var shen = new UtilityBrain(0, NoHand);
        var dashed = false;
        for (var step = 0; step < 10 && !dashed; step++)
        {
            var o = Dash();
            o.Time += step * 0.1;
            dashed = Casts(shen, o, 2);
        }
        TestAssert.True(dashed, $"Shen opens with his taunt dash ({shen.Task})");

        // Nidalee's forms (AspectOfTheCougar in R of both; the cougar's Q is Takedown).
        SpellView Cougar() => Spell(3, "AspectOfTheCougar", 0, 0x50804, 20, 100);
        var nidalee = new UtilityBrain(0, NoHand);
        var turned = false;
        for (var step = 0; step < 10 && !turned; step++)
        {
            var o = Duel(1.0, 400);
            o.Time += step * 0.1;
            o.Self.Spells[0] = Spell(0, "JavelinToss", 7, 0x1C400, 1500, 60);
            o.Self.Spells[0].Ready = false;
            o.Self.Spells[3] = Cougar();
            turned = Casts(nidalee, o, 3);
        }
        TestAssert.True(turned, $"turns cougar to fight a hero at 400 ({nidalee.Task})");
        var alone = Rift(hp: 1.0, at: 3000);
        alone.Time = 400.0;
        alone.Self.Spells[0] = Spell(0, "Takedown", 0, 0x50804, 500, 20);
        alone.Self.Spells[3] = Cougar();
        TestAssert.True(Casts(new UtilityBrain(0, NoHand), alone, 3), "back to human with no enemy hero within 1000");
        var chased = Rift(hp: 0.2, at: 3000);
        chased.Time = 400.0;
        chased.Self.Spells[0] = Spell(0, "Takedown", 0, 0x50804, 500, 20);
        chased.Self.Spells[3] = Cougar();
        var hunter = Hero(77, 3400, health: 600);
        hunter.AttackTarget = Me;
        chased.Enemies.Add(hunter);
        chased.Enemies.Add(Hero(78, 3500, health: 600));
        var runner = new UtilityBrain(0, NoHand);
        TestAssert.False(Casts(runner, chased, 3), $"stays cougar (faster) while running from a hero ({runner.Task})");
        var plain = Duel(0.3, 400);
        TestAssert.False(Run(new UtilityBrain(0, NoHand), plain).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3 }), "no form swap for a champion without it");
    }

    [Check("brain.utility-minion-fire")]
    public static void UtilityAnswersMinionFire()
    {
        // Sundial minion-aggro (RiotZed af26a1eb): standing still under a minion's fire, it hits that minion.
        var brain = new UtilityBrain(0, NoHand);
        Observation Shot(double time)
        {
            var o = Rift(hp: 1.0, at: 4000);
            o.Time = time;
            var m = Minion(300, Team.Chaos, 4300);
            m.AttackTarget = o.Self.Unit.Id;
            m.Lane = 0;
            o.Minions.Add(m);
            return o;
        }
        Run(brain, Shot(100.0));
        var acts = Run(brain, Shot(101.5));
        TestAssert.True(acts.Any(a => a is { Kind: BrainActionKind.Attack, Target: 300 }), $"answers the minion that shoots it ({brain.Task})");
    }

    [Check("brain.utility-destiny-joins")]
    public static void UtilityDestinyJoinsAFight()
    {
        // Sundial roster-hints (RiotZed af26a1eb): Twisted Fate's Destiny joins an ally fighting far away.
        var o = Rift(hp: 1.0, at: 1000);
        o.Time = 900;
        o.Self.Spells[3] = new SpellView { Slot = 3, Name = "Destiny", Rank = 1, Ready = true, Range = 5500, Targeting = 0, ManaCost = 150 };
        o.Self.Unit.Mana = 500; o.Self.Unit.MaxMana = 500;
        o.Allies.Add(Ally(50, 4500, 0));
        var e = Hero(77, 4900, health: 600);
        o.Enemies.Add(e);
        var brain = new UtilityBrain(0, NoHand);
        var acts = Run(brain, o);
        TestAssert.True(acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3 }), $"casts Destiny to join ({brain.Task}: {string.Join(" ", acts)})");
    }

    [Check("brain.utility-dominion-guardian")]
    public static void UtilityTreatsAnEnemyPointAsATurret()
    {
        // An enemy-held point shoots: no all-in on a hero standing under it; the bot channels as soon as it is in reach.
        var o = Lane(hp: 1.0, at: 4000);
        o.Map = 8;
        o.Structures.Add(new UnitView { Id = 950, Kind = UnitKind.Turret, Team = Team.Chaos, Position = new Position2(4700, 0), Guardian = true,
            AttackRange = 850, AttackDamage = 100, Radius = 100, Health = 1000, MaxHealth = 1000, Targetable = false });
        o.Enemies.Add(Hero(77, 4600, health: 600));
        var brain = new UtilityBrain(0, NoHand);
        var acts = Run(brain, o);
        TestAssert.False(acts.Any(a => a is { Kind: BrainActionKind.Attack, Target: 77 }), $"no dive under an enemy point on a healthy hero ({brain.Task})");
        // Owner (18 December 2026, game 622 at 11:40: "Leona could dive me but does not"): a sure kill is dived.
        var low = Lane(hp: 1.0, at: 4000);
        low.Map = 8;
        low.Structures.Add(new UnitView { Id = 950, Kind = UnitKind.Turret, Team = Team.Chaos, Position = new Position2(4700, 0), Guardian = true,
            AttackRange = 850, AttackDamage = 100, Radius = 100, Health = 1000, MaxHealth = 1000, Targetable = false });
        low.Enemies.Add(Hero(77, 4500, health: 40));
        var diver = new UtilityBrain(0, NoHand);
        TestAssert.True(Run(diver, low).Any(a => a is { Kind: BrainActionKind.Attack, Target: 77 }) || diver.Task == "allin", $"dives a sure kill under the point ({diver.Task})");

        var cap = Lane(hp: 1.0, at: 4000);
        cap.Map = 8;
        cap.Capture = 951;
        cap.CaptureAt = new Position2(4430, 0);
        var capturer = new UtilityBrain(0, NoHand);
        TestAssert.True(Run(capturer, cap).Any(a => a.Kind == BrainActionKind.Use), $"channels from 430 ({capturer.Task})");
        // Owner (18 December 2026, game 588): a point holds its fire on a hero channeling it, so the channel starts at the edge of the
        // use's reach. Owner (18 December 2026: "they wait in front of the point"): that reach is the capture spell's 500 (UseObject), so
        // from 470 it channels, from 560 it walks in first.
        var edge = Lane(hp: 1.0, at: 4000);
        edge.Map = 8;
        edge.Capture = 951;
        edge.CaptureAt = new Position2(4470, 0);
        var early = new UtilityBrain(0, NoHand);
        TestAssert.True(Run(early, edge).Any(a => a.Kind == BrainActionKind.Use), $"channels from 470 ({early.Task})");
        var far = Lane(hp: 1.0, at: 4000);
        far.Map = 8;
        far.Capture = 951;
        far.CaptureAt = new Position2(4560, 0);
        var walker = new UtilityBrain(0, NoHand);
        var walk = Run(walker, far);
        TestAssert.True(!walk.Any(a => a.Kind == BrainActionKind.Use) && walk.Any(a => a.Kind == BrainActionKind.Move), "walks in from 560");
    }

    [Check("brain.utility-deterministic")]
    public static void UtilitySameObservationsSameActs()
    {
        string Play()
        {
            var brain = new UtilityBrain(42, NoHand);
            var log = new List<string>();
            for (var step = 0; step < 80; step++)
            {
                var o = Lane(hp: 1.0 - step * 0.01, at: 4000 + step * 10);
                o.Time = 100.0 + step * 0.1;
                o.Minions.Add(Minion(10, Team.Order, 4600));
                o.Minions.Add(Minion(20, Team.Chaos, 4800, health: 300 - step * 3));
                o.Enemies.Add(Hero(77, 5200 - step * 5, health: 500 - step * 4));
                log.AddRange(Run(brain, o).Select(act => act.ToString()));
            }
            return string.Join('\n', log);
        }
        TestAssert.Equal(Play(), Play(), "deterministic");
    }

    /// <summary>A three-lane observation on the middle lane (z 0), as on Summoner's Rift.</summary>
    private static Observation Rift(double hp, double at)
    {
        var o = Lane(hp, at);
        o.Lanes.Add([new Position2(0, 20000), new Position2(10000, 20000)]);
        o.Lanes.Add([new Position2(0, 0), new Position2(5000, 0), new Position2(10000, 0)]);
        o.Lanes.Add([new Position2(0, -20000), new Position2(10000, -20000)]);
        return o;
    }

    private static UnitView Ally(uint id, double x, double z, double health = 600, double maxHealth = 600) => new()
    {
        Id = id, Kind = UnitKind.Hero, Team = Team.Order, Position = new Position2(x, z), Health = health, MaxHealth = maxHealth,
        HealthAtAttack = health, AttackRange = 550, AttackDamage = 50, Radius = 65, Level = 8, MoveSpeed = 330,
    };

    [Check("brain.utility-chase-stops-at-turret")]
    public static void UtilityStopsAChaseIntoATurret()
    {
        var o = Rift(hp: 0.9, at: 6000);
        o.Enemies.Add(Hero(77, 7600, health: 300));
        o.Self.Unit.AttackTarget = 77;
        o.Structures.Add(Turret(900, Team.Chaos, 8000));
        var brain = new UtilityBrain(0, NoHand);
        var acts = Run(brain, o);
        TestAssert.Equal("chase-stop", brain.Task, "task");
        TestAssert.True(acts.Any(act => act.Kind == BrainActionKind.Stop), "stop order");
        TestAssert.False(acts.Any(act => act.Kind == BrainActionKind.Attack && act.Target == 77), "no new attack on the hero");
    }

    [Check("brain.utility-game-578-fixes")]
    public static void UtilityGame578Fixes()
    {
        // Karma and Sivir took turns between keeping their all-in and stopping the chase at Caitlyn's turret, every 0.1 s for 8 s.
        Observation Chase(double enemyX, bool attacking, double time)
        {
            var o = Rift(hp: 1.0, at: 6000);
            o.Time = time;
            o.Self.Unit.MaxHealth = o.Self.Unit.Health = 1000;
            o.Enemies.Add(Hero(77, enemyX, health: 150));
            if (attacking) o.Self.Unit.AttackTarget = 77;
            o.Structures.Add(Turret(900, Team.Chaos, 8200));
            return o;
        }
        var chaser = new UtilityBrain(0, NoHand);
        Run(chaser, Chase(6500, attacking: true, time: 100.0));
        TestAssert.Equal("allin", chaser.Task, "goes all in on a weak hero in reach");
        Run(chaser, Chase(7700, attacking: true, time: 100.1));
        TestAssert.Equal("chase-stop", chaser.Task, "the chase into the turret stops");
        var after = Run(chaser, Chase(7700, attacking: false, time: 100.2));
        TestAssert.True(chaser.Task != "allin", $"and is not taken up again ({chaser.Task})");
        TestAssert.False(after.Any(act => act.Kind == BrainActionKind.Move && act.Point.X > 6100), "no step toward the turret");

        // A duo laner whose partner is dead stays out of the two enemies' reach, and says so.
        Observation Duo(bool partnerDead)
        {
            var o = Rift(hp: 1.0, at: 6000);
            o.Time = 200.0;
            o.Self.Unit.MaxHealth = o.Self.Unit.Health = 1000;
            var partner = Ally(2, 5900, 150, 1000, 1000);
            partner.RoleLane = o.LaneId;
            partner.Dead = partnerDead;
            o.Allies.Add(partner);
            o.Enemies.Add(Hero(77, 6700, health: 500));
            o.Enemies.Add(Hero(78, 6800, health: 500));
            return o;
        }
        var alone = new UtilityBrain(0, NoHand);
        Run(alone, Duo(partnerDead: true));
        TestAssert.True(alone.Task is not ("allin" or "trade"), $"no fight alone against two ({alone.Task})");
        TestAssert.True(alone.Said.Contains("Alone vs two, playing safe"), $"calls it ({string.Join(" | ", alone.Said)})");
        var pair = new UtilityBrain(0, NoHand);
        Run(pair, Duo(partnerDead: false));
        TestAssert.False(pair.Said.Contains("Alone vs two, playing safe"), "with its partner, no such call");
    }

    [Check("brain.utility-owner-requests-17-dec-evening")]
    public static void UtilityOwnerRequestsOfTheEvening()
    {
        // Ganks go in through the brush beside the lane, not down the lane.
        Observation Gank()
        {
            var o = Rift(hp: 1.0, at: 1000);
            o.Time = 300.0;
            o.Jungler = true;
            o.Self.Unit.MoveSpeed = 340;
            o.Self.Unit.Level = 4;
            o.Self.Unit.Position = new Position2(3000, -1500);
            o.Enemies.Add(Hero(77, 5000, health: 600));
            o.Allies.Add(Ally(2, 4600, 200));
            o.Brush = [[new Position2(4750, -950), new Position2(4800, -900), new Position2(4850, -850)]];
            return o;
        }
        var ganker = new UtilityBrain(0, NoHand);
        var walk = Run(ganker, Gank());
        TestAssert.Equal("gank", ganker.Task, "ganks");
        TestAssert.True(walk.Any(a => a.Kind == BrainActionKind.Move && Math.Abs(a.Point.X - 4800) < 60 && Math.Abs(a.Point.Z + 900) < 60),
            $"walks to the brush first ({string.Join(" ", walk.Select(a => $"{a.Kind}:{a.Point.X:0},{a.Point.Z:0}"))})");

        // A player's request in team chat: answered, and the jungler goes.
        var asked = Gank();
        asked.Enemies.Clear();
        var helper = new UtilityBrain(0, NoHand);
        helper.RequestGank(1, 2, "mid", asked.Time);
        Run(helper, asked);
        TestAssert.True(helper.Said.Contains("omw mid"), $"answers ({string.Join(" | ", helper.Said)})");
        TestAssert.Equal("gank", helper.Task, "goes");
        // ... but not at level two, nor from the other end of the map; and a player can call it off.
        var young = Gank(); young.Enemies.Clear(); young.Self.Unit.Level = 2;
        var low = new UtilityBrain(0, NoHand);
        low.RequestGank(1, 2, "mid", young.Time);
        Run(low, young);
        TestAssert.True(low.Said.Contains("Too low level, after level 3") && low.Task != "gank", $"too low ({string.Join(" | ", low.Said)})");
        var far = Gank(); far.Enemies.Clear(); far.Self.Unit.Position = new Position2(3000, -9000);
        var distant = new UtilityBrain(0, NoHand);
        distant.RequestGank(1, 2, "mid", far.Time);
        Run(distant, far);
        TestAssert.True(distant.Said.Contains("Too far, I'm on the other side"), $"too far ({string.Join(" | ", distant.Said)})");
        // Game 586: Volibear at the red buff refused the bot lane, ~14 s away. The owner's limit is 17 s (16 s here).
        var near = Gank(); near.Enemies.Clear(); near.Self.Unit.Position = new Position2(4600, 200 - 16 * 340);
        var willing = new UtilityBrain(0, NoHand);
        willing.RequestGank(1, 2, "mid", near.Time);
        Run(willing, near);
        TestAssert.True(willing.Said.Contains("omw mid") && willing.Task == "gank", $"16 s away still comes ({willing.Task}: {string.Join(" | ", willing.Said)})");
        // Game 608 (18 December 2026): Yorick answered "omw top" and went back to his camps 15 s later, still on his way. The window stays
        // open while it is more than 1500 from the gank, up to 40 s.
        Observation OnTheWay(double time)
        {
            var o = Gank();
            o.Enemies.Clear();
            o.Time = time;
            o.Self.Unit.Position = new Position2(4600, 200 - 16 * 340);
            o.Camps.Add(new CampView { Index = 2, Position = new Position2(4000, -5000), Own = true });
            return o;
        }
        var walker = new UtilityBrain(0, NoHand);
        walker.RequestGank(1, 2, "mid", 300.0);
        var trace = "";
        for (var at = 300.0; at <= 330.0; at += 2.0) { Run(walker, OnTheWay(at)); trace += $" {at}:{walker.Task}"; }
        TestAssert.Equal("gank", walker.Task, $"30 s on and still far: still on its way{trace}");
        for (var at = 332.0; at <= 345.0; at += 2.0) Run(walker, OnTheWay(at));
        TestAssert.False(walker.Task == "gank", $"40 s at most ({walker.Task})");
        var going = new UtilityBrain(0, NoHand);
        Run(going, Gank());
        going.CancelGank(300.0);
        var called = Gank(); called.Time = 301.0;
        Run(going, called);
        TestAssert.True(going.Task != "gank" && going.Said.Contains("ok, back to jungle"), $"called off ({going.Task}: {string.Join(" | ", going.Said)})");

        // Toggles: Singed turns his poison on next to an enemy hero, and off two seconds after.
        Observation Singed(double enemyX, bool on, double time)
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Time = time;
            o.Self.Unit.MaxMana = o.Self.Unit.Mana = 300;
            var q = o.Self.Spells[0];
            q.Rank = 1; q.Ready = true; q.Name = "PoisonTrail"; q.Targeting = 0; q.Flags = 0x400;
            if (on) o.Self.Buffs.Add("PoisonTrail");
            o.Enemies.Add(Hero(77, enemyX, health: 600));
            return o;
        }
        var singed = new UtilityBrain(0, NoHand);
        TestAssert.True(Run(singed, Singed(3400, on: false, 100.0)).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "poison on");
        TestAssert.False(Run(singed, Singed(6000, on: true, 101.0)).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "kept a moment");
        TestAssert.True(Run(singed, Singed(6000, on: true, 104.0)).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "poison off");

        // A hero two levels up is not all-in'ed at full health, and it backs off from it.
        Observation Fed(int level)
        {
            var o = Rift(hp: 0.7, at: 6000);
            o.Time = 400.0;
            o.Self.Unit.MaxHealth = 1000; o.Self.Unit.Health = 700;
            o.Self.Unit.Level = 5;
            var e = Hero(77, 6500, health: 900);
            e.MaxHealth = 1000; e.Level = level; e.Champion = "Vladimir";
            o.Enemies.Add(e);
            return o;
        }
        var even = new UtilityBrain(0, NoHand);
        Run(even, Fed(5));
        var wary = new UtilityBrain(tuning: new BotTuning { Chat = "en", Human = false });
        Run(wary, Fed(8));
        TestAssert.True(wary.Task is not ("allin" or "trade"), $"no fight with a hero three levels up ({wary.Task}; even levels: {even.Task})");
        TestAssert.False(wary.Said.Any(line => line.Contains("is fed")), $"no fed line any more ({string.Join(" | ", wary.Said)})");
        // Two levels up is not "fed" any more (the power comparison still weighs the levels).
        TestAssert.False(UtilityBrain.Ahead(Fed(7).Self.Unit, Fed(7).Enemies[0]), "two levels up is not ahead");
        TestAssert.True(UtilityBrain.Ahead(Fed(8).Self.Unit, Fed(8).Enemies[0]), "three levels up is");

        // One pair of boots.
        var shop = new FakeShop();
        shop.Items[3111] = (1200, [1001]);
        var adapted = BrainBuilds.Adapt([3020, 3089, 3111, 3157], ChampionClass.Tank, ["Annie"], 0, shop, [3020, 0, 0]);
        TestAssert.Equal(1, adapted.Count(item => BrainBuilds.IsBoots(item, shop)), $"one pair in the build ({string.Join(",", adapted)})");
        TestAssert.Equal(1026, BrainBuilds.Next([3111, 3089], [3020, 0, 0, 0, 0, 0], 1000, shop), "no second pair, nor Boots of Speed");

        // What one bot learns of a site, a teammate knows.
        var a1 = new UtilityBrain(0, NoHand);
        var seen = Rift(hp: 1.0, at: 3000);
        seen.DragonCamp = 6;
        seen.Camps.Add(new CampView { Index = 6, Position = new Position2(3100, 0) });
        Run(a1, seen);
        TestAssert.True(a1.Marks.Any(m => m.Camp == 6 && m.Until > seen.Time), "it marks the empty pit");

        // Side steps: a hard bot steps out of a line missile coming at it, sideways; never out of one that misses it.
        Observation Shot(double offset)
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Time = 200.0;
            o.Self.Unit.MoveSpeed = 340;
            o.Shots.Add(new ShotView(9001, new Position2(4100, offset), new Position2(-1, 0), 1200, 120, 1100));
            return o;
        }
        var dodged = 0;
        for (uint seed = 0; seed < 20; seed++)
        {
            var dodger = new UtilityBrain(seed, BotTuning.Hard with { Human = false });
            var step = Run(dodger, Shot(20));
            if (dodger.Task == "dodge")
            {
                dodged++;
                TestAssert.True(step.Any(a => a.Kind == BrainActionKind.Move && Math.Abs(a.Point.X - 3000) < 5 && Math.Abs(a.Point.Z) > 80),
                    "steps sideways");
            }
            var calm = new UtilityBrain(seed, BotTuning.Hard with { Human = false });
            Run(calm, Shot(400));
            TestAssert.True(calm.Task != "dodge", "no step for a shot that misses");
        }
        TestAssert.True(dodged >= 15, $"a hard bot dodges nearly every shot (90%: {dodged}/20)");

        // Owner's choices 1-3 (17 December 2026). (1) The engine hits at LineWidth + radius: a shot 160 off a bot of radius 65 under a 120 wide
        // line still hits, so it is stepped out of (the old half-width rule ignored it).
        var sure = BotTuning.Hard with { DodgeChance = 1.0, Human = false };
        var edge = new UtilityBrain(0, sure);
        var edgeStep = Run(edge, Shot(160));
        TestAssert.Equal("dodge", edge.Task, "steps out at the edge of the contact width");
        TestAssert.True(edgeStep.Any(a => a.Kind == BrainActionKind.Move && Math.Abs(a.Point.Z - 160) > 120 + 65), "clear of LineWidth + radius");
        // (2) The step is sent even right after another move to a point nearby (the repeat guard held all 60 at the bench) and counted.
        var busy = new UtilityBrain(1, sure);
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var moving = Shot(20);
        typeof(UtilityBrain).GetField("_goal", Hidden)!.SetValue(busy, (Position2?)new Position2(3000, 60));
        typeof(UtilityBrain).GetField("_goalTime", Hidden)!.SetValue(busy, moving.Time - 0.1);
        var sent = Run(busy, moving);
        TestAssert.True(sent.Any(a => a.Kind == BrainActionKind.Move), "the side step is sent despite the move 0.1 s before");
        TestAssert.True(busy.DodgesSent == 1 && busy.ShotsThreatening == 1, $"counted ({busy.ShotsThreatening} threatening, {busy.DodgesSent} sent)");
        // (3) A shot that leaves the view while it could have reached a bot standing inside its width is counted as taken.
        var still = new UtilityBrain(2, BotTuning.Hard with { DodgeChance = 0.0, Human = false });
        Run(still, Shot(20));
        var after = Shot(20); after.Shots.Clear(); after.Time += 1.0;
        Run(still, after);
        TestAssert.True(still.ShotsThreatening == 1 && still.DodgesSent == 0 && still.ShotsTaken == 1,
            $"taken ({still.ShotsThreatening}/{still.DodgesSent}/{still.ShotsTaken})");
        var clean = new UtilityBrain(3, BotTuning.Hard with { DodgeChance = 0.0, Human = false });
        Run(clean, Shot(400));
        TestAssert.Equal(0, clean.ShotsThreatening, "a shot that misses is not counted");

        // Lines by character.
        TestAssert.True(new UtilityBrain(seed: 0, tuning: NoHand).Line("thanks", 0) is { Length: > 0 }, "a calm bot thanks");
        TestAssert.True(new UtilityBrain(seed: 1, tuning: NoHand).Line("taunt", 0) is { Length: > 0 }, "a teasing bot taunts");
        TestAssert.True(new UtilityBrain(seed: 2, tuning: new BotTuning { Chat = "off", Human = false }).Line("gg", 0) is null, "silent when chat is off");
    }

    [Check("brain.utility-team-play-and-channels")]
    public static void UtilityTeamPlayAndChannels()
    {
        // A channel (Galio R, Nunu R, Katarina R) is not broken by a move or another order.
        var ch = Rift(hp: 1.0, at: 3000);
        ch.Self.Channeling = true;
        ch.Enemies.Add(Hero(77, 3400, health: 600));
        var channeler = new UtilityBrain(0, NoHand);
        var held = Run(channeler, ch);
        TestAssert.Equal("channel", channeler.Task, "keeps channelling");
        TestAssert.Equal(0, held.Count, "no order during the channel");

        // An enemy that leaves sight near it in the laning phase is called missing, once.
        Observation Seen(double time, bool visible)
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Time = time;
            if (visible) { var e = Hero(77, 4200, health: 600); e.Champion = "Vayne"; o.Enemies.Add(e); }
            return o;
        }
        var watcher = new UtilityBrain(tuning: new BotTuning { Chat = "en", Human = false });
        Run(watcher, Seen(300.0, true));
        Run(watcher, Seen(301.0, false));
        TestAssert.False(watcher.Events.Any(e => e.Kind == "missing"), "not at once");
        Run(watcher, Seen(304.0, false));
        TestAssert.True(watcher.Events.Any(e => e.Kind == "missing" && e.Enemy == 77), "a missing event");
        TestAssert.True(watcher.Said.Contains("Vayne missing"), $"calls it ({string.Join(" | ", watcher.Said)})");
        // A hero that died is not missing.
        var mourner = new UtilityBrain(tuning: new BotTuning { Chat = "en", Human = false });
        Run(mourner, Seen(300.0, true));
        var dead1 = Seen(301.0, false); dead1.DeadEnemies.Add(77);
        Run(mourner, dead1);
        var dead2 = Seen(304.0, false); dead2.DeadEnemies.Add(77);
        Run(mourner, dead2);
        TestAssert.False(mourner.Events.Any(e => e.Kind == "missing") || mourner.Said.Any(l => l.Contains("missing")), "no missing call for a dead hero");

        // An ally fighting a hero within 2000 is joined.
        var help = Rift(hp: 1.0, at: 3000);
        help.Time = 400.0;
        help.Self.Unit.Level = 6;
        var mate = Ally(2, 4500, 0); mate.Champion = "Annie"; mate.AttackTarget = 77;
        help.Allies.Add(mate);
        help.Enemies.Add(Hero(77, 4900, health: 500));
        var joiner = new UtilityBrain(tuning: new BotTuning { Chat = "en", Human = false });
        Run(joiner, help);
        TestAssert.Equal("allin", joiner.Task, "joins the fight");
        TestAssert.True(joiner.Said.Contains("Coming to help Annie"), $"says so ({string.Join(" | ", joiner.Said)})");

        // A missing enemy close by: no all-in on a healthy hero for a while.
        var careful = new UtilityBrain(0, NoHand);
        careful.Hear(new UtilityBrain.TeamEvent("missing", 0, 88, new Position2(3500, 500)), 2, 399.0);
        Run(careful, help);
        TestAssert.True(careful.Task != "allin", $"wary of the missing hero ({careful.Task})");

        // A duo lane goes home together.
        var duo = Rift(hp: 0.7, at: 3000);
        duo.Time = 300.0;
        duo.Self.Gold = 900;
        var partner = Ally(2, 3300, 0); partner.RoleLane = 1;
        duo.Allies.Add(partner);
        var follower = new UtilityBrain(0, NoHand);
        follower.Hear(new UtilityBrain.TeamEvent("recall", 0, 0, partner.Position), 2, 299.0);
        Run(follower, duo);
        TestAssert.True(follower.Events.Any(e => e.Kind == "recall"), $"recalls with its partner ({follower.Task})");

        // A hurt hero under its turret is dived three against one (game 582, 23 min: Katarina let go), not alone.
        Observation Dived(int allies)
        {
            var o = Rift(hp: 1.0, at: 6900);
            o.Time = 1300.0;
            o.Self.Unit.Level = 12; o.Self.Unit.AttackDamage = 120;
            o.Self.Unit.MaxHealth = o.Self.Unit.Health = 1800;
            o.Structures.Add(Turret(900, Team.Chaos, 8000));
            var kata = Hero(77, 7700, health: 500); kata.MaxHealth = 1200; kata.Level = 11; kata.Champion = "Katarina";
            o.Enemies.Add(kata);
            o.Self.Unit.AttackTarget = 77;
            for (uint i = 0; i < allies; i++) { var a = Ally(2 + i, 6800, 200.0 * (i + 1), health: 1500, maxHealth: 1500); a.Level = 12; a.AttackDamage = 110; o.Allies.Add(a); }
            return o;
        }
        var diver = new UtilityBrain(0, NoHand);
        Run(diver, Dived(2));
        TestAssert.True(diver.Task is "allin" or "hunt", $"dives three against one ({diver.Task})");
        var lone = new UtilityBrain(0, NoHand);
        Run(lone, Dived(0));
        TestAssert.True(lone.Task is not ("allin" or "hunt"), $"not alone ({lone.Task})");

        // Heimerdinger places a turret beside him toward the wave, and does not all-in a healthy hero away from his turrets.
        Observation Heim()
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Time = 200.0;
            var q = o.Self.Spells[0];
            q.Rank = 1; q.Ready = true; q.Name = "H28GEvolutionTurret"; q.Targeting = 2; q.Range = 250;
            o.Minions.Add(Minion(500, Team.Chaos, 4000));
            o.Self.Buffs.Add("HeimerdingerTurretReady");
            return o;
        }
        var heimer = new UtilityBrain(0, NoHand);
        var placed = Run(heimer, Heim());
        TestAssert.Equal("turret", heimer.Task, "sets a turret");
        TestAssert.True(placed.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 } && a.Point.X > 3000 && a.Point.X <= 3250), "beside him, toward the wave");
        // No stocked turret (HeimerdingerTurretReady), no cast: the server refuses it (champions bench, 18 December 2026).
        var empty = Heim();
        empty.Self.Buffs.Remove("HeimerdingerTurretReady");
        TestAssert.False(Run(new UtilityBrain(0, NoHand), empty).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "no turret without stock");
        // Vayne's Silver Bolts (1.0.0.132 name VayneSilveredBolts, a passive the server refuses) is never cast.
        var vayne = Rift(hp: 1.0, at: 3000);
        vayne.Time = 300.0;
        vayne.Self.Unit.Level = 6;
        var bolts = vayne.Self.Spells[1];
        bolts.Rank = 1; bolts.Ready = true; bolts.Name = "VayneSilveredBolts"; bolts.Targeting = 6; bolts.Range = 10000; bolts.Radius = 210; bolts.Flags = 0x54C04;
        vayne.Enemies.Add(Hero(77, 3400, health: 300));
        TestAssert.False(Run(new UtilityBrain(0, NoHand), vayne).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 1 }), "Silver Bolts never cast");
        var far = Heim();
        far.Self.Spells[0].Ready = false;
        far.Self.Pets.Add(new Position2(1500, 0));
        far.Self.Unit.Level = 6;
        far.Enemies.Add(Hero(77, 3500, health: 500));
        var stayer = new UtilityBrain(0, NoHand);
        Run(stayer, far);
        TestAssert.True(stayer.Task != "allin", $"no all-in away from his turrets ({stayer.Task})");

        // A ground spell whose data names no side and has no crowd control (Maokai's sapling) is still thrown at an enemy hero in a fight.
        var sap = Rift(hp: 1.0, at: 3000);
        sap.Time = 300.0;
        sap.Self.Unit.Level = 6;
        sap.Self.Unit.MaxMana = sap.Self.Unit.Mana = 400;
        var e2 = sap.Self.Spells[2];
        e2.Rank = 1; e2.Ready = true; e2.Name = "MaokaiSapling2"; e2.Targeting = 2; e2.Range = 1100; e2.Radius = 225; e2.Flags = 0x10800; // 1.0.0.132 data
        sap.Enemies.Add(Hero(77, 3500, health: 150));
        var thrower = new UtilityBrain(0, NoHand);
        var thrown = Run(thrower, sap);
        TestAssert.True(thrown.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 2 }), $"throws the sapling ({thrower.Task})");

        // A losing all-in is left at once (under half health, the target at least 10 points healthier).
        var losingFight = help;
        var loser = new UtilityBrain(0, NoHand);
        Run(loser, losingFight);
        TestAssert.Equal("allin", loser.Task, "starts the all-in");
        var later = Rift(hp: 0.49, at: 4300);
        later.Time = 401.0;
        later.Self.Unit.Level = 6;
        var mate2 = Ally(2, 4500, 0); mate2.Champion = "Annie"; mate2.AttackTarget = 77;
        later.Allies.Add(mate2);
        later.Enemies.Add(Hero(77, 4900, health: 360));
        Run(loser, later);
        TestAssert.Equal("retreat", loser.Task, "leaves the losing all-in");

        // No new all-in on a hero out of reach that it cannot catch.
        var runaway = Rift(hp: 1.0, at: 3000);
        runaway.Time = 400.0;
        runaway.Self.Unit.Level = 6;
        runaway.Self.Unit.MoveSpeed = 330;
        runaway.Self.Unit.AttackDamage = 300;
        runaway.Enemies.Add(Hero(77, 3900, health: 200));
        var chaser = new UtilityBrain(0, NoHand);
        Run(chaser, runaway);
        TestAssert.True(chaser.Task != "allin", $"no all-in it cannot finish ({chaser.Task})");

        // No late wave alone on the enemy's half while heroes are unseen.
        var deep = Rift(hp: 1.0, at: 7000);
        deep.Time = 1300.0;
        deep.EnemyChampions.AddRange(["A", "B", "C", "D", "E"]);
        deep.Minions.Add(Minion(600, Team.Chaos, 8000));
        deep.Minions[0].Lane = 0;
        deep.Minions[0].Position = new Position2(8000, 3000);
        deep.Minions[0].Targetable = true;
        var lonely = new UtilityBrain(0, NoHand);
        Run(lonely, deep);
        TestAssert.True(lonely.Task != "late-farm", $"stays off an exposed wave ({lonely.Task})");

        // Maokai turns his ultimate on in a fight beside a hero.
        var mao = Rift(hp: 0.5, at: 3000);
        mao.Time = 600.0;
        mao.Self.Unit.MaxMana = mao.Self.Unit.Mana = 400;
        var r = mao.Self.Spells[3];
        r.Rank = 1; r.Ready = true; r.Name = "MaokaiDrain3"; r.Targeting = 2;
        mao.Enemies.Add(Hero(77, 3300, health: 600));
        var maokai = new UtilityBrain(0, NoHand);
        TestAssert.True(Run(maokai, mao).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3 }), $"Maokai's ultimate on ({maokai.Task})");

        // Karma's shield waits for a fight: not on a healthy ally next to a hero who hits nobody, yes on an ally that hero is hitting at 60%.
        Observation Shield(bool hit)
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Time = 300.0;
            o.Self.Unit.MaxMana = o.Self.Unit.Mana = 400;
            var e3 = o.Self.Spells[2];
            // 1.0.0.132 data: KarmaSoulShield, TargettingType 1, Flags 0x18804, range 650.
            e3.Rank = 1; e3.Ready = true; e3.Name = "KarmaSoulShield"; e3.Targeting = 1; e3.Range = 650; e3.Flags = 0x18804;
            e3.Effect = SpellEffects.Of("KarmaSoulShield");
            var mate = Ally(2, 3300, 0, health: hit ? 360 : 600, maxHealth: 600);
            o.Allies.Add(mate);
            var foe = Hero(77, 3700, health: 600);
            if (hit) { foe.AttackTarget = 2; mate.AttackTarget = 77; }
            o.Enemies.Add(foe);
            return o;
        }
        var calm = new UtilityBrain(0, NoHand);
        TestAssert.False(Run(calm, Shield(hit: false)).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 2 }), "no shield out of a fight");
        var guard = new UtilityBrain(0, NoHand);
        TestAssert.True(Run(guard, Shield(hit: true)).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 2, Target: 2 }), $"shields the ally being hit ({guard.Task})");

        // A teammate giving up an objective: it drops it too.
        var leaver = new UtilityBrain(0, NoHand);
        leaver.Hear(new UtilityBrain.TeamEvent("leave", 6, 0, default), 2, 300.0);
        TestAssert.True(leaver.Task is not "objective", "drops the objective");
    }

    [Check("brain.utility-defends-its-turret")]
    public static void UtilityHoldsBehindItsTurretOrGoesHome()
    {
        Observation Siege(double hp)
        {
            var o = Rift(hp, at: 3000);
            o.Time = 300.0;
            var turret = Turret(800, Team.Order, 4000);
            turret.RoleLane = 1;
            o.Structures.Add(turret);
            var attacker = Hero(77, 4500, health: 500);
            attacker.AttackTarget = 800;
            o.Enemies.Add(attacker);
            return o;
        }
        var holder = new UtilityBrain(0, NoHand);
        var acts = Run(holder, Siege(0.9));
        TestAssert.Equal("defend", holder.Task, "a healthy bot defends");
        var move = acts.Single(act => act.Kind == BrainActionKind.Move);
        TestAssert.True(Math.Abs(move.Point.X - (4000 - 88 - 65 - 40)) < 1.0, $"at the post behind the turret (x {move.Point.X:0})");

        var hurt = new UtilityBrain(0, NoHand);
        Run(hurt, Siege(0.32));
        TestAssert.True(hurt.Task is "recall" or "retreat", $"a hurt bot gives it up for home ({hurt.Task})");
    }

    [Check("brain.utility-keeps-apart")]
    public static void UtilitySpotKeepsItsDistanceFromAllies()
    {
        var o = Rift(hp: 1.0, at: 3000);
        o.Allies.Add(Ally(2, 3100, 0));
        var apart = typeof(UtilityBrain).GetMethod("Apart", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var spot = (Position2)apart.Invoke(null, [o, new Position2(3150, 0)])!;
        var d = Math.Sqrt((spot.X - 3100) * (spot.X - 3100) + spot.Z * spot.Z);
        TestAssert.True(d >= 299.0, $"300 from the ally ({d:0})");
        var same = (Position2)apart.Invoke(null, [o, new Position2(3100, 0)])!;
        TestAssert.True(Math.Abs(same.Z) >= 299.0 && Math.Abs(same.X - 3100) < 1.0, $"a spot on the ally moves across the lane ({same.X:0},{same.Z:0})");
    }

    [Check("brain.utility-takes-dragon")]
    public static void UtilityGathersForDragonAndStartsIt()
    {
        Observation Pit(bool atPit)
        {
            var o = Rift(hp: 1.0, at: atPit ? 5100 : 3000);
            o.Time = 300.0;
            o.Self.Unit.Level = 8;
            o.Self.Unit.MaxHealth = o.Self.Unit.Health = 2000;
            o.Self.Unit.MoveSpeed = 330;
            o.DragonCamp = 6;
            o.Camps.Add(new CampView { Index = 6, Position = new Position2(5000, -3000) });
            o.Camps.Add(new CampView { Index = 12, Position = new Position2(5000, 3000) });
            var near = atPit ? new Position2(5000, -3000) : new Position2(3000, 0);
            o.Allies.Add(Ally(2, near.X - 300, near.Z + 200, 2000, 2000));
            o.Allies.Add(Ally(3, near.X + 300, near.Z - 200, 2000, 2000));
            if (atPit)
            {
                o.Self.Unit.Position = new Position2(5100, -2900);
                o.Monsters.Add(new UnitView
                {
                    Id = 600, Kind = UnitKind.Monster, Team = Team.Neutral, Lane = 6, Position = new Position2(5000, -3000),
                    Health = 3000, MaxHealth = 3000, AttackDamage = 100, Armor = 20, Radius = 100, AttackRange = 150,
                });
            }
            return o;
        }
        var walker = new UtilityBrain(0, NoHand);
        var walk = Run(walker, Pit(atPit: false));
        TestAssert.Equal("objective", walker.Task, "the team goes to the pit in the window");
        TestAssert.True(walk.Any(act => act.Kind == BrainActionKind.Move && act.Point.Z < -2000), "walks to the Dragon");

        var attacker = new UtilityBrain(0, NoHand);
        var hit = Run(attacker, Pit(atPit: true));
        TestAssert.True(hit.Any(act => act.Kind == BrainActionKind.Attack && act.Target == 600), $"attacks the Dragon ({attacker.Task})");

        // Game 608 (18 December 2026): Galio reached the Dragon he called and left at once, his teammates 1500 to 3500 from it. Those
        // counted for the call (within 4500) are waited for, up to 20 s.
        Observation Early(double time)
        {
            var o = Pit(atPit: true);
            o.Time = time;
            o.Allies[0].Position = new Position2(1500, -3000);
            o.Allies[1].Position = new Position2(1600, -2600);
            return o;
        }
        var galio = new UtilityBrain(0, NoHand);
        Run(galio, Pit(atPit: false));
        Run(galio, Early(301.0));
        Run(galio, Early(305.0));
        TestAssert.True(galio.Task == "objective" && !galio.Said.Any(line => line.StartsWith("Not enough")),
            $"waits for the teammates on their way ({galio.Task}: {string.Join(" | ", galio.Said)})");
        Run(galio, Early(330.0));
        TestAssert.True(galio.Said.Any(line => line.StartsWith("Not enough")), $"not forever ({galio.Task}: {string.Join(" | ", galio.Said)})");

        // A Dragon below 70% that its side is fighting is finished, even when two could not have started it (owner, Veigar, 17 December).
        var half = Pit(atPit: true);
        half.Allies.RemoveAt(1);
        half.Allies[0].AttackDamage = 10;
        half.Self.Unit.AttackDamage = 10;
        half.Monsters[0].Health = 1400;
        half.Self.Unit.AttackTarget = 600;
        var stays = new UtilityBrain(0, NoHand);
        Run(stays, half);
        TestAssert.True(stays.Task == "objective" && !stays.Said.Any(line => line.StartsWith("Not enough")), $"finishes it ({stays.Task}: {string.Join(" | ", stays.Said)})");

        // Hit by the Dragon under 35% of its health, it steps out of the Dragon's reach (game 576: four deaths at the Dragon).
        var hurt = Pit(atPit: true);
        hurt.Monsters[0].Health = 1400;
        hurt.Monsters[0].AttackTarget = Me;
        hurt.Self.Unit.Health = 660;
        hurt.Self.Unit.AttackTarget = 600;
        hurt.Time = 301.0;
        var stepper = new UtilityBrain(0, NoHand);
        Run(stepper, Pit(atPit: true));
        var outActs = Run(stepper, hurt);
        TestAssert.True(stepper.Task is "pit-out" && !outActs.Any(act => act.Kind == BrainActionKind.Attack),
            $"steps out of the Dragon's reach ({stepper.Task})");

        // In front of an enemy hero at the pit, no new trip.
        var faced = Pit(atPit: false);
        faced.Enemies.Add(Hero(77, 5200, health: 500));
        faced.Enemies[0].Position = new Position2(5200, -2600);
        var wary = new UtilityBrain(0, NoHand);
        Run(wary, faced);
        TestAssert.False(wary.Task == "objective", $"no trip with an enemy hero at the pit ({wary.Task})");
    }

    [Check("brain.utility-objective-moment-and-chat")]
    public static void UtilityPicksItsMomentAndCalls()
    {
        Observation Trip()
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Time = 300.0;
            o.Self.Unit.Level = 8;
            o.Self.Unit.MaxHealth = o.Self.Unit.Health = 2000;
            o.Self.Unit.MoveSpeed = 330;
            o.DragonCamp = 6;
            o.Camps.Add(new CampView { Index = 6, Position = new Position2(5000, -3000) });
            o.Camps.Add(new CampView { Index = 12, Position = new Position2(5000, 3000) });
            o.Allies.Add(Ally(2, 2700, 200, 2000, 2000));
            o.Allies.Add(Ally(3, 3300, -200, 2000, 2000));
            return o;
        }
        var caller = new UtilityBrain(tuning: new BotTuning { Chat = "fr", Human = false });
        Run(caller, Trip());
        TestAssert.Equal("objective", caller.Task, "the team goes to the pit");
        TestAssert.True(caller.Said.Contains("Je vais au Dragon, venez"), $"calls it ({string.Join(" | ", caller.Said)})");

        // Down in numbers (a teammate dead, no enemy dead): not the moment.
        var fewer = Trip();
        fewer.Allies.Add(Ally(4, 0, 0, 0, 2000));
        fewer.Allies[^1].Dead = true;
        var outnumbered = new UtilityBrain(0, NoHand);
        Run(outnumbered, fewer);
        TestAssert.True(outnumbered.Task != "objective", $"no Dragon four against five ({outnumbered.Task})");

        // A turret of its own under siege: no new call. Amber Classic (owner, 17 December 2026, choice B after game 584): a call already
        // made holds for the team; only the bot whose lane turret it is stays back, without a word.
        Observation Sieged(double time = 305.0)
        {
            var o = Trip();
            o.Time = time;
            o.Structures.Add(new UnitView
            {
                Id = 900, Kind = UnitKind.Turret, Team = o.Self.Unit.Team, Position = new Position2(-6000, 0),
                Health = 2000, MaxHealth = 2000, Radius = 80, AttackRange = 775,
            });
            o.Enemies.Add(Hero(78, -5500, health: 1000));
            o.Enemies.Add(Hero(79, -5400, health: 1000));
            return o;
        }
        var fresh = new UtilityBrain(0, NoHand);
        Run(fresh, Sieged());
        TestAssert.True(fresh.Task != "objective", $"no Dragon with a turret under siege ({fresh.Task})");
        var before = caller.Events.Count;
        Run(caller, Sieged());
        TestAssert.Equal("objective", caller.Task, "the call holds: the turret is not the caller's to defend");
        TestAssert.False(caller.Said.Contains("On laisse le Dragon, pas le moment"), $"no call-off line ({string.Join(" | ", caller.Said)})");
        TestAssert.False(caller.Events.Skip(before).Any(e => e.Kind == "leave"), "no leave for the team");

        // The bot whose lane turret is threatened (two heroes at it, within 1600 of the bot) stays back alone: no leave, no line.
        Observation OwnTurret()
        {
            var o = Trip();
            o.Time = 305.0;
            o.Structures.Add(new UnitView
            {
                Id = 901, Kind = UnitKind.Turret, Team = o.Self.Unit.Team, Position = new Position2(1800, 0), RoleLane = 1,
                Health = 2000, MaxHealth = 2000, Radius = 80, AttackRange = 775,
            });
            o.Enemies.Add(Hero(78, 2600, health: 1000));
            o.Enemies.Add(Hero(79, 2700, health: 1000));
            return o;
        }
        var defender = new UtilityBrain(0, NoHand);
        defender.Hear(new UtilityBrain.TeamEvent("go", 6, 0, default), 2, 300.0);
        Run(defender, OwnTurret());
        TestAssert.True(defender.Task != "objective", $"the defender stays back ({defender.Task})");
        TestAssert.False(defender.Events.Any(e => e.Kind == "leave"), "the defender sends no leave");
        TestAssert.False(defender.Said.Any(l => l.StartsWith("Skip")), $"the defender says nothing about it ({string.Join(" | ", defender.Said)})");

        // A teammate losing a fight: only a bot within 2000 of it stays out; one farther keeps the call.
        Observation Struggle(double allyZ)
        {
            var o = Trip();
            o.Time = 305.0;
            var mate = Ally(5, 3000, allyZ, health: 200, maxHealth: 600);
            o.Allies.Add(mate);
            var foe = Hero(80, 3000, health: 1000);
            foe.Position = new Position2(3000, allyZ + 300);
            foe.AttackTarget = 5;
            o.Enemies.Add(foe);
            return o;
        }
        var far = new UtilityBrain(0, NoHand);
        far.Hear(new UtilityBrain.TeamEvent("go", 6, 0, default), 2, 300.0);
        Run(far, Struggle(8000));
        TestAssert.Equal("objective", far.Task, "a teammate's fight 8000 away does not stop the held call");
        TestAssert.False(far.Events.Any(e => e.Kind == "leave"), "no leave from the far bot");
        var near = new UtilityBrain(0, NoHand);
        near.Hear(new UtilityBrain.TeamEvent("go", 6, 0, default), 2, 300.0);
        Run(near, Struggle(1500));
        TestAssert.True(near.Task != "objective", $"the bot next to the losing teammate stays out ({near.Task})");
        TestAssert.False(near.Events.Any(e => e.Kind == "leave"), "no leave from the near bot");

        // Danger still calls it off for all: a teammate's leave (pit contested, team outnumbered) drops the held call.
        var follower = new UtilityBrain(0, NoHand);
        follower.Hear(new UtilityBrain.TeamEvent("go", 6, 0, default), 2, 300.0);
        follower.Hear(new UtilityBrain.TeamEvent("leave", 6, 0, default), 3, 304.0);
        var calm = Trip();
        calm.Time = 305.0;
        Run(follower, calm);
        TestAssert.True(follower.Task != "objective", $"a leave for danger drops the held call ({follower.Task})");
        // Down in numbers during the hold: the holder calls it off for the team and says why.
        var holder = new UtilityBrain(0, NoHand);
        holder.Hear(new UtilityBrain.TeamEvent("go", 6, 0, default), 2, 300.0);
        var down = Trip();
        down.Time = 305.0;
        down.Allies.Add(Ally(4, 0, 0, 0, 2000));
        down.Allies[^1].Dead = true;
        Run(holder, down);
        TestAssert.True(holder.Task != "objective", $"outnumbered ends the held call ({holder.Task})");
        TestAssert.True(holder.Events.Any(e => e.Kind == "leave"), "and tells the team");

        // After the hold (20 s), a siege anywhere calls the trip off for the team again, and says so.
        Run(caller, Sieged(321.0));
        TestAssert.True(caller.Task != "objective", $"after the hold the trip is called off ({caller.Task})");
        TestAssert.True(caller.Said.Contains("On laisse le Dragon, pas le moment"), $"says why ({string.Join(" | ", caller.Said)})");

        // English by default, or silent.
        var english = new UtilityBrain(0, NoHand);
        Run(english, Trip());
        TestAssert.True(english.Said.Contains("Going Dragon, come"), $"English call ({string.Join(" | ", english.Said)})");
        var quiet = new UtilityBrain(tuning: new BotTuning { Chat = "off", Human = false });
        Run(quiet, Trip());
        TestAssert.Equal(0, quiet.Said.Count, "no chat when off");
    }

    [Check("brain.utility-covers-around-people")]
    public static void UtilityFillsTheLanesItsPeopleLeave()
    {
        // At the start: a person playing a mid champion takes mid, the bots share the rest.
        TestAssert.Equal("0,2,2,0", string.Join(',', BrainSeats.AssignLanes([1], [1, 2, 2, 0], threeLanes: true)), "start");

        // In game: the person settles mid for 10 s; the mid bot leaves it for the bottom lane (a tie goes bottom).
        Observation Mid(double time)
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Time = time;
            var person = Ally(2, 5000, 0);
            person.Player = true;
            person.RoleLane = 0;
            o.Allies.Add(person);
            var top = Ally(3, 3000, 20000); top.RoleLane = 0; o.Allies.Add(top);
            var bottom = Ally(4, 3000, -20000); bottom.RoleLane = 2; o.Allies.Add(bottom);
            return o;
        }
        var brain = new UtilityBrain(0, NoHand);
        var first = Mid(100.0);
        Run(brain, first);
        TestAssert.Equal(1, first.LaneId, "keeps mid while the person's lane is unsettled (its role lane is top)");
        var later = Mid(111.0);
        Run(brain, later);
        TestAssert.Equal(2, later.LaneId, "goes bottom once the person settled mid");

        // Game 587: Ryze mid, Teemo and Lux bottom, Lee Sin (a person with Smite; his role lane is top) in the jungle. The Vayne bot,
        // role bottom, went mid because Lee Sin's role counted for top. A person marked jungler holds no lane.
        Observation Four()
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Time = 100.0;
            UnitView Person(uint id, double x, double z, int role, bool jungler = false)
            {
                var p = Ally(id, x, z); p.Player = true; p.RoleLane = role; p.Jungler = jungler; return p;
            }
            o.Allies.Add(Person(2, 9000, 9000, 1));
            o.Allies.Add(Person(3, 9000, -9000, 2));
            o.Allies.Add(Person(4, 9000, -9000, 2));
            o.Allies.Add(Person(5, 0, 0, 0, jungler: true));
            return o;
        }
        var vayne = new UtilityBrain(0, NoHand);
        var four = Four();
        four.LaneId = 2;
        Run(vayne, four);
        TestAssert.Equal(0, four.LaneId, "takes the empty top lane, not mid beside Ryze");
    }

    [Check("brain.utility-twisted-treeline")]
    public static void UtilityPlaysTwistedTreeline()
    {
        TestAssert.Equal("0,2,2", string.Join(',', BrainSeats.AssignTwoLanes(0, 3)), "three bots: top, bottom, bottom");
        TestAssert.Equal("2,2", string.Join(',', BrainSeats.AssignTwoLanes(1, 2)), "a person takes top");

        // The Dragon (no Baron on the classic map): the team waits 900 from it on its side until two gather (owner, 18 December 2026: "two players should do"; three before).
        Observation Pit(int allies)
        {
            var o = Lane(hp: 1.0, at: 3000);
            o.Map = 4;
            // Owner (18 December 2026): a laner goes to the Dragon on its own only after the laning phase (before 20 minutes here).
            o.Time = 1170.0;
            o.Self.Unit.MaxHealth = o.Self.Unit.Health = 2000;
            o.Self.Unit.Position = new Position2(5100, -2800);
            o.DragonCamp = 7;
            o.Camps.Add(new CampView { Index = 7, Position = new Position2(5000, -3000) });
            for (var i = 0; i < 3; i++) o.Allies.Add(Ally((uint)(2 + i), i < allies ? 5000 + 100 * i : 0, i < allies ? -2500 : 0, 2000, 2000));
            o.Monsters.Add(new UnitView
            {
                Id = 600, Kind = UnitKind.Monster, Team = Team.Neutral, Lane = 7, Position = new Position2(5000, -3000),
                Health = 2500, MaxHealth = 2500, AttackDamage = 100, Armor = 20, Radius = 100, AttackRange = 150,
            });
            return o;
        }
        var pair = new UtilityBrain(0, NoHand);
        var two = Run(pair, Pit(allies: 1));
        TestAssert.True(two.Any(act => act.Kind == BrainActionKind.Attack && act.Target == 600), $"two gathered start it ({pair.Task})");
        // Game 576: Lee Sin and Sona stood at the pit with nobody coming; nobody coming is no trip.
        var alone = new UtilityBrain(0, NoHand);
        Run(alone, Pit(allies: 0));
        TestAssert.True(alone.Task != "objective", $"alone, nobody coming: no Dragon wait ({alone.Task})");
        var gathered = new UtilityBrain(0, NoHand);
        var hit = Run(gathered, Pit(allies: 3));
        TestAssert.True(hit.Any(act => act.Kind == BrainActionKind.Attack && act.Target == 600), $"four gathered start it ({gathered.Task})");
    }

    [Check("brain.utility-crystal-scar")]
    public static void UtilityCapturesOnTheCrystalScar()
    {
        Observation Scar(double at, bool enemyNear)
        {
            var o = Lane(hp: 1.0, at: at);
            o.Map = 8;
            o.Capture = 700;
            o.CaptureAt = new Position2(4000, 0);
            o.Lane.Clear();
            o.Lane.Add(o.OwnFountain);
            o.Lane.Add(o.CaptureAt);
            if (enemyNear) o.Enemies.Add(Hero(77, at + 500, health: 500));
            return o;
        }
        var walker = new UtilityBrain(0, NoHand);
        var walk = Run(walker, Scar(1000, enemyNear: false));
        TestAssert.Equal("capture", walker.Task, "walks to its point");
        TestAssert.True(walk.Any(act => act.Kind == BrainActionKind.Move && Math.Abs(act.Point.X - (4000 - 380)) < 1.0), "to its stand on the point's edge");
        var taker = new UtilityBrain(0, NoHand);
        var use = Run(taker, Scar(3700, enemyNear: false)).Single(act => act.Kind == BrainActionKind.Use);
        TestAssert.Equal(700u, use.Target, "channels the point");
        var packet = BrainPackets.Encode(Me, use, _ => 0.0)!;
        TestAssert.Equal(9, packet.Length, "UseObject is 9 bytes");
        TestAssert.Equal((byte)0x3F, packet[0], "UseObject opcode");
        var fighter = new UtilityBrain(0, NoHand);
        Run(fighter, Scar(3700, enemyNear: true));
        TestAssert.False(fighter.Task == "capture", $"fights an enemy hero near instead ({fighter.Task})");
    }

    [Check("brain.utility-shopping-trip")]
    public static void UtilityGoesHomeToSpendItsGold()
    {
        Observation Rich(double gold)
        {
            var o = Lane(hp: 0.9, at: 5000);
            o.Time = 400.0;
            o.Self.Gold = gold;
            o.Self.Class = ChampionClass.Mage;
            o.Self.Unit.MoveSpeed = 330;
            o.Shop = new FakeShop();
            return o;
        }
        var rich = new UtilityBrain(0, NoHand);
        Run(rich, Rich(1500));
        TestAssert.True(rich.Task is "recall" or "retreat", $"1500 gold and a purchase: goes home ({rich.Task})");
        var poor = new UtilityBrain(0, NoHand);
        Run(poor, Rich(800));
        TestAssert.False(poor.Task is "recall" or "retreat", $"800 gold: keeps playing ({poor.Task})");
    }

    [Check("brain.utility-aram")]
    public static void UtilityStaysOnTheAramLane()
    {
        // Amber Classic ARAM (Map3 in CLASSIC): hurt and alone, or rich, a bot never goes home: no Recall, no walk to the fountain.
        var hurt = Lane(hp: 0.2, at: 3000);
        hurt.Time = 300.0;
        hurt.Map = 3;
        var brain = new UtilityBrain(0, NoHand);
        var acts = Run(brain, hurt);
        TestAssert.False(acts.Any(act => act is { Kind: BrainActionKind.Cast, Slot: BrainPackets.RecallSlot }), $"no Recall in ARAM ({brain.Task})");
        TestAssert.False(brain.Task is "recall" or "heal", $"no trip home in ARAM ({brain.Task})");
        var rich = Lane(hp: 0.9, at: 5000);
        rich.Time = 400.0;
        rich.Map = 3;
        rich.Self.Gold = 1500;
        rich.Self.Class = ChampionClass.Mage;
        rich.Shop = new FakeShop();
        var spender = new UtilityBrain(0, NoHand);
        Run(spender, rich);
        TestAssert.False(spender.Task is "recall", $"no shopping trip in ARAM ({spender.Task})");
        // The lanes of Map3: the platform's [aram] game gives every bot lane 1 (C), and the protection ladder falls from the front.
        TestAssert.True(Amberline.Core.GameMaps.IsAram(3, "CLASSIC") && !Amberline.Core.GameMaps.IsAram(3, "TUTORIAL") &&
                        Amberline.Core.GameMaps.IsPlayedIn(3, "CLASSIC") && !Amberline.Core.GameMaps.IsAram(1, "CLASSIC"), "ARAM is Map3 in CLASSIC");
    }

    [Check("brain.aram-protection")]
    public static void AramStructuresFallFromTheFront()
    {
        var world = new WorldState();
        Entity Add(EntityKind kind, UnitType type, Team team, double x) =>
            world.Register(new Entity(world.Allocate(type), kind, type, team, new Position2(x, x)) { Name = kind + "" + x, Health = 100, MaxHealth = 100 });
        var nexus = Add(EntityKind.Nexus, UnitType.Structure, Team.Order, 1900);
        var inhibitor = Add(EntityKind.Inhibitor, UnitType.Structure, Team.Order, 2800);
        var inner = Add(EntityKind.Turret, UnitType.Turret, Team.Order, 3200);
        var outer = Add(EntityKind.Turret, UnitType.Turret, Team.Order, 5900);
        Add(EntityKind.Nexus, UnitType.Structure, Team.Chaos, 12500);
        Amberline.Simulation.Combat.ProtectionRules.RecomputeAram(world, null);
        TestAssert.True(!outer.Protected && inner.Protected && inhibitor.Protected && nexus.Protected, "only the front tower is open");
        outer.Alive = false;
        Amberline.Simulation.Combat.ProtectionRules.RecomputeAram(world, null);
        TestAssert.True(!inner.Protected && inhibitor.Protected && nexus.Protected, "then the tower before the inhibitor");
        inner.Alive = false;
        Amberline.Simulation.Combat.ProtectionRules.RecomputeAram(world, null);
        TestAssert.True(!inhibitor.Protected && nexus.Protected, "then the inhibitor");
        inhibitor.Alive = false;
        Amberline.Simulation.Combat.ProtectionRules.RecomputeAram(world, null);
        TestAssert.False(nexus.Protected, "then the nexus");
    }

    private static UnitView Camp(uint id, int camp, double x, double z, double health = 1500) => new()
    {
        Id = id, Kind = UnitKind.Monster, Team = Team.Neutral, Lane = camp, Position = new Position2(x, z), Health = health, MaxHealth = health,
        AttackDamage = 40, Armor = 10, Radius = 80, AttackRange = 150,
    };

    [Check("brain.utility-full-clear")]
    public static void UtilityJunglerFullClearsBlueFirst()
    {
        // Owner (18 December 2026): every Rift jungler opens at its blue, then wolves, wraiths, red, golems, then chooses its own way.
        Observation Jungle(double time)
        {
            var o = Rift(hp: 1.0, at: 1000);
            o.Time = time;
            o.Jungler = true;
            o.Self.Champion = "Jax";
            o.Self.UsesMana = false;
            o.Self.Unit.MoveSpeed = 340;
            // Strong enough for every camp of the route (CampDamage): the route's own order.
            o.Self.Unit.MaxHealth = o.Self.Unit.Health = 1500;
            o.Self.Unit.Armor = 40;
            o.Self.Unit.AttackDamage = 90;
            o.Camps.Add(new CampView { Index = 1, Position = new Position2(-2000, -6000), Own = true });  // blue, farthest
            o.Camps.Add(new CampView { Index = 2, Position = new Position2(2000, -3000), Own = true });   // wolves
            o.Camps.Add(new CampView { Index = 3, Position = new Position2(4000, -2000), Own = true });   // wraiths
            o.Camps.Add(new CampView { Index = 4, Position = new Position2(1200, -1200), Own = true });   // red, nearest
            o.Camps.Add(new CampView { Index = 5, Position = new Position2(6000, -4000), Own = true });   // golems
            return o;
        }
        bool GoesTo(List<BrainAction> acts, double x, double z) =>
            acts.Any(a => a.Kind == BrainActionKind.Move && Math.Abs(a.Point.X - x) < 400 && Math.Abs(a.Point.Z - z) < 400);
        var brain = new UtilityBrain(0, NoHand);
        var open = Run(brain, Jungle(100));
        TestAssert.True(GoesTo(open, -2000, -6000), $"opens at its blue, not the nearer red ({brain.Task})");
        // Owner, 18 December 2026 ("the route by the damage values"): a level-one jungler who cannot clear blue alone (the 1.0.0.132 Ancient
        // Golem: 1250 health, 65 damage) opens at the next camp of the route it can clear: its wolves, with Smite.
        var weak = Jungle(100);
        weak.Self.Unit.MaxHealth = weak.Self.Unit.Health = 600;
        weak.Self.Unit.Armor = 30;
        weak.Self.Unit.AttackDamage = 64;
        weak.Self.Summoners[0].Name = "SummonerSmite";
        weak.Self.Summoners[0].Ready = true;
        var weakBrain = new UtilityBrain(0, Exact);
        var weakOpen = Run(weakBrain, weak);
        TestAssert.True(GoesTo(weakOpen, 2000, -3000), $"opens at its wolves, not a blue it cannot clear ({weakBrain.Task})");
        brain.LearnSite(1, 400);
        var second = Run(brain, Jungle(200));
        TestAssert.True(GoesTo(second, 2000, -3000), $"blue done: the wolves next ({brain.Task})");
        brain.LearnSite(2, 400);
        brain.LearnSite(3, 400);
        var red = Jungle(260);
        red.Self.Unit.Level = 2;
        var fourth = Run(brain, red);
        TestAssert.True(GoesTo(fourth, 1200, -1200), $"then its red, whatever its level ({brain.Task})");
        brain.LearnSite(4, 400);
        TestAssert.True(GoesTo(Run(brain, Jungle(300)), 6000, -4000), "then its golems");
        // No gank before the clear is done.
        var lane = Jungle(200);
        lane.Self.Unit.Level = 4;
        lane.Enemies.Add(Hero(77, 5000, health: 200));
        lane.Allies.Add(Ally(2, 4600, 200));
        var waiting = new UtilityBrain(0, NoHand);
        waiting.LearnSite(1, 400);
        Run(waiting, lane);
        TestAssert.False(waiting.Task == "gank", $"no gank during its full clear ({waiting.Task})");
    }

    [Check("brain.utility-full-clear-gives-up-a-lost-camp")]
    public static void UtilityJunglerFullClearGivesUpACampItLeftAlive()
    {
        // Game 606 (18 December 2026): Shaco went home low from a living blue golem and came back to it, again and again, for ten minutes.
        Observation Jungle(double time, double hp, Position2 at)
        {
            var o = Rift(hp: hp, at: 1000);
            o.Time = time;
            o.Jungler = true;
            o.Self.Champion = "Shaco";
            o.Self.Unit.MoveSpeed = 340;
            o.Self.Unit.Position = at;
            o.Camps.Add(new CampView { Index = 1, Position = new Position2(-2000, -6000), Own = true });  // blue
            o.Camps.Add(new CampView { Index = 2, Position = new Position2(2000, -3000), Own = true });   // wolves
            o.Camps.Add(new CampView { Index = 3, Position = new Position2(4000, -2000), Own = true });   // wraiths
            o.Camps.Add(new CampView { Index = 4, Position = new Position2(1200, -1200), Own = true });   // red
            o.Camps.Add(new CampView { Index = 5, Position = new Position2(6000, -4000), Own = true });   // golems
            return o;
        }
        bool GoesTo(List<BrainAction> acts, double x, double z) =>
            acts.Any(a => a.Kind == BrainActionKind.Move && Math.Abs(a.Point.X - x) < 400 && Math.Abs(a.Point.Z - z) < 400);
        var brain = new UtilityBrain(0, NoHand);
        var blue = new Position2(-2000, -6000);
        UnitView Golem(Observation o, double share)
        {
            var g = Camp(301, 1, blue.X, blue.Z);
            g.Health = share * g.MaxHealth;
            g.AttackTarget = o.Self.Unit.Id;
            return g;
        }
        var fighting = Jungle(139, 0.8, new Position2(-1900, -5900));
        fighting.Monsters.Add(Golem(fighting, 0.95));
        Run(brain, fighting);
        var losing = Jungle(140, 0.28, new Position2(-1900, -5900));
        losing.Monsters.Add(Golem(losing, 0.9));
        Run(brain, losing);
        TestAssert.True(brain.Task is "recall" or "retreat", $"too low to finish its blue: it goes home ({brain.Task})");
        var home = Jungle(170, 1.0, losing.OwnFountain);
        Run(brain, home);
        var back = Jungle(171, 1.0, losing.OwnFountain);
        var next = Run(brain, back);
        TestAssert.False(GoesTo(next, blue.X, blue.Z), $"not back to the blue it lost ({brain.Task})");
        TestAssert.True(GoesTo(next, 2000, -3000), $"on to its wolves ({brain.Task})");
    }

    [Check("brain.utility-shaco-box-setup")]
    public static void UtilityShacoSetsUpBoxesAtHisFirstCamp()
    {
        // Owner (18 December 2026): "at level one Shaco can set boxes up to help him at blue".
        Observation Shaco(double time, Position2 at)
        {
            var o = Rift(hp: 1.0, at: 1000);
            o.Time = time;
            o.Jungler = true;
            o.Self.Champion = "Shaco";
            o.Self.UsesMana = true;
            o.Self.Unit.MaxMana = 300;
            o.Self.Unit.Mana = 300;
            o.Self.Unit.MoveSpeed = 350;
            o.Self.Unit.Position = at;
            var box = o.Self.Spells[1];
            box.Name = "JackInTheBox"; box.Rank = 1; box.Ready = true; box.Targeting = 6; box.Range = 425; box.ManaCost = 50; box.Flags = 0x400;
            o.Self.Unit.Armor = 30;
            o.Self.Unit.AttackDamage = 64;
            o.Self.Summoners[0].Name = "SummonerSmite";
            o.Self.Summoners[0].Ready = true;
            o.Camps.Add(new CampView { Index = 1, Position = new Position2(-2000, -6000), Own = true });
            o.Camps.Add(new CampView { Index = 2, Position = new Position2(2000, -3000), Own = true });
            return o;
        }
        var brain = new UtilityBrain(0, NoHand);
        Run(brain, Shaco(40, new Position2(0, 0)));
        // His first camp is the wolves (a level-one blue is beyond him alone, CampDamage).
        var set = Run(brain, Shaco(80, new Position2(2150, -3200)));
        TestAssert.True(set.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 1 } && Math.Abs(a.Point.X - 2000) < 500 && Math.Abs(a.Point.Z + 3000) < 500),
            $"a box at his first camp before the spawn ({brain.Task})");
        var early = new UtilityBrain(0, NoHand);
        Run(early, Shaco(40, new Position2(0, 0)));
        TestAssert.False(Run(early, Shaco(50, new Position2(2150, -3200))).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 1 }),
            "not so early that it is gone by the fight");
        // Level one: Jack in the Box first.
        var learn = Shaco(5, new Position2(0, 0));
        learn.Self.SkillPoints = 1;
        foreach (var sp in learn.Self.Spells) { sp.Rank = 0; sp.Upgradeable = sp.Slot != 3; sp.Flags |= 0x400; }
        var first = Run(new UtilityBrain(0, NoHand), learn).FirstOrDefault(a => a.Kind == BrainActionKind.Upgrade);
        TestAssert.Equal(1, first.Slot, "W first");
    }

    [Check("brain.utility-jungles")]
    public static void UtilityJunglerClearsItsCampsAndGanks()
    {
        // The rules before the owner's first full clear (18 December 2026), which takes the first ten minutes: see brain.utility-full-clear.
        static UtilityBrain Before() => new(0, BotTuning.Normal with { FullClear = false, Human = false });
        TestAssert.Equal(1, BrainSeats.ChooseJungler(["Ashe", "Udyr", "Annie", "Janna", "Garen"], 0, false), "a usual jungler");
        TestAssert.Equal(-1, BrainSeats.ChooseJungler(["Ashe", "Udyr", "Annie", "Janna"], 1, true), "a person with Smite jungles");
        TestAssert.Equal(-1, BrainSeats.ChooseJungler(["Ashe", "Udyr", "Annie"], 1, false), "only a team of five");
        TestAssert.Equal(2, BrainSeats.ChooseJungler(["KogMaw", "Janna", "Annie", "Ashe", "Sona"], 0, false), "a mage before a marksman or a support");
        TestAssert.Equal(2, BrainSeats.ChooseJungler(["Twitch", "Janna", "Annie", "Ashe", "Sona"], 0, false), "Twitch never jungles");
        TestAssert.Equal(-1, BrainSeats.ChooseJungler(["Twitch"], 4, false), "not even as the only bot");
        TestAssert.Equal(-1, BrainSeats.ChooseJungler(["Ashe", "Janna"], 3, false), "a marksman or a support never jungles");

        Observation Jungle(double time)
        {
            var o = Rift(hp: 1.0, at: 1000);
            o.Time = time;
            o.Jungler = true;
            o.Self.Unit.MoveSpeed = 340;
            o.Camps.Add(new CampView { Index = 2, Position = new Position2(2000, -3000), Own = true });   // wolves
            o.Camps.Add(new CampView { Index = 4, Position = new Position2(3000, -5000), Own = true });   // its red
            o.Camps.Add(new CampView { Index = 8, Position = new Position2(8000, 3000), Own = false });   // the enemy's
            return o;
        }
        var opener = Before();
        var open = Run(opener, Jungle(100));
        TestAssert.True(open.Any(a => a.Kind == BrainActionKind.Move && a.Point.Z is > -4000 and < -2000), $"opens at its inner camp, not its red ({opener.Task})");

        // A strong jungler opens at its buff (red for a champion without mana), and takes it at level one.
        var strong = Jungle(100);
        strong.Self.Champion = "Jax";
        strong.Self.UsesMana = false;
        var buffer = Before();
        TestAssert.True(Run(buffer, strong).Any(a => a.Kind == BrainActionKind.Move && a.Point.Z < -4000), $"Jax opens at his red ({buffer.Task})");
        var spawned = Jungle(120);
        spawned.Self.Champion = "Jax";
        spawned.Self.UsesMana = false;
        spawned.Self.Unit.Position = new Position2(2600, -4600);
        spawned.Monsters.Add(Camp(510, 4, 3000, -5000, health: 1400));
        spawned.Monsters.Add(Camp(500, 2, 2000, -3000));
        TestAssert.True(Run(Before(), spawned).Any(a => a.Kind == BrainActionKind.Attack && a.Target == 510), "attacks the red at level one");
        var none = Jungle(100);
        none.Self.Champion = "Jax";
        var noneBrain = new UtilityBrain(0, BotTuning.Normal with { BuffFirst = "none", FullClear = false, Human = false });
        TestAssert.True(Run(noneBrain, none).Any(a => a.Kind == BrainActionKind.Move && a.Point.Z is > -4000 and < -2000), "BuffFirst none: the wolves");

        // The Twisted Treeline: a team of three has a jungler; it opens at its own small camp, not the Lizard Elder between the jungles.
        TestAssert.Equal(0, BrainSeats.ChooseJungler(["Warwick", "Ashe"], 1, false, twistedTreeline: true), "a TT team of three has a jungler");
        TestAssert.Equal(-1, BrainSeats.ChooseJungler(["Warwick"], 1, false, twistedTreeline: true), "not a TT team of two");
        var tt = Jungle(100);
        tt.Map = 4;
        tt.Camps.Clear();
        tt.Camps.Add(new CampView { Index = 1, Position = new Position2(2000, -3000), Own = true });    // its wraiths
        tt.Camps.Add(new CampView { Index = 8, Position = new Position2(1500, -1500), Own = false });   // the Lizard Elder
        tt.Camps.Add(new CampView { Index = 2, Position = new Position2(8000, -3000), Own = false });   // the enemy's
        var ttBrain = Before();
        TestAssert.True(Run(ttBrain, tt).Any(a => a.Kind == BrainActionKind.Move && a.Point.Z < -2000 && a.Point.X < 3000), $"TT: opens at its wraiths ({ttBrain.Task})");
        var elder = Jungle(400);
        elder.Map = 4;
        elder.Camps.Clear();
        elder.Self.Unit.Level = 4;
        elder.Self.Unit.Position = new Position2(1600, -1600);
        elder.Camps.Add(new CampView { Index = 8, Position = new Position2(1500, -1500), Own = false });
        elder.Monsters.Add(Camp(520, 8, 1500, -1500, health: 1400));
        TestAssert.True(Run(Before(), elder).Any(a => a.Kind == BrainActionKind.Attack && a.Target == 520), "TT: takes the Lizard Elder at level 4");

        // Game 576: a camp it has just cleared is left at once, even before every Twisted Treeline camp has spawned.
        Observation Cleared(double time, bool alive)
        {
            var c = Jungle(time);
            c.Map = 4;
            c.Camps.Clear();
            c.Camps.Add(new CampView { Index = 1, Position = new Position2(2000, -3000), Own = true });
            c.Camps.Add(new CampView { Index = 3, Position = new Position2(2000, 3000), Own = true });
            c.Self.Unit.Position = new Position2(2050, -2950);
            if (alive) c.Monsters.Add(Camp(530, 1, 2000, -3000, health: 100));
            return c;
        }
        var clearer2 = Before();
        Run(clearer2, Cleared(130, alive: true));
        var next = Run(clearer2, Cleared(131, alive: false));
        TestAssert.True(next.Any(a => a.Kind == BrainActionKind.Move && a.Point.Z > 0), $"goes on to its next camp ({clearer2.Task})");

        // A buff it started is finished at 42% health even when its monster stepped back (game 564).
        var started = Jungle(290);
        started.Self.Unit.Level = 2;
        started.Self.Unit.Health = 0.42 * started.Self.Unit.MaxHealth;
        started.Self.Unit.Position = new Position2(3000, -3900);
        started.Monsters.Add(Camp(510, 4, 3000, -5000, health: 1400));
        started.Monsters[0].Health = 900;
        started.Monsters.Add(Camp(500, 2, 2000, -3000));
        var finisher = Before();
        var finish = Run(finisher, started);
        TestAssert.True(finish.Any(a => (a.Kind == BrainActionKind.Attack && a.Target == 510) || (a.Kind == BrainActionKind.Move && a.Point.Z < -4500)),
            $"goes back to its started red ({finisher.Task})");

        var clearer = Before();
        var at = Jungle(300);
        at.Self.Unit.Position = new Position2(2100, -2900);
        at.Monsters.Add(Camp(500, 2, 2000, -3000));
        var hit = Run(clearer, at);
        TestAssert.True(hit.Any(a => a.Kind == BrainActionKind.Attack && a.Target == 500), $"clears the wolves ({clearer.Task})");

        var ganker = Before();
        var lane = Jungle(300);
        lane.Self.Unit.Position = new Position2(3000, -1500);
        var prey = Hero(77, 5000, health: 600);
        lane.Enemies.Add(prey);
        lane.Allies.Add(Ally(2, 4600, 200));
        lane.Self.Unit.Level = 2;
        Run(ganker, lane);
        TestAssert.True(ganker.Task != "gank", $"no gank at level two on a healthy hero ({ganker.Task})");
        // Owner, 18 December 2026: camps first; it ganks in the time its camps take to come back.
        ganker = Before();
        lane.Self.Unit.Level = 3;
        Run(ganker, lane);
        TestAssert.True(ganker.Task != "gank", $"no gank while a camp of its own is up ({ganker.Task})");
        ganker = Before();
        ganker.LearnSite(2, 305);
        ganker.LearnSite(4, 305);
        Run(ganker, lane);
        TestAssert.True(ganker.Task != "gank", $"no gank when its camps are back before it gets there ({ganker.Task})");
        ganker = Before();
        ganker.LearnSite(2, 360);
        ganker.LearnSite(4, 360);
        Run(ganker, lane);
        TestAssert.Equal("gank", ganker.Task, "ganks an isolated opponent beside its laner while its camps respawn");

        // Its lane minions near a laner are left to that laner.
        var share = Jungle(300);
        share.Camps.Clear();
        share.Self.Unit.Position = new Position2(3000, 0);
        share.Minions.Add(Minion(300, Team.Chaos, 3100, health: 10));
        share.Allies.Add(Ally(2, 3500, 0));
        var sharer = Before();
        TestAssert.False(Run(sharer, share).Any(a => a.Kind == BrainActionKind.Attack && a.Target == 300), $"leaves the laner's last hit ({sharer.Task})");
    }

    [Check("brain.utility-checks-brush")]
    public static void UtilitySearchesTheBrushAHeroVanishedInto()
    {
        var brush = new List<IReadOnlyList<Position2>> { new List<Position2> { new(4000, 600), new(4050, 600) } };
        var brain = new UtilityBrain(0, NoHand);
        var seen = Rift(hp: 0.9, at: 3500);
        seen.Time = 300.0;
        seen.Self.Unit.Level = 3;
        seen.Brush = brush;
        seen.Enemies.Add(Hero(77, 3950, health: 300));
        seen.Enemies[0].Position = new Position2(3950, 550);
        seen.Allies.Add(Ally(2, 3400, 100));
        Run(brain, seen);
        var gone = Rift(hp: 0.9, at: 3500);
        gone.Time = 300.1;
        gone.Self.Unit.Level = 3;
        gone.Brush = brush;
        gone.Allies.Add(Ally(2, 3400, 100));
        var acts = Run(brain, gone);
        TestAssert.Equal("brush", brain.Task, "searches the brush");
        TestAssert.True(acts.Any(a => a.Kind == BrainActionKind.Move && Math.Abs(a.Point.Z - 600) < 200), "walks to the brush");
    }

    [Check("brain.utility-crystal-scar-relic-and-stand")]
    public static void UtilityTakesARelicAndCapturesFromItsSide()
    {
        var o = Lane(hp: 0.4, at: 3000);
        o.Map = 8;
        o.Capture = 700;
        o.CaptureAt = new Position2(5000, 0);
        o.Lane.Clear(); o.Lane.Add(o.OwnFountain); o.Lane.Add(o.CaptureAt);
        o.Relics.Add(new UnitView { Id = 650, Kind = UnitKind.Minion, Team = Team.Neutral, Position = new Position2(3400, 600), Health = 1, MaxHealth = 1 });
        var hurt = new UtilityBrain(0, NoHand);
        var take = Run(hurt, o);
        TestAssert.Equal("relic", hurt.Task, "a hurt bot takes the health relic");
        TestAssert.True(take.Any(a => a.Kind == BrainActionKind.Move && Math.Abs(a.Point.X - 3400) < 1.0), "walks onto it");

        var healthy = Lane(hp: 1.0, at: 3000);
        healthy.Map = 8; healthy.Capture = 700; healthy.CaptureAt = new Position2(5000, 0);
        healthy.Lane.Clear(); healthy.Lane.Add(healthy.OwnFountain); healthy.Lane.Add(healthy.CaptureAt);
        var walker = new UtilityBrain(0, NoHand);
        var move = Run(walker, healthy).Single(a => a.Kind == BrainActionKind.Move);
        TestAssert.True(Math.Abs(move.Point.X - (5000 - 380)) < 1.0, $"walks to its stand on the point's edge ({move.Point.X:0})");
    }

    [Check("brain.utility-no-flip-flop")]
    public static void UtilityStopsAlternatingBetweenTwoGoals()
    {
        // Game 569: Anivia sent her moves to two places in turn for eleven seconds without getting anywhere.
        var brain = new UtilityBrain(0, NoHand);
        var move = typeof(UtilityBrain).GetMethod("Move", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        var o = Lane(hp: 0.6, at: 4000);
        var home = new Position2(3000, 0);
        var away = new Position2(4000, 900);
        var sent = new List<Position2>();
        for (var i = 0; i < 8; i++)
        {
            o.Time = 100.0 + i;
            var acts = new List<BrainAction>();
            move.Invoke(brain, [o, i % 2 == 0 ? home : away, acts, true]);
            sent.AddRange(acts.Where(a => a.Kind == BrainActionKind.Move).Select(a => a.Point));
        }
        TestAssert.True(sent.Skip(3).Take(4).All(p => Math.Abs(p.X - home.X) < 1.0 && Math.Abs(p.Z - home.Z) < 1.0),
            $"keeps the goal nearer its fountain for three seconds ({string.Join(" ", sent.Select(p => $"{p.X:0},{p.Z:0}"))})");
    }

    [Check("brain.utility-surrounded-retreat")]
    public static void UtilityHealthyIdleBotBacksOffWhenSurrounded()
    {
        // Sundial f252daa6 (server.bot.utility.options): an idle Rift hold is overrun before the first hit, even at full health.
        const System.Reflection.BindingFlags Private = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        double Retreat(double still, bool rift = true)
        {
            var o = rift ? Rift(hp: 1.0, at: 3000) : Lane(hp: 1.0, at: 3000);
            o.Self.Unit.Level = 3;
            o.Enemies.Add(Hero(88, 3500, 600));
            o.Enemies.Add(Hero(89, 3600, 600));
            var brain = new UtilityBrain(0, NoHand);
            typeof(UtilityBrain).GetField("_progressTime", Private)!.SetValue(brain, o.Time - still);
            typeof(UtilityBrain).GetMethod("Score", Private)!.Invoke(brain, [o]);
            return ((double[])typeof(UtilityBrain).GetField("_scores", Private)!.GetValue(brain)!)[4];
        }
        TestAssert.True(Retreat(2.0) >= 0.75, $"idle and two to one: it backs off at full health ({Retreat(2.0):0.00})");
        TestAssert.True(Retreat(0.5) < 0.75, $"not while it is still moving ({Retreat(0.5):0.00})");
        TestAssert.True(Retreat(2.0, rift: false) < 0.75, $"Summoner's Rift only ({Retreat(2.0, rift: false):0.00})");
    }

    [Check("brain.utility-turret-edge-leave")]
    public static void UtilityRetreatClearsAHeldTurretEdge()
    {
        // Sundial 93af415c and f252daa6: the held turret's edge is waited at; a stuck retreat aims 600 beyond it.
        const System.Reflection.BindingFlags Private = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        Position2 Goal(bool retreat, double still)
        {
            var o = Rift(hp: 0.5, at: 7100);
            o.Structures.Add(Turret(700, Team.Chaos, 6000));
            o.Structures[0].AttackRange = 775;
            var brain = new UtilityBrain(0, NoHand);
            typeof(UtilityBrain).GetField("_turretHeld", Private)!.SetValue(brain, 700u);
            typeof(UtilityBrain).GetField("_progressTime", Private)!.SetValue(brain, o.Time - still);
            if (retreat) { var option = typeof(UtilityBrain).GetField("_option", Private)!; option.SetValue(brain, Enum.ToObject(option.FieldType, 4)); }
            return (Position2)typeof(UtilityBrain).GetMethod("AvoidTurrets", Private)!.Invoke(brain, [o, new Position2(3000, 0)])!;
        }
        var edge = 775 + 88 + 65 + 120 + 100;
        TestAssert.Near(6000 + edge, Goal(retreat: false, still: 2.0).X, 1.0, "waits at the held turret's edge");
        TestAssert.Near(6000 + edge, Goal(retreat: true, still: 0.5).X, 1.0, "a retreat still moving keeps the edge");
        TestAssert.Near(6000 + edge + 600, Goal(retreat: true, still: 2.0).X, 1.0, "a stuck retreat aims 600 beyond it");
    }

    [Check("brain.utility-jungler-free-time")]
    public static void JunglerGanksOrInvadesWhileItsCampsRespawn()
    {
        // Game 602 (18 December 2026): Skarner cleared every camp, then wandered between empty ones.
        static UtilityBrain Brain() => new(0, BotTuning.Normal with { FullClear = false, Human = false });
        Observation Wood(double time, bool alive)
        {
            var o = Rift(hp: 1.0, at: 1000);
            o.Time = time;
            o.Jungler = true;
            o.Self.Unit.MoveSpeed = 340;
            o.Self.Unit.Level = 6;
            o.Camps.Add(new CampView { Index = 2, Position = new Position2(2000, -3000), Own = true, RespawnDelay = 60 });
            o.Self.Unit.Position = new Position2(2050, -2950);
            if (alive) o.Monsters.Add(Camp(530, 2, 2000, -3000, health: 100));
            return o;
        }
        // A camp it saw die is down for the map's respawn delay (60 s here), not 45 s: 40 s after, it still has time for a gank.
        var timer = Brain();
        Run(timer, Wood(300, alive: true));
        Run(timer, Wood(301, alive: false));
        var later = Wood(341, alive: false);
        later.Self.Unit.Position = new Position2(3000, -1500);
        later.Enemies.Add(Hero(77, 5000, health: 600));
        later.Allies.Add(Ally(2, 4600, 200));
        Run(timer, later);
        TestAssert.Equal("gank", timer.Task, "ganks in the time its camp takes to come back");

        // With its camps down, it takes an enemy camp when their jungler (Smite) is seen far away; not when their jungler is unseen.
        Observation Raid(bool junglerSeen)
        {
            var o = Rift(hp: 1.0, at: 1000);
            o.Time = 600;
            o.Jungler = true;
            o.Self.Unit.MoveSpeed = 340;
            o.Self.Unit.Level = 6;
            o.Camps.Add(new CampView { Index = 2, Position = new Position2(2000, -3000), Own = true, RespawnDelay = 60 });
            o.Camps.Add(new CampView { Index = 8, Position = new Position2(5000, 3000), Own = false, RespawnDelay = 60 });
            var jungler = Hero(70, 12000, health: 600);
            jungler.Smite = true; jungler.Visible = junglerSeen;
            o.Enemies.Add(jungler);
            return o;
        }
        BrainAction? Went(bool junglerSeen)
        {
            var b = Brain();
            b.LearnSite(2, 700);
            return Run(b, Raid(junglerSeen)).Where(a => a.Kind == BrainActionKind.Move && a.Point.Z > 2000).Select(a => (BrainAction?)a).FirstOrDefault();
        }
        TestAssert.True(Went(true) is not null, "invades the enemy camp with their jungler far away");
        TestAssert.True(Went(false) is null, "no invade with their jungler unseen");
        // Owner (18 December 2026: "I don't remember a bot ever trying to invade"): their jungler seen far 20 s ago is still away.
        var recent = Brain();
        recent.LearnSite(2, 700);
        var earlier = Raid(true);
        earlier.Time = 580;
        earlier.Camps[0].RespawnDelay = 60;
        earlier.Self.Unit.Level = 3;   // too young to invade then: it only sees their jungler
        Run(recent, earlier);
        var now = Raid(false);
        now.Enemies.Clear();
        var raid = Run(recent, now);
        TestAssert.True(recent.Said.Contains("Going into their jungle") && raid.Any(a => a.Kind == BrainActionKind.Move && Math.Abs(a.Point.X - 5000) < 600 && Math.Abs(a.Point.Z - 3000) < 600),
            $"their jungler seen far 20 s ago: invades ({recent.Task}: {string.Join(" | ", recent.Said)})");
    }

    [Check("brain.utility-scar-point-dive")]
    public static void ScarBotsDiveAPointThreeAgainstOne()
    {
        // Owner, 18 December 2026 (Crystal Scar at 10:10): three bots against one player under his point did not dive.
        Observation Fight(int allies)
        {
            var o = Lane(hp: 0.9, at: 4300);
            o.Map = 8;
            var point = new UnitView { Id = 900, Kind = UnitKind.Turret, Team = Team.Chaos, Position = new Position2(4900, 0), Guardian = true,
                AttackRange = 435, Radius = 100, AttackDamage = 120, Health = 1000, MaxHealth = 1000, Targetable = false };
            o.Structures.Add(point); o.Points.Add(point);
            var player = Hero(77, 4850, health: 600);
            player.Visible = true; player.Targetable = true; player.Human = true;
            o.Enemies.Add(player);
            for (var i = 0; i < allies; i++) o.Allies.Add(Ally((uint)(2 + i), 4250, 150 * (i + 1)));
            return o;
        }
        bool Engages(int allies)
        {
            var brain = new UtilityBrain(0, NoHand);
            var acts = Run(brain, Fight(allies));
            return brain.Task == "allin" || acts.Any(a => a.Kind == BrainActionKind.Attack && a.Target == 77);
        }
        TestAssert.True(Engages(2), "three against one under the point: the bots dive");
        TestAssert.True(!Engages(0), "alone: no dive under the point");
    }

    [Check("brain.utility-karthus-zombie")]
    public static void KarthusCastsInHisZombieLife()
    {
        // Owner, 18 December 2026: "Karthus should use his spells when dead" (Death Defied): one health point, no move, spells free.
        var o = Lane(hp: 1.0 / 600.0, at: 4500);
        o.Self.Champion = "Karthus";
        o.Self.Zombie = true;
        var q = o.Self.Spells[0];
        q.Rank = 3; q.Ready = true; q.Name = "LayWaste"; q.Targeting = 2; q.Flags = 0x1C400; q.Range = 875; q.Radius = 175;
        q.Facts = SpellKnowledge.Of("LayWaste");
        var foe = Hero(77, 5100, health: 400);
        foe.Visible = true; foe.Targetable = true;
        o.Enemies.Add(foe);
        var brain = new UtilityBrain(0, NoHand);
        var acts = Run(brain, o);
        TestAssert.Equal("zombie", brain.Task, "the zombie life has its own task");
        TestAssert.True(acts.Any(a => a.Kind == BrainActionKind.Cast && a.Slot == 0), $"Lay Waste at the champion ({string.Join(";", acts)})");
        TestAssert.True(acts.All(a => a.Kind != BrainActionKind.Move), "no move order");
    }

    // --- Sundial's four rules ported on 18 December 2026 (owner: "bring the 4 points") ---

    private const System.Reflection.BindingFlags Inside = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
    private static object? Call(UtilityBrain brain, string method, params object?[] args) => typeof(UtilityBrain).GetMethod(method, Inside)!.Invoke(brain, args);
    private static void SetField(UtilityBrain brain, string field, object? value) => typeof(UtilityBrain).GetField(field, Inside)!.SetValue(brain, value);
    private static T GetField<T>(UtilityBrain brain, string field) => (T)typeof(UtilityBrain).GetField(field, Inside)!.GetValue(brain)!;

    [Check("brain.utility-twisted-fate-cards")]
    public static void UtilityTwistedFateLocksTheCardItWants()
    {
        // Sundial (roster-hints, Use::card): Gold Card in a fight, Blue Card under 40% mana, Red Card otherwise, or whichever shows 2 s after the draw.
        List<BrainAction> Shown(string card, double sinceDraw, double mana = 1.0, bool foe = false)
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Self.Unit.MaxMana = 400;
            o.Self.Unit.Mana = 400 * mana;
            var w = o.Self.Spells[1];
            w.Name = card; w.Rank = 1; w.Ready = true; w.Targeting = 0;
            if (foe) o.Enemies.Add(Hero(88, 3700, 600));
            var brain = new UtilityBrain(0, NoHand);
            GetField<double[]>(brain, "_slotTried")[1] = o.Time - sinceDraw;
            var acts = new List<BrainAction>();
            Call(brain, "CastSpells", o, acts, null);
            return acts;
        }
        bool Locks(List<BrainAction> acts) => acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 1, Target: Me });
        TestAssert.True(Locks(Shown("RedCardLock", 0.5)), "no fight, mana: Red Card at once");
        TestAssert.True(!Locks(Shown("BlueCardLock", 0.5)), "not Blue Card then");
        TestAssert.True(Locks(Shown("BlueCardLock", 2.5)), "whichever shows two seconds after the draw");
        TestAssert.True(Locks(Shown("BlueCardLock", 0.5, mana: 0.3)), "Blue Card under 40% mana");
        TestAssert.True(Locks(Shown("GoldCardLock", 0.5, foe: true)), "Gold Card with a hero within 900");
        TestAssert.True(!Locks(Shown("RedCardLock", 0.5, foe: true)), "not Red Card in a fight");
    }

    [Check("brain.utility-flash-frost-detonates")]
    public static void UtilityFlashFrostDetonatesOnAHero()
    {
        // Sundial (roster-hints, Use::detonate): the second press once an enemy hero stands within CastRadius of where the missile has got to.
        Observation Flying(Position2 foe)
        {
            var o = Rift(hp: 1.0, at: 1000);
            var q = o.Self.Spells[0];
            q.Name = "FlashFrost"; q.Rank = 1; q.Ready = false; q.Targeting = 7; q.Range = 1100; q.Radius = 210; q.MissileSpeed = 850; q.CastTime = 0.25;
            o.Self.Buffs.Add("FlashFrost");
            var e = Hero(88, foe.X, 600);
            e.Position = foe;
            o.Enemies.Add(e);
            return o;
        }
        List<BrainAction> Press(Position2 foe)
        {
            var o = Flying(foe);
            var brain = new UtilityBrain(0, NoHand);
            // Cast a second ago toward (1500, 0): the missile flies to its full 1100 (2100, 0) and stands 637 out, at (1637, 0).
            Call(brain, "Remember", new Observation { Time = o.Time - 1.0, Self = { Unit = { Position = new Position2(1000, 0) }, Spells = o.Self.Spells } },
                new List<BrainAction> { BrainAction.Cast(0, new Position2(1500, 0)) });
            var acts = new List<BrainAction>();
            Call(brain, "CastSpells", o, acts, null);
            return acts;
        }
        TestAssert.True(Press(new Position2(1700, 150)).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0, Target: Me }), "detonates on a hero by the missile");
        TestAssert.True(!Press(new Position2(2100, 700)).Any(a => a.Kind == BrainActionKind.Cast && a.Slot == 0), "not with the hero away from it");
    }

    [Check("brain.utility-support-tether")]
    public static void UtilitySupportStaysWithItsCarry()
    {
        // Sundial (sr-roles, RiftPolicy::follow): beyond 550 the support walks back to its carry's fountain side; within, its moves stop 450 from it.
        Observation Pair(double carryAt, double time = 1500, bool person = false)
        {
            var o = Rift(hp: 1.0, at: 3000);
            o.Time = time;
            o.Self.Class = ChampionClass.Support;
            var carry = Ally(2, carryAt, 0);
            carry.Class = ChampionClass.Marksman;
            o.Allies.Add(carry);
            if (person) o.Allies.Add(new UnitView { Id = 3, Kind = UnitKind.Hero, Team = Team.Order, Position = new Position2(0, 5000), Player = true });
            return o;
        }
        var walker = new UtilityBrain(0, NoHand);
        var back = Call(walker, "Follow", Pair(6000)) as Position2?;
        TestAssert.True(back is Position2 p && Math.Abs(p.X - 5750) < 1 && Math.Abs(p.Z) < 1, $"walks to 250 on the fountain side of its far carry ({back})");
        var near = new UtilityBrain(0, NoHand);
        var o = Pair(3300);
        TestAssert.True(Call(near, "Follow", o) is null && GetField<Position2?>(near, "_tether") is Position2 { X: 3300 }, "within 550 the carry is its tether");
        var acts = new List<BrainAction>();
        Call(near, "Move", o, new Position2(6000, 0), acts, true);
        TestAssert.True(acts.Any(a => a.Kind == BrainActionKind.Move && a.Point.X <= 3300 + 450 + 1), $"its moves stop 450 from the carry ({string.Join(" ", acts.Select(a => a.Point.X.ToString("0")))})");
        TestAssert.True(Call(new UtilityBrain(0, NoHand), "Follow", Pair(6000, person: true)) is null, "not with a person in its team");
        var mage = Pair(6000);
        mage.Self.Class = ChampionClass.Mage;
        TestAssert.True(Call(new UtilityBrain(0, NoHand), "Follow", mage) is null, "only a support");
        var laning = new UtilityBrain(0, NoHand);
        TestAssert.True(Call(laning, "Follow", Pair(6000, time: 300)) is null, "in the laning phase the wave leads a support away from its carry");
    }

    [Check("brain.utility-human-hand")]
    public static void UtilityHumanHandSeesLateAndClicksShort()
    {
        // Sundial's human brain: the enemy heroes as they were a reaction time ago, and clicks short of a far goal on the line to it.
        var brain = new UtilityBrain(7, BotTuning.Normal);
        TestAssert.True(BotTuning.Normal.Human, "on by default");
        Call(brain, "Persona");
        SetField(brain, "_reaction", 0.2);
        var history = GetField<List<(double Time, List<UnitView> Enemies)>>(brain, "_history");
        var then = Hero(88, 5000, 600);
        history.Add((100.0, []));
        history.Add((100.1, [then]));
        var moved = Hero(88, 5300, 300);
        var o = Rift(hp: 1.0, at: 3000);
        o.Enemies.Add(moved);
        o.Time = 100.25;
        var early = (List<UnitView>)Call(brain, "Perceived", o)!;
        TestAssert.True(early.Count == 0, "a hero seen 0.15 s ago is not noticed yet (reaction 0.2 s)");
        o.Time = 100.35;
        var late = (List<UnitView>)Call(brain, "Perceived", o)!;
        TestAssert.True(late.Count == 1 && Math.Abs(late[0].Position.X - 5000) < 1 && Math.Abs(late[0].Health - 600) < 1,
            "0.25 s later: where it stood and its health then, not now");

        var hand = new UtilityBrain(11, BotTuning.Normal);
        Call(hand, "Persona");
        var far = Rift(hp: 1.0, at: 0);
        var points = new List<Position2>();
        for (var i = 0; i < 40; i++)
        {
            SetField(hand, "_intent", (BrainAction?)BrainAction.Move(new Position2(10000, 0)));
            SetField(hand, "_clicked", false);
            SetField(hand, "_direct", false);
            far.Time = 200 + i;
            var acts = new List<BrainAction>();
            Call(hand, "Click", far, acts);
            points.AddRange(acts.Where(a => a.Kind == BrainActionKind.Move).Select(a => a.Point));
        }
        TestAssert.Equal(40, points.Count, "an idle hand clicks a new goal");
        TestAssert.True(points.All(p => Math.Abs(p.Z) <= 46 && p.X <= 10046), "every click lies on the way to the goal, within its scatter");
        TestAssert.True(points.Count(p => p.X < 9000) >= 20, $"most clicks fall short of a goal 10000 away ({string.Join(" ", points.Select(p => p.X.ToString("0")))})");
        TestAssert.True(!(bool)typeof(UtilityBrain).GetMethod("TurnsBack", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .Invoke(null, [new Position2(0, 0), new Position2(1000, 0), new Position2(1000, 300)])! &&
            (bool)typeof(UtilityBrain).GetMethod("TurnsBack", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!
            .Invoke(null, [new Position2(0, 0), new Position2(1000, 0), new Position2(-800, 100)])!, "a turn back is a goal more than 120 degrees away");
    }

    [Check("brain.utility-jungler-kit")]
    public static void UtilityJunglerStartsWithClothAndSmitesItsBuff()
    {
        var o = Rift(hp: 1.0, at: 0);
        o.Time = 5.0;
        o.Jungler = true;
        o.Self.Gold = 475;
        o.Self.CanShop = true;
        o.Shop = new FakeShop();
        ((FakeShop)o.Shop).Items[1029] = (300, []);
        var shopper = new UtilityBrain(0, NoHand);
        TestAssert.True(Run(shopper, o).Any(a => a is { Kind: BrainActionKind.Buy, Item: 1029 }), "opens with Cloth Armor");
        // Owner (18 December 2026: "AP junglers have alternatives"): a mage, a tank or an AP fighter opens Regrowth Pendant (Philosopher's
        // Stone, then Heart of Gold), never Cloth Armor toward Wriggle's Lantern.
        var vlad = Rift(hp: 1.0, at: 0);
        vlad.Time = 5.0;
        vlad.Jungler = true;
        vlad.Self.Gold = 475;
        vlad.Self.CanShop = true;
        vlad.Self.Champion = "Vladimir";
        vlad.Self.Class = ChampionClass.Mage;
        vlad.Shop = new FakeShop();
        ((FakeShop)vlad.Shop).Items[1029] = (300, []);
        ((FakeShop)vlad.Shop).Items[1007] = (435, []);
        var vladBuys = Run(new UtilityBrain(0, Exact), vlad);
        TestAssert.True(vladBuys.Any(a => a is { Kind: BrainActionKind.Buy, Item: 1007 }) && !vladBuys.Any(a => a is { Kind: BrainActionKind.Buy, Item: 1029 }),
            "Vladimir opens Regrowth Pendant, not Cloth Armor");
        // Owner (18 December 2026: "one of the three, not the three"): one gold item by class, a tank Heart of Gold from Cloth Armor.
        var amumu = Rift(hp: 1.0, at: 0);
        amumu.Time = 5.0;
        amumu.Jungler = true;
        amumu.Self.Gold = 475;
        amumu.Self.CanShop = true;
        amumu.Self.Champion = "Amumu";
        amumu.Self.Class = ChampionClass.Tank;
        amumu.Shop = new FakeShop();
        ((FakeShop)amumu.Shop).Items[1029] = (300, []);
        ((FakeShop)amumu.Shop).Items[1007] = (435, []);
        TestAssert.True(Run(new UtilityBrain(0, Exact), amumu).Any(a => a is { Kind: BrainActionKind.Buy, Item: 1029 }), "Amumu opens Cloth Armor");
        var junglerBuild = typeof(UtilityBrain).GetMethod("JunglerBuild", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        IReadOnlyList<int> Build(Observation who)
        {
            var shop = new FakeShop();
            shop.Items[3096] = (700, []); shop.Items[3132] = (825, []); shop.Items[3154] = (1600, []);
            return (IReadOnlyList<int>)junglerBuild.Invoke(null, [who, new List<int> { 3020, 3132, 3096, 3089 }, shop])!;
        }
        var tankBuild = Build(amumu);
        var mageBuild = Build(vlad);
        TestAssert.True(tankBuild[0] == 3132 && !tankBuild.Contains(3096) && !tankBuild.Contains(3154), $"tank: Heart of Gold only ({string.Join(",", tankBuild)})");
        TestAssert.True(mageBuild[0] == 3096 && !mageBuild.Contains(3132) && !mageBuild.Contains(3154), $"mage: Philosopher's Stone only ({string.Join(",", mageBuild)})");
        // Owner (18 December 2026: "equip themselves efficiently"): no Regrowth Pendant again after the Philosopher's Stone (Vladimir's
        // list opens with it), and six finished items besides a Doran's item.
        var pendantShop = new FakeShop();
        pendantShop.Items[3096] = (700, [1004, 1007]); pendantShop.Items[1004] = (180, []); pendantShop.Items[1007] = (435, []);
        pendantShop.Items[3020] = (650, [1001]); pendantShop.Items[1001] = (350, []); pendantShop.Items[1056] = (475, []);
        var vladBuild = (IReadOnlyList<int>)junglerBuild.Invoke(null, [vlad, new List<int> { 1007, 3020, 3136, 3116, 3157, 3089 }, pendantShop])!;
        TestAssert.False(vladBuild.Contains(1007), $"no Regrowth Pendant after the Philosopher's Stone ({string.Join(",", vladBuild)})");
        var six = BrainBuilds.Cap([1056, 3020, 3027, 3165, 3116, 3089, 3157, 3135], pendantShop);
        TestAssert.Equal(7, six.Count, $"a Doran's item and six finished items ({string.Join(",", six)})");

        var smiter = new UtilityBrain(0, NoHand);
        var buff = Rift(hp: 0.8, at: 3000);
        buff.Time = 200.0;
        buff.Jungler = true;
        buff.Self.Unit.Level = 2;
        buff.Self.Unit.Position = new Position2(3050, -4950);
        buff.Self.Summoners[1].Name = "SummonerSmite";
        buff.Self.Summoners[1].Slot = 1;
        buff.Self.Summoners[1].Ready = true;
        buff.Self.Summoners[1].Range = 625;
        buff.Camps.Add(new CampView { Index = 4, Position = new Position2(3000, -5000), Own = true });
        buff.Monsters.Add(Camp(500, 4, 3000, -5000, health: 1400));
        buff.Monsters[0].Health = 400;
        var acts = Run(smiter, buff);
        TestAssert.True(acts.Any(a => a is { Kind: BrainActionKind.Summoner, Slot: 1, Target: 500 }), $"Smites the buff it can finish ({smiter.Task})");
    }

    [Check("brain.utility-spell-knowledge")]
    public static void BotsKnowTheir132Spells()
    {
        // The table read from the 1.0.0.132 scripts.
        var pulse = SpellKnowledge.Of("ForcePulse");
        TestAssert.True(pulse.Slow >= 0.45 && pulse.Damage > 200.0, $"Force Pulse slows and hits ({pulse})");
        var rift = SpellKnowledge.Of("RiftWalk");
        TestAssert.True(rift.CostGrows && (rift.Move & SpellMove.Blink) != 0, $"Rift Walk blinks and its cost grows ({rift})");
        var infuse = SpellKnowledge.Of("Infuse");
        TestAssert.True(infuse.AllyMana > 0.0 && infuse.Silence > 0.0, $"Infuse gives an ally mana or silences an enemy ({infuse})");
        TestAssert.True(SpellKnowledge.Of("KarmaSpiritBondC").Slow > SpellKnowledge.Of("KarmaSpiritBond").Slow, "Mantra doubles Spirit Bond's slow");
        TestAssert.True(SpellKnowledge.Of("KarmaHeavenlyWaveC").AllyHeal > 0.0 && SpellKnowledge.Of("KarmaHeavenlyWave").AllyHeal == 0.0,
            "Mantra's Heavenly Wave heals allies");
        TestAssert.True(SpellEffects.Of("LuxLightBinding").Hold >= 1.5 && SpellEffects.Of("AhriSeduce").Hold >= 1.5, "Light Binding and Charm hold");
        // Kennen's stuns need three Marks of the Storm: not an opener.
        TestAssert.True(SpellKnowledge.Of("KennenBringTheLight").Hold == 0.0 && SpellKnowledge.Of("KennenBringTheLight").MarkedHold > 0.0,
            "Kennen's stun needs marks");

        // A channelling enemy champion is stopped by the stun in reach, rather than the nearer hero it would hit otherwise.
        var channel = Lane(hp: 0.9, at: 4500);
        SetSpell(channel, 2, "TestStun", 1, 0x10400, 650, new SpellEffect(1.5, 0, 0, 0, 0, 0, 0));
        var near = Hero(76, 4750, health: 300);
        near.Visible = true; near.Targetable = true;
        var lotus = Hero(78, 5050, health: 600);
        lotus.Visible = true; lotus.Targetable = true; lotus.Channeling = true;
        channel.Enemies.Add(near);
        channel.Enemies.Add(lotus);
        var stop = Run(new UtilityBrain(0, NoHand), channel).FirstOrDefault(a => a.Kind == BrainActionKind.Cast);
        TestAssert.True(stop is { Slot: 2, Target: 78 }, $"stops the channel ({stop})");

        // Sivir's Spell Shield: up against a spell cast at her that lands within 0.4 s, not otherwise.
        bool Shielded(bool incoming)
        {
            var o = Lane(hp: 0.8, at: 4500);
            SetSpell(o, 2, "SpellShield", 0, 0x50804, 0, default);
            var foe = Hero(77, 4900, health: 600);
            foe.Visible = true; foe.Targetable = true; foe.AttackTarget = Me;
            o.Enemies.Add(foe);
            if (incoming) o.Incoming.Add(new IncomingSpell(77, 0.2));
            return Run(new UtilityBrain(0, NoHand), o).Any(a => a.Kind == BrainActionKind.Cast && a.Slot == 2);
        }
        TestAssert.True(Shielded(true), "Spell Shield against an incoming spell");
        TestAssert.True(!Shielded(false), "no Spell Shield without one");

        // Infuse: an ally champion under 20% of its mana in reach gets mana; one at half its mana does not.
        BrainAction? Infused(double allyMana)
        {
            var o = Lane(hp: 0.95, at: 4500);
            o.Self.Champion = "Soraka";
            o.Self.UsesMana = true;
            o.Self.Unit.Mana = 400; o.Self.Unit.MaxMana = 500;
            var e = SetSpell(o, 2, "Infuse", 1, 0x1CC00, 725, default);
            e.Facts = SpellKnowledge.Of("Infuse");
            var ally = Ally(2, 4700, 100, 500, 600);
            ally.Champion = "Annie"; ally.Kind = UnitKind.Hero; ally.Targetable = true; ally.Mana = allyMana; ally.MaxMana = 500;
            o.Allies.Add(ally);
            return Run(new UtilityBrain(0, NoHand), o).Where(a => a.Kind == BrainActionKind.Cast && a.Slot == 2).Select(a => (BrainAction?)a).FirstOrDefault();
        }
        TestAssert.True(Infused(60) is { Target: 2 }, $"Infuse on the ally short of mana ({Infused(60)})");
        TestAssert.True(Infused(250) is null, $"no Infuse on an ally with mana ({Infused(250)})");

        // Starcall clears three minions around Soraka with half her mana.
        BrainAction? Starcall(int minions)
        {
            var o = Lane(hp: 0.95, at: 4500);
            o.Self.Champion = "Soraka";
            o.Self.UsesMana = true;
            o.Self.Unit.Mana = 400; o.Self.Unit.MaxMana = 500;
            var q = SetSpell(o, 0, "Starcall", 4, 0x1C400 | 0x8000, 660, default);
            q.Radius = 660; q.Facts = SpellKnowledge.Of("Starcall");
            for (var i = 0; i < minions; i++) o.Minions.Add(Minion((uint)(300 + i), Team.Chaos, 4800 + 40 * i));
            return Run(new UtilityBrain(0, NoHand), o).Where(a => a.Kind == BrainActionKind.Cast && a.Slot == 0).Select(a => (BrainAction?)a).FirstOrDefault();
        }
        TestAssert.True(Starcall(3) is not null, "Starcall clears three minions");
        TestAssert.True(Starcall(1) is null, "no Starcall for one minion");

        // Karma: Mantra goes up for Soul Shield on an ally being hit with an enemy champion next to it, then the empowered shield goes on it.
        Observation Karma(bool mantra)
        {
            var o = Lane(hp: 0.9, at: 4500);
            o.Self.Champion = "Karma";
            o.Self.Unit.Mana = 400; o.Self.Unit.MaxMana = 500;
            SetSpell(o, 0, mantra ? "KarmaHeavenlyWaveC" : "KarmaHeavenlyWave", 3, 0x1C400, 400, default);
            SetSpell(o, 1, mantra ? "KarmaSpiritBondC" : "KarmaSpiritBond", 1, 0x1EC00, 800, default);
            var e = SetSpell(o, 2, mantra ? "KarmaSoulShieldC" : "KarmaSoulShield", 1, 0x18804, 650, SpellEffects.Of("KarmaSoulShield"));
            SetSpell(o, 3, "KarmaChakra", 0, 0x50804, 200, default).Ready = !mantra;
            o.Self.Spells[0].Ready = false; o.Self.Spells[1].Ready = false;
            var ally = Ally(2, 4700, 100, 400, 600);
            ally.Kind = UnitKind.Hero; ally.Targetable = true;
            o.Allies.Add(ally);
            var foe = Hero(77, 4950, health: 600);
            foe.AttackTarget = 2; foe.Targetable = true;
            o.Enemies.Add(foe);
            return o;
        }
        var up = Run(new UtilityBrain(0, NoHand), Karma(false)).FirstOrDefault(a => a.Kind == BrainActionKind.Cast);
        TestAssert.True(up is { Slot: 3 }, $"Mantra for Soul Shield ({up})");
        var empowered = Run(new UtilityBrain(0, NoHand), Karma(true)).FirstOrDefault(a => a.Kind == BrainActionKind.Cast);
        TestAssert.True(empowered is { Slot: 2, Target: 2 }, $"the empowered Soul Shield on the ally ({empowered})");
        // Without a use for an empowered spell, no Mantra.
        var idle = Karma(false);
        idle.Enemies[0].AttackTarget = 0;
        idle.Enemies[0].Position = new Position2(5600, 0);
        TestAssert.True(Run(new UtilityBrain(0, NoHand), idle).All(a => a.Kind != BrainActionKind.Cast || a.Slot != 3), "no Mantra without its use");

        static SpellView SetSpell(Observation o, int slot, string name, int targeting, int flags, double range, SpellEffect effect)
        {
            var s = o.Self.Spells[slot];
            s.Rank = 3; s.Ready = true; s.Name = name; s.Targeting = targeting; s.Flags = flags; s.Range = range; s.Effect = effect;
            s.Facts = SpellKnowledge.Of(name);
            return s;
        }
    }

    [Check("brain.utility-jungler-sundial-00b6e318")]
    public static void JunglerFightsItMeetsAndShovesAfterAGank()
    {
        // Sundial 00b6e318 (18 December 2026), choice A of the owner: a fight the jungler meets between camps, judged by the damage plan.
        static UtilityBrain Brain() => new(0, BotTuning.Normal with { FullClear = false, Human = false });
        Observation Jungle(double time)
        {
            var o = Rift(hp: 1.0, at: 1000);
            o.Time = time;
            o.Jungler = true;
            o.Self.Unit.MoveSpeed = 340;
            o.Self.Unit.Level = 6;
            o.Self.Unit.AttackDamage = 90;
            o.Camps.Add(new CampView { Index = 2, Position = new Position2(2000, -3000), Own = true });
            o.Monsters.Add(Camp(500, 2, 2000, -3000));
            return o;
        }
        string Acts(List<BrainAction> acts) => string.Join(" ", acts.Select(a => $"{a.Kind}:{a.Target}:{a.Point.X:0},{a.Point.Z:0}"));
        // A hurt hero 500 away between camps: it turns on him instead of walking on to its wolves.
        var met = Jungle(400);
        met.Enemies.Add(Hero(77, 1500, health: 120));
        var fighter = Brain();
        var fight = Run(fighter, met);
        TestAssert.True(fight.Any(a => a.Kind == BrainActionKind.Attack && a.Target == 77) || (fighter.Task == "allin" && !fight.Any(a => a.Target == 500)),
            $"fights the hero it meets ({fighter.Task}: {Acts(fight)})");
        TestAssert.Equal("allin", fighter.Task, "an all-in: its plan takes him");
        // The same hero with two more of his team by him: no fight of its own choosing.
        var crowd = Jungle(400);
        crowd.Enemies.Add(Hero(77, 1500, health: 120));
        crowd.Enemies.Add(Hero(78, 1700, health: 600));
        crowd.Enemies.Add(Hero(79, 1800, health: 600));
        var careful = Brain();
        var away = Run(careful, crowd);
        TestAssert.False(careful.Task is "jungle-fight" or "allin" or "trade", $"outnumbered: no jungle fight ({careful.Task}: {Acts(away)})");
        // A hero under an enemy turret's cover + 300 is left alone.
        var covered = Jungle(400);
        covered.Enemies.Add(Hero(77, 1500, health: 120));
        covered.Structures.Add(Turret(900, Team.Chaos, 2200));
        var cautious = Brain();
        Run(cautious, covered);
        TestAssert.False(cautious.Task is "allin" or "trade", $"not under a turret ({cautious.Task})");

        // After a gank with nobody to follow: the enemy wave by the gank point is pushed with basic attacks; a wave by an allied laner is left.
        Observation Shove(bool laner)
        {
            var o = Jungle(400);
            o.Monsters.Clear();
            o.Camps.Clear();
            o.Self.Unit.Position = new Position2(4000, 0);
            o.Minions.Add(Minion(300, Team.Chaos, 4500));
            if (laner) o.Allies.Add(Ally(2, 3800, 0));
            return o;
        }
        var shover = Brain();
        shover.RequestGank(1, 2, "mid", 399.0);
        var gank = Jungle(399);
        gank.Monsters.Clear();
        gank.Camps.Clear();
        gank.Self.Unit.Position = new Position2(4000, 0);
        gank.Allies.Add(Ally(2, 4300, 0));
        Run(shover, gank);
        TestAssert.Equal("gank", shover.Task, $"answers the request ({string.Join(" | ", shover.Said)})");
        var push = Run(shover, Shove(laner: false));
        TestAssert.True(shover.Task == "gank-wave" && push.Any(a => a.Kind == BrainActionKind.Attack && a.Target == 300), $"pushes the wave after the gank ({shover.Task}: {Acts(push)})");
        TestAssert.False(push.Any(a => a.Kind == BrainActionKind.Cast), "basic attacks only");
        var sharer = Brain();
        sharer.RequestGank(1, 2, "mid", 399.0);
        Run(sharer, gank);
        var left = Run(sharer, Shove(laner: true));
        TestAssert.False(left.Any(a => a.Kind == BrainActionKind.Attack && a.Target == 300), $"leaves its laner's wave ({sharer.Task}: {Acts(left)})");
    }

    [Check("brain.tt-one-top-one-bottom")]
    public static void TwistedTreelineLanersSplit()
    {
        // Owner, 18 December 2026: "on the Twisted Treeline the bots must understand it is 1 top, 1 bottom, 1 jungler".
        Observation Tt(double time, UnitView mate)
        {
            var o = Lane(hp: 1.0, at: 8000);
            o.Time = time;
            o.Map = 4;
            o.OwnFountain = new Position2(-6000, 0);
            o.EnemyFountain = new Position2(26000, 0);
            o.SideLanes[0] = [new Position2(0, 3000), new Position2(20000, 3000)];
            o.SideLanes[2] = [new Position2(0, -3000), new Position2(20000, -3000)];
            o.LaneId = 2;
            o.Lane.Clear();
            o.Lane.AddRange(o.SideLanes[2]);
            o.Self.Unit.Position = new Position2(8000, -3000);
            o.Self.Unit.Id = 5;
            o.Minions.Clear();
            o.Allies.Add(mate);
            return o;
        }
        int LaneAfter(UnitView mate)
        {
            var b = new UtilityBrain(0, NoHand);
            var lane = -1;
            foreach (var t in new[] { 300.0, 306.0, 312.0 })
            {
                var o = Tt(t, mate);
                Run(b, o);
                lane = o.LaneId;
            }
            return lane;
        }
        var person = Ally(50, 8200, -3000); person.Player = true; person.RoleLane = 2;
        TestAssert.Equal(0, LaneAfter(person), "a person on its bottom lane: it goes top");
        var lowBot = Ally(0, 8200, -3000); lowBot.RoleLane = 2;
        TestAssert.Equal(0, LaneAfter(lowBot), "a bot of a lower id on its lane: it goes top");
        var highBot = Ally(9, 8200, -3000); highBot.RoleLane = 2;
        TestAssert.Equal(2, LaneAfter(highBot), "a bot of a higher id on its lane: it stays, the other moves");
        var top = Ally(50, 8200, 3000); top.Player = true; top.RoleLane = 0;
        TestAssert.Equal(2, LaneAfter(top), "the person top: it stays bottom");
        var jungler = Ally(0, 8200, -3000); jungler.RoleLane = 2; jungler.Jungler = true;
        TestAssert.Equal(2, LaneAfter(jungler), "the jungler is no laner");
        // Game 626: Malzahar (assigned bottom) called "Gank bot" from the top lane, where the enemy stood.
        var smiter = Ally(60, 2000, 0); smiter.Player = true; smiter.Jungler = true;
        var call = Tt(200, smiter);
        call.Self.Unit.Position = new Position2(8000, 3000);
        var prey = Hero(77, 8400, health: 200); prey.Position = new Position2(8400, 3000);
        call.Enemies.Add(prey);
        var caller = new UtilityBrain(0, NoHand);
        Run(caller, call);
        TestAssert.True(caller.Said.Any(l => l.Contains("Gank top")), $"names the lane the enemy is in ({string.Join(" | ", caller.Said)})");
        // Game 626: Malzahar, bottom laner at 4:31, called the Dragon and left his lane.
        string Dragon(double time)
        {
            var o = Tt(time, Ally(2, 8300, -3000));
            o.Self.Unit.Level = 6; o.Allies[0].Level = 6;
            o.DragonCamp = 9;
            o.Camps.Add(new CampView { Index = 9, Position = new Position2(9000, 0) });
            o.Monsters.Add(Camp(540, 9, 9000, 0, health: 1500));
            var b = new UtilityBrain(0, NoHand);
            Run(b, o);
            return b.Task + " | " + string.Join(" | ", b.Said);
        }
        TestAssert.False(Dragon(300).Contains("Dragon"), $"laning phase: no Dragon call of its own ({Dragon(300)})");
        TestAssert.True(Dragon(1170).Contains("Dragon") || Dragon(1170).Contains("objective"), $"after the laning phase it may go ({Dragon(1170)})");
        // "I don't want them stuck on objectives": with a person in the team, no Dragon of a bot's own, laning phase or not.
        var withPerson = Tt(1170, Ally(2, 8300, -3000));
        withPerson.Allies[0].Player = true;
        withPerson.Self.Unit.Level = 6; withPerson.Allies[0].Level = 6;
        withPerson.DragonCamp = 9;
        withPerson.Camps.Add(new CampView { Index = 9, Position = new Position2(9000, 0) });
        withPerson.Monsters.Add(Camp(540, 9, 9000, 0, health: 1500));
        var quiet = new UtilityBrain(0, NoHand);
        Run(quiet, withPerson);
        TestAssert.False(quiet.Said.Any(l => l.Contains("Dragon")) || quiet.Task == "objective", $"a person in the team: the people call it ({quiet.Task} | {string.Join(" | ", quiet.Said)})");
    }

    [Check("brain.hand-keeps-channels")]
    public static void HandKeepsAChannel()
    {
        // Game 626 (owner: "Malzahar cancelled his R right after casting it"): the hand re-clicked the walk it was on while the channel ran.
        Observation Walk(double time, bool channel)
        {
            var o = Rift(hp: 1.0, at: 1000);
            o.Time = time;
            o.Minions.Clear();
            o.Minions.Add(Minion(10, Team.Order, 6000));
            o.Minions.Add(Minion(11, Team.Chaos, 6500));
            o.Self.Channeling = channel;
            return o;
        }
        var walker = new UtilityBrain(0, Exact with { Human = true });
        var before = 0;
        for (var tick = 0; tick < 10; tick++) before += Run(walker, Walk(300.0 + 0.1 * tick, false)).Count(a => a.Kind == BrainActionKind.Move);
        var during = 0;
        for (var tick = 10; tick < 40; tick++) during += Run(walker, Walk(300.0 + 0.1 * tick, true)).Count(a => a.Kind is BrainActionKind.Move or BrainActionKind.Attack);
        TestAssert.True(before > 0, $"it walks before ({before})");
        TestAssert.Equal(0, during, "no click while it channels");
    }

    [Check("brain.team-play")]
    public static void UtilityTeamPlay()
    {
        // Owner, 18 December 2026: "they each think alone ... know the other champions' spells, which combo to do; Caitlyn could set a
        // trap for Blitzcrank to grab into"; "help the jungler: leash, gank a lane that is ready"; "the jungler walks the fog".
        var team = NoHand with { Teamwork = 1.0 };
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        void AllIn(UtilityBrain b)
        {
            var option = typeof(UtilityBrain).GetField("_option", Hidden)!;
            option.SetValue(b, Enum.ToObject(option.FieldType, 3));
            typeof(UtilityBrain).GetField("_focus", Hidden)!.SetValue(b, 77u);
            typeof(UtilityBrain).GetField("_allinTarget", Hidden)!.SetValue(b, 77u);
        }
        Observation Stun(double time, bool held)
        {
            var o = Rift(hp: 0.9, at: 4000);
            o.Time = time;
            var s = o.Self.Spells[0];
            s.Name = "TestStun"; s.Rank = 1; s.Ready = true; s.Targeting = 1; s.Range = 650; s.Flags = 0x400 | 0x10000;
            s.Effect = new SpellEffect(1.5, 0, 0, 0, 0, 0, 0);
            var foe = Hero(77, 4400, health: 500);
            foe.Immobile = held;
            o.Enemies.Add(foe);
            return o;
        }
        bool Stuns(List<BrainAction> acts) => acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 });
        // A stun of its own goes out on a free hero, and is told to the team.
        var alone = new UtilityBrain(0, team);
        AllIn(alone);
        TestAssert.True(Stuns(Run(alone, Stun(900.0, held: false))), "its stun on a free hero");
        TestAssert.True(alone.Events.Any(e => e.Kind == "cc" && e.Enemy == 77u), "the team is told");
        // A teammate's stun holds the hero until 902: its own waits, then goes as that one ends.
        var chain = new UtilityBrain(0, team);
        AllIn(chain);
        chain.Hear(new UtilityBrain.TeamEvent("cc", 0, 77u, new Position2(4400, 0), 900.0, 902.0), 5u, 900.0);
        TestAssert.False(Stuns(Run(chain, Stun(900.5, held: true))), "no stun on top of a teammate's");
        TestAssert.True(Stuns(Run(chain, Stun(901.85, held: true))), "its stun as the teammate's ends");
        // Caitlyn beside a Blitzcrank whose grab is ready, a hero in the grab's reach: the trap goes in front of Blitzcrank.
        var cait = Rift(hp: 0.9, at: 4000);
        cait.Time = 300.0;
        var trap = cait.Self.Spells[2];
        trap.Name = "CaitlynYordleTrap"; trap.Rank = 1; trap.Ready = true; trap.Targeting = 6; trap.Range = 800; trap.Flags = 0x800;
        var blitz = Ally(5, 4200, 0);
        blitz.Kit = [new SpellView { Slot = 0, Name = "RocketGrab", Rank = 1, Ready = true, Range = 925, Targeting = 7 }];
        cait.Allies.Add(blitz);
        cait.Enemies.Add(Hero(77, 4900, health: 600));
        var trapper = new UtilityBrain(0, team);
        AllIn(trapper);
        var set = Run(trapper, cait);
        TestAssert.True(set.Any(a => a.Kind == BrainActionKind.Cast && a.Slot == 2 && Math.Abs(a.Point.X - 4385) < 30),
            "the trap in front of Blitzcrank");
        TestAssert.True(trapper.Events.Any(e => e.Kind == "setup"), "and the grab is called");
        // The jungler reads its laner's kit: a lane whose bot has spent its stun is not ganked; with the stun ready it is.
        var gank = Rift(hp: 0.9, at: 1000);
        var laner = Ally(6, 4000, 0);
        laner.Kit = [new SpellView { Slot = 0, Name = "TestStun", Rank = 1, Ready = false, Effect = new SpellEffect(1.5, 0, 0, 0, 0, 0, 0) }];
        gank.Allies.Add(laner);
        var prey = Hero(78, 4500, health: 600);
        TestAssert.False(UtilityBrain.LaneReadyFor(gank, prey), "no gank: the laner's stun is down");
        laner.Kit[0].Ready = true;
        TestAssert.True(UtilityBrain.LaneReadyFor(gank, prey), "gank: the laner's stun is up");
        // The jungler's opening buff: the nearest laner walks there to leash it.
        var leash = Rift(hp: 1.0, at: 3000);
        leash.Time = 100.0;
        var jungler = Ally(7, 2000, 3000);
        jungler.Jungler = true;
        leash.Allies.Add(jungler);
        leash.Minions.Clear();
        var leasher = new UtilityBrain(0, team);
        leasher.Hear(new UtilityBrain.TeamEvent("open", 1, 0u, new Position2(3000, 2500)), 7u, 100.0);
        var walk = Run(leasher, leash);
        TestAssert.Equal("leash", leasher.Task, "the laner goes to leash");
        TestAssert.True(walk.Any(a => a.Kind == BrainActionKind.Move && Math.Abs(a.Point.Z - 2500) < 500), "toward the buff");
        // The jungler's way: off the lane (the middle lane at z 0), on any walkable ground.
        var fog = Rift(hp: 1.0, at: 1000);
        fog.Jungler = true;
        fog.Walkable = _ => true;
        var path = new UtilityBrain(0, team).SneakPathFor(fog, new Position2(1000, 300), new Position2(9000, 300));
        TestAssert.True(path is not null && path.Max(p => Math.Abs(p.Z)) >= 500.0, "the jungler's path leaves the lane");
        // Difficulty: the easy bot errs most and cooperates least.
        TestAssert.True(BotTuning.Easy.CalcError > BotTuning.Normal.CalcError && BotTuning.Normal.CalcError > BotTuning.Hard.CalcError &&
            BotTuning.Easy.Teamwork < BotTuning.Normal.Teamwork && BotTuning.Normal.Teamwork < BotTuning.Hard.Teamwork &&
            BotTuning.Easy.AimError > BotTuning.Hard.AimError && BotTuning.Easy.LastHitSlip > BotTuning.Hard.LastHitSlip, "mistakes by difficulty");
    }

    [Check("brain.crash-and-siege")]
    public static void UtilityCrashesAndSieges()
    {
        // Owner, 18 December 2026: "crash a wave with their spells if nobody is around, then back"; "they dare not hit the tower".
        Observation Wave(double hp)
        {
            var o = Rift(hp: hp, at: 4000);
            o.Time = 300.0;
            o.Self.UsesMana = true; o.Self.Unit.MaxMana = 300; o.Self.Unit.Mana = 120;
            var s = o.Self.Spells[0];
            s.Name = "TestWave"; s.Rank = 1; s.Ready = true; s.Targeting = 2; s.Range = 700; s.Radius = 250; s.ManaCost = 50;
            s.Flags = 0x400 | 0x8000; s.RankDamage = 120;
            o.Minions.Clear();
            for (var i = 0; i < 3; i++)
                o.Minions.Add(new UnitView { Id = 500u + (uint)i, Kind = UnitKind.Minion, Team = Team.Chaos, Lane = 1, Position = new Position2(4500 + 40 * i, 0),
                    Health = 250, MaxHealth = 450, HealthAtAttack = 250, Radius = 48, AttackDamage = 12, AttackRange = 110 });
            return o;
        }
        bool Casts(List<BrainAction> acts) => acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 });
        var healthy = new UtilityBrain(0, NoHand);
        TestAssert.False(Casts(Run(healthy, Wave(1.0))), "healthy, 40% mana: no wave spell (it keeps its mana)");
        var hurt = new UtilityBrain(0, NoHand);
        TestAssert.True(Casts(Run(hurt, Wave(0.5))), "hurt with nobody around: it crashes the wave with its spell, to go home");
        // A turret its side kills before the shots hurt: taken without a wave.
        Observation Tower(double health)
        {
            var o = Rift(hp: 0.9, at: 5500);
            o.Time = 900.0;
            o.Self.Unit.AttackDamage = 150; o.Self.Unit.AttackPeriod = 0.8; o.Self.Unit.MaxHealth = o.Self.Unit.Health = 1500;
            o.Minions.Clear();
            var t = Turret(900, Team.Chaos, 6500);
            t.Health = health; t.MaxHealth = 1300; t.RoleLane = 1;
            o.Structures.Add(t);
            return o;
        }
        bool Hits(List<BrainAction> acts) => acts.Any(a => a.Kind == BrainActionKind.Attack && a.Target == 900u) ;
        var low = new UtilityBrain(0, NoHand);
        var lowActs = new List<BrainAction>();
        for (var i = 0; i < 5; i++) { var o = Tower(200); o.Time += i; lowActs.AddRange(Run(low, o)); }
        TestAssert.True(Hits(lowActs) || low.Task == "push", $"a turret at 200 health: taken ({low.Task})");
        var full = new UtilityBrain(0, NoHand);
        var fullActs = new List<BrainAction>();
        for (var i = 0; i < 5; i++) { var o = Tower(1300); o.Time += i; fullActs.AddRange(Run(full, o)); }
        TestAssert.False(Hits(fullActs), $"a full turret alone, no wave: not tanked ({full.Task})");
        // Owner (18 December 2026, game 625: "almost no turret fell"): already in the turret's cover, a turret that falls first is taken,
        // not left (the cover retreat beat the dive).
        var inside = new UtilityBrain(0, NoHand);
        var insideActs = new List<BrainAction>();
        for (var i = 0; i < 5; i++)
        {
            var o = Tower(200);
            o.Self.Unit.Position = new Position2(5900, 0);
            o.Time += i;
            insideActs.AddRange(Run(inside, o));
        }
        TestAssert.True(Hits(insideActs) && inside.Task != "retreat", $"in its cover, a falling turret is taken ({inside.Task} {inside.RetreatWhy})");
        // Game 625 at 24:30: three bots went home at full health from an undefended turret with their big wave at it.
        Observation Siege(bool wave)
        {
            var o = Tower(1300);
            o.Time = 1470.0;
            o.Self.CanShop = true;
            o.Self.Gold = 3000;
            var shop = new FakeShop();
            shop.Recommended = [3089];
            o.Shop = shop;
            if (wave)
                for (var i = 0; i < 5; i++)
                    o.Minions.Add(new UnitView { Id = 600u + (uint)i, Kind = UnitKind.Minion, Team = Team.Order, Lane = 1, Position = new Position2(6000 + 40 * i, 0),
                        Health = 450, MaxHealth = 450, HealthAtAttack = 450, Radius = 48, AttackDamage = 12, AttackRange = 110 });
            return o;
        }
        string Goes(bool wave)
        {
            var b = new UtilityBrain(0, NoHand);
            var tasks = new List<string>();
            for (var i = 0; i < 4; i++) { var o = Siege(wave); o.Time += i; Run(b, o); tasks.Add(b.Events.Any(e => e.Kind == "recall") ? "recall" : b.Task); }
            return string.Join(",", tasks);
        }
        TestAssert.True(Goes(false).Contains("recall"), $"3000 gold, no siege: the trip home ({Goes(false)})");
        TestAssert.False(Goes(true).Contains("recall"), $"3000 gold, its wave at the enemy turret: no trip home ({Goes(true)})");
        // Game 625 at 34:10: three bots went home from the enemy base, at an inhibitor, with two teammates and no wave.
        var inhib = new UtilityBrain(0, NoHand);
        var inhibTasks = new List<string>();
        for (var i = 0; i < 4; i++)
        {
            var o = Siege(false);
            o.Structures.Clear();
            o.Structures.Add(new UnitView { Id = 950, Kind = UnitKind.Inhibitor, Team = Team.Chaos, Position = new Position2(6400, 0), Health = 4000, MaxHealth = 4000, Radius = 200 });
            o.Allies.Add(Ally(31, 5400, 200));
            o.Allies.Add(Ally(32, 5400, -200));
            o.Time += i;
            Run(inhib, o);
            inhibTasks.Add(inhib.Events.Any(e => e.Kind == "recall") ? "recall" : inhib.Task);
        }
        TestAssert.False(inhibTasks.Contains("recall"), $"3000 gold, at the enemy inhibitor with two teammates: no trip home ({string.Join(",", inhibTasks)})");
        // Game 625 at 26:50: Anivia, shot by the inner mid turret, stood at the outer one's edge between the two.
        var between = Rift(hp: 0.9, at: 7300);
        between.Time = 1600.0;
        between.Minions.Clear();
        var inner = Turret(910, Team.Chaos, 8000);
        inner.AttackTarget = between.Self.Unit.Id;
        between.Structures.Add(inner);
        between.Structures.Add(Turret(911, Team.Chaos, 4500));
        var stuck = new UtilityBrain(0, NoHand);
        var stuckActs = new List<BrainAction>();
        for (var i = 0; i < 3; i++) { between.Time += 0.5; stuckActs.AddRange(Run(stuck, between)); }
        var outMoves = stuckActs.Where(a => a.Kind == BrainActionKind.Move).ToList();
        TestAssert.True(outMoves.Count > 0 && outMoves[^1].Point.X < 4500.0,
            $"between two turrets, it walks on home past the outer one ({stuck.Task} {stuck.RetreatWhy} {(outMoves.Count > 0 ? outMoves[^1].Point : default)})");
        // Game 625 at 28:20: push / turret-cover every two seconds: the push counted minions the cover rule did not.
        string Edge(double x)
        {
            var o = Tower(1300);
            o.Self.Unit.AttackDamage = 50; o.Self.Unit.MaxHealth = 600; o.Self.Unit.Health = 300;
            o.Self.Unit.Position = new Position2(x, 0);
            for (var i = 0; i < 3; i++)
                o.Minions.Add(new UnitView { Id = 700u + (uint)i, Kind = UnitKind.Minion, Team = Team.Order, Lane = 1, Position = new Position2(5640, 30 * i),
                    Health = 450, MaxHealth = 450, HealthAtAttack = 450, Radius = 48, AttackDamage = 12, AttackRange = 110 });
            var b = new UtilityBrain(0, NoHand);
            Run(b, o);
            return b.Task;
        }
        TestAssert.False(Edge(5300) == "push", $"minions at the edge of the turret's reach: no push the cover undoes ({Edge(5300)})");
    }

    [Check("brain.playbook")]
    public static void UtilityPlaybook()
    {
        // Owner, 18 December 2026: listen to the people, freeze a won lane.
        TestAssert.Equal(("group", 1), BrainSeats.Order("group mid") ?? ("", -9), "group mid");
        // Owner, 19 December 2026: only "group" + lane groups them; a lane word alone, "go" or "push" does not.
        TestAssert.Equal(("group", 0), BrainSeats.Order("group top") ?? ("", -9), "group top");
        TestAssert.Equal(("group", 2), BrainSeats.Order("ok group bot now") ?? ("", -9), "group bot");
        foreach (var line in new[] { "top", "mid", "bot", "go bot", "push mid", "go base", "stop", "regroup mid", "grp top", "groupe bas" })
            TestAssert.True(BrainSeats.Order(line) is null, $"no order in \"{line}\"");
        TestAssert.Equal(("def", 0), BrainSeats.Order("def top pls") ?? ("", -9), "def top");
        TestAssert.Equal("drag", BrainSeats.Order("drag now")?.Kind ?? "", "drag");
        TestAssert.True(BrainSeats.Order("gg wp") is null, "no order in gg wp");
        var team = NoHand with { Teamwork = 1.0 };
        // A person's "group bot": the plan's lane is bottom.
        var asked = Rift(hp: 0.9, at: 3000);
        asked.Time = 1000.0;
        var follower = new UtilityBrain(0, team);
        follower.HearOrder("group", 2, 1000.0);
        Run(follower, asked);
        TestAssert.Equal(2, asked.LaneId, "the asked lane");
        // A ping 2500 away: the bot walks there.
        var pinged = Rift(hp: 0.9, at: 1000);
        pinged.Time = 1000.0;
        pinged.Minions.Clear();
        var listener = new UtilityBrain(0, team);
        listener.HearPing(new Position2(1000, 2500), 1000.0);
        var walk = Run(listener, pinged);
        TestAssert.Equal("ping", listener.Task, "answers the ping");
        // A freeze: ahead of its opponent, the wave on its half: no spell on the wave; level with him: the spell goes.
        Observation Lane(int foeLevel, double foeAt, double time)
        {
            var o = Rift(hp: 1.0, at: 2000);
            o.Time = time;
            o.Self.Unit.Level = 5;
            var s = o.Self.Spells[0];
            s.Name = "TestWave"; s.Rank = 1; s.Ready = true; s.Targeting = 2; s.Range = 700; s.Radius = 250; s.ManaCost = 10;
            s.Flags = 0x400 | 0x8000; s.RankDamage = 200;
            o.Self.UsesMana = true; o.Self.Unit.MaxMana = 300; o.Self.Unit.Mana = 300;
            o.Minions.Clear();
            for (var i = 0; i < 3; i++)
                o.Minions.Add(new UnitView { Id = 600u + (uint)i, Kind = UnitKind.Minion, Team = Team.Chaos, Lane = 1, Position = new Position2(2450 + 30 * i, 0),
                    Health = 60, MaxHealth = 450, HealthAtAttack = 60, Radius = 48, AttackDamage = 12, AttackRange = 110 });
            var foe = Hero(77, foeAt, health: 600);
            foe.Level = foeLevel;
            o.Enemies.Add(foe);
            return o;
        }
        bool Casts(List<BrainAction> acts) => acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 });
        bool Wave(int foeLevel)
        {
            var b = new UtilityBrain(0, team);
            Run(b, Lane(foeLevel, 3300, 300.0));
            return Casts(Run(b, Lane(foeLevel, 4200, 300.5)));
        }
        var even = Wave(5);
        var ahead = Wave(3);
        TestAssert.True(even && !ahead, $"freeze when ahead (even {even}, ahead {ahead})");
        // The Twisted Treeline (owner: bots on the Rift, the Treeline and the Crystal Scar): the jungler's way leaves its lanes there too.
        var treeline = BrainChecks.Lane(hp: 1.0, at: 1000);
        treeline.Map = 4;
        treeline.Jungler = true;
        treeline.Walkable = _ => true;
        treeline.SideLanes[0] = [new Position2(0, 0), new Position2(10000, 0)];
        treeline.SideLanes[2] = [new Position2(0, -6000), new Position2(10000, -6000)];
        var treePath = new UtilityBrain(0, team).SneakPathFor(treeline, new Position2(1000, 300), new Position2(9000, 300));
        TestAssert.True(treePath is not null && treePath.Max(p => Math.Abs(p.Z)) >= 500.0, "the Treeline jungler's path leaves the lane");
    }

    [Check("brain.clone-orders")]
    public static void UtilityDrivesItsClone()
    {
        // Owner, 18 December 2026: "LeBlanc's bot should move her clone (Shaco too)".
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var o = Rift(hp: 0.3, at: 3000);
        o.Self.Clone = 4242;
        o.Self.CloneAt = new Position2(3000, 0);
        o.Enemies.Add(Hero(77, 3500, health: 600));
        var brain = new UtilityBrain(0, NoHand);
        var option = typeof(UtilityBrain).GetField("_option", Hidden)!;
        option.SetValue(brain, Enum.ToObject(option.FieldType, 4));
        var acts = Run(brain, o);
        var decoy = acts.FirstOrDefault(a => a.Kind == BrainActionKind.Pet);
        TestAssert.True(decoy.Kind == BrainActionKind.Pet && decoy.Item == 4242 && decoy.Slot == 6, "the clone is sent off as a decoy");
        TestAssert.True(Math.Abs(decoy.Point.Z) > 300.0, $"off its way home ({decoy.Point.X:0}, {decoy.Point.Z:0})");
        var packet = BrainPackets.Encode(1u, decoy, _ => 0.0)!;
        TestAssert.Equal((byte)0x76, packet[0], "an IssueOrderReq");
        TestAssert.Equal(4242u, System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(packet.AsSpan(1, 4)), "with the clone as actor");
        TestAssert.Equal((byte)6, packet[5], "a hard move");
    }

    [Check("brain.capture-cover-and-poppy")]
    public static void UtilityCapturesUnderCoverAndPoppy()
    {
        // Owner, 18 December 2026: "with several of them, one bot keeps capturing while the other defends it".
        Observation Point(bool guard)
        {
            var o = Lane(hp: 1.0, at: 3000);
            o.Map = 8;
            o.Capture = 900;
            o.CaptureAt = new Position2(3300, 0);
            o.Self.Unit.Id = 1;
            if (guard) o.Allies.Add(Ally(20, 3200, 150));
            o.Enemies.Add(Hero(77, 3800, health: 600));
            return o;
        }
        bool Uses(List<BrainAction> acts) => acts.Any(a => a.Kind == BrainActionKind.Use);
        TestAssert.False(Uses(Run(new UtilityBrain(0, NoHand), Point(guard: false))), "alone with an enemy near: it fights");
        TestAssert.True(Uses(Run(new UtilityBrain(0, NoHand), Point(guard: true))), "a teammate covers it: it captures");
        // Owner: "Poppy should not use her ultimate for nothing, only in precise cases".
        Observation Poppy(int enemies)
        {
            var o = Rift(hp: 0.9, at: 3000);
            o.Time = 900.0;
            var r = o.Self.Spells[3];
            r.Name = "PoppyDiplomaticImmunity"; r.Rank = 1; r.Ready = true; r.Targeting = 1; r.Range = 900; r.Flags = 0x400 | 0x10000;
            for (var i = 0; i < enemies; i++) o.Enemies.Add(Hero(77u + (uint)i, 3300 + 50 * i, health: 300));
            o.Allies.Add(Ally(20, 3100, 100));
            o.Allies.Add(Ally(21, 3050, -100));
            return o;
        }
        bool Ults(UtilityBrain b, Observation o)
        {
            const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var option = typeof(UtilityBrain).GetField("_option", Hidden)!;
            option.SetValue(b, Enum.ToObject(option.FieldType, 3));
            typeof(UtilityBrain).GetField("_focus", Hidden)!.SetValue(b, 77u);
            typeof(UtilityBrain).GetField("_allinTarget", Hidden)!.SetValue(b, 77u);
            return Run(b, o).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3 });
        }
        TestAssert.False(Ults(new UtilityBrain(0, NoHand), Poppy(1)), "one enemy: no Diplomatic Immunity");
        TestAssert.True(Ults(new UtilityBrain(0, NoHand), Poppy(2)), "two enemies in the fight: Diplomatic Immunity");
    }

    [Check("brain.breaks-the-egg")]
    public static void UtilityBreaksAniviasEgg()
    {
        // Owner, 18 December 2026 (game 625): "Sona does not help me kill Anivia's egg".
        var o = Rift(hp: 0.8, at: 3000);
        o.Time = 600.0;
        var egg = Hero(77, 3500, health: 1000);
        egg.Champion = "Anivia";
        egg.Buffs.Add("Rebirth");
        o.Enemies.Add(egg);
        var brain = new UtilityBrain(0, NoHand);
        var acts = Run(brain, o);
        TestAssert.True(brain.Task == "allin" || acts.Any(a => a is { Kind: BrainActionKind.Attack, Target: 77 }), $"goes for the egg ({brain.Task})");
    }

    [Check("brain.turns-on-a-dying-hero")]
    public static void UtilityTurnsOnADyingHero()
    {
        // Owner, 18 December 2026 (game 625): "Urgot and Anivia could have turned on me but ran, I had 15%".
        var o = Rift(hp: 0.6, at: 3000);
        o.Time = 600.0;
        o.Self.Unit.AttackDamage = 90;
        var tank = Hero(77, 3120, health: 1800);
        tank.MaxHealth = 1800;
        tank.AttackDamage = 45;
        var carry = Hero(78, 3250, health: 80);
        carry.MaxHealth = 530;
        o.Enemies.Add(tank);
        o.Enemies.Add(carry);
        var brain = new UtilityBrain(0, NoHand);
        var acts = Run(brain, o);
        TestAssert.True(brain.Task != "retreat" && (brain.Task == "allin" || acts.Any(a => a is { Kind: BrainActionKind.Attack, Target: 78 })),
            $"turns on the dying carry ({brain.Task} {brain.RetreatWhy})");
    }

    [Check("brain.kennen-combo")]
    public static void UtilityKennenCombo()
    {
        // Owner, 18 December 2026: "Kennen uses his combos and ultimate badly".
        Observation Kennen(int marks, int heroes)
        {
            var o = Rift(hp: 0.9, at: 3000);
            o.Time = 900.0;
            o.Self.Champion = "Kennen";
            var w = o.Self.Spells[1];
            w.Name = "KennenBringTheLight"; w.Rank = 1; w.Ready = true; w.Targeting = 0; w.Range = 800; w.Flags = 0x400;
            var r = o.Self.Spells[3];
            r.Name = "KennenShurikenStorm"; r.Rank = 1; r.Ready = true; r.Targeting = 0; r.Radius = 550; r.Flags = 0x400;
            for (var i = 0; i < heroes; i++)
            {
                var e = Hero(77u + (uint)i, 3300 + 60 * i, health: 1500);
                e.MaxHealth = 1500;
                e.StormMarks = marks;
                o.Enemies.Add(e);
            }
            o.Allies.Add(Ally(20, 3100, 100));
            o.Allies.Add(Ally(21, 3050, -100));
            return o;
        }
        bool Casts(List<BrainAction> acts, int slot) => acts.Any(a => a.Kind == BrainActionKind.Cast && a.Slot == slot);
        TestAssert.False(Casts(Run(new UtilityBrain(0, NoHand), Kennen(0, 1)), 1), "no Electrical Surge without a mark");
        var kb = new UtilityBrain(0, NoHand);
        var ka = Run(kb, Kennen(2, 1));
        TestAssert.True(Casts(ka, 1), $"Electrical Surge on two marks (the stun) ({kb.Task}: {string.Join(" ", ka)})");
        TestAssert.False(Casts(Run(new UtilityBrain(0, NoHand), Kennen(0, 1)), 3), "no Slicing Maelstrom on one unmarked hero it does not kill");
        TestAssert.True(Casts(Run(new UtilityBrain(0, NoHand), Kennen(0, 2)), 3), "Slicing Maelstrom on two heroes in its radius");
    }

    private static List<BrainAction> Run(UtilityBrain brain, Observation o)
    {
        var acts = new List<BrainAction>();
        brain.Decide(o, acts);
        return acts;
    }

    private static UnitView Hero(uint id, double x, double health) => new()
    {
        Id = id, Kind = UnitKind.Hero, Team = Team.Chaos, Position = new Position2(x, 0), Health = health, MaxHealth = 600,
        HealthAtAttack = health, AttackRange = 550, AttackDamage = 50, Radius = 65, Level = 3, MoveSpeed = 330,
    };

    private static List<BrainAction> Decide(MinimalBrain brain, Observation o)
    {
        var acts = new List<BrainAction>();
        brain.Decide(o, acts);
        return acts;
    }

    private static Observation Lane(double hp, double at)
    {
        var o = new Observation
        {
            Time = 100.0,
            OwnFountain = new Position2(-500, 0),
            EnemyFountain = new Position2(10500, 0),
            LaneId = 1,
            Lane = { new Position2(0, 0), new Position2(5000, 0), new Position2(10000, 0) },
        };
        var me = o.Self.Unit;
        me.Id = Me;
        me.Kind = UnitKind.Hero;
        me.Team = Team.Order;
        me.Position = new Position2(at, 0);
        me.MaxHealth = 600;
        me.Health = hp * 600;
        me.AttackRange = 550;
        me.AttackDamage = 55;
        me.Radius = 65;
        o.Self.RecallReady = true;
        return o;
    }

    private static UnitView Minion(uint id, Team team, double x, double health = 450) => new()
    {
        Id = id, Kind = UnitKind.Minion, Team = team, Lane = 1, Position = new Position2(x, 0), Health = health, MaxHealth = 450,
        HealthAtAttack = health, AttackRange = 110, AttackDamage = 12, Radius = 48,
    };

    private static UnitView Turret(uint id, Team team, double x) => new()
    {
        Id = id, Kind = UnitKind.Turret, Team = team, Position = new Position2(x, 0), Health = 1300, MaxHealth = 1300,
        AttackRange = 775, AttackDamage = 150, Radius = 88,
    };

    // --- Sundial 0241f226 (RiotZed, 19 December 2026): camp marks, condemned minions, the wave in the danger ---

    [Check("brain.utility-camp-marks-keep-the-respawn")]
    public static void UtilityCampMarksKeepTheRespawn()
    {
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        double Until(UtilityBrain b, int camp) =>
            ((Dictionary<int, double>)typeof(UtilityBrain).GetField("_checkedUntil", Hidden)!.GetValue(b)!).TryGetValue(camp, out var t) ? t : 0.0;
        // A mark only moves later; 0 (seen alive) clears it.
        var learner = new UtilityBrain(0, NoHand);
        learner.LearnSite(4, 600);
        learner.LearnSite(4, 345);
        TestAssert.Equal(600.0, Until(learner, 4), "a teammate's 45 s mark does not shorten a known respawn");
        learner.LearnSite(4, 0);
        TestAssert.Equal(0.0, Until(learner, 4), "seen alive clears the mark");

        Observation AtRed(double time, bool alive, Func<Position2, bool>? walkable = null)
        {
            var o = Rift(hp: 1.0, at: 1000);
            o.Time = time;
            o.Jungler = true;
            o.Self.Champion = "Jax";
            o.Self.UsesMana = false;
            o.Self.Unit.Position = new Position2(1300, -1200);
            o.Self.Unit.MaxHealth = o.Self.Unit.Health = 1500;
            o.Walkable = walkable;
            o.Camps.Add(new CampView { Index = 4, Position = new Position2(1200, -1200), Own = true, RespawnDelay = 300 });  // red, 100 away
            o.Camps.Add(new CampView { Index = 5, Position = new Position2(1300, -800), Own = true, RespawnDelay = 60 });    // golems, 400 away
            o.Camps.Add(new CampView { Index = 2, Position = new Position2(1300, -1800), Own = true, RespawnDelay = 60 });   // wolves, 600 away
            if (alive)
                o.Monsters.Add(new UnitView { Id = 600, Kind = UnitKind.Monster, Team = Team.Neutral, Lane = 4, Position = new Position2(1200, -1200),
                    Health = 100, MaxHealth = 1500, HealthAtAttack = 100, Radius = 100, Targetable = true });
            return o;
        }
        // The red it saw die stays down for its respawn delay while the bot stands by it (it was taken for empty for 45 s a tick later).
        var jungler = new UtilityBrain(0, NoHand);
        Run(jungler, AtRed(400.0, alive: true));
        Run(jungler, AtRed(400.1, alive: false));
        Run(jungler, AtRed(400.2, alive: false));
        TestAssert.True(Until(jungler, 4) >= 699.0, $"red down until its respawn ({Until(jungler, 4):0.0})");
        // The golems at 400 are not scouted from there any more (250, as the buffs); the wolves at 600 still are, in sight.
        TestAssert.Equal(0.0, Until(jungler, 5), "golems not marked empty from 400");
        TestAssert.True(Until(jungler, 2) >= 445.0, $"wolves in sight marked empty ({Until(jungler, 2):0.0})");
        // A wall between the bot and the wolves (the line crosses z -1500): no empty mark, the camp may be there.
        var walled = new UtilityBrain(0, NoHand);
        Run(walled, AtRed(400.0, alive: true, walkable: p => Math.Abs(p.Z + 1500) > 30));
        Run(walled, AtRed(400.1, alive: false, walkable: p => Math.Abs(p.Z + 1500) > 30));
        TestAssert.Equal(0.0, Until(walled, 2), "wolves behind a wall not marked empty");
    }

    [Check("brain.utility-farm-skips-condemned-minions")]
    public static void UtilityFarmSkipsCondemnedMinions()
    {
        // Sundial 0241f226 (lane-execution): a minion the hits on their way kill first is not waited for nor hit; the next one is.
        var o = Lane(hp: 1.0, at: 4000);
        o.Time = 200.0;
        var doomed = Minion(20, Team.Chaos, 4300, health: 30);
        doomed.HealthAtAttack = -5;
        o.Minions.Add(doomed);
        o.Minions.Add(Minion(21, Team.Chaos, 4350, health: 200));
        o.Minions.Add(Minion(10, Team.Order, 4400));
        var brain = new UtilityBrain(0, NoHand);
        var acts = Run(brain, o);
        TestAssert.False(acts.Any(a => a is { Kind: BrainActionKind.Attack, Target: 20 }), $"no swing at a condemned minion ({brain.Task})");
        TestAssert.True(acts.Any(a => a is { Kind: BrainActionKind.Attack, Target: 21 }), $"hits the next one ({brain.Task}: {string.Join(" ", acts)})");
    }

    [Check("brain.utility-danger-counts-the-wave")]
    public static void UtilityDangerCountsTheWave()
    {
        // Sundial 0241f226 (lane-trade): under 45% health in its lane (60% in Sundial), the enemy minions' hits on it count with the heroes' danger.
        Observation Trade(bool underFire)
        {
            var o = Rift(hp: 0.42, at: 4000);
            o.Time = 300.0;
            o.Self.Unit.Level = 3;
            var foe = Hero(77, 4700, health: 300);
            foe.AttackDamage = 20; foe.Level = 1;
            o.Enemies.Add(foe);
            if (underFire)
                for (uint i = 0; i < 3; i++)
                {
                    var m = Minion(30 + i, Team.Chaos, 4150 + 20 * i);
                    m.AttackDamage = 40;
                    m.AttackTarget = o.Self.Unit.Id;
                    o.Minions.Add(m);
                }
            return o;
        }
        var fired = new UtilityBrain(0, NoHand);
        Run(fired, Trade(underFire: true));
        TestAssert.Equal("danger-wave", fired.RetreatWhy, $"the wave's hits with the hero's danger send it back ({fired.Task})");
        var calm = new UtilityBrain(0, NoHand);
        Run(calm, Trade(underFire: false));
        TestAssert.False(calm.RetreatWhy == "danger-wave", $"the hero alone does not ({calm.RetreatWhy})");
        // The rule leaves an all-in to the race and danger rules.
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var hunter = new UtilityBrain(0, NoHand);
        var option = typeof(UtilityBrain).GetField("_option", Hidden)!;
        option.SetValue(hunter, Enum.ToObject(option.FieldType, 3));
        typeof(UtilityBrain).GetField("_focus", Hidden)!.SetValue(hunter, 77u);
        Run(hunter, Trade(underFire: true));
        TestAssert.False(hunter.RetreatWhy == "danger-wave", $"not during an all-in ({hunter.RetreatWhy})");
    }

    // --- Amber Classic, 19 December 2026 (jungler analysis of the A/B bench): the failed camp, the camp estimate, Udyr's fourth stance ---

    [Check("brain.utility-failed-camp-waits-for-a-level")]
    public static void UtilityFailedCampWaitsForALevel()
    {
        // Bench of 19 December 2026: Amumu went home three times from the same camp, a minute apart, at the same level.
        var fountain = Rift(hp: 1.0, at: 1000).OwnFountain;
        var wolves = new Position2(fountain.X + 1500, fountain.Z);
        var wraiths = new Position2(fountain.X + 4500, fountain.Z);
        Observation Jungle(double time, double hp, Position2 at, int level)
        {
            var o = Rift(hp: hp, at: 1000);
            o.Time = time;
            o.Jungler = true;
            o.Self.Champion = "Amumu";
            o.Self.UsesMana = false;
            o.Self.Unit.MoveSpeed = 340;
            o.Self.Unit.Level = level;
            o.Self.Unit.Position = at;
            o.Camps.Add(new CampView { Index = 2, Position = wolves, Own = true });
            o.Camps.Add(new CampView { Index = 3, Position = wraiths, Own = true });
            return o;
        }
        bool GoesTo(List<BrainAction> acts, Position2 p) =>
            acts.Any(a => a.Kind == BrainActionKind.Move && Math.Abs(a.Point.X - p.X) < 400 && Math.Abs(a.Point.Z - p.Z) < 400);
        UnitView Wolf(Observation o)
        {
            var w = Camp(302, 2, wolves.X, wolves.Z);
            w.Health = 0.9 * w.MaxHealth;
            w.AttackTarget = o.Self.Unit.Id;
            return w;
        }
        var near = new Position2(wolves.X + 100, wolves.Z);
        var brain = new UtilityBrain(0, NoHand);
        var fighting = Jungle(699, 0.8, near, 4);
        fighting.Monsters.Add(Wolf(fighting));
        Run(brain, fighting);
        var losing = Jungle(700, 0.28, near, 4);
        losing.Monsters.Add(Wolf(losing));
        Run(brain, losing);
        TestAssert.True(brain.Task is "recall" or "retreat", $"too low to finish its wolves: it goes home ({brain.Task})");
        Run(brain, Jungle(760, 1.0, fountain, 4));
        // Seventy seconds later, the minute of the trip is over: same level, the wolves wait; the wraiths beyond them are its camp.
        var same = Run(brain, Jungle(770, 1.0, fountain, 4));
        TestAssert.False(GoesTo(same, wolves), $"not back to its wolves at the same level ({brain.Task})");
        TestAssert.True(GoesTo(same, wraiths), $"on to its wraiths ({brain.Task})");
        // A level later the wolves are its nearest camp again.
        var brain2 = new UtilityBrain(0, NoHand);
        var f2 = Jungle(699, 0.8, near, 4);
        f2.Monsters.Add(Wolf(f2));
        Run(brain2, f2);
        var l2 = Jungle(700, 0.28, near, 4);
        l2.Monsters.Add(Wolf(l2));
        Run(brain2, l2);
        Run(brain2, Jungle(760, 1.0, fountain, 5));
        TestAssert.True(GoesTo(Run(brain2, Jungle(770, 1.0, fountain, 5)), wolves), $"a level later, its wolves ({brain2.Task})");
        // The bench's case (Amumu, seed 5): the retreat clears its camp and takes it out of the wolves' sight before it asks for its trip home.
        var brain3 = new UtilityBrain(0, NoHand);
        var f3 = Jungle(699, 0.8, near, 4);
        f3.Monsters.Add(Wolf(f3));
        Run(brain3, f3);
        var f3b = Jungle(700, 0.7, near, 4);
        f3b.Monsters.Add(Wolf(f3b));
        Run(brain3, f3b);
        typeof(UtilityBrain).GetField("_camp", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(brain3, 0);
        Run(brain3, Jungle(705, 0.25, new Position2(wolves.X, wolves.Z + 1000), 4));
        TestAssert.True(brain3.Task is "recall" or "retreat", $"out of sight and low: it goes home ({brain3.Task})");
        Run(brain3, Jungle(760, 1.0, fountain, 4));
        var again = Run(brain3, Jungle(775, 1.0, fountain, 4));
        TestAssert.False(GoesTo(again, wolves), $"backed off out of sight first: still not back to its wolves at the same level ({brain3.Task})");
    }

    [Check("brain.utility-no-wait-at-a-camp-that-needs-a-level")]
    public static void UtilityDoesNotWaitAtACampThatNeedsALevel()
    {
        // Simulated match of 23 December 2026: Lee Sin, level 1, had gone home from his five camps; each waited for his next level, and he
        // stood by his living wolves, without experience, from 6:00 to the end.
        var fountain = Rift(hp: 1.0, at: 1000).OwnFountain;
        Position2 Site(int camp) => new(fountain.X + 1500 * camp, fountain.Z);
        const System.Reflection.BindingFlags Any = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        (string Task, List<BrainAction> Acts) Decide(int level, int[] failed, int downCamp = 0, double downFor = 0.0, bool smite = false, int failedLevel = 0)
        {
            var brain = new UtilityBrain(0, NoHand);
            var failedAt = (Dictionary<int, int>)typeof(UtilityBrain).GetField("_failedAt", Any)!.GetValue(brain)!;
            foreach (var camp in failed) failedAt[camp] = failedLevel > 0 ? failedLevel : level;
            if (downCamp != 0)
                ((Dictionary<int, double>)typeof(UtilityBrain).GetField("_checkedUntil", Any)!.GetValue(brain)!)[downCamp] = 700.0 + downFor;
            var o = Rift(hp: 1.0, at: 1000);
            o.Time = 700.0;
            o.Jungler = true;
            o.Self.Champion = "LeeSin";
            o.Self.UsesMana = false;
            o.Self.Unit.MoveSpeed = 340;
            o.Self.Unit.Level = level;
            o.Self.Unit.Position = new Position2(Site(2).X, Site(2).Z + 700);
            if (smite) o.Self.Summoners = [new SummonerView { Name = "SummonerSmite", Slot = 4, Ready = false }];
            for (var camp = 1; camp <= 5; camp++) o.Camps.Add(new CampView { Index = camp, Position = Site(camp), Own = true });
            var acts = Run(brain, o);
            return (brain.Task, acts);
        }
        bool GoesTo(List<BrainAction> acts, int camp) =>
            acts.Any(a => a.Kind == BrainActionKind.Move && Math.Abs(a.Point.X - Site(camp).X) < 400 && Math.Abs(a.Point.Z - Site(camp).Z) < 400);
        var stuck = Decide(1, [1, 2, 3, 4, 5]);
        TestAssert.False(stuck.Task is "jungle-wait" or "jungle", $"five failed camps: he plays his lane ({stuck.Task})");
        // The buffs, never tried, are not for level one, nor for level two without Smite: the same wait without an end.
        var buffs = Decide(1, [2, 3, 5]);
        TestAssert.False(buffs.Task is "jungle-wait" or "jungle", $"three failed camps and two buffs at level one: his lane ({buffs.Task})");
        var second = Decide(2, [2, 3, 5]);
        TestAssert.False(second.Task is "jungle-wait" or "jungle", $"the same at level two without Smite ({second.Task})");
        TestAssert.Equal("jungle-wait", Decide(2, [2, 3, 5], smite: true).Task, "at level two the buff waits for his Smite only");
        // With a camp he may take back in ten seconds, he waits at that one, not at a living one he refuses.
        var due = Decide(1, [1, 2, 4, 5], downCamp: 3, downFor: 10.0);
        TestAssert.Equal("jungle-wait", due.Task, "a camp due in ten seconds is waited for");
        TestAssert.True(GoesTo(due.Acts, 3), "at its own site");
        // A level later his camps are his again.
        TestAssert.Equal("jungle", Decide(2, [1, 2, 3, 4, 5], failedLevel: 1).Task, "a level later, a camp");
    }

    [Check("brain.utility-camp-damage-counts-cast-spells")]
    public static void UtilityCampDamageCountsOnlySpellsCastAtMonsters()
    {
        // Jungler analysis, 19 December 2026: the camp estimate counted a toggle, a spell that reaches champions only and an ultimate
        // among the damage of the opening; CastSpells never casts those at a monster.
        var damage = typeof(UtilityBrain).GetMethod("CampDamage", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        Observation Jungler()
        {
            var o = Rift(hp: 1.0, at: 1000);
            o.Jungler = true;
            o.Self.Unit.MaxHealth = o.Self.Unit.Health = 700;
            o.Self.Unit.Armor = 25;
            o.Self.Unit.AttackDamage = 60;
            foreach (var sp in o.Self.Spells) { sp.Rank = 0; sp.Ready = false; }
            return o;
        }
        double Cost(Observation o) => (double)damage.Invoke(null, [o, 1])!;
        void Give(Observation o, int slot, string name, int targeting, int flags)
        {
            var sp = o.Self.Spells[slot];
            sp.Name = name; sp.Rank = 1; sp.Ready = true; sp.Targeting = targeting; sp.Flags = flags;
            sp.Facts = sp.Facts with { Damage = 300 };
        }
        var bare = Cost(Jungler());
        var toggle = Jungler();
        Give(toggle, 0, "Defile", 0, 0x400 | 0x8000);
        TestAssert.Equal(bare, Cost(toggle), "a toggle is not counted");
        var heroesOnly = Jungler();
        Give(heroesOnly, 1, "HeroOnlyBolt", 1, 0x400 | 0x10000);
        TestAssert.Equal(bare, Cost(heroesOnly), "a unit spell that reaches champions only is not counted");
        var ultimate = Jungler();
        Give(ultimate, 3, "SomeUltimate", 2, 0x400 | 0x8000);
        TestAssert.Equal(bare, Cost(ultimate), "an ultimate is not counted");
        var phoenix = Jungler();
        Give(phoenix, 3, "UdyrPhoenixStance", 0, 0x1C404);
        TestAssert.True(Cost(phoenix) < bare, $"Udyr's fourth stance is ({Cost(phoenix):0} < {bare:0})");
        var bolt = Jungler();
        Give(bolt, 0, "SomeBolt", 1, 0x400 | 0x8000);
        TestAssert.True(Cost(bolt) < bare, "a damaging basic spell is");
    }

    [Check("brain.utility-udyr-phoenix-at-monsters")]
    public static void UtilityUdyrCastsHisFourthStanceAtMonsters()
    {
        // Jungler analysis, 19 December 2026: Udyr learned Phoenix Stance first and never cast it in the jungle (slot 3 only at champions).
        var cast = typeof(UtilityBrain).GetMethod("CastSpells", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        List<BrainAction> At(string name)
        {
            var o = Rift(hp: 1.0, at: 1000);
            o.Time = 200.0;
            o.Jungler = true;
            o.Self.Champion = "Udyr";
            o.Self.UsesMana = true;
            o.Self.Unit.MaxMana = o.Self.Unit.Mana = 300;
            foreach (var sp in o.Self.Spells) { sp.Rank = 0; sp.Ready = false; }
            var r = o.Self.Spells[3];
            r.Name = name; r.Rank = 1; r.Ready = true; r.Targeting = 0; r.Flags = 0x1C404; r.Range = 600; r.ManaCost = 50;
            var monster = Camp(301, 2, o.Self.Unit.Position.X + 150, o.Self.Unit.Position.Z);
            monster.Targetable = true;
            o.Monsters.Add(monster);
            var acts = new List<BrainAction>();
            cast.Invoke(new UtilityBrain(0, NoHand), [o, acts, monster]);
            return acts;
        }
        TestAssert.True(At("UdyrPhoenixStance").Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3 }), "Phoenix Stance at a monster");
        TestAssert.False(At("SomeUltimate").Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3 }), "another ultimate still kept for champions");
    }

    [Check("brain.utility-minion-fire-needs-a-quarter-when-healthy")]
    public static void UtilityMinionFireNeedsAQuarterWhenHealthy()
    {
        // Owner, 19 December 2026 ("the bots play too passive"): "mobbed" was a fifth of the bots' time in retreat on the bench.
        Observation UnderFire(double hp)
        {
            var o = Rift(hp: hp, at: 4000);
            o.Time = 300.0;
            o.Self.Unit.MaxHealth = 1500;
            o.Self.Unit.Health = hp * 1500;
            o.Self.Unit.Level = 4;
            var foe = Hero(77, 5300, health: 200);
            foe.MaxHealth = 600; foe.AttackDamage = 20; foe.Level = 1;
            o.Enemies.Add(foe);
            for (uint i = 0; i < 2; i++)
            {
                var m = Minion(30 + i, Team.Chaos, 4150 + 20 * i);
                m.AttackDamage = 40;
                m.AttackTarget = o.Self.Unit.Id;
                o.Minions.Add(m);
            }
            return o;
        }
        var healthy = new UtilityBrain(0, NoHand);
        Run(healthy, UnderFire(0.6));
        TestAssert.False(healthy.RetreatWhy == "mobbed", $"two minions on it at 60%: it stays ({healthy.RetreatWhy}, {healthy.Task})");
        var hurt = new UtilityBrain(0, NoHand);
        Run(hurt, UnderFire(0.35));
        TestAssert.True(hurt.RetreatWhy != "", $"at 35% the same minions send it back ({hurt.Task})");
    }

    // --- Amber Classic, 19 December 2026: the bugs of the games of that day ---

    [Check("brain.vayne-tumbles-after-her-attack")]
    public static void VayneTumblesAfterHerAttack()
    {
        // Game d3577fd9: Vayne cast Tumble 8 times in 28 minutes (it was kept as an escape).
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        List<BrainAction> Fight(bool windup, uint attacking)
        {
            var o = Lane(hp: 0.9, at: 3000);
            o.Self.Spells[0] = new SpellView { Slot = 0, Name = "VayneTumble", Rank = 1, Ready = true, Targeting = 6, Range = 300, Flags = 0x400 };
            o.Self.Unit.AttackTarget = attacking;
            o.Self.AttackWindup = windup;
            o.Enemies.Add(Hero(77, 3300, health: 500));
            var brain = new UtilityBrain(0, NoHand);
            var option = typeof(UtilityBrain).GetField("_option", Hidden)!;
            option.SetValue(brain, Enum.ToObject(option.FieldType, 3));
            typeof(UtilityBrain).GetField("_focus", Hidden)!.SetValue(brain, 77u);
            typeof(UtilityBrain).GetField("_allinTarget", Hidden)!.SetValue(brain, 77u);
            return Run(brain, o);
        }
        var after = Fight(windup: false, attacking: 77);
        var tumble = after.FirstOrDefault(a => a is { Kind: BrainActionKind.Cast, Slot: 0 });
        TestAssert.True(tumble.Kind == BrainActionKind.Cast, "Tumble right after her attack on the hero: " + string.Join(",", after.Select(a => a.Kind + ":" + a.Slot)));
        TestAssert.True(Math.Abs(tumble.Point.Z) > 250.0, $"sideways ({tumble.Point.X:0}, {tumble.Point.Z:0})");
        TestAssert.False(Fight(windup: true, attacking: 77).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "not during the wind-up");
        TestAssert.False(Fight(windup: false, attacking: 0).Any(a => a is { Kind: BrainActionKind.Cast, Slot: 0 }), "not before an attack on it");
    }

    [Check("brain.champion-only-spell-not-cast-at-monsters")]
    public static void ChampionOnlySpellIsNotCastAtMonsters()
    {
        // Game d3577fd9: jungler Nasus's Wither refused 111 times, "cannot target that unit".
        const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
        var cast = typeof(UtilityBrain).GetMethod("CastSpells", Hidden)!;
        UnitView Monster(uint id) => new()
        {
            Id = id, Kind = UnitKind.Monster, Team = Team.Neutral, Position = new Position2(3200, 0), Health = 800, MaxHealth = 800,
            HealthAtAttack = 800, Radius = 80, Targetable = true,
        };
        bool Casts(UtilityBrain brain, SpellView spell, UnitView monster, double time = 600.0)
        {
            var o = Lane(hp: 0.9, at: 3000);
            o.Time = time;
            o.Self.Spells[1] = spell;
            var acts = new List<BrainAction>();
            cast.Invoke(brain, [o, acts, monster]);
            return acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 1 });
        }
        var wither = new SpellView { Slot = 1, Name = "Wither", Rank = 1, Ready = true, Targeting = 1, Range = 600, Flags = 0x400 | 0x10000 };
        TestAssert.False(Casts(new UtilityBrain(0, NoHand), wither, Monster(500)), "a spell for champions only is not cast at a monster");
        var nuke = new SpellView { Slot = 1, Name = "TestNuke", Rank = 1, Ready = true, Targeting = 1, Range = 600, Flags = 0x400 | 0x8000 | 0x10000,
                                   Facts = new SpellFacts { Damage = 100 } };
        TestAssert.True(Casts(new UtilityBrain(0, NoHand), nuke, Monster(500)), "a spell that reaches monsters is");
        // Refused three times on monsters (its data said otherwise): the brain keeps it for champions for the rest of the game.
        var brain = new UtilityBrain(0, NoHand);
        for (var k = 0; k < 3; k++)
        {
            var o = Lane(hp: 0.9, at: 3000);
            o.Time = 600.0 + 3.0 * k;
            o.Self.Spells[1] = nuke;
            o.Results.Add(new BrainActionResult(BrainAction.Cast(1, new Position2(3200, 0), 500u + (uint)k), false));
            Run(brain, o);
        }
        TestAssert.False(Casts(brain, nuke, Monster(600), time: 700.0), "after three refusals on monsters, not at a new one");
    }

    [Check("brain.one-sight-ward-in-the-bag")]
    public static void OneSightWardInTheBag()
    {
        // Game d3577fd9: Karma and Soraka kept two Sight Wards each (two slots of six).
        var shop = new FakeShop(); shop.Items[2044] = (75, []);
        var o = Rift(hp: 1.0, at: 0);
        o.Time = 400.0;
        o.Self.Unit.Position = o.OwnFountain;
        o.Self.CanShop = true;
        o.Self.Gold = 200;
        o.Self.Class = ChampionClass.Support;
        o.Shop = shop;
        o.Brush = [[new Position2(5000, 500), new Position2(5050, 550)]];
        o.Self.Items[1] = 2044;
        TestAssert.False(Run(new UtilityBrain(0, NoHand), o).Contains(BrainAction.Buy(2044)), "a support with a ward in its bag buys no second one");
        o.Self.Items[1] = 0;
        TestAssert.True(Run(new UtilityBrain(0, NoHand), o).Contains(BrainAction.Buy(2044)), "it buys one when it has none");
    }

    // --- Amber Classic, 19 December 2026: summoner spells review ---

    /// <summary>CastSummoners alone, on the option given (Group, Retreat, Allin, ...).</summary>
    private static List<BrainAction> Summoners(Observation o, string option = "Group")
    {
        var brain = new UtilityBrain(0, NoHand);
        var field = typeof(UtilityBrain).GetField("_option", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        field.SetValue(brain, Enum.Parse(field.FieldType, option));
        var acts = new List<BrainAction>();
        typeof(UtilityBrain).GetMethod("CastSummoners", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(brain, [o, acts]);
        return acts;
    }

    private static Observation WithSummoner(string name, double hp = 1.0, double range = 0.0)
    {
        var o = Lane(hp, at: 4500);
        o.Self.Summoners[0].Name = name;
        o.Self.Summoners[0].Ready = true;
        o.Self.Summoners[0].Range = range;
        return o;
    }

    [Check("brain.summoners-cleanse-what-it-removes")]
    public static void CleanseOnlyOnWhatItRemoves()
    {
        static Observation Held(double hard, double soft, double hp = 0.8)
        {
            var o = WithSummoner("SummonerBoost", hp);
            o.Enemies.Add(Hero(77, 4900, health: 600));
            o.Self.CleanseHard = hard;
            o.Self.CleanseSoft = soft;
            return o;
        }
        var suppressed = Held(0.0, 0.0);
        suppressed.Self.Unit.Immobile = true;
        TestAssert.False(Summoners(suppressed).Any(), "held by what Cleanse does not remove (a suppression, a knock-up): no Cleanse");
        TestAssert.True(Summoners(Held(1.0, 0.0)).Any(a => a is { Kind: BrainActionKind.Summoner, Slot: 0 }), "a stun with a second left: Cleanse");
        TestAssert.False(Summoners(Held(0.3, 0.0)).Any(), "a stun about to end: no Cleanse");
        TestAssert.True(Summoners(Held(0.0, 2.0, hp: 0.4), "Retreat").Any(), "slowed on a retreat, below half health: Cleanse");
        TestAssert.False(Summoners(Held(0.0, 2.0, hp: 0.4)).Any(), "slowed out of a retreat: no Cleanse");
    }

    [Check("brain.summoners-heal-reach-is-600")]
    public static void HealReachesAnAllyWithinSixHundred()
    {
        static Observation At(double gap)
        {
            var o = WithSummoner("SummonerHeal");
            o.Allies.Add(Ally(60, 4500 + gap, 0, health: 100));
            o.Enemies.Add(Hero(77, 4500 + gap + 400, health: 600));
            return o;
        }
        TestAssert.True(Summoners(At(500)).Any(a => a.Kind == BrainActionKind.Summoner), "an ally at 500 under a quarter of its health: Heal");
        TestAssert.False(Summoners(At(700)).Any(), "an ally at 700 is out of Heal's 600");
    }

    [Check("brain.summoners-heal-before-a-burst")]
    public static void HealBeforeABurstUnderHalfHealth()
    {
        var o = WithSummoner("SummonerHeal", hp: 0.45);
        var e = Hero(77, 4800, health: 600);
        e.AttackDamage = 400;
        e.AttackTarget = Me;
        o.Enemies.Add(e);
        TestAssert.True(Summoners(o).Any(a => a.Kind == BrainActionKind.Summoner), "45% health, the danger in reach covers it: Heal");
        var full = WithSummoner("SummonerHeal", hp: 0.9);
        full.Enemies.Add(e);
        TestAssert.False(Summoners(full).Any(), "90% health: no Heal");
    }

    [Check("brain.summoners-no-second-ignite")]
    public static void NoIgniteOnABurningHero()
    {
        var o = WithSummoner("SummonerDot");
        var e = Hero(77, 4900, health: 60);
        o.Enemies.Add(e);
        TestAssert.True(Summoners(o).Any(a => a is { Kind: BrainActionKind.Summoner, Target: 77 }), "a low hero: Ignite");
        e.Buffs.Add("SummonerDot");
        TestAssert.False(Summoners(o).Any(), "the same hero already burning: no second Ignite");
    }

    [Check("brain.summoners-exhaust-reach-and-peel")]
    public static void ExhaustInItsReachOnTheAttackerOfAHurtAlly()
    {
        static Observation At(double gap)
        {
            var o = WithSummoner("SummonerExhaust", range: 550.0);
            var ally = Ally(60, 4400, 0, health: 200);
            o.Allies.Add(ally);
            var e = Hero(77, 4500 + gap, health: 600);
            e.AttackTarget = 60;
            o.Enemies.Add(e);
            return o;
        }
        TestAssert.True(Summoners(At(500)).Any(a => a is { Kind: BrainActionKind.Summoner, Target: 77 }), "the attacker of an ally at a third of its health, at 500: Exhaust");
        TestAssert.False(Summoners(At(600)).Any(), "at 600: out of the server's 550");
    }

    [Check("brain.summoners-smite-steals-dragon")]
    public static void SmiteTakesADragonItKills()
    {
        static Observation Dragon(double health)
        {
            var o = WithSummoner("SummonerSmite", range: 625.0);
            o.Self.Unit.Level = 4;
            o.DragonCamp = 6;
            o.Monsters.Add(new UnitView
            {
                Id = 600, Kind = UnitKind.Monster, Team = Team.Neutral, Lane = 6, Position = new Position2(5000, 0), Health = health, MaxHealth = 3000,
                HealthAtAttack = health, Radius = 100,
            });
            return o;
        }
        // In a fight on the pit (the trip's contest), not on its own camp trip: 420 + 25 x 4 = 520.
        TestAssert.True(Summoners(Dragon(500), "Allin").Any(a => a is { Kind: BrainActionKind.Summoner, Target: 600 }), "Dragon at 500: Smite");
        TestAssert.False(Summoners(Dragon(600), "Allin").Any(), "Dragon at 600: Smite does not kill it");
    }

    [Check("brain.summoners-on-the-walk-home")]
    public static void SummonersOnTheWalkHome()
    {
        var o = WithSummoner("SummonerHeal", hp: 0.2);
        var e = Hero(77, 4800, health: 600);
        e.AttackTarget = Me;
        o.Enemies.Add(e);
        var brain = new UtilityBrain(0, NoHand);
        var acts = Run(brain, o);
        TestAssert.True(acts.Any(a => a is { Kind: BrainActionKind.Summoner, Slot: 0 }), $"Heal on the walk home ({brain.Task}: {string.Join(" ", acts)})");
        TestAssert.True(acts.FindIndex(a => a.Kind == BrainActionKind.Summoner) < Math.Max(0, acts.FindIndex(a => a.Kind == BrainActionKind.Move)) ||
            !acts.Any(a => a.Kind == BrainActionKind.Move), "the cast before the walk's move");
    }

    [Check("brain.nasus-learns-siphoning-strike-first")]
    public static void NasusLearnsSiphoningStrikeFirst()
    {
        var o = Lane(1.0, at: 4500);
        o.Self.Champion = "Nasus";
        o.Self.SkillPoints = 1;
        var names = new[] { "SiphoningStrikeNew", "Wither", "SpiritFire", "GodofDeath" };
        foreach (var sp in o.Self.Spells)
        {
            sp.Name = names[sp.Slot];
            sp.Rank = 0;
            sp.Upgradeable = sp.Slot != 3;
            sp.Flags = sp.Slot == 0 ? 0x50804 : 0x400;
            sp.Rank1Cooldown = sp.Slot == 0 ? 8 : 12;
        }
        var first = Run(new UtilityBrain(0, NoHand), o).FirstOrDefault(a => a.Kind == BrainActionKind.Upgrade);
        TestAssert.Equal(0, first.Slot, "Siphoning Strike first");
        o.Self.Spells[0].Rank = 1;
        o.Self.Spells[1].Rank = 1;
        o.Self.Spells[2].Rank = 1;
        var next = Run(new UtilityBrain(0, NoHand), o).FirstOrDefault(a => a.Kind == BrainActionKind.Upgrade);
        TestAssert.Equal(0, next.Slot, "and ranked first");
    }

    [Check("brain.jungler-first-spell")]
    public static void JunglerLearnsItsCampSpellFirst()
    {
        // The 1.0.0.132 names, flags and first-rank cooldowns the server's data gives (headless dump, 19 December 2026).
        static int First(string champion, (string Name, int Flags, double Cooldown)[] kit, int level = 1, bool jungler = true)
        {
            var o = Lane(1.0, at: 4500);
            o.Self.Champion = champion;
            o.Self.Unit.Level = level;
            o.Jungler = jungler;
            o.Self.SkillPoints = 1;
            foreach (var sp in o.Self.Spells)
            {
                (sp.Name, sp.Flags, sp.Rank1Cooldown) = kit[sp.Slot];
                sp.Rank = 0;
                sp.Upgradeable = sp.Slot != 3 || champion == "Udyr" || level >= 6;
            }
            return Run(new UtilityBrain(0, NoHand), o).FirstOrDefault(a => a.Kind == BrainActionKind.Upgrade).Slot;
        }
        TestAssert.Equal(0, First("Udyr", [("UdyrTigerStance", 0x1C404, 6), ("UdyrTurtleStance", 0x1C404, 6), ("UdyrBearStance", 0x1C404, 6),
            ("UdyrPhoenixStance", 0x1C404, 6)]), "Udyr: Tiger Stance, not Phoenix taken for an ultimate");
        TestAssert.Equal(1, First("Amumu", [("BandageToss", 0x5C400, 16), ("AuraofDespair", 0x50814, 1), ("Tantrum", 0x1C400, 10),
            ("CurseoftheSadMummy", 0x1C400, 170)]), "Amumu: Despair");
        TestAssert.Equal(0, First("Warwick", [("HungeringStrike", 0x1C400, 10), ("HuntersCall", 0x10804, 24), ("BloodScent", 0x10404, 0),
            ("InfiniteDuress", 0x10404, 90)]), "Warwick: Hungering Strike, not Blood Scent");
        TestAssert.Equal(0, First("Nunu", [("Consume", 0xC400, 18), ("BloodBoil", 0x18804, 15), ("IceBlast", 0x1E400, 6),
            ("AbsoluteZero", 0x1C400, 150)]), "Nunu: Consume");
        TestAssert.Equal(0, First("LeeSin", [("BlindMonkQOne", 0x1C400, 11), ("BlindMonkWOne", 0x4018804, 8), ("BlindMonkEOne", 0x5C400, 10),
            ("BlindMonkRKick", 0x10400, 0)]), "Lee Sin: Sonic Wave");
        TestAssert.Equal(2, First("Nunu", [("Consume", 0xC400, 18), ("BloodBoil", 0x18804, 15), ("IceBlast", 0x1E400, 6),
            ("AbsoluteZero", 0x1C400, 150)], jungler: false), "a laning Nunu keeps the generic order (Ice Blast)");
        TestAssert.Equal(3, First("Amumu", [("BandageToss", 0x5C400, 16), ("AuraofDespair", 0x50814, 1), ("Tantrum", 0x1C400, 10),
            ("CurseoftheSadMummy", 0x1C400, 170)], level: 6), "level 6: the ultimate first");
    }

    // --- 22 December 2026: camps lost from sight, the standing hand, last hits kept for ---

    [Check("brain.utility-camp-out-of-sight-stays-up")]
    public static void CampOutOfSightStaysUp()
    {
        double Marked(double backAt)
        {
            var b = new UtilityBrain(0, BotTuning.Normal with { FullClear = false, Human = false });
            Observation Wood(double time, bool seen)
            {
                var o = Rift(hp: 1.0, at: 1000);
                o.Time = time; o.Jungler = true; o.Self.Unit.MoveSpeed = 340; o.Self.Unit.Level = 6;
                o.Camps.Add(new CampView { Index = 2, Position = new Position2(2000, -3000), Own = true, RespawnDelay = 60, Timed = true, BackAt = seen ? 0.0 : backAt });
                o.Self.Unit.Position = new Position2(1000, -3000);
                o.Walkable = p => p.X < 1300 || p.X > 1500;
                if (seen) o.Monsters.Add(Camp(530, 2, 2000, -3000));
                return o;
            }
            Run(b, Wood(300, true));
            Run(b, Wood(301, false));
            var marks = (Dictionary<int, double>)typeof(UtilityBrain).GetField("_checkedUntil",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(b)!;
            return marks.TryGetValue(2, out var until) ? until : 0.0;
        }
        TestAssert.Equal(0.0, Marked(0.0), "a camp that only left its sight behind a wall is still up");
        TestAssert.Equal(360.5, Marked(360.5), "a camp its team saw fall is back at the known time");
    }

    [Check("brain.hand-walks-on-after-a-short-walk")]
    public static void HandWalksOnAfterAShortWalk()
    {
        // Each click's walk is over at once (no path): the longest time between two clicks is the time it stands.
        var longest = 0.0;
        for (uint seed = 0; seed < 40; seed++)
        {
            var walker = new UtilityBrain(seed, Exact with { Human = true });
            var last = -1.0;
            for (var tick = 0; tick < 200; tick++)
            {
                var o = Rift(hp: 1.0, at: 1000);
                o.Time = 300.0 + 0.1 * tick;
                o.Minions.Clear();
                o.Minions.Add(Minion(10, Team.Order, 6000));
                o.Minions.Add(Minion(11, Team.Chaos, 6500));
                if (!Run(walker, o).Any(a => a.Kind == BrainActionKind.Move)) continue;
                if (last >= 0.0) longest = Math.Max(longest, o.Time - last);
                last = o.Time;
            }
            TestAssert.True(last > 319.0, $"seed {seed} still clicks");
        }
        TestAssert.True(longest <= 0.55, $"it stands at most the hand's gap ({longest:0.00} s)");
    }

    [Check("brain.utility-last-hit-looks-ahead")]
    public static void LanerKeepsItsSwingForTheLastHit()
    {
        // The lane hero hits for 50; its next swing is 1.5 s after this one.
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
}

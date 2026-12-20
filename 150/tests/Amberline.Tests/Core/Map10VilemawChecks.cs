using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
using Amberline.Network.Sessions;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Neutral;
using Amberline.Simulation.Spells;

namespace Amberline.Tests;

/// <summary>
/// 150 Forêt Torturée: Vilemaw (TT_Spiderboss) fights with the spells written for 1.0.0.150 (150/scripts; the 1.0.0.150 client ships its
/// scripts with their preloads only). In a map 10 match, Vilemaw is spawned by the Map10 camp 7 and bound to CharScriptTT_Spiderboss as
/// production binds it; a hit wakes its rotation (TT_ActionTimer / TT_ActionTimer2). Webbing (TT_SpiderbossAttack) at range adds four stacks
/// of Corrosion, Vile Sting (TT_SpiderbossAttack2 / 3) within reach one, the Vortex (TT_SpiderbossVortex) stuns and reels in the units of its
/// cone for the record's ChannelDuration, the Smash's slam (TT_SpiderbossSmashCaster) adds fifteen (LoL wiki, page Vilemaw, October 2012).
/// </summary>
public static class Map10VilemawChecks
{
    private const string Corrosion = "TT_SpiderbossAttackDebuff";

    [Check("map10.vilemaw-webbing-and-vile-sting", Serial = true, TimeoutSeconds = 300)] // Serial: the match reads the process's map.
    public static void WebbingAtRangeAndVileStingWithinReach()
    {
        using var lair = Lair.Open();
        var (vilemaw, hero, other) = (lair.Vilemaw, lair.Order, lair.Chaos);
        // The two specials wait (their cooldown buffs are up), so the rotation only attacks.
        lair.Runtime.SpellBuffs.Add(vilemaw, "TT_SpiderbossVortexCD", BuffType.Internal, 100.0, vilemaw.NetId);
        lair.Runtime.SpellBuffs.Add(vilemaw, "TT_SpiderbossSmashCD", BuffType.Internal, 100.0, vilemaw.NetId);
        lair.Place(other, 0.0, 3000.0); // far out of the lair
        lair.Place(hero, 0.0, Gap(vilemaw, hero, 800.0)); // 800 between the bodies: Webbing
        var health = hero.Health;
        lair.Wake(hero);
        var timeline = lair.RunUntil(4.0, () => Stacks(hero) > 0);
        TestAssert.Equal(4, Stacks(hero), "Webbing adds four stacks of Corrosion; " + timeline);
        TestAssert.True(hero.Health < health, "Webbing hits");
        TestAssert.False(Has(hero, "TT_SpiderbossVortexStun"), "no Vortex while its cooldown buff is up");
        TestAssert.Equal(1, lair.Casts("TT_SpiderbossAttack"), "the stacks come from Vilemaw's Webbing (Data*Spell4), cast at the champion");
        TestAssert.Equal(0, lair.Casts("TT_SpiderbossAttack2") + lair.Casts("TT_SpiderbossAttack3"), "no Vile Sting at range");

        // Within reach (200 between the bodies): each Vile Sting adds one stack.
        lair.Place(hero, 0.0, Gap(vilemaw, hero, 200.0));
        var before = Stacks(hero);
        timeline = lair.RunUntil(4.0, () => Stacks(hero) > before);
        TestAssert.Equal(before + 1, Stacks(hero), "a Vile Sting adds one stack; " + timeline);
        before = Stacks(hero);
        timeline = lair.RunUntil(4.0, () => Stacks(hero) > before);
        TestAssert.Equal(before + 1, Stacks(hero), "the next Vile Sting adds one more; " + timeline);
        TestAssert.Equal(2, lair.Casts("TT_SpiderbossAttack2") + lair.Casts("TT_SpiderbossAttack3"),
            "the two stacks come from two Vile Stings (TT_SpiderbossAttack2 or 3, Data*Spell3 and Spell2)");
        TestAssert.Equal(1, lair.Casts("TT_SpiderbossAttack"), "no Webbing within reach");
        TestAssert.Equal(0, lair.Failures.Count, "no script failure: " + string.Join("; ", lair.Failures));
    }

    // The 1.0.0.150 stub CharScriptTT_Spiderboss preloads ResistantSkinDragon: Vilemaw wears the Dragon's resistant skin, so Syndra's
    // Force of Will does not seize it (owner, 20 December 2026: "Syndra can grab the epic monsters (Vilemaw / Nashor)").
    [Check("map10.vilemaw-wears-the-dragons-skin-and-is-not-seized", Serial = true, TimeoutSeconds = 300)]
    public static void VilemawWearsTheDragonsSkin()
    {
        using var lair = Lair.Open("Syndra");
        var (vilemaw, syndra) = (lair.Vilemaw, lair.Order);
        TestAssert.True(vilemaw.Buffs.Any(state => string.Equals(state.Name, "ResistantSkinDragon", StringComparison.OrdinalIgnoreCase) &&
            state.CasterNetId == vilemaw.NetId), "Vilemaw carries its own ResistantSkinDragon");
        lair.Place(syndra, 0.0, Gap(vilemaw, syndra, 300.0));
        lair.Place(lair.Chaos, 0.0, 4000.0);
        for (var slot = 0; slot < 4; slot++) syndra.SpellRanks[slot] = 1;
        syndra.Mana = syndra.MaxMana;
        var at = vilemaw.Position;
        var point = new Position3(at.X, 0.0, at.Z);
        var spells = lair.Runtime.Spells;
        spells.HandleCastRequest(syndra, new SpellCastRequest(1, false, point, point, vilemaw.NetId), spells.CurrentTime);
        lair.RunUntil(0.3, () => false);
        TestAssert.False(Has(vilemaw, "SyndraWBuff"), "Vilemaw is not seized");
        TestAssert.False(Has(syndra, "SyndraWTooltip"), "Syndra holds nothing");
        TestAssert.Near(at.X, vilemaw.Position.X, 1.0, "Vilemaw has not moved");
        TestAssert.Equal(0, lair.Failures.Count, "no script failure: " + string.Join("; ", lair.Failures));
    }

    [Check("map10.vilemaw-vortex-pulls-the-cone-then-smash", Serial = true, TimeoutSeconds = 300)]
    public static void VortexPullsTheConeThenSmash()
    {
        using var lair = Lair.Open();
        var (vilemaw, hero, other) = (lair.Vilemaw, lair.Order, lair.Chaos);
        lair.Place(hero, 0.0, Gap(vilemaw, hero, 700.0)); // in front, the closest champion: the Vortex's target
        lair.Place(other, 75.0, Gap(vilemaw, other, 900.0)); // to the side, farther, outside the cone
        lair.Wake(hero);
        var timeline = lair.RunUntil(4.0, () => Has(hero, "TT_SpiderbossVortexStun"));
        TestAssert.True(Has(hero, "TT_SpiderbossVortexStun"), "the Vortex reels in its target; " + timeline);
        var reelStart = lair.Runtime.World.Clock.Now();
        var otherStart = other.Position;
        TestAssert.True(hero.Buffs.Any(buff => buff.Name == "TT_SpiderbossVortexStun" && buff.Type == BuffType.Stun), "the reel stuns");
        TestAssert.True(Has(vilemaw, "TT_SpiderbossVortexCD"), "the Vortex starts its cooldown buff");
        TestAssert.Equal(1, lair.Casts("TT_SpiderbossVortex"), "the reel comes from Vilemaw's Vortex (Data*Spell1), cast at the champion");
        TestAssert.False(Has(other, "TT_SpiderbossVortexStun"), "a champion behind Vilemaw is outside the cone");
        lair.RunUntil(2.0, () => !Has(hero, "TT_SpiderbossVortexStun"));
        TestAssert.Near(1.4, lair.Runtime.World.Clock.Now() - reelStart, 0.1, "the reel lasts the record's ChannelDuration (1.4 s)");
        var gap = Distance(hero.Position, vilemaw.Position) - hero.CombatRadius - vilemaw.CombatRadius;
        TestAssert.True(gap < 100.0, $"the reel pulls the target to Vilemaw (gap {gap:0.0} between the bodies)");
        TestAssert.Near(Distance(otherStart, other.Position), 0.0, 1e-6, "the champion outside the cone stays");

        // The pulled champion is now within reach: the Smash's slam lands where it stood and adds fifteen stacks.
        var before = Stacks(hero);
        timeline = lair.RunUntil(5.0, () => Stacks(hero) >= before + 15);
        TestAssert.True(Has(vilemaw, "TT_SpiderbossSmashCD"), "the Smash starts its cooldown buff; " + timeline);
        TestAssert.True(Stacks(hero) - before >= 15, "the slam adds fifteen stacks of Corrosion; " + timeline);
        TestAssert.Equal(0, lair.Failures.Count, "no script failure: " + string.Join("; ", lair.Failures));
    }

    private static double Distance(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    /// <summary>The centre distance at which <paramref name="gap"/> units separate the two bodies.</summary>
    private static double Gap(Entity a, Entity b, double gap) => gap + a.CombatRadius + b.CombatRadius;

    private static bool Has(Entity unit, string buff) => unit.Buffs.Any(state => string.Equals(state.Name, buff, StringComparison.OrdinalIgnoreCase));

    /// <summary>The champion's Corrosion stacks (one buff state, or one per stack).</summary>
    private static int Stacks(Entity unit)
    {
        var states = unit.Buffs.Where(state => state.Name == Corrosion).ToList();
        return states.Count == 0 ? 0 : states.Count == 1 ? states[0].Stacks : states.Count;
    }

    private sealed class Lair : IDisposable
    {
        private const double Step = 1.0 / 30.0;

        private Lair(MatchRuntime runtime, Entity vilemaw, Entity order, Entity chaos)
        {
            Runtime = runtime;
            Vilemaw = vilemaw;
            Order = order;
            Chaos = chaos;
            _front = vilemaw.Facing;
        }

        private readonly Position2 _front;
        private readonly Capture _capture = new();

        public MatchRuntime Runtime { get; }
        public Entity Vilemaw { get; }
        public Entity Order { get; }
        public Entity Chaos { get; }
        public IReadOnlyList<string> Failures => Runtime.Spells.UnitScripts!.ScriptFailures.Select(failure => failure.ToString()!).ToList();

        public static Lair Open(string orderChampion = "Annie")
        {
            var map10 = GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012);
            GameData.ConfigureDefault(map10);
            SessionParticipantDefinition[] roster =
            [
                new(1, 0, "Order", orderChampion, Team.Order), new(2, 1, "Chaos", "Annie", Team.Chaos),
            ];
            var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(map10), GameData.Default,
                readySettleSeconds: 0.0, roster: roster, mapId: GameMaps.TwistedTreeline2012);
            runtime.World.Clock.SetVirtual(0.0);
            runtime.Session.CreateWorld();
            for (var index = 0; index < roster.Length; index++)
            {
                var connection = 100L + index;
                TestAssert.True(runtime.Session.Authenticate(connection, runtime.Session.BuildKeyCheck(roster[index].PlayerId)) is not null, "authenticate");
                runtime.Session.Spawn(connection);
                TestAssert.True(runtime.Session.MarkReady(connection), "ready");
            }
            runtime.Session.RunSchedulers();
            TestAssert.True(runtime.Session.Started, "the map 10 match starts");

            // Camp 7 (Vilemaw) of the Map10 NeutralMinionSpawn, bound to its character script as production binds every camp member.
            var grid = runtime.Navigation;
            var sink = new ProtocolNeutralPacketSink(packet => runtime.Delivery.Enqueue(packet), runtime.SyncIds, runtime.World.Allocate,
                new NavigationBounds(grid.MinX, grid.MaxX, grid.MinZ, grid.MaxZ), (x, z) => grid.HeightAt(new Position2(x, z)));
            var scheduler = new JungleScheduler(runtime.World, runtime.GameData, sink, [7], grid);
            scheduler.BindUnitCharacter = (unit, character) => runtime.Spells.UnitScripts!.BindUnit(unit, character);
            scheduler.Start(0.0);
            scheduler.Tick(600.5);
            var vilemaw = scheduler.MembersForCamp(7).Single().Entity;
            TestAssert.Equal("TT_Spiderboss", vilemaw.Name, "Vilemaw at 10:00");
            vilemaw.Created = true;
            var heroes = runtime.Session.Participants.Select(participant => participant.Hero!).ToList();
            foreach (var hero in heroes)
            {
                hero.HeroAutoAcquire = false;
                runtime.Buffs.AddBuff(hero, "VilemawCheckHealth", BuffType.CombatEnhancer, 600, hero.NetId, new BuffPayload { MaxHp = 20000 });
                hero.Health = hero.MaxHealth;
            }
            var lair = new Lair(runtime, vilemaw, heroes.Single(hero => hero.Team == Team.Order), heroes.Single(hero => hero.Team == Team.Chaos));
            // The Order champion's client: Vilemaw's casts reach it as cast answers (0xBD) naming the spell.
            var observer = new ReplicationObserver(1, Team.Order, lair.Order.NetId, lair._capture, ready: true);
            runtime.Delivery.AddObserver(observer);
            observer.View.Known.Add(vilemaw.NetId);
            observer.View.Visible.Add(vilemaw.NetId);
            return lair;
        }

        /// <summary>Puts <paramref name="hero"/> <paramref name="distance"/> from Vilemaw's centre, <paramref name="degrees"/> off the way Vilemaw
        /// faces from its spawn (its camp's face position: out of the lair).</summary>
        public void Place(Entity hero, double degrees, double distance)
        {
            var angle = Math.Atan2(_front.Z, _front.X) + degrees * Math.PI / 180.0;
            hero.Position = new Position2(Vilemaw.Position.X + Math.Cos(angle) * distance, Vilemaw.Position.Z + Math.Sin(angle) * distance);
        }

        /// <summary>How many cast answers (0xBD) of Vilemaw naming <paramref name="spell"/> the Order client got.</summary>
        public int Casts(string spell)
        {
            var hash = SpellSystem.ProtocolHash(spell);
            return _capture.Packets.Select(packet => packet.Plaintext.ToArray()).Count(bytes => bytes.Length > 60 &&
                bytes[0] == SpellPackets.CastSpellAnswerOpcode && BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(1)) == Vilemaw.NetId &&
                BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(11)) == hash);
        }

        /// <summary>The champion's hit wakes Vilemaw (CharOnPreDamage starts the rotation).</summary>
        public void Wake(Entity hero) =>
            TestAssert.True(Runtime.Combat.ApplyHit(hero.NetId, Vilemaw.NetId, 1.0, DamageType.Physical, DamageSourceKind.Basic), "the hit lands on Vilemaw");

        /// <summary>Runs the match until <paramref name="done"/> or <paramref name="seconds"/>; returns what happened, for the messages.</summary>
        public string RunUntil(double seconds, Func<bool> done)
        {
            var log = new List<string>();
            var end = Runtime.World.Clock.Now() + seconds;
            var last = "";
            while (Runtime.World.Clock.Now() < end && !done())
            {
                Runtime.Tick(Step);
                var state = string.Join(",", Vilemaw.Buffs.Where(buff => buff.Name.StartsWith("TT_", StringComparison.Ordinal)).Select(buff => buff.Name)) +
                            " | " + Order.Health.ToString("0") + " at " + Distance(Order.Position, Vilemaw.Position).ToString("0") + " | " +
                            string.Join(",", Order.Buffs.Where(buff => buff.Name.StartsWith("TT_", StringComparison.Ordinal) || buff.Type == BuffType.Stun)
                                .Select(buff => buff.Name + "x" + buff.Stacks)) + " | " +
                            string.Join(",", Runtime.Spells.UnitScripts!.LiveMissiles.Select(missile => missile.SpellName)) + " | other " +
                            Distance(Chaos.Position, Vilemaw.Position).ToString("0") + " " + string.Join(",", Chaos.Buffs.Where(buff =>
                                buff.Name.StartsWith("TT_", StringComparison.Ordinal)).Select(buff => buff.Name));
                if (state != last) log.Add($"{Runtime.World.Clock.Now():0.00}: {state}");
                last = state;
            }
            return string.Join(" / ", log.TakeLast(12));
        }

        public void Dispose()
        {
            Runtime.World.Clock.UseReal();
            Runtime.Dispose();
            GameData.ConfigureDefault(GameDataPaths.Default);
        }
    }

    private sealed class Capture : IReplicationTransport
    {
        public List<PlaintextPacket> Packets { get; } = [];
        public void Send(PlaintextPacket packet) => Packets.Add(packet);
    }
}

using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
using Amberline.Network.Sessions;
using Amberline.Simulation.Maps;
using Amberline.Simulation.Spells;

namespace Amberline.Tests;

/// <summary>
/// What a client of the new Twisted Treeline (map 10) receives, through the production composition and the client's replication store: the
/// altar meter at every server step of a capture, and the speed shrine's buff renewed without re-lighting its client-drawn effect.
/// </summary>
public static class Map10TreelineWireChecks
{
    private sealed class Tap(MatchRuntime runtime, SessionParticipant seat, List<(double At, byte[] Bytes)> sent) : IReplicationTransport
    {
        public void Send(PlaintextPacket packet)
        {
            if (seat.View.Store.Process(packet, seat.Hero?.NetId ?? 0) is not { } processed) return;
            sent.Add((runtime.World.Clock.Now(), processed.Plaintext.ToArray()));
        }
    }

    [Check("map10.altar-meter-and-shrine-wire", Serial = true, TimeoutSeconds = 300)] // Serial: the match reads the process's map.
    public static void AltarMeterAndShrineWire()
    {
        var map10 = GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012);
        GameData.ConfigureDefault(map10);
        try
        {
            SessionParticipantDefinition[] roster = [new(1, 0, "Order", "Annie", Team.Order), new(2, 1, "Chaos", "Annie", Team.Chaos)];
            using var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(map10), GameData.Default,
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
            var sent = new List<(double At, byte[] Bytes)>();
            var seat = runtime.Session.Participants[0];
            runtime.Delivery.AddObserver(MatchRuntimeNetwork.NewObserver(runtime, seat, new Tap(runtime, seat, sent)));
            var script = (runtime.Dependencies.Simulation as ProductionSimulationDriver)?.MapScript?.Target as TwistedTreelineScript;
            TestAssert.True(script is not null, "map 10 runs TwistedTreelineScript");
            var hero = seat.Hero!;
            const double step = 1.0 / 30.0;
            double Now() => runtime.Combat.CurrentTime;
            while (Now() < TwistedTreelineScript.AltarUnlockSeconds - 2.0) runtime.Tick(step);

            // An 8 s capture of the West altar: its mana (the meter) reaches the client at every server step, rising each time.
            var west = script!.Altars[0];
            var from = sent.Count;
            while (west.Owner != Team.Order && Now() < TwistedTreelineScript.AltarUnlockSeconds + 12.0)
            {
                hero.Position = TwistedTreelineScript.WestAltar;
                runtime.Tick(step);
            }
            TestAssert.Equal(Team.Order, west.Owner, "Order takes the West altar");

            // The altars' buffs as Riot's server sent them (1.0.0.151 Twisted Treeline replays 0b45a6be, 6204835c, 8c52f4f3): the capture's
            // TreelineLanternCap hidden and cast by the altar, the tier buff shown and cast by its holder, both under [Character]TT_Buffplat_L00.
            var ofCapture = sent.Skip(from).Select(packet => packet.Bytes).ToList();
            var capAdd = ofCapture.FirstOrDefault(bytes => IsAddOf(bytes, hero.NetId, "TreelineLanternCap"));
            TestAssert.True(capAdd is not null, "the capturing champion gets TreelineLanternCap");
            TestAssert.Equal(1, (int)capAdd![8], "TreelineLanternCap is hidden (no icon in the buff bar)");
            TestAssert.Equal(west.Unit!.NetId, BinaryPrimitives.ReadUInt32LittleEndian(capAdd.AsSpan(21)), "TreelineLanternCap is cast by the altar");
            var tierAdd = ofCapture.FirstOrDefault(bytes => IsAddOf(bytes, hero.NetId, "TreelineMasterBuffT1Left"));
            TestAssert.True(tierAdd is not null, "Order gets TreelineMasterBuffT1Left");
            TestAssert.Equal(0, (int)tierAdd![8], "the tier buff is shown");
            TestAssert.Equal(hero.NetId, BinaryPrimitives.ReadUInt32LittleEndian(tierAdd.AsSpan(21)), "the tier buff is cast by its holder");
            var sink = runtime.Spells.Effects as ProtocolSpellEffectSink;
            TestAssert.True(sink is not null, "the production match sends effects through ProtocolSpellEffectSink");
            var altarPackage = Patch150Wire.CharacterPackageHash("TT_Buffplat_L", 0);
            TestAssert.Equal(altarPackage, sink!.BuffPackageOf(hero.NetId, capAdd[5]), "TreelineLanternCap goes under [Character]TT_Buffplat_L00");
            TestAssert.Equal(altarPackage, sink.BuffPackageOf(hero.NetId, tierAdd[5]), "the tier buff goes under [Character]TT_Buffplat_L00");
            var meter = sent.Skip(from).Where(packet => IsManaOf(packet.Bytes, west.Unit!.NetId))
                .Select(packet => (packet.At, Mana: BinaryPrimitives.ReadSingleLittleEndian(packet.Bytes.AsSpan(19)))).ToList();
            var rising = meter.TakeWhile(update => update.Mana > 40000f).ToList();
            TestAssert.True(rising.Count >= 200, $"the meter reaches the client at every step of the 8 s capture ({rising.Count} updates)");
            var widest = rising.Zip(rising.Skip(1), (a, b) => b.At - a.At).Max();
            TestAssert.True(widest < 0.05, $"no gap longer than a server step between two meter updates ({widest:0.000} s)");
            TestAssert.True(rising.Zip(rising.Skip(1), (a, b) => b.Mana > a.Mana).All(up => up), "an Order capture only fills the meter");
            TestAssert.Near(60000.0, rising[^1].Mana, 1e-3, "the meter ends full");
            TestAssert.Near(40000.0, meter[^1].Mana, 1e-3, "then rests again");

            // The speed shrine: one add of TT_SpeedShrine_Buff, then its half-second renewals as NpcBuffUpdateCount (0x1F), which leaves the
            // client's tt_speedshrine_buf.troy (the buff's AutoBuffActivateEffect) lit; a 0x32 would re-light it at each renewal.
            hero.Position = new Position2(3000.0, 7000.0);
            for (var tick = 0; tick < 30; tick++) runtime.Tick(step);
            from = sent.Count;
            var until = Now() + 3.0;
            while (Now() < until)
            {
                hero.Position = TwistedTreelineScript.SpeedShrine;
                runtime.Tick(step);
            }
            TestAssert.True(hero.Buffs.Any(buff => buff.Name == "TT_SpeedShrine_Buff"), "a champion on the shrine carries TT_SpeedShrine_Buff");
            var ofHero = sent.Skip(from).Where(packet => packet.Bytes.Length >= 5 && BinaryPrimitives.ReadUInt32LittleEndian(packet.Bytes.AsSpan(1)) == hero.NetId)
                .Select(packet => packet.Bytes).ToList();
            var shrineHash = SpellPackets.BuffNameHash("TT_SpeedShrine_Buff");
            TestAssert.Equal(1, ofHero.Count(bytes => bytes[0] == SpellPackets.BuffAddOpcode && bytes.Length >= 13 && BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(9)) == shrineHash),
                "one add of the shrine's buff");
            TestAssert.True(ofHero.Count(bytes => bytes[0] == 0x1F) >= 4, "its renewals go out as 0x1F");
            TestAssert.Equal(0, ofHero.Count(bytes => bytes[0] == 0x32), "no 0x32 renewal re-lights its effect");
        }
        finally
        {
            GameData.ConfigureDefault(GameDataPaths.Default);
        }
    }

    private static bool IsAddOf(byte[] bytes, uint netId, string buff) =>
        bytes.Length >= 25 && bytes[0] == SpellPackets.BuffAddOpcode && BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(1)) == netId &&
        BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(9)) == SpellPackets.BuffNameHash(buff);

    /// <summary>
    /// The 1.0.0.150 client does not hold a camp monster's CreateNeutral in its visibility list, so a leave (0x55, 150 0x4E) for a camp it never
    /// saw enter fails there ("Trying to erase object that does not exist!", owner's TT r3dlog of 20 December 2026, when the camps came up at
    /// 1:35). Riot's 150 replays send a camp created out of sight neither enter nor leave until it is seen. So no camp monster gets a leave
    /// before an enter.
    /// </summary>
    [Check("map10.unseen-camps-get-no-leave-before-an-enter", Serial = true, TimeoutSeconds = 300)] // Serial: the match reads the process's map.
    public static void UnseenCampsGetNoLeaveBeforeAnEnter()
    {
        var map10 = GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012);
        GameData.ConfigureDefault(map10);
        try
        {
            SessionParticipantDefinition[] roster = [new(1, 0, "Order", "Annie", Team.Order), new(2, 1, "Chaos", "Annie", Team.Chaos)];
            using var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(map10), GameData.Default,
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
            var sent = new List<(double At, byte[] Bytes)>();
            var seat = runtime.Session.Participants[0];
            runtime.Delivery.AddObserver(MatchRuntimeNetwork.NewObserver(runtime, seat, new Tap(runtime, seat, sent)));
            const double step = 1.0 / 30.0;
            while (runtime.Combat.CurrentTime < 130.0) runtime.Tick(step);

            var camps = runtime.World.Entities.Values.Where(unit => unit.Kind == EntityKind.Neutral).Select(unit => unit.NetId).ToHashSet();
            TestAssert.True(camps.Count >= 10, $"the camps are up by 2:10 ({camps.Count} monsters)");
            var entered = new HashSet<uint>();
            var early = new List<uint>();
            foreach (var (_, bytes) in sent)
            {
                if (bytes.Length < 5) continue;
                var netId = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(1));
                if (!camps.Contains(netId)) continue;
                if (bytes[0] == 0xC3) entered.Add(netId);
                else if (bytes[0] == VisionPackets.LeaveVisibilityOpcode && !entered.Contains(netId)) early.Add(netId);
            }
            TestAssert.Equal(0, early.Count, $"no camp monster is told it left a sight it never entered ({string.Join(", ", early.Select(id => $"0x{id:X8}"))})");
        }
        finally
        {
            GameData.ConfigureDefault(GameDataPaths.Default);
        }
    }

    /// <summary>A one-unit replication block of the unit's current mana only (map 2, mask 2), as the client's replication store leaves it.</summary>
    private static bool IsManaOf(byte[] bytes, uint netId) =>
        bytes.Length == 23 && bytes[0] == 0xCD && bytes[10] == 0x02 &&
        BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(11)) == netId && BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(15)) == 0x02;
}

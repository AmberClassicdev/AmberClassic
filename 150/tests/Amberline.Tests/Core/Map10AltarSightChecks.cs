using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
using Amberline.Network.Sessions;
using Amberline.Simulation.Maps;

namespace Amberline.Tests;

/// <summary>
/// The Twisted Treeline altars' sight as a client receives it, against Riot's three 1.0.0.151 Twisted Treeline replays: a 300 bubble per
/// team over each altar and a 1 bubble over the altar itself, both for the whole match; a capture takes the area bubble from the team that
/// does not hold the altar. Until 20 December 2026 the bubble went out once with a 1 s life and the client lost the altars' sight.
/// </summary>
public static class Map10AltarSightChecks
{
    private sealed class Tap(MatchRuntime runtime, SessionParticipant seat, List<(double At, byte[] Bytes)> sent) : IReplicationTransport
    {
        public void Send(PlaintextPacket packet)
        {
            if (seat.View.Store.Process(packet, seat.Hero?.NetId ?? 0) is not { } processed) return;
            sent.Add((runtime.World.Clock.Now(), processed.Plaintext.ToArray()));
        }
    }

    private readonly record struct Bubble(double At, float Radius, float X, float Z, float Ttl, uint Id);

    private static Bubble? AsAdd((double At, byte[] Bytes) packet) =>
        packet.Bytes.Length == 49 && packet.Bytes[0] == 0x7C
            ? new Bubble(packet.At, BinaryPrimitives.ReadSingleLittleEndian(packet.Bytes.AsSpan(13)),
                BinaryPrimitives.ReadSingleLittleEndian(packet.Bytes.AsSpan(17)), BinaryPrimitives.ReadSingleLittleEndian(packet.Bytes.AsSpan(25)),
                BinaryPrimitives.ReadSingleLittleEndian(packet.Bytes.AsSpan(29)), BinaryPrimitives.ReadUInt32LittleEndian(packet.Bytes.AsSpan(33)))
            : null;

    private static bool Over(Bubble bubble, Position2 at) => Math.Abs(bubble.X - at.X) < 1.0 && Math.Abs(bubble.Z - at.Z) < 1.0;

    [Check("map10.altar-sight-wire", Serial = true, TimeoutSeconds = 300)] // Serial: the match reads the process's map.
    public static void AltarSightWire()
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
            const double step = 1.0 / 30.0;
            double Now() => runtime.Combat.CurrentTime;
            while (Now() < TwistedTreelineScript.AltarUnlockSeconds - 2.0) runtime.Tick(step);

            // The Order client: over each altar one 300 bubble and one 1 bubble, sent once, for the whole match.
            var adds = sent.Select(AsAdd).OfType<Bubble>().ToList();
            foreach (var altar in new[] { TwistedTreelineScript.WestAltar, TwistedTreelineScript.EastAltar })
            {
                var over = adds.Where(bubble => Over(bubble, altar)).ToList();
                TestAssert.Equal(1, over.Count(bubble => bubble.Radius == 300f), "one area bubble over each altar");
                TestAssert.Equal(1, over.Count(bubble => bubble.Radius == 1f), "one bubble over the altar itself");
                TestAssert.True(over.All(bubble => bubble.Ttl > 20000f), "the altar bubbles last the match");
            }
            var westArea = adds.Single(bubble => Over(bubble, TwistedTreelineScript.WestAltar) && bubble.Radius == 300f).Id;
            TestAssert.False(sent.Any(packet => packet.Bytes[0] == 0x38), "no altar bubble removed before a capture");

            // Chaos takes the West altar: Order loses its area bubble there, keeps the one over the altar itself and the East altar's.
            var chaos = runtime.Session.Participants[1].Hero!;
            var west = script!.Altars[0];
            var from = sent.Count;
            while (west.Owner != Team.Chaos && Now() < TwistedTreelineScript.AltarUnlockSeconds + 12.0)
            {
                chaos.Position = TwistedTreelineScript.WestAltar;
                runtime.Tick(step);
            }
            TestAssert.Equal(Team.Chaos, west.Owner, "Chaos takes the West altar");
            for (var tick = 0; tick < 30; tick++) runtime.Tick(step);
            var removed = sent.Skip(from).Where(packet => packet.Bytes[0] == 0x38 && packet.Bytes.Length == 9)
                .Select(packet => BinaryPrimitives.ReadUInt32LittleEndian(packet.Bytes.AsSpan(5))).ToList();
            TestAssert.Equal(1, removed.Count(id => id == westArea), "Order's area bubble over the West altar goes");
            TestAssert.False(sent.Skip(from).Select(AsAdd).OfType<Bubble>().Any(bubble => Over(bubble, TwistedTreelineScript.WestAltar) && bubble.Radius == 300f),
                "Order gets no new area bubble over an altar Chaos holds");
            TestAssert.True(runtime.World.TimedVisionBubbles.Any(bubble => bubble.Team == Team.Chaos && bubble.Radius == 300.0 &&
                Math.Abs(bubble.Position.X - TwistedTreelineScript.WestAltar.X) < 1.0), "Chaos sees the West altar's platform");
            TestAssert.Equal(4, runtime.World.TimedVisionBubbles.Count(bubble => bubble.Radius == 1.0), "both teams still see both altars themselves");
        }
        finally
        {
            GameData.ConfigureDefault(GameDataPaths.Default);
        }
    }
}

using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Sessions;
using Amberline.Network.Transport;
using Amberline.Simulation;

namespace Amberline.Tests.Network;

/// <summary>
/// 1.0.0.150: the order in which the client receives the start of a match over the real transport (MatchRuntimeNetwork).
/// </summary>
public static class Patch150SpawnOrderChecks
{
    /// <summary>
    /// Riot's 150 server sent every CreateTurret (150 0x9A) before EndSpawn (0x11) and StartGame (0x59) (LoLReplay player replay
    /// 14aa14e8, October 2012). The 150 client's EndSpawn handler (case near 0x824130) runs the turret death (obj_AI_Turret vtable
    /// +0x268: Death animation and the FriendlyTurretDeath / EnemyTurretDeath global effect) on every turret it has not bound yet, and a
    /// later CreateTurret resets it. The server held the channel-3 creations for its 0xFF batch while the unencrypted EndSpawn and
    /// StartGame left at once, so every tower and the fountain turrets exploded when a game started (the project owner's Twisted Treeline games of
    /// 20 December 2026: the client's r3dlog handles the CreateTurret after PKT_StartGame).
    /// </summary>
    [Check("network.150-turrets-created-before-end-spawn", Serial = true)]
    public static void TurretCreationsReachTheClientBeforeEndSpawn()
    {
        var runtime = MatchRuntime.CreateProduction(NavigationGrid.LoadDefault(), GameData.Default, readySettleSeconds: 0.0,
            roster: [new SessionParticipantDefinition(123, 0, "Order", "Annie", Team.Order)]);
        runtime.World.Clock.SetVirtual(0.0);
        using var network = new MatchRuntimeNetwork(runtime, new LeagueEnetHost(0, 1, 8, bindHost: "127.0.0.1"), ownsHost: true);
        using var client = new LeagueEnetHost(0, 1, 8, bindHost: "127.0.0.1");
        var received = new List<byte[]>();
        var seat = runtime.Session.Participants[0];
        var peer = client.Connect("127.0.0.1", network.Port, 8);
        Wait(() => network.ConnectionIds.Count == 1);
        peer.Send(0, runtime.Session.BuildKeyCheck(seat.PlayerId), LeagueEnetPacketFlags.Reliable);
        client.Flush(); Wait(() => seat.ConnectionId is not null);
        // SynchVersion (150 0xBA, 265 bytes, encrypted), which arms the seat's spawn burst.
        var version = new byte[265];
        version[0] = 0xBA;
        System.Text.Encoding.ASCII.GetBytes("Version 1.0.0.150 [PUBLIC]").CopyTo(version, 9);
        peer.Send(1, runtime.Cipher.Encrypt(version), LeagueEnetPacketFlags.Reliable);
        // CharSelected, the client's "loaded" report: 132 0xC7, 150 0xBB.
        var charSelected = new byte[] { Patch150Wire.Opcode150(0xC7)!.Value, 0, 0, 0, 0 };
        peer.Send(1, charSelected, LeagueEnetPacketFlags.Reliable);
        client.Flush(); Wait(() => seat.Spawned);
        peer.Send(1, charSelected, LeagueEnetPacketFlags.Reliable);
        client.Flush();
        Wait(() => received.Any(packet => packet[0] == 0x59));

        var opcodes = received.Select(packet => packet[0]).ToList();
        var endSpawn = opcodes.IndexOf(0x11);
        TestAssert.True(endSpawn >= 0, "the client gets EndSpawn");
        var turrets = Enumerable.Range(0, opcodes.Count).Where(index => opcodes[index] == 0x9A).ToArray();
        TestAssert.Equal(MapDefinitions.Turrets.Count, turrets.Length, "one CreateTurret per turret");
        TestAssert.True(turrets.All(index => index < endSpawn), "every CreateTurret reaches the client before EndSpawn, as Riot's did");
        TestAssert.True(endSpawn < opcodes.IndexOf(0x59), "EndSpawn before StartGame");

        void Wait(Func<bool> done)
        {
            var deadline = DateTime.UtcNow + TimeSpan.FromSeconds(10);
            while (!done())
            {
                // The server's own loop: native events, then one simulation step (the session's schedulers and the step's flush).
                network.Pump(1, 32, flushDelivery: false);
                network.Tick(1.0 / 30.0);
                while (true)
                {
                    var @event = client.Service(0);
                    if (@event.Type == LeagueEnetEventType.None) break;
                    if (@event.Type != LeagueEnetEventType.Receive || @event.Channel != LeagueProtocolConstants.CombatChannel) continue;
                    var plaintext = @event.Payload.Length >= 8 ? runtime.Cipher.Decrypt(@event.Payload) : @event.Payload;
                    if (plaintext.Length > 0 && plaintext[0] == Patch150Batch.Opcode) received.AddRange(Unbatch(plaintext));
                    else received.Add(plaintext);
                }
                if (DateTime.UtcNow >= deadline) throw new InvalidOperationException(
                    $"150 spawn order loopback timeout (connected {seat.ConnectionId is not null}, loaded {seat.Loaded}, spawned {seat.Spawned}, ready {seat.Ready}, started {runtime.Session.Started}, {received.Count} packets)");
            }
        }
    }

    // The cipher pads a payload to whole 8-byte blocks with zeros, which the client's batch reader leaves unread: a batch ends where
    // its count of packets does.
    private static List<byte[]> Unbatch(byte[] payload)
    {
        for (var padding = 0; padding < 8 && padding < payload.Length; padding++)
            if (Patch150Batch.Split(payload.AsSpan(0, payload.Length - padding)) is { } packets) return packets;
        throw new InvalidOperationException("a 0xFF batch the client could not walk");
    }
}

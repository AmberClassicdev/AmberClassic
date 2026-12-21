using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Sessions;
using Amberline.Network.Transport;
using Amberline.Simulation.Spells;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests.Network;

/// <summary>An instant spell is answered when the press is handled, a spell with a windup with the step (MatchRuntimeNetwork.SendInstantCast).</summary>
public static class InstantCastChecks150
{
    [Check("network.instant-cast-leaves-the-network-before-the-step", Serial = true)]
    public static void AnInstantCastLeavesBeforeTheStep()
    {
        var roster = new List<SessionParticipantDefinition> { new(1, 0, "Caster", "Evelynn", Team.Order), new(2, 1, "Enemy", "Annie", Team.Chaos, IsBot: true) };
        using var runtime = MatchRuntime.CreateProduction(NavigationGrid.LoadDefault(), GameData.Default, readySettleSeconds: 0.0, roster: roster);
        var session = runtime.Session;
        runtime.World.Clock.SetVirtual(0.0);
        using var network = new MatchRuntimeNetwork(runtime, new LeagueEnetHost(0, 1, 8, bindHost: "127.0.0.1"), ownsHost: true);
        using var client = new LeagueEnetHost(0, 1, 8, bindHost: "127.0.0.1");
        var packets = new List<byte[]>();
        var seat = session.Participants[0];
        var peer = client.Connect("127.0.0.1", network.Port, 8);
        bool Wait(Func<bool> done, int milliseconds = 5000)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (!done())
            {
                if (clock.ElapsedMilliseconds > milliseconds) return false;
                network.Pump(1, 32, flushDelivery: false);
                for (var received = client.Service(0); received.Type != LeagueEnetEventType.None; received = client.Service(0))
                    if (received.Type == LeagueEnetEventType.Receive && received.Channel == 3)
                        packets.Add(received.Payload.Length >= 8 ? runtime.Cipher.Decrypt(received.Payload) : received.Payload);
            }
            return true;
        }
        TestAssert.True(Wait(() => network.ConnectionIds.Count == 1), "the client connects");
        peer.Send(0, session.BuildKeyCheck(seat.PlayerId), LeagueEnetPacketFlags.Reliable);
        client.Flush();
        TestAssert.True(Wait(() => seat.ConnectionId is not null), "the seat is authenticated");
        session.Spawn(seat.ConnectionId!.Value);
        session.MarkReady(seat.ConnectionId!.Value);
        TestAssert.True(Wait(() => session.Started), "the match starts");
        for (var step = 0; step < 30; step++) { network.Tick(Step); network.Pump(0, 32, flushDelivery: false); }
        Wait(() => false, 50);

        var hero = seat.Hero!;
        for (var slot = 0; slot < 3; slot++) hero.SpellRanks[slot] = 1;
        hero.Mana = hero.MaxMana;
        var foe = session.Participants[1].Hero!;
        foe.Position = hero.Position + new Position2(150, 0);
        network.Tick(Step);
        Wait(() => false, 50);

        // The client's cast request (0x97): net id, slot, the point, the end point, the target.
        void Press(int slot, uint target)
        {
            var request = new byte[26];
            request[0] = 0x97;
            BinaryPrimitives.WriteUInt32LittleEndian(request.AsSpan(1), hero.NetId);
            request[5] = (byte)slot;
            foreach (var at in new[] { 6, 14 })
            {
                BinaryPrimitives.WriteSingleLittleEndian(request.AsSpan(at), (float)foe.Position.X);
                BinaryPrimitives.WriteSingleLittleEndian(request.AsSpan(at + 4), (float)foe.Position.Z);
            }
            BinaryPrimitives.WriteUInt32LittleEndian(request.AsSpan(22), target);
            packets.Clear();
            peer.Send(1, NativeRequestWire.Encrypt(runtime.Cipher, request), LeagueEnetPacketFlags.Reliable);
            client.Flush();
        }
        int Answers(string spell)
        {
            var hash = new byte[4];
            BinaryPrimitives.WriteUInt32LittleEndian(hash, SpellSystem.ProtocolHash(spell));
            return packets.Count(packet => packet.AsSpan().IndexOf(hash) >= 0);
        }

        var time = runtime.Combat.CurrentTime;
        Press(1, hero.NetId);
        TestAssert.True(Wait(() => Answers("EvelynnW") > 0, 1000), "Dark Frenzy (an instacast) is answered without a step");
        TestAssert.Equal(time, runtime.Combat.CurrentTime, "no step ran");
        var answers = Answers("EvelynnW");
        network.Tick(Step);
        Wait(() => false, 50);
        TestAssert.Equal(answers, Answers("EvelynnW"), "the step does not send it again");

        Press(2, foe.NetId);
        Wait(() => false, 100);
        TestAssert.True(hero.CastWindupRemaining > 0.0, "Ravage winds up");
        TestAssert.Equal(0, Answers("EvelynnE"), "its answer waits for the step");
        network.Tick(Step);
        TestAssert.True(Wait(() => Answers("EvelynnE") > 0, 1000), "and leaves with it");
    }
}

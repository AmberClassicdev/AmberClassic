using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Sessions;
using Amberline.Simulation;

namespace Amberline.Tests.Network;

/// <summary>NOT RETAIL (Amber addition): packets no stock client sends, from a player seated in a running match.</summary>
public static class ClientPacketFloodChecks150
{
    private const int Packets = 20_000;

    [Check("network.150-malformed-client-packets", Serial = true, TimeoutSeconds = 300)]
    public static void MalformedPacketsNeverThrow()
    {
        var champions = (Environment.GetEnvironmentVariable("FUZZ_CHAMPIONS") ?? "Annie,Garen").Split(',');
        var seed = int.Parse(Environment.GetEnvironmentVariable("FUZZ_SEED") ?? "150");
        var random = new Random(seed);
        var runtime = MatchRuntime.CreateProduction(NavigationGrid.LoadDefault(), GameData.Default, readySettleSeconds: 0.0,
            roster: [new SessionParticipantDefinition(1, 0, "One", champions[0], Team.Order), new SessionParticipantDefinition(2, 1, "Two", champions[1], Team.Chaos)]);
        var session = runtime.Session;
        session.ClientWire150 = true;
        runtime.World.Clock.SetVirtual(0);
        foreach (var seat in session.Participants)
        {
            var connection = (long)seat.PlayerId;
            session.Authenticate(connection, session.BuildKeyCheck(seat.PlayerId));
            session.Spawn(connection);
            session.MarkReady(connection);
        }
        session.RunSchedulers();
        TestAssert.True(session.Started);
        var failures = new SortedDictionary<string, (int Count, string Example)>(StringComparer.Ordinal);
        foreach (var seat in session.Participants) runtime.Combat.AwardHeroProgress(seat.Hero!, gold: 50_000, experience: 20_000);
        var accepted = new SortedDictionary<byte, int>();
        var ids = runtime.World.Entities.Values.Select(unit => unit.NetId).ToArray();
        for (var index = 0; index < Packets; index++)
        {
            var channel = (byte)(random.Next(20) == 0 ? random.Next(0, 8) : 1);
            var packet = new byte[random.Next(6) == 0 ? random.Next(1, 300) : random.Next(1, 60)];
            random.NextBytes(packet);
            // Real net ids, small numbers and odd floats reach further than random bytes.
            for (var at = 1; at + 4 <= packet.Length; at += random.Next(1, 5))
                switch (random.Next(8))
                {
                    case 0: BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(at), ids[random.Next(ids.Length)]); break;
                    case 1: BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(at), session.Participants[0].Hero!.NetId); break;
                    case 2: BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(at), random.Next(-2, 70)); break;
                    case 3: BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(at), random.NextSingle() * 15000); break;
                    case 4: BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(at), random.Next(3) switch { 0 => float.NaN, 1 => float.PositiveInfinity, _ => float.MaxValue }); break;
                    case 5: packet[at] = (byte)random.Next(0, 70); break;
                }
            if (channel == 1) packet[0] = (byte)index;
            // Three in four are a real request of the client (132 layout, as the session reads it) with a few fields replaced.
            session.ClientWire150 = index % 4 == 0;
            if (!session.ClientWire150) (channel, packet) = (1, Request(random, session.Participants[0].Hero!, ids));
            var step = "receive";
            try
            {
                session.Receive(1, channel, packet.Length >= LegacyBlowfishCipher.BlockSize && channel is 1 or 2 or 5 ? Encrypt(runtime, packet) : packet,
                    context =>
                    {
                        if (!runtime.Dependencies.Gameplay!(context)) return false;
                        accepted[context.Payload.Span[0]] = accepted.GetValueOrDefault(context.Payload.Span[0]) + 1;
                        return true;
                    });
                if (runtime.Session.Participants[0].Hero!.Alive == false && index % 500 == 0) runtime.Combat.RespawnImmediately(session.Participants[0].Hero!);
                step = "tick";
                if (index % 20 == 0) { session.Participants[0].Hero!.Mana = session.Participants[0].Hero!.MaxMana; runtime.Tick(1.0 / 30.0); session.RunSchedulers(); runtime.Delivery.Flush(); }
            }
            catch (Exception error)
            {
                var where = error.StackTrace?.Split('\n').FirstOrDefault(line => line.Contains("Amberline", StringComparison.Ordinal))?.Trim() ?? "";
                var key = $"{step} {error.GetType().Name} {where}";
                failures[key] = failures.TryGetValue(key, out var seen) ? (seen.Count + 1, seen.Example)
                    : (1, $"channel {channel}, {Convert.ToHexString(packet)}: {error.Message}");
            }
        }
        var hero = session.Participants[0].Hero!;
        if (Environment.GetEnvironmentVariable("FUZZ_REPORT") is { } report) File.AppendAllText(report, $"{string.Join(',', champions)} {seed} ranks {string.Join(',', hero.SpellRanks)} accepted {string.Join(' ', accepted.Select(pair => $"{pair.Key:X2}={pair.Value}"))} alive {hero.Alive} time {runtime.Session.HudTime}\n");
        TestAssert.True(failures.Count == 0, $"seed {seed}: " + string.Join("\n", failures.Select(pair => $"{pair.Value.Count} x {pair.Key}\n    {pair.Value.Example}")));
        TestAssert.True(session.Participants[1].Hero is not null && !runtime.Combat.GameOver, "the match goes on");
    }

    private static byte[] Request(Random random, Entity hero, uint[] ids)
    {
        var packet = new byte[random.Next(11) switch { 0 or 1 => 22, 2 or 3 or 4 or 5 => 34, 6 => 7, 7 or 8 => 9, 9 => 6, _ => 14 }];
        packet[0] = packet.Length switch
        {
            22 => 0x76, 34 => 0xA3, 7 => (byte)(random.Next(2) == 0 ? 0x3E : 0x23), 6 => (byte)(random.Next(2) == 0 ? 0x3E : 0x09),
            9 => random.Next(3) switch { 0 => 0x3F, 1 => 0x88, _ => 0x4D }, _ => random.Next(3) switch { 0 => 0x5B, 1 => 0xF6, _ => 0xAD },
        };
        BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(1), random.Next(12) == 0 ? ids[random.Next(ids.Length)] : hero.NetId);
        packet[5] = (byte)random.Next(0, 24);
        if (packet.Length > 6) packet[6] = (byte)(random.Next(3) == 0 ? random.Next(0, 9) : 0);
        void Point(int at, bool height)
        {
            BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(at), (float)hero.Position.X + random.Next(-1500, 1500));
            BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(at + (height ? 8 : 4)), (float)hero.Position.Z + random.Next(-1500, 1500));
        }
        var target = random.Next(3) == 0 ? 0 : ids[random.Next(ids.Length)];
        if (packet.Length == 34)
        {
            Point(6, height: true);
            Point(18, height: true);
            BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(30), target);
        }
        else if (packet.Length == 22)
        {
            Point(6, height: true);
            BinaryPrimitives.WriteUInt32LittleEndian(packet.AsSpan(18), target);
        }
        else if (packet.Length == 9) BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(5), packet[0] == 0x88 ? random.Next(1000, 3300) : (int)target);
        // One field in six packets takes a value no client sends.
        if (random.Next(6) == 0 && packet.Length >= 9)
            BinaryPrimitives.WriteSingleLittleEndian(packet.AsSpan(random.Next(5, packet.Length - 3)),
                random.Next(4) switch { 0 => float.NaN, 1 => float.NegativeInfinity, 2 => float.MaxValue, _ => -1e9f });
        return packet;
    }

    private static byte[] Encrypt(MatchRuntime runtime, byte[] packet)
    {
        var whole = packet.Length - packet.Length % LegacyBlowfishCipher.BlockSize;
        return [.. runtime.Cipher.Encrypt(packet.AsSpan(0, whole)), .. packet[whole..]];
    }
}

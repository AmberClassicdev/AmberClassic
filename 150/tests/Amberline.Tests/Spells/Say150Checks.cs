using System.Text;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Tests;

public static partial class ChampionLiveRegressionChecks
{
    // Riot's 1.0.0.151 server (spectator replay 5944afbf of 150/replays, 9 stuck fish): the countdown of Chum the Waters is three
    // NPC_MessageToClient packets on the target (150 opcode 0x18: n and n + 1 as u16 at 5 (CombatPackets.MessageToClient), 0x40000000 at 9,
    // zero at 0xD, 0x11 and 0x12, floating text type 21 at 0x13, " 3", " 2",
    // " 1" at 0x17), and Fizz deals no damage between the fish landing and the shark. The 132 script counts down with 3, 2 and 1 damage.
    [Check("spells-150-fizz-chum-the-waters-counts-down-in-text")]
    public static void FizzChumTheWatersCountsDownInText()
    {
        using var match = new Match("Fizz", Team.Order);
        var runtime = match.Runtime;
        var hero = match.Hero(0);
        var enemy = match.Hero(1);
        enemy.Position = hero.Position + new Position2(400, 0);
        runtime.Delivery.Flush();
        match.Clear();
        var point = new Position3(enemy.Position.X, runtime.Navigation.HeightAt(enemy.Position), enemy.Position.Z);
        TestAssert.True(runtime.Spells.HandleCastRequest(hero, new SpellCastRequest(3, false, point, point, 0), runtime.Spells.CurrentTime),
            "Chum the Waters is accepted");
        runtime.Delivery.Flush();
        RunSpellTenths(match, 30);
        foreach (var viewer in new[] { 0, 1 })
        {
            var packets = match.Captures[viewer].Packets;
            var said = packets.Where(packet => Opcode(packet) == 0x1B).Select(packet => packet.Plaintext.ToArray()).ToArray();
            TestAssert.Equal(3, said.Length, $"viewer {viewer}: three countdown texts");
            for (var tick = 0; tick < 3; tick++)
            {
                var expected = new List<byte> { 0x1B };
                expected.AddRange(BitConverter.GetBytes(enemy.NetId));
                var first = (ushort)((enemy.NetId & 0xFFFF) + 117);
                expected.AddRange(BitConverter.GetBytes(first));
                expected.AddRange(BitConverter.GetBytes((ushort)(first + 1)));
                expected.AddRange(new byte[] { 0, 0, 0, 0x40, 0, 0, 0, 0, 0, 0, 21, 0, 0, 0 });
                expected.AddRange(Encoding.ASCII.GetBytes(" " + (3 - tick)));
                expected.Add(0);
                TestAssert.Equal(Convert.ToHexString(expected.ToArray()), Convert.ToHexString(said[tick]), $"viewer {viewer}: text {tick + 1}");
                TestAssert.Equal((byte)0x18, Patch150Wire.Opcode150(0x1B)!.Value, "the 150 opcode of NPC_MessageToClient");
            }
            var damages = packets.Count(packet => Opcode(packet) == Patch150Wire.Opcode132(0x62)!.Value);
            TestAssert.Equal(1, damages, $"viewer {viewer}: the shark's damage is the only damage packet");
        }
    }
}

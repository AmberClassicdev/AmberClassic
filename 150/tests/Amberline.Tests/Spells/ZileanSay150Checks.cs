using System.Text;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Tests;

public static partial class ChampionLiveRegressionChecks
{
    // Riot's 1.0.0.151 server (spectator replays 1cadb5b9 and 2027a60c of 150/replays, 14 bombs): Time Bomb counts down " 4", " 3", " 2",
    // " 1" as NPC_MessageToClient texts of floating text type 21 on the carrier, one a second, with no damage packet before the blast. The
    // 132 script counts down with 3, 2 and 1 damage. The first text's moment follows the engine's first update of a buff with a TickRate.
    [Check("spells-150-zilean-time-bomb-counts-down-in-text")]
    public static void ZileanTimeBombCountsDownInText()
    {
        using var match = new Match("Zilean", Team.Order);
        var runtime = match.Runtime;
        var hero = match.Hero(0);
        var enemy = match.Hero(1);
        enemy.Position = hero.Position + new Position2(400, 0);
        runtime.Delivery.Flush();
        match.Clear();
        TestAssert.True(runtime.Spells.HandleCastRequest(hero, new SpellCastRequest(0, false, new Position3(enemy.Position.X, 0, enemy.Position.Z),
            new Position3(enemy.Position.X, 0, enemy.Position.Z), enemy.NetId), runtime.Spells.CurrentTime), "Time Bomb is accepted");
        runtime.Delivery.Flush();
        RunSpellTenths(match, 50);
        foreach (var viewer in new[] { 0, 1 })
        {
            var packets = match.Captures[viewer].Packets;
            var said = packets.Where(packet => Opcode(packet) == 0x1B).Select(packet => packet.Plaintext.ToArray()).ToArray();
            TestAssert.True(said.Length >= 3, $"viewer {viewer}: the countdown texts ({said.Length})");
            for (var tick = 0; tick < said.Length; tick++)
            {
                var expected = new List<byte> { 0x1B };
                expected.AddRange(BitConverter.GetBytes(enemy.NetId));
                var first = (ushort)((enemy.NetId & 0xFFFF) + 117);
                expected.AddRange(BitConverter.GetBytes(first));
                expected.AddRange(BitConverter.GetBytes((ushort)(first + 1)));
                expected.AddRange(new byte[] { 0, 0, 0, 0x40, 0, 0, 0, 0, 0, 0, 21, 0, 0, 0 });
                expected.AddRange(Encoding.ASCII.GetBytes(" " + (4 - tick)));
                expected.Add(0);
                TestAssert.Equal(Convert.ToHexString(expected.ToArray()), Convert.ToHexString(said[tick]), $"viewer {viewer}: text {tick + 1}");
            }
            var damages = packets.Count(packet => Opcode(packet) == Patch150Wire.Opcode132(0x62)!.Value);
            TestAssert.Equal(1, damages, $"viewer {viewer}: the blast's damage is the only damage packet");
        }
    }
}

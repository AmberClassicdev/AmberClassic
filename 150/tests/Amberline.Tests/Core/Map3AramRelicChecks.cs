using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Simulation.Maps;

namespace Amberline.Tests;

/// <summary>
/// The Proving Grounds' health relics (1.0.0.150 ARAM, LEVELS/Map3 in the mode ARAM): NeutralMinionSpawn's four OdinShieldRelic camps.
/// Riot's 1.0.0.151 ARAM spectator replay 8ee38b94 (protocol 150) is the reference: the four relics stand at 190 s, a pickup kills
/// the relic (OdinShieldRelicAura, the 132 script) and its camp spawns a new one 40 s later.
/// </summary>
public static class Map3AramRelicChecks
{
    [Check("map3.aram-health-relic-heals-and-comes-back", Serial = true, TimeoutSeconds = 900)]
    public static void AramHealthRelicHealsAndComesBack()
    {
        var root = Path.Combine(Path.GetTempPath(), "league-map3-relic-" + Guid.NewGuid().ToString("N"));
        var wire = Path.Combine(root, "aram.wire");
        Entity? relic = null, hero = null;
        double? firstWave = null, firstSpawn = null, pickup = null, respawn = null;
        double healthBefore = 0, manaBefore = 0, healthAfter = 0, manaAfter = 0;
        var level = 0;
        var phase = 0;
        try
        {
            var report = Amberline.Tools.Diagnostics.HeadlessMatch.Run(new Amberline.Tools.Diagnostics.HeadlessMatchOptions(150, Path.Combine(root, "aram"), 5.0)
            {
                MapId = GameMaps.Tutorial,
                GameMode = GameMaps.AramMode,
                Wire150 = wire,
                OnStep = runtime =>
                {
                    var now = runtime.World.Clock.Now();
                    var relics = runtime.World.Entities.Values.Where(unit => unit.Alive && unit.Kind == EntityKind.Neutral && unit.Name == "OdinShieldRelic").ToList();
                    if (firstSpawn is null && relics.Count > 0) firstSpawn = now;
                    if (firstWave is null && runtime.World.Entities.Values.Any(unit => unit.Alive && unit.Kind == EntityKind.Minion)) firstWave = now;
                    switch (phase)
                    {
                        case 0 when relics.Count == 4 && now > (firstSpawn ?? now) + 2.0:
                            relic = relics.OrderBy(unit => unit.NetId).First();
                            hero = runtime.World.Heroes().First(unit => unit.Team == Team.Order && unit.Alive);
                            hero.Health = 100.0;
                            hero.Mana = 0.0;
                            healthBefore = hero.Health;
                            manaBefore = hero.Mana;
                            level = hero.Level;
                            hero.Position = relic.Position;
                            phase = 1;
                            break;
                        case 1:
                            if (!relic!.Alive)
                            {
                                pickup = now;
                                healthAfter = hero!.Health;
                                manaAfter = hero.Mana;
                                phase = 2;
                            }
                            else
                            {
                                hero!.Position = relic.Position;
                            }
                            break;
                        case 2 when relics.Any(unit => unit != relic && Math.Abs(unit.Position.X - relic!.Position.X) < 1.0 &&
                                                       Math.Abs(unit.Position.Z - relic.Position.Z) < 1.0):
                            respawn = now;
                            phase = 3;
                            break;
                    }
                },
                StopWhen = () => phase == 3,
            });
            Console.WriteLine(report.Summary());
            Console.WriteLine($"relic wave={firstWave:F2} first={firstSpawn:F2} pickup={pickup:F2} respawn={respawn:F2} level={level} health {healthBefore:F1}->{healthAfter:F1} mana {manaBefore:F1}->{manaAfter:F1}");
            // Riot: the first lane wave at 60.05 s, the relics at 190.04 s (the wire's clock; ours runs about 2 s ahead of the HUD on both).
            TestAssert.True(firstWave is { } wave && firstSpawn is { } spawn && Math.Abs(spawn - wave - 130.0) < 0.5,
                $"the relics first stand 130 s after the first lane wave, as in Riot's ARAM replay ({firstWave} -> {firstSpawn})");
            TestAssert.True(pickup is not null, "the champion takes the relic");
            // OdinShieldRelicBuffHeal (the 132 script): 90 + 9 per level, the Proving Grounds Aura's 20% heal cut; mana 0.6 of the base amount.
            var baseHeal = 90.0 + 9.0 * (level - 1);
            TestAssert.True(Math.Abs(healthAfter - healthBefore - baseHeal * 0.8) < 2.0,
                $"the relic heals {baseHeal * 0.8:F1} at level {level} ({healthBefore:F1} -> {healthAfter:F1})");
            TestAssert.True(Math.Abs(manaAfter - manaBefore - baseHeal * 0.6) < 2.0,
                $"the relic restores {baseHeal * 0.6:F1} mana ({manaBefore:F1} -> {manaAfter:F1})");
            TestAssert.True(respawn is { } back && pickup is { } took && Math.Abs(back - took - 40.0) < 1.0,
                $"the camp spawns a new relic 40 s after the pickup, as in Riot's replay ({pickup} -> {respawn})");
            // The relic is NoRender (OdinShieldRelicAura): the clients see it by its rune, odin_heal_rune.troy (hash 0x0AB79559) bound to it, and
            // on the minimap by the camp icon "HealthPack" (Riot's 0xE6 and CreateNeutral).
            var bytes = File.ReadAllText(wire);
            TestAssert.True(bytes.Contains("5995B70A", StringComparison.OrdinalIgnoreCase), "the relic's odin_heal_rune.troy goes on the wire");
            TestAssert.True(bytes.Contains(Convert.ToHexString("HealthPack"u8), StringComparison.OrdinalIgnoreCase), "the relic camp's minimap icon is HealthPack");
            // The relic's own model is an Order cavalry minion: no client is ever sent a word without NoRender for it (150 layout: set 1, bit 7 of
            // the replication block 0xC1, NoRender bit 15), at its pickup either.
            var words = File.ReadLines(wire).SelectMany(PacketsOf).SelectMany(packet => WordsOf(packet, relic!.NetId)).ToList();
            TestAssert.True(words.Count >= 2 && words.All(word => (word & 0x8000u) != 0),
                "every word sent for the taken relic holds NoRender: " + string.Join(" ", words.Distinct().Select(word => word.ToString("X"))));
        }
        finally
        {
            GameMaps.AramMatch = false;
            try { Directory.Delete(root, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    // The packets a line of the 150 wire capture carries: one, or those of its 0xFF batch. A line with no payload has "-" in its place.
    private static IEnumerable<byte[]> PacketsOf(string line)
    {
        var hex = line[(line.LastIndexOf(' ') + 1)..];
        if (hex.Length < 10) return [];
        var packet = Convert.FromHexString(hex);
        return packet[0] != Patch150Batch.Opcode ? [packet]
            : Patch150Batch.Split(packet) ?? throw new InvalidOperationException("a 0xFF batch the client could not walk");
    }

    // The ActionStates a replication block (0xC1) carries for the unit. Each unit of a block: the byte of its sets, its net id, then per set a mask
    // and four bytes per bit.
    private static List<uint> WordsOf(byte[] packet, uint netId)
    {
        var words = new List<uint>();
        if (packet.Length < 15 || packet[0] != 0xC1) return words;
        var at = 10;
        for (var unit = 0; unit < packet[9]; unit++)
        {
            var sets = packet[at];
            var id = BitConverter.ToUInt32(packet, at + 1);
            at += 5;
            for (var set = 0; set < 8; set++)
            {
                if ((sets >> set & 1) == 0) continue;
                var mask = BitConverter.ToUInt32(packet, at);
                at += 4;
                if (id == netId && set == 1 && (mask & 1u << 7) != 0)
                    words.Add(BitConverter.ToUInt32(packet, at + 4 * System.Numerics.BitOperations.PopCount(mask & 0x7Fu)));
                at += 4 * System.Numerics.BitOperations.PopCount(mask);
            }
        }
        return words;
    }
}

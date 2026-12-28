using System.Security.Cryptography;
using System.Text;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (Amber Classic, owner's reports of 17 December 2026 on Proving Grounds: no fountain laser; the second Chaos tower missing
/// from the minimap, turning with its target, firing twice and impossible to target). The ARAM match (the game server's
/// MapDefinitions.AramChaosTower, AramOrderShrine, AramChaosShrine) adds three turrets to Map3's three, and the stock client binds a
/// server turret (CreateTurret) only to a turret of its map's scene. Before each start the player tool gives the client's LEVELS/Map3/Scene
/// the three scene meshes (Turret_T2_C_07 from Map3's Turret_T1_C_07, the fountain turrets from Map1's, each moved to its place: the
/// Chaos tower mirrors Order's through the middle of the nexuses, a fountain turret stands 420 behind its spawn) and lists them in the
/// scene's room.dsc, and its Scripts/CreateLevelProps.luaobj (the client's own, which creates the client's turrets: CreateChildTurret
/// Turret_T2_C_07 ChaosTurretGiant (the Rift's Chaos inhibitor tower, owner's choice) with tower id 2, Turret_OrderTurretShrine OrderTurretShrine,
/// Turret_ChaosTurretShrine ChaosTurretShrine, as Map1's).
/// The meshes and the script are made from the client's files, so they are not kept here: <see cref="ServerPart"/> fetches them.
/// A mesh is written only where none is; room.dsc and the script only from their stock bytes, after the meshes. It never stops a start.
/// The Basic Tutorial, also on Map3, then shows those three turrets too.
/// </summary>
internal static class AramSceneFiles
{
    private const string StockRoom = "B63B0B9F4F4D395668EB8801D6DA0086AED63C1C1DCF385DB7958D01605D7C2C";
    internal const string AramRoom = "CCC504E8173B1C83BFED6C628EE14B98649CC370C36ACE2D9F0B756EC7E395AD";
    private static readonly byte[] RoomLines = Encoding.ASCII.GetBytes("Turret_T2_C_07.sco -100\r\nTurret_OrderTurretShrine.sco -100\r\nTurret_ChaosTurretShrine.sco -100\r\n");

    private const string StockProps = "22C3655528CBFB3787C535ABA11AE26311013C5E22BBB598CF4B7D68D32C02E3";
    internal const string AramProps = "C12EAAFCA87F9CFB62C0B010E2F10B0AD89207473917C6964F1779887683C646";
    private const string PropsPart = "map3-create-level-props.bin";

    internal static readonly (string Name, string Sha, string Part)[] Meshes =
    [
        ("Turret_T2_C_07.SCB", "A4960DBC9AF2DD9F4DFB7EDA7995D6F5230D934DEF6A222F97BD417CEBCC4281", "map3-turret-t2-c-07.bin"),
        ("Turret_OrderTurretShrine.SCB", "48E18A72F695C31BC3498305E8CE5D2193382F5018723D4A4C378041FB1B9A66", "map3-turret-orderturretshrine.bin"),
        ("Turret_ChaosTurretShrine.SCB", "41B6A8CE921CDD7DEB43448EBE0694541E05CF0DCA90E52E3AC7EF128A5DD190", "map3-turret-chaosturretshrine.bin"),
    ];

    /// <summary>Brings <paramref name="gameRelease"/>'s Map3 scene to the ARAM turrets; returns what it did, for the start's log.</summary>
    internal static string Apply(string gameRelease)
    {
        var scene = Path.Combine(gameRelease, "LEVELS", "Map3", "Scene");
        if (!Directory.Exists(scene)) return "no LEVELS\\Map3\\Scene";
        var done = new List<string>();
        foreach (var (name, sha, part) in Meshes)
        {
            var path = Path.Combine(scene, name);
            if (File.Exists(path))
            {
                var current = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
                done.Add($"{name} {(current == sha ? "ready" : "left as it is (not ours)")}");
                if (current != sha) return string.Join(", ", done) + ", room.dsc not changed";
                continue;
            }
            var temporary = path + ".aram";
            File.WriteAllBytes(temporary, ServerPart.Fetch(part, sha));
            File.Move(temporary, path, overwrite: true);
            done.Add($"{name} written");
        }
        var room = Path.Combine(scene, "room.dsc");
        if (!File.Exists(room)) return string.Join(", ", done) + ", room.dsc missing";
        var stock = File.ReadAllBytes(room);
        var roomSha = Convert.ToHexString(SHA256.HashData(stock));
        if (roomSha == AramRoom) { done.Add("room.dsc ready"); return string.Join(", ", done) + ", " + Props(gameRelease); }
        if (roomSha != StockRoom) { done.Add("room.dsc left as it is (not the stock file)"); return string.Join(", ", done); }
        var next = stock.Concat(RoomLines).ToArray();
        if (Convert.ToHexString(SHA256.HashData(next)) != AramRoom) throw new InvalidDataException("room.dsc: the change did not give the expected file");
        File.WriteAllBytes(room + ".aram", next);
        File.Move(room + ".aram", room, overwrite: true);
        done.Add("room.dsc changed");
        return string.Join(", ", done) + ", " + Props(gameRelease);
    }

    private static string Props(string gameRelease)
    {
        var path = Path.Combine(gameRelease, "LEVELS", "Map3", "Scripts", "CreateLevelProps.luaobj");
        if (!File.Exists(path)) return "CreateLevelProps.luaobj missing";
        var sha = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
        if (sha == AramProps) return "CreateLevelProps.luaobj ready";
        if (sha != StockProps) return "CreateLevelProps.luaobj left as it is (not the stock file)";
        File.WriteAllBytes(path + ".aram", ServerPart.Fetch(PropsPart, AramProps));
        File.Move(path + ".aram", path, overwrite: true);
        return "CreateLevelProps.luaobj changed";
    }
}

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
    internal static readonly byte[] AramPropsBytes = Convert.FromBase64String("G0x1YVEAAQQEBAgAAAAAAAAAAAAAAAAAAAACAgMAAAAkAAAABwAAAB4AgAABAAAABBEAAABDcmVhdGVMZXZlbFByb3BzAAEAAAAAAAAAAQAAAAUAAAAAAAAGKwAAAAUAAABBQAAAgYAAAMXAAAABAQEAQQEBABxAAAMFAAAAQUABAIGAAADFwAAAAYEBAEEBAQAcQAADBQAAAEHAAQCBAAIAxUACAAEBAQBBAQEAHEAAAwUAAABBgAIAgcACAMVAAgABgQEAQQEBABxAAAMFAAAAQQADAIFAAwDFwAAAAYEDAEEBAQAcQAADBQAAAEHAAwCBAAQAxUACAAGBAwBBAQEAHEAAAx4AgAARAAAABBIAAABDcmVhdGVDaGlsZFR1cnJldAAEDwAAAFR1cnJldF9UMV9DXzA3AAQUAAAAT3JkZXJUdXJyZXRUdXRvcmlhbAAECwAAAFRFQU1fT1JERVIAAwAAAAAAAPA/BA8AAABUdXJyZXRfVDFfQ18wOAADAAAAAAAAAEAEDwAAAFR1cnJldF9UMl9MXzAxAAQUAAAAQ2hhb3NUdXJyZXRUdXRvcmlhbAAECwAAAFRFQU1fQ0hBT1MABA8AAABUdXJyZXRfVDJfQ18wNwAEEQAAAENoYW9zVHVycmV0R2lhbnQABBkAAABUdXJyZXRfT3JkZXJUdXJyZXRTaHJpbmUABBIAAABPcmRlclR1cnJldFNocmluZQADAAAAAAAAAAAEGQAAAFR1cnJldF9DaGFvc1R1cnJldFNocmluZQAEEgAAAENoYW9zVHVycmV0U2hyaW5lAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA=");

    internal static readonly (string Name, string Sha, byte[] Bytes)[] Meshes =
    [
        ("Turret_T2_C_07.SCB", "A4960DBC9AF2DD9F4DFB7EDA7995D6F5230D934DEF6A222F97BD417CEBCC4281", Convert.FromBase64String("cjNkMk1lc2gCAAIAVHVycmV0X1QyX0NfMDcAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAgAAAAEAAAAoIC5GAABIQtR0J0Yg0rxCAAAAAODRvEIoIC5GAABIQn+yJ0YhXC9GAABIQtR0J0bUXS5GAABIQnjuKEbMmS9GAABIQs6wKEb63C5GAABIQqYxKEYAAAAAAwAAAAIAAABsYW1iZXJ0MQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAADAPgAAID8AAMA+AAAAAAAAgD4AAIA+AQAAAAMAAAAAAAAAbGFtYmVydDEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAID8AACA/AADAPgAAAAAAAIA+AAAAAAAAAAAAAAAAAAAAAAAAAAAAAA==")),
        ("Turret_OrderTurretShrine.SCB", "48E18A72F695C31BC3498305E8CE5D2193382F5018723D4A4C378041FB1B9A66", Convert.FromBase64String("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")),
        ("Turret_ChaosTurretShrine.SCB", "41B6A8CE921CDD7DEB43448EBE0694541E05CF0DCA90E52E3AC7EF128A5DD190", Convert.FromBase64String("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")),
    ];

    /// <summary>Brings <paramref name="gameRelease"/>'s Map3 scene to the ARAM turrets; returns what it did, for the start's log.</summary>
    internal static string Apply(string gameRelease)
    {
        var scene = Path.Combine(gameRelease, "LEVELS", "Map3", "Scene");
        if (!Directory.Exists(scene)) return "no LEVELS\\Map3\\Scene";
        var done = new List<string>();
        foreach (var (name, sha, bytes) in Meshes)
        {
            if (Convert.ToHexString(SHA256.HashData(bytes)) != sha) throw new InvalidDataException($"{name}: the embedded mesh is damaged");
            var path = Path.Combine(scene, name);
            if (File.Exists(path))
            {
                var current = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
                done.Add($"{name} {(current == sha ? "ready" : "left as it is (not ours)")}");
                if (current != sha) return string.Join(", ", done) + ", room.dsc not changed";
                continue;
            }
            var temporary = path + ".aram";
            File.WriteAllBytes(temporary, bytes);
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
        if (Convert.ToHexString(SHA256.HashData(AramPropsBytes)) != AramProps) throw new InvalidDataException("CreateLevelProps.luaobj: the embedded script is damaged");
        var path = Path.Combine(gameRelease, "LEVELS", "Map3", "Scripts", "CreateLevelProps.luaobj");
        if (!File.Exists(path)) return "CreateLevelProps.luaobj missing";
        var sha = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(path)));
        if (sha == AramProps) return "CreateLevelProps.luaobj ready";
        if (sha != StockProps) return "CreateLevelProps.luaobj left as it is (not the stock file)";
        File.WriteAllBytes(path + ".aram", AramPropsBytes);
        File.Move(path + ".aram", path, overwrite: true);
        return "CreateLevelProps.luaobj changed";
    }
}

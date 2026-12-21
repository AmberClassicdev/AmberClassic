using System.Text;
using Amberline.Core;

namespace Amberline.Data;

/// <summary>Placements read from the shipped static scene meshes (<c>LEVELS/&lt;map&gt;/Scene/*.SCB</c>).</summary>
public static class SceneMesh
{
    /// <summary>
    /// The mesh's own name (the header's 128-byte field after the magic and version): the name the client gives the scene object and
    /// hashes into its network id (ObjectManager_RegisterNetworkWorld). It is not
    /// always the file's spelling: Map4's ChaosShop01.SCB holds <c>chaosShop01</c> (batch 704).
    /// </summary>
    public static string Name(string path)
    {
        var header = new byte[140];
        using (var file = File.OpenRead(path))
            file.ReadExactly(header);
        if (Encoding.ASCII.GetString(header, 0, 8) != "r3d2Mesh")
            throw new InvalidDataException($"{path} is not an r3d2Mesh file");
        var name = header.AsSpan(12);
        var end = name.IndexOf((byte)0);
        return Encoding.ASCII.GetString(end < 0 ? name : name[..end]);
    }

    /// <summary>
    /// The CentralPoint of a static mesh (r3d2Mesh .SCB, versions 2.2 and 3.2): after the 152-byte header (name, counts, flags), the
    /// 24-byte bounding box, the optional 4-byte vertex type of 3.2, the vertices (and per-vertex colours when the type is 1), three floats.
    /// </summary>
    public static Position3 CentralPoint(string path)
    {
        var data = File.ReadAllBytes(path);
        if (data.Length < 160 || Encoding.ASCII.GetString(data, 0, 8) != "r3d2Mesh")
            throw new InvalidDataException($"{path} is not an r3d2Mesh file");
        var major = BitConverter.ToUInt16(data, 8);
        var minor = BitConverter.ToUInt16(data, 10);
        var vertexCount = (int)BitConverter.ToUInt32(data, 140);
        var offset = 152 + 24;
        var vertexType = 0u;
        if (major == 3 && minor == 2) { vertexType = BitConverter.ToUInt32(data, offset); offset += 4; }
        offset += 12 * vertexCount;
        if (vertexType == 1) offset += 4 * vertexCount;
        return new Position3(BitConverter.ToSingle(data, offset), BitConverter.ToSingle(data, offset + 4),
            BitConverter.ToSingle(data, offset + 8));
    }

    /// <summary>
    /// A scene object's world position. Map 10 (the 1.0.0.150 Twisted Treeline) ships a <c>.sco</c> beside each <c>.SCB</c> whose CentralPoint is
    /// not the .SCB's: the .SCB pivot is a corner of the mesh (the Order nexus's is 294 units from the .sco point, 330 from the centre of its
    /// mesh; a turret's, the far corner of its box). Riot's server places objects at the <c>.sco</c> point: in the 1.0.0.151 Twisted Treeline
    /// replay 0b45a6be every position that matches a scene object (both teams' respawn point in the 0xB7 packets, two turrets in the 0x1A
    /// attack packets) is the <c>.sco</c> value to four decimals, and none is a .SCB value. Other maps keep the .SCB point
    /// (<see cref="CentralPoint"/>): Map1's equals its mesh centre.
    /// </summary>
    public static Position3 PlacementPoint(string scbPath, int mapId)
    {
        if (mapId == 10)
        {
            var sco = Path.ChangeExtension(scbPath, ".sco");
            if (!File.Exists(sco)) sco = Path.ChangeExtension(scbPath, ".SCO");
            if (File.Exists(sco) && ScoCentralPoint(sco) is { } point) return point;
        }
        return CentralPoint(scbPath);
    }

    private static Position3? ScoCentralPoint(string path)
    {
        foreach (var line in File.ReadLines(path))
        {
            if (!line.StartsWith("CentralPoint", StringComparison.Ordinal)) continue;
            var values = line[(line.IndexOf('=') + 1)..].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (values.Length == 3 &&
                float.TryParse(values[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x) &&
                float.TryParse(values[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var y) &&
                float.TryParse(values[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var z))
                return new Position3(x, y, z);
            return null;
        }
        return null;
    }
}

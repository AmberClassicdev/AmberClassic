using System.IO.Compression;
using System.Security.Cryptography;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (Amber Classic practice tool, owner's request of 18 December 2026): the clickable practice panel in the game client's chat movie,
/// <c>DATA\Menu\HudChat.gfx</c> (Scaleform, ActionScript 2). Two of the movie's DoInitAction tags are replaced: <c>Riot.Hud.Main</c> (sprite
/// 20505) gains the panel, and <c>Riot.Hud.Communication.CommandParser</c> (sprite 20480) hands every chat line to it first. The panel stays
/// hidden until a chat line holds "[Practice]" (the server's greeting to a seat that may cheat, PracticeTool.Greeting); each button sends one
/// chat command as the chat's Enter key does (<c>fscommand("ChatSend", text)</c>), opening the chat entry first when it is closed (with the entry
/// closed, ChatSend only opens it: owner's test, 18 December 2026).
/// <para>
/// The tags were built with JPEXS from the client's own scripts plus the panel, so they are not kept here: <see cref="ServerPart"/> fetches them.
/// Only the stock file (<see cref="Stock"/>) is changed, and only
/// when the result is exactly the expected movie (<see cref="PatchedBody"/>, the hash of the uncompressed movie after its 8-byte header). The stock
/// file is kept beside it as <c>HudChat.gfx.before-practice</c>.
/// </para>
/// </summary>
internal static class HudPracticePanel
{
    internal const string Stock = "E290C76AFFB1BED36449283EB8262CC60A3CF8F0BCB2D9E9022B256939B7C2DD";
    internal const string PatchedBody = "86723716089C0BD7ED6A7F72254CDEA28E5C0D9B2D3839092D8DFFC2C41EDE3F";

    /// <summary>The uncompressed bodies of the panel's earlier versions: such a movie is rebuilt from the stock file kept beside it.</summary>
    internal static readonly string[] EarlierBodies = ["964919BEC6E7915B5344CE7E9613E152E965FDB12F2DDFBE842C97894350FE46", "50C77CCF15E75E6F005D1E66C25B5C8654B1CBEA3E3B1BD2EF9CE97F78B5C5AA",
        "D33702C7DD0599EE1A74A10CC7D65F69CC43D3F965B9D46F4F12F6F3747F5309"];
    private const ushort DoInitAction = 59;

    private static readonly (int Index, ushort Sprite, string StockSha, string Part, string PartSha)[] Tags =
    [
        (63, 20480, "167C9AEB0DF42A4BA78E1E3BF7C6BFAEC597E0D51FFB7AA743EF5E6EF7A04359",
            "hud-practice-63.bin", "CE8C75BECD6D85D33650737179BFCD0C94FD0695D7F8CD6A4A739EBA20496074"),
        (138, 20505, "D754F7069A9B38B3EB36C299323F39F4054B0565393747AC79F66958F595ECD7",
            "hud-practice-138.bin", "C17874BE3EE9D21D20645F6BF41131B49015AD040F4D050BC93715B1BC22DE31"),
    ];

    /// <summary>Brings <paramref name="gameRelease"/>'s chat movie to the practice panel; returns what it did, for the start's log.</summary>
    internal static string Apply(string gameRelease, Func<string, string, byte[]>? part = null)
    {
        var path = Path.Combine(gameRelease, "DATA", "Menu", "HudChat.gfx");
        if (!File.Exists(path)) return "no DATA\\Menu\\HudChat.gfx";
        var bytes = File.ReadAllBytes(path);
        if (IsPatched(bytes)) return "HudChat.gfx ready";
        var backup = path + ".before-practice";
        var earlier = IsEarlier(bytes);
        // An earlier panel is rebuilt from the stock file the first change kept.
        if (earlier && File.Exists(backup)) bytes = File.ReadAllBytes(backup);
        if (Convert.ToHexString(SHA256.HashData(bytes)) != Stock)
            return earlier ? "HudChat.gfx left as it is (an earlier panel without its stock copy)" : "HudChat.gfx left as it is (not the stock file)";
        var next = Patch(bytes, part);
        if (!File.Exists(backup)) File.WriteAllBytes(backup, bytes);
        File.WriteAllBytes(path + ".practice", next);
        File.Move(path + ".practice", path, overwrite: true);
        return earlier ? "HudChat.gfx updated" : "HudChat.gfx changed";
    }

    /// <summary>Whether <paramref name="file"/> is the patched movie (its uncompressed body is the expected one).</summary>
    internal static bool IsPatched(byte[] file)
    {
        try { return Convert.ToHexString(SHA256.HashData(Body(file))) == PatchedBody; }
        catch (Exception ex) when (ex is InvalidDataException or IOException) { return false; }
    }

    private static bool IsEarlier(byte[] file)
    {
        try { return EarlierBodies.Contains(Convert.ToHexString(SHA256.HashData(Body(file)))); }
        catch (Exception ex) when (ex is InvalidDataException or IOException) { return false; }
    }

    /// <summary>The stock movie with the two tags replaced, compressed again ("CFX", zlib).</summary>
    internal static byte[] Patch(byte[] stock, Func<string, string, byte[]>? part = null)
    {
        var body = Body(stock);
        var rect = (5 + (body[0] >> 3) * 4 + 7) / 8;
        var output = new MemoryStream();
        output.Write(body, 0, rect + 4);
        var position = rect + 4;
        var index = 0;
        var replaced = 0;
        while (position < body.Length)
        {
            var header = BitConverter.ToUInt16(body, position);
            var code = (ushort)(header >> 6);
            var length = header & 0x3f;
            var headerLength = 2;
            if (length == 0x3f) { length = BitConverter.ToInt32(body, position + 2); headerLength = 6; }
            var tag = body.AsSpan(position + headerLength, length);
            var patch = Tags.FirstOrDefault(item => item.Index == index);
            if (patch.Part is not null)
            {
                if (code != DoInitAction || BitConverter.ToUInt16(tag[..2]) != patch.Sprite || Convert.ToHexString(SHA256.HashData(tag)) != patch.StockSha)
                    throw new InvalidDataException($"HudChat.gfx: tag {index} is not the expected one");
                var replacement = (part ?? ServerPart.Fetch)(patch.Part, patch.PartSha);
                output.Write(BitConverter.GetBytes((ushort)((DoInitAction << 6) | 0x3f)));
                output.Write(BitConverter.GetBytes(replacement.Length));
                output.Write(replacement);
                replaced++;
            }
            else output.Write(body, position, headerLength + length);
            position += headerLength + length;
            index++;
            if (code == 0) break;
        }
        var next = output.ToArray();
        if (replaced != Tags.Length || Convert.ToHexString(SHA256.HashData(next)) != PatchedBody)
            throw new InvalidDataException("HudChat.gfx: the change did not give the expected movie");
        var file = new MemoryStream();
        file.Write("CFX"u8);
        file.WriteByte(stock[3]);
        file.Write(BitConverter.GetBytes(next.Length + 8));
        using (var zlib = new ZLibStream(file, CompressionLevel.Optimal, leaveOpen: true)) zlib.Write(next);
        return file.ToArray();
    }

    /// <summary>The uncompressed movie after the 8-byte header of a "CFX" (zlib) or "GFX" (plain) file.</summary>
    private static byte[] Body(byte[] file)
    {
        if (file.Length < 8 || file[1] != (byte)'F' || file[2] != (byte)'X') throw new InvalidDataException("not a Scaleform movie");
        if (file[0] == (byte)'G') return file[8..];
        if (file[0] != (byte)'C') throw new InvalidDataException("not a Scaleform movie");
        using var zlib = new ZLibStream(new MemoryStream(file, 8, file.Length - 8), CompressionMode.Decompress);
        var body = new MemoryStream();
        zlib.CopyTo(body);
        return body.ToArray();
    }
}

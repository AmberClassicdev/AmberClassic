using System.IO.Compression;
using System.Security.Cryptography;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (owner's ask of 27 December 2026): a search box in the game's item shop. Riot's 1.0.0.150 shop has none. This is its half in the
/// shop's movie, <c>DATA\Menu\ItemShop.gfx</c>; the keyboard comes from <see cref="GameShopKeyboard"/>. The box stays hidden until that half
/// answers, so a game it could not change shows Riot's shop.
/// <para>One DoInitAction tag of the stock movie is replaced (our source and how to build it: <c>tools/item-shop-search</c>). The new tag holds the
/// client's own class too, so it is not kept here: <see cref="ServerPart"/> fetches it when the movie is still to be changed. Only the exact stock
/// file is changed, and it is kept beside it as <c>ItemShop.gfx.before-search</c>.</para>
/// </summary>
internal static class ItemShopSearch
{
    /// <summary>SHA-256 of the stock 1.0.0.150 ItemShop.gfx.</summary>
    internal const string Stock = "BFBC4E106A408BAD84CEAF2B59565887692598C5243E66E1893C2F23FBDD506A";
    /// <summary>SHA-256 of the changed movie, uncompressed, without its 8-byte header.</summary>
    internal const string ChangedBody = "B58CA28563927CB481D66AFEE4642071EB77FB5BE13C13BFD1132CB5ED5A96B1";

    /// <summary>The new tag's file on the file host and its SHA-256.</summary>
    internal const string TagFile = "item-shop-search-1.bin";
    internal const string TagSha = "3DBE55F3A599F807BE0F29B84CE9B73C48946B92D32DF7ABFD090F12D1EF2B3C";

    private const int DoInitAction = 59;
    private const int TagIndex = 402;
    private const string StockTag = "7EBBD39A8FFC52C81FF639988B861A220461E103BC55008561D0CBF1E21D98A8";

    /// <summary>
    /// Puts the search box in <paramref name="gameRelease"/>'s shop movie; returns what it did, for the start's log. <paramref name="part"/> gives the
    /// new tag (<see cref="ServerPart.Fetch"/>; a test's own otherwise).
    /// </summary>
    internal static string Apply(string gameRelease, Func<string, string, byte[]>? part = null)
    {
        var path = Path.Combine(gameRelease, "DATA", "Menu", "ItemShop.gfx");
        if (!File.Exists(path)) return "no DATA\\Menu\\ItemShop.gfx";
        var bytes = File.ReadAllBytes(path);
        if (IsChanged(bytes)) return "ItemShop.gfx ready";
        if (Sha(bytes) != Stock) return "ItemShop.gfx left as it is (not the stock file)";
        var next = Change(bytes, (part ?? ServerPart.Fetch)(TagFile, TagSha));
        File.WriteAllBytes(path + ".before-search", bytes);
        File.WriteAllBytes(path + ".search", next);
        File.Move(path + ".search", path, overwrite: true);
        return "ItemShop.gfx changed";
    }

    internal static bool IsChanged(byte[] file)
    {
        try { return Sha(Body(file)) == ChangedBody; }
        catch (InvalidDataException) { return false; }
    }

    /// <summary>The stock movie with its tag replaced, compressed again ("CFX", zlib).</summary>
    internal static byte[] Change(byte[] stock, byte[] tag)
    {
        var body = Body(stock);
        var position = (5 + (body[0] >> 3) * 4 + 7) / 8 + 4;   // the frame's rectangle, rate and count
        int length, header;
        for (var index = 0; ; index++)
        {
            length = BitConverter.ToUInt16(body, position) & 0x3F;
            header = 2;
            if (length == 0x3F) { length = BitConverter.ToInt32(body, position + 2); header = 6; }
            if (index == TagIndex) break;
            position += header + length;
        }
        if (BitConverter.ToUInt16(body, position) >> 6 != DoInitAction || Sha(body.AsSpan(position + header, length)) != StockTag)
            throw new InvalidDataException("ItemShop.gfx: the tag to replace is not the expected one");
        byte[] next = [.. body[..position], .. BitConverter.GetBytes((ushort)((DoInitAction << 6) | 0x3F)), .. BitConverter.GetBytes(tag.Length),
            .. tag, .. body[(position + header + length)..]];
        if (Sha(next) != ChangedBody) throw new InvalidDataException("ItemShop.gfx: the change did not give the expected movie");
        var file = new MemoryStream();
        file.Write("CFX"u8);
        file.WriteByte(stock[3]);
        file.Write(BitConverter.GetBytes(next.Length + 8));
        using (var zlib = new ZLibStream(file, CompressionLevel.Optimal, leaveOpen: true)) zlib.Write(next);
        return file.ToArray();
    }

    /// <summary>The uncompressed movie after the 8-byte header of a "CFX" (zlib) file.</summary>
    private static byte[] Body(byte[] file)
    {
        if (file.Length < 8 || !file.AsSpan().StartsWith("CFX"u8)) throw new InvalidDataException("not a compressed Scaleform movie");
        using var zlib = new ZLibStream(new MemoryStream(file, 8, file.Length - 8), CompressionMode.Decompress);
        var body = new MemoryStream();
        zlib.CopyTo(body);
        return body.ToArray();
    }

    private static string Sha(ReadOnlySpan<byte> bytes) => Convert.ToHexString(SHA256.HashData(bytes));
}

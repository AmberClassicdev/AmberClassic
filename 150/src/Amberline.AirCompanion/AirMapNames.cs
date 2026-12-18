using System.IO.Compression;
using System.Security.Cryptography;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (Amber Classic, owner's request of 17 December 2026): the autumn rift's tile (map 2) launches Proving Grounds, and the stock AIR
/// client has no name for map 2 (it shows "**SummonersRiftWinter"). Its locale bundles (assets/locale/resources-&lt;locale&gt;.swf, a compressed
/// SWF of Flex resource classes) name map 3 instead (map_displayname_3, "Tutorial"), which the client never shows in a custom game. So before
/// each start the player tool renames that key map_displayname_2 (one byte of the string pool) and points its value at the bundle's own name
/// of the Basic Tutorial's arena (basic_tutorial_game_mode_subtitle: "Proving Grounds", "Centre d'entraînement", ...; the same two-byte index
/// width, so nothing moves). A file is only ever changed from the stock 1.52 bytes, which its SHA-256 and its inflated body's prove; anything
/// else is left as it is. The AIR runtime does not check the package signature of an installed client (Amberline already rewrites
/// lol.properties, which META-INF/signatures.xml lists too). It never stops a start: the caller logs a failure.
/// </summary>
internal static class AirMapNames
{
    private sealed record Bundle(string File, string Stock, string Body, string Ready, (int Offset, string Old, string New)[] Patches);

    private static readonly Bundle[] Bundles =
    [
        new("resources-de_DE.swf", "D4094D2D1DAD37570723D6D91182369993E6C6C4654085DDF5D2D19AB9F3572E", "8AD150DBFBFF3A1C20243640D3460F941EC36C3C4F02EA6AFE494182CD8F0A62", "31842FA23B69B42B407AE710EA4D3D8E26988CE364288B889D8B653D2EE19B5A", [(734456, "33", "32"), (780401, "f60b", "8206")]),
        new("resources-en_GB.swf", "75DA29262879B32A200A801CD4D73E4BF239EDC9C6030CF15DDFE18957E1605E", "E82CB9BFF6368A1E3F29D69688CD1DE439EE76D21CA6E9FAF6467CC19894F35C", "003132A7748C57E259F8FDD59A4EDF0148D174584F21725C6C1644EF64A0D37A", [(74924, "33", "32"), (660719, "8f0b", "d40f")]),
        new("resources-en_US.swf", "2E7415C2367F0155FA897D119BF994F63A8D769B64E6C9E4FABC7C7B9F127B2F", "305C8E93EBFD80C441A70D1815A52A02E76EC44A46EC85CCDBC5A98A79F78597", "B75F812256F667FDF10487FF5FF595CDF84128F4C11C9BD2544D20FC83F4BAAF", [(128583, "33", "32"), (664001, "9314", "d03d")]),
        new("resources-es_ES.swf", "81AFF03B4C39383B5564E1B89253F9D8BB22CD9EDDC90FAAEEB1215A9D61CE1C", "045DE4D38AE80D63127877F657AC9E3E405135E0830B4D5BF6D752756F6A7D7B", "D3718EB894BC3DB43E580F4DD9C0BEADDA4D6FEAF7ADBB69E1989E62473EBEAB", [(457112, "33", "32"), (730891, "f020", "8025")]),
        new("resources-fr_FR.swf", "75CF8880D0C84EEC978E669B27D4968E143001057EFCA07D15FCA7245234D287", "00EA8AB48CBD3C23681CE12AB4560E47A2382B5F7450B36DD760A5E6F87EFE74", "96445A139BE991641A28DDEBE2E7DB1B8D989D08F149B935BA2A3E99165F9929", [(44345, "33", "32"), (712043, "cf01", "da27")]),
        new("resources-ko_KR.swf", "DF4B9E7A1CCB89EAD8F1BB4E7DB971BA7218858033275E0587E0F9B961132ECC", "7C73646F7837AB2043FF4BA06FC5B8CC5247643DD229DF961CFA59FACB12DCFF", "0E92B62CC42B4C707A51E888591BE85650B0338175641C51B938214799BC6195", [(762856, "33", "32"), (801276, "912a", "902b")]),
        new("resources-pl_PL.swf", "3431AB2FC096E1339149D64EA51F2506F084F3572F1804FE60DE100FF042D7FF", "55DBD325E3EE96DB97088F154EEFDAB387DF6D8A6298FF704CC886C64A781D28", "DE3DBF37E50469F60032F73D3D37F6E55BD17FE202CF3265C2B0124E2D683D29", [(54976, "33", "32"), (691780, "a004", "fb35")]),
    ];

    internal static string Apply(string airRoot)
    {
        var folder = Path.Combine(airRoot, "assets", "locale");
        if (!Directory.Exists(folder)) return "no assets\\locale";
        var changed = 0; var ready = 0; var other = 0;
        foreach (var bundle in Bundles)
        {
            var path = Path.Combine(folder, bundle.File);
            if (!File.Exists(path)) continue;
            switch (Patch(path, bundle))
            {
                case "changed": changed++; break;
                case "ready": ready++; break;
                default: other++; break;
            }
        }
        return $"locale bundles: {changed} changed, {ready} ready, {other} left as they are";
    }

    private static string Patch(string path, Bundle bundle)
    {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length < 8 || bytes[0] != (byte)'C' || bytes[1] != (byte)'W' || bytes[2] != (byte)'S') return "other";
        var body = Inflate(bytes);
        var bodySha = Convert.ToHexString(SHA256.HashData(body));
        if (bodySha == bundle.Ready) return "ready";
        if (Convert.ToHexString(SHA256.HashData(bytes)) != bundle.Stock || bodySha != bundle.Body) return "other";
        foreach (var (offset, old, replacement) in bundle.Patches)
        {
            var was = Convert.FromHexString(old);
            var now = Convert.FromHexString(replacement);
            if (was.Length != now.Length || !body.AsSpan(offset, was.Length).SequenceEqual(was))
                throw new InvalidDataException($"{bundle.File}: not the stock bytes at {offset}");
            now.CopyTo(body, offset);
        }
        if (Convert.ToHexString(SHA256.HashData(body)) != bundle.Ready) throw new InvalidDataException($"{bundle.File}: the change did not give the expected bundle");
        using var output = new MemoryStream();
        output.Write(bytes, 0, 8);   // CWS, the version and the inflated length, which the change keeps
        using (var zlib = new ZLibStream(output, CompressionLevel.SmallestSize, leaveOpen: true)) zlib.Write(body);
        var check = Inflate(output.ToArray());
        if (Convert.ToHexString(SHA256.HashData(check)) != bundle.Ready) throw new InvalidDataException($"{bundle.File}: the rewritten file does not inflate to the change");
        var temporary = path + ".amber";
        File.WriteAllBytes(temporary, output.ToArray());
        File.Move(temporary, path, overwrite: true);
        return "changed";
    }

    private static byte[] Inflate(byte[] swf)
    {
        using var input = new MemoryStream(swf, 8, swf.Length - 8);
        using var zlib = new ZLibStream(input, CompressionMode.Decompress);
        using var body = new MemoryStream();
        zlib.CopyTo(body);
        return body.ToArray();
    }
}

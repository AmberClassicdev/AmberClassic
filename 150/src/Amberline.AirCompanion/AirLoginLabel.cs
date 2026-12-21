using System.IO.Compression;
using System.Text;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (Amber Classic, owner's request of 18 December 2026): the login form's "Remember Username" box is the "stay signed in"
/// switch (<see cref="StaySignedInFile"/>), so before each start the player tool renames it in the client's login bundles. 1.0.0.150 line
/// (owner, 20 December 2026: "le .150 ne retient pas les mdp"): AIR 1.70 keeps the login form's texts in its own bundles,
/// assets/locale/login/login-&lt;locale&gt;.swf (eleven locales; 1.52 had them in assets/locale/resources-&lt;locale&gt;.swf), read by
/// mod/lgn's LoginView. The text is the value of <c>login_checkbox_rememberUsername</c>, a string of the bundle's ABC pool pushed right
/// after its key, used nowhere else; it is rewritten in place (the pool keeps its count and order, so no index moves) and the DoABC tag's
/// and the file's lengths follow. Only a bundle whose value is still the stock 1.70 text of its locale changes; one that already has the
/// new text is left as it is, and anything else too. It never stops a start: what it did is one line of the start's log.
/// </summary>
internal static class AirLoginLabel
{
    private const string Key = "login_checkbox_rememberUsername";

    /// <summary>Per bundle: the stock 1.70 text (read from the shipped 1.70.12_10_25_23_35 bundles) and the new one. The seven locales 1.52
    /// also had keep 1.52's texts; the Greek, Brazilian Portuguese, Romanian and Turkish labels are Reconstruction (no Amber text existed).</summary>
    internal static readonly (string File, string Stock, string Label)[] Labels =
    [
        ("login-de_DE.swf", "Benutzernamen merken", "Angemeldet bleiben"),
        ("login-el_GR.swf", "Απομνημόνευση χρήστη", "Παραμονή σύνδεσης"),
        ("login-en_GB.swf", "Remember Username", "Stay signed in"),
        ("login-en_US.swf", "Remember Username", "Stay signed in"),
        ("login-es_ES.swf", "Recordar nombre de usuario", "Mantener sesión iniciada"),
        ("login-fr_FR.swf", "Mémoriser nom d'utilisateur", "Rester connecté"),
        ("login-ko_KR.swf", "계정 이름 기억하기", "로그인 상태 유지"),
        ("login-pl_PL.swf", "Zapamiętaj nazwę użytkownika", "Nie wylogowuj mnie"),
        ("login-pt_BR.swf", "Lembrar Nome de Usuário", "Manter conectado"),
        ("login-ro_RO.swf", "Reține utilizator", "Rămâi conectat"),
        ("login-tr_TR.swf", "Kullanıcı Adını Hatırla", "Oturumu açık tut"),
        // Only in the Chinese packs (LanguagePacks.DeployAir), read from the tmnt realm's 1.70 bundles; both labels are Reconstruction.
        ("login-zh_CN.swf", "记住用户名", "保持登录状态"),
        ("login-zh_TW.swf", "記住帳號", "保持登入狀態"),
    ];

    internal static string Apply(string airRoot)
    {
        var folder = Path.Combine(airRoot, "assets", "locale", "login");
        if (!Directory.Exists(folder)) return "login label: no assets\\locale\\login";
        int changed = 0, ready = 0, other = 0;
        foreach (var (file, stock, label) in Labels)
        {
            var path = Path.Combine(folder, file);
            if (!File.Exists(path)) continue;
            string result;
            try { result = Patch(path, stock, label); }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException or IndexOutOfRangeException
                                                  or ArgumentException) { result = "other"; }
            switch (result)
            {
                case "changed": changed++; break;
                case "ready": ready++; break;
                default: other++; break;
            }
        }
        return $"login label: {changed} changed, {ready} ready, {other} left as they are";
    }

    /// <summary>"changed", "ready" (the new text is there) or "other" (not understood, or another text: left as it is).</summary>
    internal static string Patch(string path, string stock, string label)
    {
        var bytes = File.ReadAllBytes(path);
        var rewritten = Rewrite(bytes, stock, label, out var state);
        if (rewritten is null) return state;
        var temporary = path + ".amber";
        File.WriteAllBytes(temporary, rewritten);
        File.Move(temporary, path, overwrite: true);
        return "changed";
    }

    /// <summary>The file with the label's value replaced; null with <paramref name="state"/> "ready" or "other" when nothing changes.</summary>
    internal static byte[]? Rewrite(byte[] swf, string stock, string label, out string state)
    {
        state = "other";
        if (swf.Length < 9 || swf[0] != (byte)'C' || swf[1] != (byte)'W' || swf[2] != (byte)'S') return null;
        var body = Inflate(swf);
        if (BitConverter.ToUInt32(swf, 4) != body.Length + 8) return null;
        // The body starts after the 8-byte header: the frame rectangle, then the frame rate and count (4 bytes), then the tags.
        var nbits = body[0] >> 3;
        var at = (5 + 4 * nbits + 7) / 8 + 4;
        while (at + 2 <= body.Length)
        {
            var tagStart = at;
            var codeAndLength = BitConverter.ToUInt16(body, at);
            at += 2;
            var code = codeAndLength >> 6;
            var length = codeAndLength & 0x3F;
            var longForm = length == 0x3F;
            if (longForm) { length = checked((int)BitConverter.ToUInt32(body, at)); at += 4; }
            var content = at;
            if (content + length > body.Length) return null;
            at += length;
            if (code == 0) break;
            if (code != 82 || !longForm) continue;
            // DoABC: 4 bytes of flags, a null-terminated name, then the ABC.
            var nameEnd = Array.IndexOf(body, (byte)0, content + 4, length - 4);
            if (nameEnd < 0) return null;
            var abcStart = nameEnd + 1;
            var abc = body.AsSpan(abcStart, content + length - abcStart);
            var pool = StringPool(abc);
            var key = pool.FindIndex(entry => entry.Text == Key);
            if (key < 0) continue;
            var value = ValueAfter(abc, key + 1);
            if (value is not { } index || index < 1 || index > pool.Count) return null;
            var entry = pool[index - 1];
            if (entry.Text == label) { state = "ready"; return null; }
            if (entry.Text != stock) return null;
            var replacement = U30(Encoding.UTF8.GetByteCount(label)).Concat(Encoding.UTF8.GetBytes(label)).ToArray();
            var oldStart = abcStart + entry.Prefix;
            var oldEnd = abcStart + entry.End;
            var delta = replacement.Length - (oldEnd - oldStart);
            var output = new byte[body.Length + delta];
            body.AsSpan(0, oldStart).CopyTo(output);
            replacement.CopyTo(output, oldStart);
            body.AsSpan(oldEnd).CopyTo(output.AsSpan(oldStart + replacement.Length));
            BitConverter.GetBytes((uint)(length + delta)).CopyTo(output, tagStart + 2);
            var file = new byte[8];
            swf.AsSpan(0, 8).CopyTo(file);
            BitConverter.GetBytes((uint)(output.Length + 8)).CopyTo(file, 4);
            using var stream = new MemoryStream();
            stream.Write(file);
            using (var zlib = new ZLibStream(stream, CompressionLevel.SmallestSize, leaveOpen: true)) zlib.Write(output);
            var result = stream.ToArray();
            if (!Inflate(result).AsSpan().SequenceEqual(output)) throw new InvalidDataException("the rewritten bundle does not inflate to the change");
            var check = StringPool(Inflate(result).AsSpan(abcStart, content + length + delta - abcStart));
            if (check.Count != pool.Count || check[index - 1].Text != label) throw new InvalidDataException("the rewritten bundle does not read back");
            return result;
        }
        return null;
    }

    private sealed record PoolEntry(int Prefix, int End, string Text);

    /// <summary>The ABC's string pool (index 1 is the first entry): each string's start (its length prefix), end and text.</summary>
    private static List<PoolEntry> StringPool(ReadOnlySpan<byte> abc)
    {
        var at = 4; // minor and major version
        for (var kind = 0; kind < 2; kind++)
        {
            var count = ReadU30(abc, ref at);
            for (var i = 1; i < count; i++) ReadU30(abc, ref at);
        }
        var doubles = ReadU30(abc, ref at);
        if (doubles > 1) at += 8 * (doubles - 1);
        var strings = ReadU30(abc, ref at);
        var pool = new List<PoolEntry>(Math.Max(0, strings - 1));
        for (var i = 1; i < strings; i++)
        {
            var start = at;
            var size = ReadU30(abc, ref at);
            pool.Add(new PoolEntry(start, at + size, Encoding.UTF8.GetString(abc.Slice(at, size))));
            at += size;
        }
        return pool;
    }

    /// <summary>The string pushed right after the key (pushstring key; pushstring value), when that pair occurs exactly once.</summary>
    private static int? ValueAfter(ReadOnlySpan<byte> abc, int key)
    {
        var pattern = new byte[] { 0x2C }.Concat(U30(key)).Append((byte)0x2C).ToArray();
        int? found = null;
        for (var at = abc.IndexOf(pattern); at >= 0;)
        {
            if (found is not null) return null;
            var read = at + pattern.Length;
            found = ReadU30(abc, ref read);
            var next = abc[(at + 1)..].IndexOf(pattern);
            at = next < 0 ? -1 : at + 1 + next;
        }
        return found;
    }

    private static int ReadU30(ReadOnlySpan<byte> data, ref int at)
    {
        var value = 0;
        for (var shift = 0; shift < 35; shift += 7)
        {
            var b = data[at++];
            value |= (b & 0x7F) << shift;
            if ((b & 0x80) == 0) return value;
        }
        throw new InvalidDataException("a u30 longer than 5 bytes");
    }

    private static byte[] U30(int value)
    {
        var bytes = new List<byte>();
        do
        {
            var b = (byte)(value & 0x7F);
            value >>= 7;
            bytes.Add(value != 0 ? (byte)(b | 0x80) : b);
        } while (value != 0);
        return [.. bytes];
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

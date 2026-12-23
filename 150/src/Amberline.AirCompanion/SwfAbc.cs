using System.IO.Compression;
using System.Text;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (Amber Classic, 1.0.0.150 line): one DoABC tag of a compressed AIR SWF, opened far enough to append strings to its pool and to insert
/// instructions into a method body that has no jump and no exception range (<see cref="AirRiftMaps"/>), or to replace some by as many bytes where there
/// are jumps (<see cref="AirLobbyBots"/>). Appending keeps every existing index; the
/// lengths that change (the body's code, the tag, the file) are written again. The ABC layout is Adobe's AVM2 overview, section 4.
/// </summary>
internal sealed class SwfAbc
{
    /// <summary>A method body: where its max_stack is, where its code starts and ends, and whether it has exception ranges (offsets into the ABC).</summary>
    internal sealed record Body(int MaxStack, int CodeLength, int CodeStart, int CodeEnd, bool Exceptions);

    private readonly byte[] _swf, _body;
    private readonly int _tagLength, _abcStart, _abcEnd;
    private readonly int _countAt, _countEnd, _poolEnd;

    /// <summary>The string pool; index 0 is the empty any-name entry.</summary>
    internal IReadOnlyList<string> Strings { get; }

    internal IReadOnlyList<Body> Bodies { get; }

    internal ReadOnlySpan<byte> Abc => _body.AsSpan(_abcStart, _abcEnd - _abcStart);

    private SwfAbc(byte[] swf, byte[] body, int tagLength, int abcStart, int abcEnd)
    {
        (_swf, _body, _tagLength, _abcStart, _abcEnd) = (swf, body, tagLength, abcStart, abcEnd);
        var read = new Reader(body, abcStart, abcEnd);
        read.Skip(4); // minor and major version
        for (var kind = 0; kind < 2; kind++)
            for (var left = read.U30() - 1; left > 0; left--) read.U30();
        read.Skip(8 * Math.Max(0, read.U30() - 1));
        _countAt = read.At;
        var strings = new List<string> { "" };
        var count = read.U30();
        _countEnd = read.At;
        for (var i = 1; i < count; i++)
        {
            var size = read.U30();
            strings.Add(Encoding.UTF8.GetString(body, read.At, size));
            read.Skip(size);
        }
        _poolEnd = read.At;
        Strings = strings;
        Bodies = ReadBodies(read, abcStart);
    }

    /// <summary>The first DoABC tag whose string pool holds <paramref name="text"/>; null when the file is not a CWS file or has none.</summary>
    internal static SwfAbc? Holding(byte[] swf, string text)
    {
        if (swf.Length < 9 || swf[0] != (byte)'C' || swf[1] != (byte)'W' || swf[2] != (byte)'S') return null;
        var body = Inflate(swf);
        if (BitConverter.ToUInt32(swf, 4) != body.Length + 8) return null;
        var needle = Encoding.UTF8.GetBytes(text);
        // After the 8-byte header: the frame rectangle, the frame rate and count (4 bytes), then the tags.
        var at = (5 + 4 * (body[0] >> 3) + 7) / 8 + 4;
        while (at + 2 <= body.Length)
        {
            var codeAndLength = BitConverter.ToUInt16(body, at);
            at += 2;
            var (code, length) = (codeAndLength >> 6, codeAndLength & 0x3F);
            var longForm = length == 0x3F;
            if (longForm) { length = checked((int)BitConverter.ToUInt32(body, at)); at += 4; }
            if (code == 0) return null;
            if (length > body.Length - at) return null;
            // DoABC: 4 bytes of flags, a null-terminated name, then the ABC. A short tag could outgrow its form, so it is not taken.
            if (code == 82 && longForm && body.AsSpan(at, length).IndexOf(needle) >= 0)
            {
                var name = Array.IndexOf(body, (byte)0, at + 4, length - 4);
                if (name >= 0)
                {
                    var abc = new SwfAbc(swf, body, at - 4, name + 1, at + length);
                    if (abc.Strings.Contains(text, StringComparer.Ordinal)) return abc;
                }
            }
            at += length;
        }
        return null;
    }

    internal int IndexOf(string text)
    {
        for (var i = 1; i < Strings.Count; i++) if (Strings[i] == text) return i;
        return -1;
    }

    /// <summary>
    /// The file with <paramref name="added"/> appended to the string pool (their indexes start at the present <see cref="Strings"/> count) and
    /// <paramref name="code"/> inserted at <paramref name="at"/> (an offset into <see cref="Abc"/>, inside <paramref name="body"/>'s code) in place of
    /// <paramref name="replaced"/> bytes, with <paramref name="stack"/> more stack.
    /// </summary>
    internal byte[] With(IReadOnlyList<string> added, Body body, int at, int replaced, byte[] code, int stack)
    {
        if (body.Exceptions || at < body.CodeStart || at + replaced > body.CodeEnd) throw new InvalidDataException("the method body is not one that can be changed");
        var codeLength = body.CodeEnd - body.CodeStart + code.Length - replaced;
        using var abc = new MemoryStream();
        void Copy(int from, int to) => abc.Write(_body, from, to - from);
        Copy(_abcStart, _countAt);
        abc.Write(U30(Strings.Count + added.Count));
        Copy(_countEnd, _poolEnd);
        foreach (var text in added)
        {
            var bytes = Encoding.UTF8.GetBytes(text);
            abc.Write(U30(bytes.Length));
            abc.Write(bytes);
        }
        var read = new Reader(_body, _abcStart + body.MaxStack, _abcEnd);
        Copy(_poolEnd, read.At);
        abc.Write(U30(read.U30() + stack));
        Copy(read.At, _abcStart + body.CodeLength);
        abc.Write(U30(codeLength));
        Copy(_abcStart + body.CodeStart, _abcStart + at);
        abc.Write(code);
        Copy(_abcStart + at + replaced, _abcEnd);

        var delta = checked((int)abc.Length) - (_abcEnd - _abcStart);
        var output = new byte[_body.Length + delta];
        _body.AsSpan(0, _abcStart).CopyTo(output);
        abc.ToArray().CopyTo(output, _abcStart);
        _body.AsSpan(_abcEnd).CopyTo(output.AsSpan(_abcEnd + delta));
        BitConverter.GetBytes(BitConverter.ToUInt32(_body, _tagLength) + (uint)delta).CopyTo(output, _tagLength);
        var header = _swf.AsSpan(0, 8).ToArray();
        BitConverter.GetBytes((uint)(output.Length + 8)).CopyTo(header, 4);
        using var file = new MemoryStream();
        file.Write(header);
        using (var zlib = new ZLibStream(file, CompressionLevel.SmallestSize, leaveOpen: true)) zlib.Write(output);
        return file.ToArray();
    }

    internal static byte[] U30(int value)
    {
        var bytes = new List<byte>();
        do
        {
            var low = (byte)(value & 0x7F);
            value >>= 7;
            bytes.Add(value != 0 ? (byte)(low | 0x80) : low);
        } while (value != 0);
        return [.. bytes];
    }

    internal static int ReadU30(ReadOnlySpan<byte> data, ref int at)
    {
        var value = 0;
        for (var shift = 0; shift < 35; shift += 7)
        {
            if (at >= data.Length) throw new InvalidDataException("a number past the end");
            var part = data[at++];
            value |= (part & 0x7F) << shift;
            if ((part & 0x80) == 0) return value;
        }
        throw new InvalidDataException("a u30 longer than 5 bytes");
    }

    private static List<Body> ReadBodies(Reader read, int abcStart)
    {
        for (var left = read.U30() - 1; left > 0; left--) { read.Skip(1); read.U30(); } // namespaces
        for (var left = read.U30() - 1; left > 0; left--) read.Many(read.U30()); // namespace sets
        for (var left = read.U30() - 1; left > 0; left--) // multinames
            switch (read.Byte())
            {
                case 0x07 or 0x0D or 0x09 or 0x0E: read.Many(2); break;
                case 0x0F or 0x10 or 0x1B or 0x1C: read.U30(); break;
                case 0x11 or 0x12: break;
                case 0x1D: read.U30(); read.Many(read.U30()); break;
                default: throw new InvalidDataException("an unknown multiname kind");
            }
        for (var left = read.U30(); left > 0; left--) // methods
        {
            var parameters = read.U30();
            read.Many(parameters + 2);
            var flags = read.Byte();
            if ((flags & 0x08) != 0) for (var options = read.U30(); options > 0; options--) { read.U30(); read.Skip(1); }
            if ((flags & 0x80) != 0) read.Many(parameters);
        }
        for (var left = read.U30(); left > 0; left--) { read.U30(); read.Many(2 * read.U30()); } // metadata
        var classes = read.U30();
        for (var i = 0; i < classes; i++) // instances
        {
            read.Many(2);
            if ((read.Byte() & 0x08) != 0) read.U30();
            read.Many(read.U30());
            read.U30();
            Traits(read);
        }
        for (var i = 0; i < classes; i++) { read.U30(); Traits(read); }
        for (var left = read.U30(); left > 0; left--) { read.U30(); Traits(read); } // scripts
        var bodies = new List<Body>();
        for (var left = read.U30(); left > 0; left--)
        {
            read.U30();
            var stack = read.At;
            read.Many(4);
            var length = read.At;
            var size = read.U30();
            var start = read.At;
            read.Skip(size);
            var exceptions = read.U30();
            read.Many(5 * exceptions);
            Traits(read);
            bodies.Add(new(stack - abcStart, length - abcStart, start - abcStart, start + size - abcStart, exceptions != 0));
        }
        if (!read.AtEnd) throw new InvalidDataException("the ABC does not end after its method bodies");
        return bodies;
    }

    private static void Traits(Reader read)
    {
        for (var left = read.U30(); left > 0; left--)
        {
            read.U30();
            var kind = read.Byte();
            read.Many(2);
            if ((kind & 0x0F) is 0 or 6 && read.U30() != 0) read.Skip(1);
            else if ((kind & 0x0F) > 6) throw new InvalidDataException("an unknown trait kind");
            if ((kind & 0x40) != 0) read.Many(read.U30());
        }
    }

    private static byte[] Inflate(byte[] swf)
    {
        using var input = new MemoryStream(swf, 8, swf.Length - 8);
        using var zlib = new ZLibStream(input, CompressionMode.Decompress);
        using var body = new MemoryStream();
        zlib.CopyTo(body);
        return body.ToArray();
    }

    private sealed class Reader(byte[] data, int at, int end)
    {
        internal int At { get; private set; } = at;
        internal bool AtEnd => At == end;
        internal byte Byte() { Skip(1); return data[At - 1]; }
        internal void Skip(int count)
        {
            if (count < 0 || count > end - At) throw new InvalidDataException("the ABC ends early");
            At += count;
        }
        internal int U30() { var at = At; var value = ReadU30(data.AsSpan(0, end), ref at); At = at; return value; }
        internal void Many(int count) { while (count-- > 0) U30(); }
    }
}

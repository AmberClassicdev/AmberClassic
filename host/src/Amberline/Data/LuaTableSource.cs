using System.Globalization;
using System.Text;

namespace Amberline.Data;

/// <summary>
/// Reads a script written for Amberline as Lua source: a list of global assignments whose values are table constructors,
/// strings, numbers, booleans, nil and bare names (a bare name is a global reference, as <see cref="LuaObjectReader"/> gives for a
/// GETGLOBAL of a name the chunk never set). The result has the shape <see cref="LuaObjectReader.Load"/> gives for a compiled data
/// chunk, so the BuildingBlocks loader reads both the same way.
/// <para>
/// NOT RETAIL: the 1.0.0.150 client ships its spell scripts without their gameplay blocks, and fifteen champions (and a few reworked
/// spells) have no shipped script in any release this server can read. Their scripts are written by hand in this form (150/scripts).
/// Nothing in the 1.0.0.126 or 1.0.0.132 lines reads such a file: <see cref="LuaObjectReader.Load"/> sends here only a file whose bytes
/// are not a compiled chunk, and every shipped script is one.
/// </para>
/// <para>
/// Grammar: <c>chunk := { [local] Name '=' value [';'] }</c> (a <c>local</c> is not part of the result: later values may name it); <c>value := nil | true | false | Number | String | Name | '-' Number |
/// table</c>; <c>table := '{' [ field { (',' | ';') field } [',' | ';'] ] '}'</c>; <c>field := '[' value ']' '=' value | Name '=' value |
/// value</c>. A name already assigned earlier in the chunk stands for that value, as GETGLOBAL does in a compiled chunk. Comments
/// (<c>--</c> and <c>--[[ ]]</c>) are skipped. Anything else is an error with its line number.
/// </para>
/// </summary>
public static class LuaTableSource
{
    /// <summary>Parses <paramref name="text"/>; a syntax error comes back as an Error result naming <paramref name="name"/> and the line.</summary>
    public static LuaLoadResult Load(string text, string name)
    {
        try
        {
            var globals = new Parser(text).Chunk();
            return new LuaLoadResult(LuaLoadStatus.Success, globals, null, null, Array.Empty<string>());
        }
        catch (LuaFormatException ex)
        {
            return LuaLoadResult.ErrorResult($"{name}: {ex.Message}");
        }
    }

    /// <summary>Whether <paramref name="data"/> is source text rather than a compiled chunk (a compiled chunk opens with ESC 'Lua').</summary>
    public static bool IsSource(ReadOnlySpan<byte> data) => data.Length > 0 && data[0] != 0x1b;

    private sealed class Parser(string text)
    {
        private int _position;
        private int _line = 1;
        private readonly Dictionary<string, LuaValue> _globals = new(StringComparer.Ordinal);
        private readonly Dictionary<string, LuaValue> _locals = new(StringComparer.Ordinal);

        public Dictionary<string, LuaValue> Chunk()
        {
            while (true)
            {
                Skip();
                if (_position >= text.Length) break;
                if (TryChar(';')) continue;
                var name = Name();
                var local = name == "local";
                if (local)
                {
                    Skip();
                    name = Name();
                }
                Skip();
                Expect('=');
                var value = Value();
                // A local is not a global of the result; later values may name it (a block list several hooks share).
                if (local)
                {
                    _locals[name] = value;
                    _globals.Remove(name);
                }
                else
                {
                    _locals.Remove(name);
                    // A name assigned twice keeps its first place, as the compiled chunk's global order does.
                    _globals[name] = value;
                }
            }
            return _globals;
        }

        private LuaValue Value()
        {
            Skip();
            if (_position >= text.Length) throw Error("value expected, found the end of the file");
            var c = text[_position];
            if (c == '{') return Table();
            if (c is '"' or '\'') return new LuaValue.String(QuotedString());
            if (c == '[' && Peek(1) is '[' or '=') return new LuaValue.String(LongString());
            if (c == '-' || char.IsAsciiDigit(c) || (c == '.' && Peek(1) is >= '0' and <= '9')) return new LuaValue.Number(Number());
            if (IsNameStart(c))
            {
                var name = Name();
                return name switch
                {
                    "nil" => new LuaValue.Nil(),
                    "true" => new LuaValue.Boolean(true),
                    "false" => new LuaValue.Boolean(false),
                    "function" => throw Error("functions are not data: write the behaviour as building blocks"),
                    _ => _locals.TryGetValue(name, out var local) ? local
                        : _globals.TryGetValue(name, out var value) ? value : new LuaValue.Global(name),
                };
            }
            throw Error($"unexpected '{c}'");
        }

        private LuaValue Table()
        {
            Expect('{');
            var map = new Dictionary<LuaValue, LuaValue>();
            var array = new List<LuaValue>();
            while (true)
            {
                Skip();
                if (TryChar('}')) break;
                if (text[_position] == '[' && Peek(1) is not '[' and not '=')
                {
                    _position++;
                    var key = Value();
                    Skip();
                    Expect(']');
                    Skip();
                    Expect('=');
                    Set(key, Value());
                }
                else if (IsNameStart(text[_position]) && NameThenEquals())
                {
                    var key = Name();
                    Skip();
                    Expect('=');
                    Set(new LuaValue.String(key), Value());
                }
                else array.Add(Value());
                Skip();
                if (TryChar(',') || TryChar(';')) continue;
                Skip();
                Expect('}');
                break;
            }
            // The compiled chunk's shapes (LuaObjectReader.Clean): an array part alone is an Array, a keyed part alone or nothing a Map,
            // and both a Map whose "[array]" key holds the array part.
            if (array.Count > 0 && map.Count == 0) return new LuaValue.Array(array);
            if (array.Count > 0) map[new LuaValue.String("[array]")] = new LuaValue.Array(array);
            return new LuaValue.Map(map);

            void Set(LuaValue key, LuaValue value)
            {
                if (key is LuaValue.Nil) throw Error("a table key cannot be nil");
                if (value is LuaValue.Nil) map.Remove(key);
                else map[key] = value;
            }
        }

        private bool NameThenEquals()
        {
            var save = (_position, _line);
            Name();
            Skip();
            var result = _position < text.Length && text[_position] == '=' && Peek(1) != '=';
            (_position, _line) = save;
            return result;
        }

        private string Name()
        {
            if (_position >= text.Length || !IsNameStart(text[_position])) throw Error("name expected");
            var start = _position;
            while (_position < text.Length && (IsNameStart(text[_position]) || char.IsAsciiDigit(text[_position]))) _position++;
            return text[start.._position];
        }

        private double Number()
        {
            var negative = false;
            if (text[_position] == '-')
            {
                negative = true;
                _position++;
                Skip();
            }
            var start = _position;
            double value;
            if (_position + 1 < text.Length && text[_position] == '0' && text[_position + 1] is 'x' or 'X')
            {
                _position += 2;
                var digits = _position;
                while (_position < text.Length && char.IsAsciiHexDigit(text[_position])) _position++;
                if (digits == _position) throw Error("hexadecimal digits expected");
                value = ulong.Parse(text.AsSpan(digits, _position - digits), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture);
            }
            else
            {
                while (_position < text.Length && (char.IsAsciiDigit(text[_position]) || text[_position] == '.')) _position++;
                if (_position < text.Length && text[_position] is 'e' or 'E')
                {
                    _position++;
                    if (_position < text.Length && text[_position] is '+' or '-') _position++;
                    while (_position < text.Length && char.IsAsciiDigit(text[_position])) _position++;
                }
                if (!double.TryParse(text.AsSpan(start, _position - start), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                    throw Error($"bad number '{text[start.._position]}'");
            }
            return negative ? -value : value;
        }

        private string QuotedString()
        {
            var quote = text[_position++];
            var builder = new StringBuilder();
            while (true)
            {
                if (_position >= text.Length || text[_position] == '\n') throw Error("unfinished string");
                var c = text[_position++];
                if (c == quote) return builder.ToString();
                if (c != '\\')
                {
                    builder.Append(c);
                    continue;
                }
                if (_position >= text.Length) throw Error("unfinished string");
                var escape = text[_position++];
                switch (escape)
                {
                    case 'n': builder.Append('\n'); break;
                    case 't': builder.Append('\t'); break;
                    case 'r': builder.Append('\r'); break;
                    case '\\': builder.Append('\\'); break;
                    case '"': builder.Append('"'); break;
                    case '\'': builder.Append('\''); break;
                    default:
                        if (!char.IsAsciiDigit(escape)) throw Error($"unknown escape '\\{escape}'");
                        var code = escape - '0';
                        for (var i = 0; i < 2 && _position < text.Length && char.IsAsciiDigit(text[_position]); i++)
                            code = code * 10 + (text[_position++] - '0');
                        builder.Append((char)code);
                        break;
                }
            }
        }

        private string LongString()
        {
            var level = LongBracketLevel() ?? throw Error("bad long string");
            var close = "]" + new string('=', level) + "]";
            var end = text.IndexOf(close, _position, StringComparison.Ordinal);
            if (end < 0) throw Error("unfinished long string");
            var value = text[_position..end];
            if (value.StartsWith('\n')) value = value[1..];
            _line += text.AsSpan(_position, end - _position).Count('\n');
            _position = end + close.Length;
            return value;
        }

        // At '[': the number of '=' of a long bracket "[==[", with the position after it; null (position unchanged) when it is not one.
        private int? LongBracketLevel()
        {
            var i = _position + 1;
            while (i < text.Length && text[i] == '=') i++;
            if (i >= text.Length || text[i] != '[') return null;
            var level = i - _position - 1;
            _position = i + 1;
            return level;
        }

        private void Skip()
        {
            while (_position < text.Length)
            {
                var c = text[_position];
                if (c == '\n')
                {
                    _line++;
                    _position++;
                }
                else if (char.IsWhiteSpace(c)) _position++;
                else if (c == '-' && Peek(1) == '-')
                {
                    _position += 2;
                    if (_position < text.Length && text[_position] == '[' && LongBracketLevel() is { } level)
                    {
                        var close = "]" + new string('=', level) + "]";
                        var end = text.IndexOf(close, _position, StringComparison.Ordinal);
                        if (end < 0) throw Error("unfinished long comment");
                        _line += text.AsSpan(_position, end - _position).Count('\n');
                        _position = end + close.Length;
                    }
                    else
                        while (_position < text.Length && text[_position] != '\n') _position++;
                }
                else break;
            }
        }

        private bool TryChar(char c)
        {
            if (_position >= text.Length || text[_position] != c) return false;
            _position++;
            return true;
        }

        private void Expect(char c)
        {
            if (!TryChar(c))
                throw Error(_position >= text.Length ? $"'{c}' expected, found the end of the file" : $"'{c}' expected, found '{text[_position]}'");
        }

        private char Peek(int offset) => _position + offset < text.Length ? text[_position + offset] : '\0';

        private static bool IsNameStart(char c) => char.IsAsciiLetter(c) || c == '_';

        private LuaFormatException Error(string message) => new($"line {_line}: {message}");
    }
}

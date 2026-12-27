using System.Globalization;
using System.Text;

namespace Amberline.Simulation.Maps.TowerDefense;

/// <param name="Tier">Frame colour: 0 silver, 1 gold, 2 violet.</param>
/// <param name="Icon">An image of the client, from DATA ("Items/Icons2D/059_Sheen.DDS").</param>
public sealed record PanelCard(int Tier, string Icon, string Name, string Text);

/// <param name="Seconds">What is left before <paramref name="Next"/>; null shows no countdown.</param>
/// <param name="Button">The text of the button that sends "!wave"; empty for no button.</param>
public sealed record PanelStatus(string Wave, string Lives, string Next = "", double? Seconds = null, string Button = "");

/// <summary>
/// The panel of up to three cards our copy of the client's chat movie draws (150/tools/towerdefense/hud). Its lines go as chat lines of
/// 128 bytes at most; a click comes back as "!td pick n".
/// </summary>
public static class CardPanel
{
    private const string Mark = "[TDA]";
    private const int LineBytes = 128;

    /// <summary>The slot of the button under the cards.</summary>
    public const int ButtonSlot = 3;

    public static IEnumerable<string> Open(string title, IReadOnlyList<PanelCard> cards, string? button = null)
    {
        yield return Line("open|" + title);
        for (var slot = 0; slot < cards.Count; slot++)
        {
            var card = cards[slot];
            yield return Line($"card|{slot}|{card.Tier}|../{card.Icon}|{card.Name}");
            foreach (var piece in Pieces(card.Text, LineBytes - Encoding.UTF8.GetByteCount($"{Mark}text|{slot}|")))
                yield return Line($"text|{slot}|{piece}");
        }
        if (button is not null) yield return Line($"button|{ButtonSlot}|{button}");
        yield return Line("show");
    }

    public static string Close() => Line("close");

    /// <summary>The line at the top of the screen; the movie counts the seconds down by itself. Null takes it away.</summary>
    public static string Bar(PanelStatus? status) => Line(status is null ? "bar" : string.Create(CultureInfo.InvariantCulture,
        $"bar|{status.Wave}|{status.Lives}|{status.Next}|{(status.Seconds is { } left ? Math.Max(0, (int)Math.Ceiling(left)) : -1)}|{status.Button}"));

    /// <summary>
    /// The tip beside the mouse: a title, a word at its right, then the lines, an empty one for a gap. It takes the place of the one shown.
    /// The client reads one chat line per image, so the lines go together, "^" between them, in as few pieces as they fit in.
    /// </summary>
    public static IEnumerable<string> Tip(string title, string right, IEnumerable<string> lines)
    {
        yield return Line($"tip|{title}|{right}");
        foreach (var piece in Pieces(string.Join('^', lines), LineBytes - Encoding.UTF8.GetByteCount($"{Mark}tiptext|")))
            yield return Line($"tiptext|{piece}");
        yield return Line("tipshow");
    }

    /// <summary>Tells the movie that the towers are there to be asked about: it says nothing of the mouse before.</summary>
    public static string TipsOn() => Line("tipon");

    public static string CloseTip() => Line("tip");

    /// <summary>The slot of a "!td pick n" line, or null for any other.</summary>
    public static int? Pick(string line) =>
        line.StartsWith("!td pick ", StringComparison.Ordinal) &&
        int.TryParse(line.AsSpan(9).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var slot) ? slot : null;

    public static bool IsMouse(string line) => line.StartsWith("!td at", StringComparison.Ordinal);

    /// <summary>
    /// Where a "!td at x y aspect" line (thousandths) puts the mouse on the screen: 0 to 1 from the left and from the top, with the screen's
    /// width over its height. Null for "!td at" alone, the mouse is not on the map, and for anything else.
    /// </summary>
    public static (double Across, double Down, double Aspect)? Mouse(string line)
    {
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (!IsMouse(line) || words.Length != 5) return null;
        Span<double> values = stackalloc double[3];
        for (var index = 0; index < 3; index++)
        {
            if (!int.TryParse(words[2 + index], NumberStyles.None, CultureInfo.InvariantCulture, out var value)) return null;
            values[index] = value / 1000.0;
        }
        return values[0] <= 1.0 && values[1] <= 1.0 && values[2] is > 0.2 and < 10.0 ? (values[0], values[1], values[2]) : null;
    }

    // The bar of the towers. The movie asks for the list from the first tower it misses on ("!td shop list n").
    public static string ShopTower(int index, string icon, int cost) => Line(string.Create(CultureInfo.InvariantCulture, $"shop|{index}|../{icon}|{cost}"));
    /// <summary>The bar is there; bit n of <paramref name="purse"/> says that the player can pay for tower n, of <paramref name="towers"/>.</summary>
    public static string ShopPurse(int purse, int towers) => Line(string.Create(CultureInfo.InvariantCulture, $"purse|{purse}|{towers}"));
    public static string ShopFlip() => Line("shopflip");
    /// <summary>The circles under the mouse, in heights of the screen: the reach's half width, what it goes over and under the mouse, the tower's own half width.</summary>
    public static string ShopRing(bool free, double across, double up, double down, double foot) => Line(string.Create(CultureInfo.InvariantCulture,
        $"ring|{(free ? 1 : 0)}|{Math.Round(across * 1000)}|{Math.Round(up * 1000)}|{Math.Round(down * 1000)}|{Math.Round(foot * 1000)}"));
    /// <summary>Why the tower was not built, beside the mouse; the movie keeps the tower in hand.</summary>
    public static string ShopSay(string text) => Line("shopsay|" + text);
    /// <summary>The tower stands: the movie lets go of it.</summary>
    public static string ShopDone() => Line("shopdone");

    /// <summary>A "!td shop verb [tower [x y aspect]]" line; null for any other.</summary>
    public static (string Verb, int Tower, (double Across, double Down, double Aspect)? Mouse)? Shop(string line)
    {
        var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (words.Length < 3 || words[0] != "!td" || words[1] != "shop") return null;
        var tower = words.Length > 3 && int.TryParse(words[3], NumberStyles.None, CultureInfo.InvariantCulture, out var index) ? index : -1;
        return (words[2], tower, words.Length == 7 ? Mouse($"!td at {words[4]} {words[5]} {words[6]}") : null);
    }

    private static string Line(string text) => Encoding.UTF8.GetByteCount(Mark + text) <= LineBytes ? Mark + text
        : throw new ArgumentException($"a panel line over {LineBytes} bytes: {text}", nameof(text));

    /// <summary>Cut before a space, which starts the next piece: the client drops the blanks at the end of a line.</summary>
    internal static IEnumerable<string> Pieces(string text, int limit)
    {
        while (Encoding.UTF8.GetByteCount(text) > limit)
        {
            var cut = text.Length;
            do cut = text.LastIndexOf(' ', cut - 1); while (cut > 0 && Encoding.UTF8.GetByteCount(text.AsSpan(0, cut)) > limit);
            if (cut <= 0) throw new ArgumentException("a word longer than a panel line", nameof(text));
            yield return text[..cut];
            text = text[cut..];
        }
        yield return text;
    }
}

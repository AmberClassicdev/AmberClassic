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
    /// The tip beside the mouse, for the tower <paramref name="tower"/>: a title, a word at its right, then the lines, an empty one for a gap.
    /// The client reads one chat line per image, so the lines go together, "^" between them, in as few pieces as they fit in.
    /// </summary>
    public static IEnumerable<string> Tip(uint tower, string title, string right, IEnumerable<string> lines)
    {
        yield return Line($"tip|{tower}|{title}|{right}");
        foreach (var piece in Pieces(string.Join('^', lines), LineBytes - Encoding.UTF8.GetByteCount($"{Mark}tiptext|")))
            yield return Line($"tiptext|{piece}");
        yield return Line("tipshow");
    }

    /// <summary>The player's camera, for the movie to find the tower under the mouse; the direction in ten-thousandths.</summary>
    public static string TipCamera(int x, int y, int z, int directionX, int directionY, int directionZ) =>
        Line(string.Create(CultureInfo.InvariantCulture, $"tipcam|{x}|{y}|{z}|{directionX}|{directionY}|{directionZ}"));

    /// <summary>A tower of the map: its foot, its height and its width from the middle. <paramref name="root"/> is the one to ask about.</summary>
    public static string TipTower(uint tower, uint root, double x, double y, double z, double height, double width) =>
        Line(string.Create(CultureInfo.InvariantCulture, $"tiptower|{tower}|{root}|{x:0}|{y:0}|{z:0}|{height:0}|{width:0}"));

    public static string TipGone(uint tower) => Line(string.Create(CultureInfo.InvariantCulture, $"tipgone|{tower}"));

    /// <summary>The slot of a "!td pick n" line, or null for any other.</summary>
    public static int? Pick(string line) =>
        line.StartsWith("!td pick ", StringComparison.Ordinal) &&
        int.TryParse(line.AsSpan(9).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var slot) ? slot : null;

    /// <summary>The tower of a "!td tip n" line, or null for any other.</summary>
    public static uint? TipAsked(string line) =>
        line.StartsWith("!td tip ", StringComparison.Ordinal) &&
        uint.TryParse(line.AsSpan(8).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var tower) ? tower : null;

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

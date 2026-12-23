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

    /// <summary>The slot of a "!td pick n" line, or null for any other.</summary>
    public static int? Pick(string line) =>
        line.StartsWith("!td pick ", StringComparison.Ordinal) &&
        int.TryParse(line.AsSpan(9).Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var slot) ? slot : null;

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

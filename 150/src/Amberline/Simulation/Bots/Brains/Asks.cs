using System.Globalization;
using System.Text;
using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>What a person asks of the bots of their team.</summary>
public enum AskKind
{
    /// <summary>Come to a place: a ping on the map, "help".</summary>
    Come,
    /// <summary>Keep away from a place: the fall back ping, "back".</summary>
    Careful,
    /// <summary>Strike this enemy hero: a ping on him.</summary>
    Focus,
    Push, Defend, Dragon, Baron,
    /// <summary>What was asked for before is no longer wanted: "stop", "don't push mid".</summary>
    Stop,
}

/// <param name="From">The hero of the person who asks.</param>
/// <param name="Lane">0 top, 1 mid, 2 bot; -1 none named.</param>
/// <param name="Target">The unit pinged, 0 for the ground.</param>
/// <param name="Ping">Asked with a ping, not in words.</param>
public readonly record struct Ask(AskKind Kind, uint From, int Lane = -1, Position2 At = default, uint Target = 0, bool Ping = false);

/// <summary>
/// NOT RETAIL (owner, 22 December 2026: "that the players' pings and chat commands no longer make them do nonsense"). Reads a team chat line
/// as an ask. It reads words: with a search for letters, "stop push" held "top" and sent five bots there, and "don't push mid" sent them mid.
/// What is told ("i go top", "they are mid", "why push top") is not an ask.
/// </summary>
public static class AskReader
{
    private const int MostWords = 8;

    private static readonly HashSet<string> Top = ["top", "haut"], Mid = ["mid", "middle", "milieu"], Bot = ["bot", "bottom", "bas"],
        Not = ["no", "not", "don", "dont", "never", "pas", "stop", "leave", "skip", "forget", "cancel", "arrete", "arretez", "laisse", "laissez", "annule", "annulez"],
        Asking = ["why", "who", "what", "how", "when", "where", "pourquoi", "qui", "quoi", "comment", "quand"],
        Praise = ["nice", "good", "gj", "wp", "bad", "lol", "haha", "ty", "thx", "merci", "bien", "bravo"],
        Self = ["i", "im", "ill", "ive", "je", "j", "jvais", "jsuis"],
        They = ["they", "them", "their", "theyre", "enemy", "enemies", "ils", "leur", "ennemi", "ennemis"],
        PushWords = ["push", "pushing", "pousse", "poussez", "pousser", "group", "grp", "regroup", "regroupe", "regroupez", "siege", "go"],
        EndWords = ["end", "finish", "finis", "finissez", "finir"],
        DefendWords = ["def", "deff", "defend", "defends", "defendez", "defense", "protect", "protege", "protegez"],
        DragonWords = ["drag", "dragon", "drake"], BaronWords = ["baron", "nash", "nashor", "vilemaw"],
        BackWords = ["back", "retreat", "recule", "reculez", "repli", "b"],
        HelpWords = ["help", "aide", "aidez", "sos"];

    /// <summary>The words of a line, in small letters and without accents.</summary>
    private static List<string> Words(string text)
    {
        var words = new List<string>();
        var word = new StringBuilder();
        foreach (var c in text.ToLowerInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            if (char.IsLetterOrDigit(c)) { word.Append(c); continue; }
            if (word.Length > 0) words.Add(word.ToString());
            word.Clear();
        }
        if (word.Length > 0) words.Add(word.ToString());
        return words;
    }

    /// <summary>What a team chat line asks for, or null: most lines ask for nothing.</summary>
    public static (AskKind Kind, int Lane)? Read(string text)
    {
        var words = Words(text);
        if (words.Count is 0 or > MostWords) return null;
        bool Any(HashSet<string> set) => words.Any(set.Contains);
        var lane = Any(Top) ? 0 : Any(Mid) ? 1 : Any(Bot) ? 2 : -1;
        if (Asking.Contains(words[0]) || Praise.Contains(words[0])) return null;
        // "help" is an ask whoever says it, "i need help" too; "no help" is a complaint.
        if (Any(HelpWords) && !Any(Not)) return (AskKind.Come, lane);
        if (Any(Self)) return null;
        // "go" alone says where to go only with a lane, and "go back" says the opposite.
        var go = !words.Any(w => w != "go" && PushWords.Contains(w));
        var kind = Any(DragonWords) ? AskKind.Dragon : Any(BaronWords) ? AskKind.Baron
            : Any(DefendWords) ? AskKind.Defend : Any(EndWords) ? AskKind.Push
            : Any(PushWords) && (go ? lane >= 0 && !Any(BackWords) : lane >= 0 || words.Count <= 3) ? AskKind.Push : (AskKind?)null;
        if (Any(Not)) return kind is not null || words.Count <= 2 && !words.Contains("no") && !words.Contains("not") && !words.Contains("pas") ? (AskKind.Stop, lane) : null;
        if (Any(They))
            // "they push mid" is a call to hold it; where they are otherwise, the bots see for themselves.
            return kind is AskKind.Push && lane >= 0 && !words.Contains("go") ? (AskKind.Defend, lane) : null;
        if (kind is AskKind.Defend && lane < 0 && words.Count > 3) return null;
        if (kind is not null) return (kind.Value, lane);
        return Any(BackWords) && words.Count <= 3 && !words.Contains("to") ? (AskKind.Careful, lane) : null;
    }
}

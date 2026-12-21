using System.Text;

namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (1.0.0.150 line, owner's ask of 21 December 2026: one language for the texts and another for the voices): the game's own setting for
/// it. Read in the 1.0.0.150 executable: LoLAudio's load (0x82b6ef) takes the game's language, then <c>[Hacks] OverrideAudioLocalization</c> when it
/// is set, for <c>LoL_Audio_&lt;locale&gt;.fev</c> and the voice banks; the texts keep Locale.cfg's language. The key is read (0x94cca0) from
/// <c>DATA/CFG/defaults/Game.cfg</c>, then from the player's Game.cfg.
/// <para>It is written into the defaults file, which the game always reads by that path. The player's own file is not used: the game takes it from
/// its Config folder (0x794b10) and copies <c>DATA/CFG/Game.cfg</c> there only while it has none (0x794e40). No shipped file names the key, so without
/// a language of their own for the voices the defaults file is Riot's, byte for byte.</para>
/// </summary>
internal static class GameVoices
{
    internal const string Section = "[Hacks]", Key = "OverrideAudioLocalization";

    private static string PathOf(string gameDirectory) => Path.Combine(gameDirectory, "DATA", "CFG", "defaults", "Game.cfg");

    /// <summary>
    /// The languages the voices can be in: those whose game project is on the PC, and those the host has a pack for (with its size). AIR needs nothing
    /// for them. zh_CN is left out: Riot's pack has no LoL_Audio_zh_CN.fev, so the game could not load its voices.
    /// </summary>
    internal static IReadOnlyList<GameLanguage.Choice> Offered(string gameDirectory) => GameLanguage.All
        .Where(choice => choice.Locale != "zh_CN")
        .Select(choice => choice.Locale == GameLanguage.DefaultLocale || GameLanguagePack.FindNewestRelease(gameDirectory, choice.Locale) is not null ? choice
            : LanguagePacks.Pins.TryGetValue(choice.Locale, out var pin) ? choice with { DownloadBytes = pin.Size } : null)
        .OfType<GameLanguage.Choice>()
        .ToList();

    /// <summary>The voices' own language the game is set to, when it is on the PC; null for the texts' language.</summary>
    internal static GameLanguage.Choice? Current(string gameDirectory, IReadOnlyList<GameLanguage.Choice> offered) =>
        Read(gameDirectory) is { } locale
            ? offered.FirstOrDefault(choice => choice.DownloadBytes == 0 && choice.Locale.Equals(locale, StringComparison.OrdinalIgnoreCase)) : null;

    /// <summary>The locale the defaults file names for the voices, else null.</summary>
    internal static string? Read(string gameDirectory)
    {
        try
        {
            var path = PathOf(gameDirectory);
            if (!File.Exists(path)) return null;
            var line = File.ReadLines(path, Encoding.Latin1).FirstOrDefault(IsKey);
            return line?[(line.IndexOf('=') + 1)..].Trim() is { Length: > 0 } value ? value : null;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException) { return null; }
    }

    /// <summary>
    /// Sets the voices' language (null: the texts' one) before the packs are deployed; a pack that is not on the PC is fetched first, and one that
    /// cannot be keeps <paramref name="current"/>. Never stops a start.
    /// </summary>
    internal static void Apply(string gameDirectory, GameLanguage.Choice? picked, GameLanguage.Choice? current, Action<string> write)
    {
        // The texts' pack, fetched just before, can be the same one.
        if (picked is { DownloadBytes: > 0 } && GameLanguagePack.FindNewestRelease(gameDirectory, picked.Locale) is null &&
            !(GameLanguage.Fetch is not null && GameLanguage.Fetch(gameDirectory, picked)))
        {
            write($"voices: the pack of {picked.Locale} could not be downloaded; the start keeps {current?.Locale ?? "the texts' language"}");
            picked = current;
        }
        try
        {
            var written = Write(gameDirectory, picked?.Locale);
            write(written ? $"voices: {picked?.Locale ?? "the texts' language"}"
                : $"voices: the game's defaults\\Game.cfg has no {Section} section to name {picked?.Locale} in; the voices are in the texts' language");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        { write($"voices: the game's defaults\\Game.cfg is not set to {picked?.Locale ?? "the texts' language"} ({exception.GetType().Name}); the game starts as it is"); }
    }

    /// <summary>
    /// Writes the key as the first line of the defaults file's [Hacks] section, or takes it out for null; every other byte is kept. False when a
    /// language was asked and there is no such file or section.
    /// </summary>
    internal static bool Write(string gameDirectory, string? locale)
    {
        var path = PathOf(gameDirectory);
        if (!File.Exists(path)) return locale is null;
        var text = File.ReadAllText(path, Encoding.Latin1);
        var lines = text.Split('\n').Where(line => !IsKey(line)).ToList();
        if (locale is not null)
        {
            var section = lines.FindIndex(line => line.Trim().Equals(Section, StringComparison.OrdinalIgnoreCase));
            if (section < 0) return false;
            lines.Insert(section + 1, $"{Key}={locale}{(lines[section].EndsWith('\r') ? "\r" : "")}");
        }
        var updated = string.Join('\n', lines);
        if (updated != text) File.WriteAllText(path, updated, Encoding.Latin1);
        return true;
    }

    private static bool IsKey(string line) =>
        line.IndexOf('=') is var separator and > 0 && line[..separator].Trim().Equals(Key, StringComparison.OrdinalIgnoreCase);
}

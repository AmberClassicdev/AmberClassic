namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (1.0.0.150 line, owner's asks of 20 December 2026: "les autres langues ... et donner le choix", then "Question à chaque lancement"):
/// the language of a player's (or the host's own) start. Retail's launcher wrote the player's language into AIR's <c>locale.properties</c> and the
/// game's <c>Data\Cfg\Locale.cfg</c>; here the start asks it each time (<see cref="PlayerInstallWindow.AskLanguage"/>), the last answer already
/// picked, and writes the same two files before AIR opens. The game's language pack (<see cref="GameLanguagePack"/>) then follows Locale.cfg.
/// <para>The languages are the eleven of the game's solution (<c>lol_game_client_sln</c> 0.0.0.197, the one of game release 0.0.0.133): exactly the
/// AIR 1.70 client's <c>assets\locale\resources-&lt;locale&gt;.swf</c> bundles. Chinese (owner, 21 December 2026) is not in that solution: its packs come
/// from Riot's tournament realm (tmnt), which shipped this same executable, and bring their own AIR files (<see cref="LanguagePacks.DeployAir"/>). Only a language whose game project and AIR bundle are both on the
/// PC is offered; en_US always is, as the start ran in English before (an install without the other projects still starts as it did).</para>
/// <para>Verified in the 1.0.0.150 executable (0x797be0): the game reads <c>[General] LanguageLocaleRegion</c> from <c>Data/Cfg/Locale.cfg</c>,
/// en_US when it is empty.</para>
/// </summary>
internal static class GameLanguage
{
    public const string DefaultLocale = GameLanguagePack.DefaultLocale;

    /// <summary>A language the start can offer: its locale and its name as its own speakers write it.</summary>
    internal sealed record Choice(string Locale, string Name, long DownloadBytes = 0)
    {
        /// <summary>The text the language window shows: the name, and the size of the pack still to come when the project is not on the PC.</summary>
        public string Label => DownloadBytes > 0 ? $"{Name} (download, {FolderMove.Gigabytes(DownloadBytes)} GB)" : Name;
    }

    /// <summary>What the start is in: the language of the texts, and the one of the voices, null for the texts' own (<see cref="GameVoices"/>).</summary>
    internal sealed record Selection(Choice Text, Choice? Voices);

    /// <summary>The live solution's eleven languages, then the two Chinese ones (<see cref="LanguagePacks.CarriesAir"/>), in the order the list shows them.</summary>
    internal static readonly IReadOnlyList<Choice> All =
    [
        new("en_US", "English (United States)"),
        new("en_GB", "English (United Kingdom)"),
        new("fr_FR", "Français"),
        new("de_DE", "Deutsch"),
        new("es_ES", "Español"),
        new("pl_PL", "Polski"),
        new("pt_BR", "Português (Brasil)"),
        new("ro_RO", "Română"),
        new("el_GR", "Ελληνικά"),
        new("ko_KR", "한국어"),
        new("tr_TR", "Türkçe"),
        new("zh_CN", "简体中文"),
        new("zh_TW", "繁體中文"),
    ];

    /// <summary>
    /// How the start asks: the languages it can offer, the ones it can offer for the voices, and the ones picked first; the answer, or null to keep
    /// the first ones (the window closed). Null when nothing asks (the checks; a start with no window).
    /// </summary>
    internal static Func<IReadOnlyList<Choice>, IReadOnlyList<Choice>, Selection, Selection?>? Ask { get; set; }

    /// <summary>
    /// NOT RETAIL (owner, 21 December 2026: "un bouton en plus" on the language window): set by the language window's Switch account button. The
    /// usual start then forgets the kept "stay signed in" token (here and on the server) before AIR opens, so AIR shows its login form
    /// (<see cref="Program.UsualStartArgumentsAsync"/>). Read once.
    /// </summary>
    internal static bool SwitchAccountRequested { get; set; }

    /// <summary>Whether this PC keeps a "stay signed in" token for the server: the language window shows its Switch account button only then (set by <see cref="Program.ApplyLanguage"/>).</summary>
    internal static bool AccountKept { get; set; }

    /// <summary>The languages whose game project (beside the game, as GameLanguagePack finds it) and AIR bundle are both there; en_US always.</summary>
    internal static IReadOnlyList<Choice> Installed(string gameDirectory, string airRoot) => All
        .Where(choice => choice.Locale == DefaultLocale ||
            (GameLanguagePack.FindNewestRelease(gameDirectory, choice.Locale) is not null &&
             HasAir(gameDirectory, airRoot, choice.Locale)))
        .ToList();

    /// <summary>Whether AIR has the language's bundle, or the language's project on the PC brings it.</summary>
    private static bool HasAir(string gameDirectory, string airRoot, string locale) =>
        File.Exists(Path.Combine(airRoot, "assets", "locale", $"resources-{locale}.swf")) || LanguagePacks.AirFolder(gameDirectory, locale) is not null;

    /// <summary>
    /// <see cref="Installed"/> plus the languages the host has a pack for (<see cref="LanguagePacks"/>) whose AIR bundle is on the PC or in the pack: those carry the
    /// pack's size, and picking one fetches it (<see cref="Fetch"/>).
    /// </summary>
    internal static IReadOnlyList<Choice> Offered(string gameDirectory, string airRoot) => All
        .Select(choice =>
        {
            if (choice.Locale == DefaultLocale) return choice;
            var hasAir = HasAir(gameDirectory, airRoot, choice.Locale);
            if (hasAir && GameLanguagePack.FindNewestRelease(gameDirectory, choice.Locale) is not null) return choice;
            if (!hasAir && !LanguagePacks.CarriesAir(choice.Locale)) return null;
            return LanguagePacks.Pins.TryGetValue(choice.Locale, out var pin) ? choice with { DownloadBytes = pin.Size } : null;
        })
        .OfType<Choice>()
        .ToList();

    /// <summary>How the start fetches a pack that is not there: the game folder and the language; true when the project is on the PC after it.</summary>
    internal static Func<string, Choice, bool>? Fetch { get; set; }

    /// <summary>The offered language the game is set to (Locale.cfg, then game.cfg), else en_US.</summary>
    internal static Choice Current(string gameDirectory, IReadOnlyList<Choice> offered)
    {
        var locale = GameLanguagePack.ResolveLocale(gameDirectory);
        return offered.FirstOrDefault(choice => choice.Locale.Equals(locale, StringComparison.OrdinalIgnoreCase)) ?? All[0];
    }

    /// <summary>
    /// Writes <paramref name="locale"/> as the launcher wrote it: <c>Data\Cfg\Locale.cfg</c> (created when missing) and, where it exists,
    /// <c>Data\Cfg\defaults\locale.cfg</c>, each a <c>[General]</c> section with that one line.
    /// </summary>
    internal static void Write(string gameDirectory, string locale)
    {
        var text = $"[General]\r\nLanguageLocaleRegion={locale}\r\n";
        var folder = Path.Combine(gameDirectory, "DATA", "CFG");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, "Locale.cfg");
        if (!File.Exists(path) || File.ReadAllText(path) != text) File.WriteAllText(path, text);
        var defaults = Path.Combine(folder, "defaults", "locale.cfg");
        if (File.Exists(defaults) && File.ReadAllText(defaults) != text) File.WriteAllText(defaults, text);
    }

    /// <summary>
    /// The start's language step, before the game's language pack is deployed (Program.PrepareGameFolder) and before AIR opens: asks (with <paramref name="ask"/>,
    /// <see cref="Ask"/> for a start, when more than one language is there), then writes the answer for the game and for AIR. A read-only or locked file
    /// is logged and the start goes on. The voices' language (owner, 21 December 2026) is the game's alone: AIR has one language for its texts and its
    /// sounds. The texts' language, for the log.
    /// </summary>
    internal static string Apply(string gameDirectory, string airRoot, Func<IReadOnlyList<Choice>, IReadOnlyList<Choice>, Selection, Selection?>? ask, Action<string>? write = null)
    {
        write ??= Console.WriteLine;
        var offered = Offered(gameDirectory, airRoot);
        var current = Current(gameDirectory, offered);
        var voicesOffered = GameVoices.Offered(gameDirectory);
        var before = new Selection(current, GameVoices.Current(gameDirectory, voicesOffered));
        var answer = offered.Count > 1 && ask is not null ? ask(offered, voicesOffered, before) ?? before : before;
        var picked = answer.Text;
        if (picked.DownloadBytes > 0)
        {
            var fetched = Fetch is not null && Fetch(gameDirectory, picked);
            write($"language: the pack of {picked.Locale} {(fetched ? "was downloaded" : "could not be downloaded; the start keeps " + current.Locale)}");
            if (!fetched) picked = current.DownloadBytes > 0 ? All[0] : current;
        }
        // The Chinese packs bring AIR's files: they go into the AIR copy at each start, as that copy is made again when its source changes.
        try
        {
            var placed = LanguagePacks.DeployAir(gameDirectory, airRoot, picked.Locale);
            if (placed > 0) write($"language: {placed} AIR files of {picked.Locale} placed");
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            write($"language: the AIR files of {picked.Locale} could not be placed ({exception.GetType().Name}); the start is in {DefaultLocale}");
            picked = All[0];
        }
        try { Write(gameDirectory, picked.Locale); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        { write($"language: the game's Locale.cfg is not set to {picked.Locale} ({exception.GetType().Name}); the game starts as it is"); }
        try { AirOverlay.SetLocale(airRoot, picked.Locale); }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        { write($"language: AIR's locale.properties is not set to {picked.Locale} ({exception.GetType().Name}); AIR starts as it is"); }
        GameVoices.Apply(gameDirectory, answer.Voices, before.Voices, write);
        write($"language: {picked.Locale} ({offered.Count} offered: {string.Join(", ", offered.Select(choice => choice.Locale))})");
        return picked.Locale;
    }
}

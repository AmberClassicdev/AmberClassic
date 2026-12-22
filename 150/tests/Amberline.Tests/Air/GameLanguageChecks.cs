using Amberline.AirCompanion;

namespace Amberline.Tests;

public static class GameLanguageChecks
{
    /// <summary>
    /// 1.0.0.150 line (owner, 21 December 2026): a player with English only is offered the languages the host has a pack for (with the pack's size),
    /// picking one calls the fetch, a failed fetch keeps the current language, and a pack's zip unpacks whole into the projects folder.
    /// </summary>
    [Check("air.game-language-pack-on-demand")]
    public static void APackTheHostHasIsOfferedFetchedAndUnpacked()
    {
        var temp = Path.Combine(Path.GetTempPath(), "language-pack-" + Guid.NewGuid().ToString("N"));
        var projects = Path.Combine(temp, "game", "projects");
        var game = Path.Combine(projects, "lol_game_client", "releases", "0.0.0.51");
        var air = Path.Combine(temp, "air");
        var before = LanguagePacks.Pins;
        try
        {
            Directory.CreateDirectory(Path.Combine(game, "DATA", "CFG"));
            Directory.CreateDirectory(Path.Combine(air, "assets", "locale"));
            Directory.CreateDirectory(Path.Combine(projects, "lol_game_client_en_us", "releases", "0.0.0.112", "DATA", "Menu"));
            File.WriteAllText(Path.Combine(projects, "lol_game_client_en_us", "releases", "0.0.0.112", "DATA", "Menu", "fontconfig_en_US.txt"), "en");
            foreach (var name in new[] { "en_US", "fr_FR", "tr_TR" }) File.WriteAllText(Path.Combine(air, "assets", "locale", $"resources-{name}.swf"), name);
            LanguagePacks.Pins = new Dictionary<string, LanguagePacks.Pin>();
            TestAssert.Equal("en_US", string.Join(", ", GameLanguage.Offered(game, air).Select(choice => choice.Locale)), "no pack on the host: English only");

            LanguagePacks.Pins = new Dictionary<string, LanguagePacks.Pin> { ["fr_FR"] = new(150_000_000, "00", 300_000_000) };
            var offered = GameLanguage.Offered(game, air);
            TestAssert.Equal("en_US, fr_FR", string.Join(", ", offered.Select(choice => choice.Locale)), "tr_TR has no pack, fr_FR has");
            TestAssert.True(offered.Single(choice => choice.Locale == "fr_FR").Label.Contains("download"), "the window says it downloads");

            GameLanguage.Fetch = (_, _) => false;
            try
            {
                TestAssert.Equal("en_US", GameLanguage.Apply(game, air, (list, _, _) => new(list.Single(choice => choice.Locale == "fr_FR"), null), _ => { }), "a failed fetch keeps English");
                var fetched = new List<string>();
                GameLanguage.Fetch = (folder, choice) =>
                {
                    fetched.Add(choice.Locale);
                    Directory.CreateDirectory(Path.Combine(projects, "lol_game_client_fr_fr", "releases", "0.0.0.99", "DATA", "Menu"));
                    File.WriteAllText(Path.Combine(projects, "lol_game_client_fr_fr", "releases", "0.0.0.99", "DATA", "Menu", "fontconfig_fr_FR.txt"), "fr");
                    return true;
                };
                TestAssert.Equal("fr_FR", GameLanguage.Apply(game, air, (list, _, _) => new(list.Single(choice => choice.Locale == "fr_FR"), null), _ => { }));
                TestAssert.Equal("fr_FR", string.Join(",", fetched));
            }
            finally { GameLanguage.Fetch = null; }

            TestAssert.Equal(projects, LanguagePacks.ProjectsFolder(game), "the pack goes beside the other language projects");
            var zip = Path.Combine(temp, "pack.zip");
            using (var archive = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
            {
                using (var entry = archive.CreateEntry("projects/lol_game_client_de_de/releases/0.0.0.95/DATA/Menu/fontconfig_de_DE.txt").Open()) entry.WriteByte(100);
            }
            LanguagePacks.Unpack(zip, projects, CancellationToken.None);
            TestAssert.True(File.Exists(Path.Combine(projects, "lol_game_client_de_de", "releases", "0.0.0.95", "DATA", "Menu", "fontconfig_de_DE.txt")), "unpacked");
            TestAssert.True(!Directory.Exists(Path.Combine(projects, ".language-staging")), "no staging left");
            var evil = Path.Combine(temp, "evil.zip");
            using (var archive = System.IO.Compression.ZipFile.Open(evil, System.IO.Compression.ZipArchiveMode.Create))
                using (var entry = archive.CreateEntry("projects/../../escape.txt").Open()) entry.WriteByte(1);
            var refused = false;
            try { LanguagePacks.Unpack(evil, projects, CancellationToken.None); } catch (InvalidDataException) { refused = true; }
            TestAssert.True(refused, "a path that leaves the folder is refused");
            TestAssert.True(!File.Exists(Path.Combine(temp, "escape.txt")));
        }
        finally
        {
            LanguagePacks.Pins = before;
            if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true);
        }
    }

    /// <summary>
    /// 1.0.0.150 line (owner, 21 December 2026: both Chinese languages). The AIR 1.70 client has no Chinese files: the pack brings them in its
    /// project's air folder. It is offered without the AIR bundle, its zip unpacks whole, the start places the AIR files that are missing (again in a
    /// new AIR copy) and never writes one that is there; a pack without its AIR files is not taken for installed.
    /// </summary>
    [Check("air.game-language-chinese-pack")]
    public static void AChinesePackBringsItsAirFiles()
    {
        var temp = Path.Combine(Path.GetTempPath(), "chinese-pack-" + Guid.NewGuid().ToString("N"));
        var projects = Path.Combine(temp, "game", "projects");
        var game = Path.Combine(projects, "lol_game_client", "releases", "0.0.0.51");
        var air = Path.Combine(temp, "air");
        var before = LanguagePacks.Pins;
        try
        {
            Directory.CreateDirectory(Path.Combine(game, "DATA", "CFG"));
            Directory.CreateDirectory(Path.Combine(projects, "lol_game_client_en_us", "releases", "0.0.0.112", "DATA"));
            Directory.CreateDirectory(Path.Combine(air, "css"));
            File.WriteAllText(Path.Combine(air, "locale.properties"), "locale=en_US\r\n");
            LanguagePacks.Pins = new Dictionary<string, LanguagePacks.Pin> { ["zh_CN"] = new(132_000_000, "00", 142_000_000), ["fr_FR"] = new(1, "00", 1) };
            TestAssert.Equal("en_US, zh_CN", string.Join(", ", GameLanguage.Offered(game, air).Select(choice => choice.Locale)),
                "zh_CN brings its AIR files; fr_FR needs AIR's own");

            Directory.CreateDirectory(Path.Combine(projects, "lol_game_client_zh_cn", "releases", "0.0.0.14", "DATA"));
            TestAssert.True(GameLanguage.Offered(game, air).Single(choice => choice.Locale == "zh_CN").DownloadBytes > 0, "a project without its AIR files is fetched again");

            var zip = Path.Combine(temp, "pack.zip");
            using (var archive = System.IO.Compression.ZipFile.Open(zip, System.IO.Compression.ZipArchiveMode.Create))
                foreach (var name in new[] { "releases/0.0.0.14/DATA/Menu/fontconfig_zh_CN.txt", "air/assets/locale/resources-zh_CN.swf", "air/css/fonts_zh_CN.swf" })
                    using (var entry = archive.CreateEntry("projects/lol_game_client_zh_cn/" + name).Open()) entry.WriteByte(100);
            GameLanguage.Fetch = (_, _) => { LanguagePacks.Unpack(zip, projects, CancellationToken.None); return true; };
            GameLanguage.Selection Chinese(IReadOnlyList<GameLanguage.Choice> list, IReadOnlyList<GameLanguage.Choice> _, GameLanguage.Selection __) =>
                new(list.Single(choice => choice.Locale == "zh_CN"), null);
            File.WriteAllText(Path.Combine(air, "css", "fonts_zh_CN.swf"), "kept");
            TestAssert.Equal("zh_CN", GameLanguage.Apply(game, air, Chinese, _ => { }));
            TestAssert.True(File.Exists(Path.Combine(air, "assets", "locale", "resources-zh_CN.swf")), "AIR has its Chinese bundle");
            TestAssert.Equal("kept", File.ReadAllText(Path.Combine(air, "css", "fonts_zh_CN.swf")), "a file already there is not written");
            TestAssert.Equal("locale=zh_CN\r\n", File.ReadAllText(Path.Combine(air, "locale.properties")));

            Directory.Delete(air, recursive: true);
            Directory.CreateDirectory(air);
            TestAssert.Equal(0L, GameLanguage.Offered(game, air).Single(choice => choice.Locale == "zh_CN").DownloadBytes, "nothing to download again");
            TestAssert.Equal("zh_CN", GameLanguage.Apply(game, air, null, _ => { }), "a new AIR copy keeps the language");
            TestAssert.True(File.Exists(Path.Combine(air, "css", "fonts_zh_CN.swf")), "and gets the files again");
        }
        finally
        {
            GameLanguage.Fetch = null;
            LanguagePacks.Pins = before;
            if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true);
        }
    }

    /// <summary>
    /// 1.0.0.150 line (owner, 20 December 2026: the language asked at each start). Only the languages whose game project (beside the game) and AIR
    /// bundle are both there are offered, en_US always; the answer goes to the game's Data\Cfg\Locale.cfg (the file the 1.0.0.150 game reads) and to
    /// AIR's locale.properties; the next start offers the last answer first; a closed window keeps it; a language whose files are gone falls back to
    /// English; and the game's language pack then deploys the picked project.
    /// </summary>
    [Check("air.game-language-choice")]
    public static void TheStartAsksTheLanguageAndWritesItForTheGameAndAir()
    {
        var temp = Path.Combine(Path.GetTempPath(), "game-language-" + Guid.NewGuid().ToString("N"));
        var game = Path.Combine(temp, "game", "projects", "lol_game_client", "releases", "0.0.0.51");
        var air = Path.Combine(temp, "air");
        var properties = Path.Combine(air, "locale.properties");
        var locale = Path.Combine(game, "DATA", "CFG", "Locale.cfg");
        var before = LanguagePacks.Pins;
        try
        {
            LanguagePacks.Pins = new Dictionary<string, LanguagePacks.Pin>(); // the installed languages only: no pack to download
            Directory.CreateDirectory(Path.Combine(game, "DATA", "CFG"));
            Directory.CreateDirectory(Path.Combine(air, "assets", "locale"));
            File.WriteAllText(properties, "host=127.0.0.1\r\nlocale=en_US\r\n");
            void Language(string name, string release, bool airBundle)
            {
                var menu = Directory.CreateDirectory(Path.Combine(temp, "game", "projects", "lol_game_client_" + name.ToLowerInvariant(), "releases", release, "DATA", "Menu"));
                File.WriteAllText(Path.Combine(menu.FullName, $"fontconfig_{name}.txt"), name);
                if (airBundle) File.WriteAllText(Path.Combine(air, "assets", "locale", $"resources-{name}.swf"), name);
            }
            Language("en_US", "0.0.0.112", true);
            Language("fr_FR", "0.0.0.99", true);
            Language("es_ES", "0.0.0.95", true);
            Language("de_DE", "0.0.0.95", false);
            File.WriteAllText(Path.Combine(air, "assets", "locale", "resources-pl_PL.swf"), "pl");

            TestAssert.Equal("en_US, fr_FR, es_ES", string.Join(", ", GameLanguage.Installed(game, air).Select(choice => choice.Locale)),
                "a game project and an AIR bundle each: de_DE has no AIR bundle, pl_PL no game project");
            IReadOnlyList<GameLanguage.Choice>? asked = null;
            GameLanguage.Choice? first = null;
            GameLanguage.Selection? Pick(IReadOnlyList<GameLanguage.Choice> offered, GameLanguage.Selection current, string? answer)
            {
                (asked, first) = (offered, current.Text);
                return answer is null ? null : new(offered.Single(choice => choice.Locale == answer), null);
            }
            TestAssert.Equal("fr_FR", GameLanguage.Apply(game, air, (offered, _, current) => Pick(offered, current, "fr_FR"), _ => { }));
            TestAssert.Equal("en_US", first!.Locale, "a first start offers English first");
            TestAssert.Equal(3, asked!.Count);
            TestAssert.Equal("[General]\r\nLanguageLocaleRegion=fr_FR\r\n", File.ReadAllText(locale), "the game's Locale.cfg, as the launcher wrote it");
            TestAssert.Equal("host=127.0.0.1\r\nlocale=fr_FR\r\n", File.ReadAllText(properties), "AIR's locale line, the others kept");
            TestAssert.Equal("fr_FR", GameLanguagePack.ResolveLocale(game), "the language pack follows Locale.cfg");

            TestAssert.Equal("fr_FR", GameLanguage.Apply(game, air, (offered, _, current) => Pick(offered, current, null), _ => { }), "a closed window keeps it");
            TestAssert.Equal("fr_FR", first!.Locale, "the next start offers the last answer first");
            TestAssert.Equal("es_ES", GameLanguage.Apply(game, air, (offered, _, current) => Pick(offered, current, "es_ES"), _ => { }));
            TestAssert.Equal("[General]\r\nLanguageLocaleRegion=es_ES\r\n", File.ReadAllText(locale));
            TestAssert.Equal("host=127.0.0.1\r\nlocale=es_ES\r\n", File.ReadAllText(properties));

            var result = GameLanguagePack.Ensure(game, "es_ES", (_, _) => false);
            TestAssert.Equal("deployed", result.Status, "the picked project is deployed into the game");
            TestAssert.True(File.Exists(Path.Combine(game, "DATA", "Menu", "fontconfig_es_ES.txt")), "its texts are in the game's DATA");

            Directory.Delete(Path.Combine(temp, "game", "projects", "lol_game_client_es_es"), recursive: true);
            TestAssert.Equal("en_US", GameLanguage.Apply(game, air, null, _ => { }), "the picked language's files are gone: back to English");
            TestAssert.Equal("[General]\r\nLanguageLocaleRegion=en_US\r\n", File.ReadAllText(locale));
            TestAssert.Equal("host=127.0.0.1\r\nlocale=en_US\r\n", File.ReadAllText(properties));
            asked = null;
            TestAssert.Equal("en_US", GameLanguage.Apply(game, air, null, _ => { }), "nothing asks: the current language");
            TestAssert.True(asked is null);
        }
        finally
        {
            LanguagePacks.Pins = before;
            if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true);
        }
    }

    /// <summary>
    /// 1.0.0.150 line (owner, 21 December 2026: one language for the texts, another for the voices). The voices' language goes to the game's
    /// defaults\Game.cfg, [Hacks] OverrideAudioLocalization, and nowhere else: Locale.cfg and AIR keep the texts' one. Its pack is fetched when it is
    /// missing and deployed beside the texts' one; it is kept for the next start; "same as the text" gives Riot's file back byte for byte.
    /// </summary>
    [Check("air.game-voices-choice")]
    public static void TheVoicesCanBeInAnotherLanguageThanTheTexts()
    {
        var temp = Path.Combine(Path.GetTempPath(), "game-voices-" + Guid.NewGuid().ToString("N"));
        var projects = Path.Combine(temp, "game", "projects");
        var game = Path.Combine(projects, "lol_game_client", "releases", "0.0.0.51");
        var air = Path.Combine(temp, "air");
        var defaults = Path.Combine(game, "DATA", "CFG", "defaults", "Game.cfg");
        var before = LanguagePacks.Pins;
        try
        {
            byte[] stock = [.. "[HUD]\r\nX = 1\r\n\r\n[Hacks]\r\nMission = Automatic\r\n; caf"u8, 0xE9, .. "\r\n[Replay]\r\nY=2"u8];
            Directory.CreateDirectory(Path.GetDirectoryName(defaults)!);
            File.WriteAllBytes(defaults, stock);
            Directory.CreateDirectory(Path.Combine(air, "assets", "locale"));
            File.WriteAllText(Path.Combine(air, "locale.properties"), "locale=en_US\r\n");
            void Project(string name)
            {
                var data = Path.Combine(projects, "lol_game_client_" + name.ToLowerInvariant(), "releases", "0.0.0.9", "DATA");
                Directory.CreateDirectory(Path.Combine(data, "Menu"));
                Directory.CreateDirectory(Path.Combine(data, "Sounds", "FMOD"));
                File.WriteAllText(Path.Combine(data, "Menu", $"fontconfig_{name}.txt"), name);
                File.WriteAllText(Path.Combine(data, "Sounds", "FMOD", $"LoL_Audio_{name}.fev"), name);
            }
            foreach (var name in new[] { "en_US", "fr_FR" })
            {
                Project(name);
                File.WriteAllText(Path.Combine(air, "assets", "locale", $"resources-{name}.swf"), name);
            }
            LanguagePacks.Pins = new Dictionary<string, LanguagePacks.Pin> { ["ko_KR"] = new(1, "00", 1), ["zh_CN"] = new(1, "00", 1) };
            string? offeredVoices = null, firstVoices = null;
            Func<IReadOnlyList<GameLanguage.Choice>, IReadOnlyList<GameLanguage.Choice>, GameLanguage.Selection, GameLanguage.Selection?> Pick(string text, string? voice) =>
                (texts, voices, current) =>
                {
                    (offeredVoices, firstVoices) = (string.Join(", ", voices.Select(choice => choice.Locale)), current.Voices?.Locale);
                    return new(texts.Single(choice => choice.Locale == text), voices.SingleOrDefault(choice => choice.Locale == voice));
                };

            GameLanguage.Fetch = (_, _) => false;
            TestAssert.Equal("fr_FR", GameLanguage.Apply(game, air, Pick("fr_FR", "ko_KR"), _ => { }));
            TestAssert.Equal("en_US, fr_FR, ko_KR", offeredVoices, "ko_KR without an AIR bundle; not zh_CN, whose pack has no LoL_Audio file");
            TestAssert.True(File.ReadAllBytes(defaults).SequenceEqual(stock), "a failed download leaves the voices in the texts' language");

            var fetched = new List<string>();
            GameLanguage.Fetch = (_, choice) => { fetched.Add(choice.Locale); Project(choice.Locale); return true; };
            TestAssert.Equal("fr_FR", GameLanguage.Apply(game, air, Pick("fr_FR", "ko_KR"), _ => { }));
            TestAssert.Equal("ko_KR", string.Join(",", fetched));
            TestAssert.Equal("ko_KR", GameVoices.Read(game));
            TestAssert.True(File.ReadAllText(defaults, System.Text.Encoding.Latin1).Contains("[Hacks]\r\nOverrideAudioLocalization=ko_KR\r\nMission = Automatic\r\n"));
            TestAssert.Equal("fr_FR", GameLanguagePack.ResolveLocale(game), "the texts keep their language");
            TestAssert.Equal("locale=fr_FR\r\n", File.ReadAllText(Path.Combine(air, "locale.properties")));

            Amberline.AirCompanion.Program.PrepareGameFolder(Path.Combine(game, "League of Legends.exe"), _ => { });
            foreach (var file in new[] { "Menu/fontconfig_fr_FR.txt", "Sounds/FMOD/LoL_Audio_fr_FR.fev", "Sounds/FMOD/LoL_Audio_ko_KR.fev" })
                TestAssert.True(File.Exists(Path.Combine(game, "DATA", file)), file + " is in the game");

            TestAssert.Equal("fr_FR", GameLanguage.Apply(game, air, null, _ => { }));
            TestAssert.Equal("ko_KR", GameVoices.Read(game), "nothing asks: the voices are kept");
            GameLanguage.Apply(game, air, Pick("fr_FR", "en_US"), _ => { });
            TestAssert.Equal("ko_KR", firstVoices, "the next start shows the last voices first");
            TestAssert.Equal(1, File.ReadAllText(defaults).Split("OverrideAudioLocalization").Length - 1, "one line only");
            GameLanguage.Apply(game, air, Pick("en_US", null), _ => { });
            TestAssert.True(File.ReadAllBytes(defaults).SequenceEqual(stock), "same as the text: Riot's file again");
        }
        finally
        {
            GameLanguage.Fetch = null;
            LanguagePacks.Pins = before;
            if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true);
        }
    }

    /// <summary>
    /// 1.0.0.150 line: what an install, a host's share and the client zip carry beside the game (FolderMove.LanguageProjects): the game's own language
    /// project first, then every other lol_game_client_&lt;xx_yy&gt; with a release that holds DATA, in the stock layout and beside a loose game folder.
    /// </summary>
    [Check("air.game-language-projects")]
    public static void EveryLanguageProjectBesideTheGameIsCarried()
    {
        var temp = Path.Combine(Path.GetTempPath(), "language-projects-" + Guid.NewGuid().ToString("N"));
        try
        {
            var projects = Path.Combine(temp, "game", "projects");
            var game = Path.Combine(projects, "lol_game_client", "releases", "0.0.0.51");
            Directory.CreateDirectory(Path.Combine(game, "DATA", "CFG"));
            foreach (var (name, data) in new[] { ("lol_game_client_en_us", true), ("lol_game_client_fr_fr", true), ("lol_game_client_ko_kr", true),
                         ("lol_game_client_de_de", false), ("lol_game_client_sln", true), ("notes", true) })
                Directory.CreateDirectory(Path.Combine(projects, name, "releases", "0.0.0.1", data ? "DATA" : "other"));
            TestAssert.Equal("lol_game_client_en_us, lol_game_client_fr_fr, lol_game_client_ko_kr",
                string.Join(", ", FolderMove.LanguageProjects(game).Select(Path.GetFileName)), "the game's own first, then the others with DATA");
            File.WriteAllText(Path.Combine(game, "DATA", "CFG", "Locale.cfg"), "[General]\r\nLanguageLocaleRegion=ko_KR\r\n");
            TestAssert.Equal("lol_game_client_ko_kr, lol_game_client_en_us, lol_game_client_fr_fr",
                string.Join(", ", FolderMove.LanguageProjects(game).Select(Path.GetFileName)), "the picked language is the game's own");

            var loose = Path.Combine(temp, "loose");
            var looseGame = Path.Combine(loose, "game");
            Directory.CreateDirectory(Path.Combine(looseGame, "DATA"));
            Directory.CreateDirectory(Path.Combine(loose, "projects", "lol_game_client_en_us", "releases", "0.0.0.112", "DATA"));
            Directory.CreateDirectory(Path.Combine(loose, "projects", "lol_game_client_es_es", "releases", "0.0.0.95", "DATA"));
            TestAssert.Equal("lol_game_client_en_us, lol_game_client_es_es",
                string.Join(", ", FolderMove.LanguageProjects(looseGame).Select(Path.GetFileName)), "a loose game folder: its parent's projects folder");
        }
        finally { if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true); }
    }
}

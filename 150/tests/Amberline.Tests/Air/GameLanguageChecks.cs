using Amberline.AirCompanion;

namespace Amberline.Tests;

public static class GameLanguageChecks
{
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
        try
        {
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
            GameLanguage.Choice? Pick(IReadOnlyList<GameLanguage.Choice> offered, GameLanguage.Choice current, string? answer)
            {
                (asked, first) = (offered, current);
                return answer is null ? null : offered.Single(choice => choice.Locale == answer);
            }
            TestAssert.Equal("fr_FR", GameLanguage.Apply(game, air, (offered, current) => Pick(offered, current, "fr_FR"), _ => { }));
            TestAssert.Equal("en_US", first!.Locale, "a first start offers English first");
            TestAssert.Equal(3, asked!.Count);
            TestAssert.Equal("[General]\r\nLanguageLocaleRegion=fr_FR\r\n", File.ReadAllText(locale), "the game's Locale.cfg, as the launcher wrote it");
            TestAssert.Equal("host=127.0.0.1\r\nlocale=fr_FR\r\n", File.ReadAllText(properties), "AIR's locale line, the others kept");
            TestAssert.Equal("fr_FR", GameLanguagePack.ResolveLocale(game), "the language pack follows Locale.cfg");

            TestAssert.Equal("fr_FR", GameLanguage.Apply(game, air, (offered, current) => Pick(offered, current, null), _ => { }), "a closed window keeps it");
            TestAssert.Equal("fr_FR", first!.Locale, "the next start offers the last answer first");
            TestAssert.Equal("es_ES", GameLanguage.Apply(game, air, (offered, current) => Pick(offered, current, "es_ES"), _ => { }));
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
        finally { if (Directory.Exists(temp)) Directory.Delete(temp, recursive: true); }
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

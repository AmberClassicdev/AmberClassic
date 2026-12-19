using Amberline.AirCompanion;

namespace Amberline.Tests.Air;

/// <summary>
/// 1.0.0.150 line (19 December 2026): the game release has no English texts of its own (lol_game_client_en_us 0.0.0.112 holds them), so a host's
/// loose game folder brings the language project placed beside it, as the client bundle and the stock layout do.
/// </summary>
public static class LanguageProject150Checks
{
    [Check("air.p150-language-project-beside-a-loose-game")]
    public static void TheLanguageProjectBesideALooseGameIsFound()
    {
        var temp = Path.Combine(Path.GetTempPath(), "amberline-p150-lang-" + Guid.NewGuid().ToString("N"));
        try
        {
            var game = Directory.CreateDirectory(Path.Combine(temp, "jeu")).FullName;
            TestAssert.True(FolderMove.LanguageProject(game) is null, "nothing beside the game");
            var language = Path.Combine(temp, "projects", "lol_game_client_en_us");
            Directory.CreateDirectory(Path.Combine(language, "releases", "0.0.0.112"));
            TestAssert.True(FolderMove.LanguageProject(game) is null, "a release without DATA does not count");
            Directory.CreateDirectory(Path.Combine(language, "releases", "0.0.0.112", "DATA", "Menu"));
            TestAssert.Equal(language, FolderMove.LanguageProject(game), "the project in projects beside the game");
            Directory.Delete(Path.Combine(temp, "projects"), true);
            var plain = Path.Combine(temp, "lol_game_client_en_us");
            Directory.CreateDirectory(Path.Combine(plain, "releases", "0.0.0.112", "DATA"));
            TestAssert.Equal(plain, FolderMove.LanguageProject(game), "the project right beside the game");
        }
        finally { Directory.Delete(temp, true); }
    }
}

using Amberline.AirCompanion;
using Amberline.Core;
using Amberline.Data;
using Amberline.Platform;
using Amf3 = Amberline.AirCompanion.MasteryPresetFiles.Amf3;

namespace Amberline.Tests.Air;

/// <summary>NOT RETAIL (Amber Classic): the player tool's mastery presets and the bot jungler's page (owner, 19 December 2026).</summary>
public static class MasteryPresetChecks
{
    private const string PageClass = "com.riotgames.platform.gameclient.summoner.masteries.MasteryPage";
    private const string EntryClass = "com.riotgames.platform.gameclient.summoner.masteries.MasteryEntry";

    private static Dictionary<int, int> Ranks((int Talent, int Rank)[] points) => points.ToDictionary(p => p.Talent, p => p.Rank);

    private static (int Talent, int Rank)[] Jungle => MasteryPresetFiles.Presets.Single(p => p.Name == "Preset Jungle").Points;
    private static (int Talent, int Rank)[] OldJungle => MasteryPresetFiles.Earlier.Single(p => p.Name == "Preset Jungle").Points;

    private static Amf3.Obj Page(string name, (int Talent, int Rank)[] points)
    {
        var entries = new Amf3.Arr();
        foreach (var (talent, rank) in points)
            entries.Dense.Add(new Amf3.Obj(EntryClass, ["rank", "talentId"], [new Amf3.Int(rank), new Amf3.Int(talent)]));
        return new Amf3.Obj(PageClass, ["name", "points"], [new Amf3.Str(name), entries]);
    }

    private static byte[] Prefs(params Amf3.Obj[] pages)
    {
        var list = new Amf3.Arr();
        list.Dense.AddRange(pages);
        var collection = new Amf3.Obj("flex.messaging.io.ArrayCollection", [], []) { External = list };
        return Amf3.Writer.Write(new Amf3.Obj("com.riotgames.platform.gameclient.domain.UserPrefs", ["currentMasteryPage", "masteryPages"],
            [new Amf3.Int(0), collection]));
    }

    private static List<(string Name, Dictionary<int, int> Ranks)> Pages(byte[] file)
    {
        var prefs = (Amf3.Obj)new Amf3.Reader(file).Read();
        var list = (Amf3.Arr)((Amf3.Obj)prefs.Get("masteryPages")!).External!;
        return list.Dense.Cast<Amf3.Obj>().Select(page => (((Amf3.Str)page.Get("name")!).Text,
            ((Amf3.Arr)page.Get("points")!).Dense.Cast<Amf3.Obj>().ToDictionary(
                e => ((Amf3.Int)e.Get("talentId")!).Number, e => ((Amf3.Int)e.Get("rank")!).Number))).ToList();
    }

    [Check("companion.mastery-presets-jungle-page-is-the-owners")]
    public static void JunglePresetIsTheOwnersPageForPlayersAndBots()
    {
        // Owner's screenshot of 19 December 2026: 19 Offense, 11 Defense, 0 Utility.
        TestAssert.Equal(30, Jungle.Sum(p => p.Rank));
        TestAssert.Equal(19, Jungle.Where(p => p.Talent / 100 == 2).Sum(p => p.Rank));
        TestAssert.Equal(11, Jungle.Where(p => p.Talent / 100 == 3).Sum(p => p.Rank));
        var bots = PlatformGames.JungleMasteries;
        TestAssert.True(bots.Count == Jungle.Length && Jungle.All(p => bots.TryGetValue(p.Talent, out var rank) && rank == p.Rank),
            "the bot jungler plays the player tool's Preset Jungle");
    }

    [Check("companion.mastery-presets-are-legal-132-pages")]
    public static void EveryPresetIsALegalPageOfThe132Tree()
    {
        // Needs the 1.0.0.132 game data (DATA/Talents/TalentTree.xml).
        var catalog = new MasteryCatalog();
        foreach (var (name, points) in MasteryPresetFiles.Presets)
            TestAssert.Equal(30, MasteryPage.Create(catalog, Ranks(points)).TotalPoints, name);
        TestAssert.Equal(30, MasteryPage.Create(catalog, PlatformGames.JungleMasteries).TotalPoints, "bot jungler");
    }

    [Check("companion.mastery-presets-update-an-unchanged-old-jungle-page")]
    public static void AnUnchangedOldJunglePresetIsUpdatedAndAChangedOneIsKept()
    {
        // A book from the first version: its untouched old Jungle preset is brought to the new page, nothing else changes.
        var untouched = Prefs(Page("Mine", [(212, 3)]), Page("Preset Jungle", OldJungle));
        var updated = MasteryPresetFiles.AddPresets(untouched, out var added, out var replaced, addMissing: false);
        TestAssert.True(updated is not null, "the file is understood");
        TestAssert.Equal(0, added, "an upgrade adds no page");
        TestAssert.Equal(1, replaced);
        var pages = Pages(updated!);
        TestAssert.Equal(2, pages.Count);
        TestAssert.Equal("Mine", pages[0].Name);
        TestAssert.True(pages[0].Ranks.Count == 1 && pages[0].Ranks[212] == 3, "the player's own page is unchanged");
        TestAssert.Equal("Preset Jungle", pages[1].Name);
        TestAssert.True(pages[1].Ranks.Count == Jungle.Length && Jungle.All(p => pages[1].Ranks[p.Talent] == p.Rank), "the new jungle page");

        // A Jungle preset the player changed keeps its points.
        var changed = OldJungle.Select(p => p.Talent == 313 ? (p.Talent, 2) : p).Append((314, 1)).ToArray();
        var kept = Prefs(Page("Preset Jungle", changed));
        var same = MasteryPresetFiles.AddPresets(kept, out added, out replaced, addMissing: false);
        TestAssert.Equal(0, added);
        TestAssert.Equal(0, replaced);
        TestAssert.True(ReferenceEquals(same, kept), "the file is left byte for byte");

        // A new book gets every preset, the jungle page at its new points.
        var fresh = MasteryPresetFiles.AddPresets(Prefs(), out added);
        TestAssert.Equal(MasteryPresetFiles.Presets.Length, added);
        var jungle = Pages(fresh!).Single(p => p.Name == "Preset Jungle").Ranks;
        TestAssert.True(Jungle.All(p => jungle[p.Talent] == p.Rank) && jungle.Count == Jungle.Length);
    }

    [Check("companion.mastery-presets-marker-versions")]
    public static void AFileMarkedByTheFirstVersionIsUpdatedOnceWithoutAddingPages()
    {
        var root = Path.Combine(Path.GetTempPath(), "amber-presets-" + Guid.NewGuid().ToString("N"));
        var folder = Path.Combine(root, "preferences");
        Directory.CreateDirectory(folder);
        try
        {
            var file = Path.Combine(folder, "someone.properties");
            File.WriteAllBytes(file, Prefs(Page("Preset Jungle", OldJungle)));
            File.WriteAllText(file + ".amber-presets", "5 preset pages added 2026-12-17T00:00:00Z\n");
            var line = MasteryPresetFiles.Apply(root);
            TestAssert.True(line.Contains("0 preset pages added, 1 updated"), line);
            var pages = Pages(File.ReadAllBytes(file));
            TestAssert.Equal(1, pages.Count, "a page the player deleted is not added back");
            TestAssert.True(Jungle.All(p => pages[0].Ranks[p.Talent] == p.Rank));
            TestAssert.True(File.Exists(file + ".before-presets"), "a copy of the file is kept");
            TestAssert.Equal("mastery-presets: nothing to do", MasteryPresetFiles.Apply(root), "once marked v2 the file is left alone");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Check("companion.mastery-presets-after-the-first-session")]
    public static void ANewInstallGetsThePresetsOnceAirHasClosed()
    {
        // Owner, 19 December 2026 (a new player's install): before AIR's first session there is no preferences folder; AIR writes the
        // summoner's file as it runs, and the presets go in once it has closed (CompanionLine.AfterAir), for the next session.
        var root = Path.Combine(Path.GetTempPath(), "amber-presets-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            TestAssert.Equal("mastery-presets: no preferences folder yet", MasteryPresetFiles.Apply(root));
            var folder = Path.Combine(root, "preferences");
            Directory.CreateDirectory(folder);
            var file = Path.Combine(folder, "newplayer.properties");
            File.WriteAllBytes(file, Prefs(Page("Mastery Page 1", [])));
            var line = CompanionLine.AfterAir(root);
            TestAssert.True(line.Contains($"{MasteryPresetFiles.Presets.Length} preset pages added"), line);
            var pages = Pages(File.ReadAllBytes(file));
            TestAssert.Equal(1 + MasteryPresetFiles.Presets.Length, pages.Count);
            TestAssert.Equal("Mastery Page 1", pages[0].Name, "the player's page stays first");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Check("companion.mastery-presets-new-summoner-first-session")]
    public static void ANewSummonerHasThePresetsBeforeAirLogsIn()
    {
        // Owner, 19 December 2026: a new player has the presets from the first session. The file is AIR's own first-session file (its
        // default settings) with an empty first page, selected, and the presets.
        var bytes = MasteryPresetFiles.NewSummonerFile();
        TestAssert.True(bytes is not null, "the template reads back");
        var prefs = (Amf3.Obj)new Amf3.Reader(bytes!).Read();
        TestAssert.True(prefs.ClassName.EndsWith("gameclient.domain.UserPrefs", StringComparison.Ordinal));
        TestAssert.Equal(0, ((Amf3.Int)prefs.Get("currentMasteryPage")!).Number, "the first page stays selected");
        TestAssert.Equal(3, ((Amf3.Int)prefs.Get("volume")!).Number, "AIR's default settings are kept");
        var pages = Pages(bytes!);
        TestAssert.Equal(1 + MasteryPresetFiles.Presets.Length, pages.Count);
        TestAssert.Equal(MasteryPresetFiles.FirstPageName, pages[0].Name);
        TestAssert.Equal(0, pages[0].Ranks.Count, "the first page is empty");
        foreach (var (name, points) in MasteryPresetFiles.Presets)
        {
            var page = pages.Single(p => p.Name == name).Ranks;
            TestAssert.True(page.Count == points.Length && points.All(p => page[p.Talent] == p.Rank), name);
        }

        var root = Path.Combine(Path.GetTempPath(), "amber-presets-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var line = MasteryPresetFiles.ApplyNewSummoner(root, "New Player");
            TestAssert.True(line.Contains("preset pages written"), line);
            var file = Path.Combine(root, "preferences", "New Player.properties");
            TestAssert.True(File.Exists(file) && File.Exists(file + ".amber-presets"), "the file and its marker are written");
            TestAssert.Equal("mastery-presets: nothing to do", MasteryPresetFiles.Apply(root), "the next start finds it done");
            var written = File.ReadAllBytes(file);
            TestAssert.True(MasteryPresetFiles.ApplyNewSummoner(root, "New Player").Contains("already there"), "an existing file is never replaced");
            TestAssert.True(written.SequenceEqual(File.ReadAllBytes(file)));
            foreach (var bad in new[] { "", "a/b", "..", " x", "shared_x", new string('x', 65) })
                TestAssert.True(MasteryPresetFiles.ApplyNewSummoner(root, bad).Contains("not usable"), $"refused: '{bad}'");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }
}

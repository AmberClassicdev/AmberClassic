using System.Text.Json;
using RtmpSharp.IO;

namespace Amberline.Platform;

/// <summary>
/// 1.0.0.150 line: the summoners' mastery pages. AIR 1.70's masteries module keeps its pages on the server (masteryBookService:
/// getMasteryBook, saveMasteryBook, selectDefaultMasteryBookPage; MasteriesController in mod/mst, MasteryBookServiceImpl in mod/ser), where
/// AIR 1.52 had one set of talents per summoner (summonerService.changeTalentRankings). A page holds talentId to rank; the current page is
/// also the account's match masteries (<see cref="PlatformGames.SaveMasteries"/>), which the launch hands the game, so the game sees the
/// page the player last saved as current.
/// NOT RETAIL: retail kept the pages in its account databases; here they are one JSON file beside the accounts (mastery-books.json), or
/// memory only when no folder is given (checks). A summoner with no stored book is shown one page, "Mastery Page 1", holding the account's
/// match masteries, so masteries set before the book existed are kept.
/// </summary>
public sealed class PlatformMasteryBooks
{
    public sealed record Page(long PageId, string Name, bool Current, Dictionary<int, int> Talents, DateTime CreatedAt);

    /// <summary>
    /// NOT RETAIL (Amber Classic, owner's request of 20 December 2026: "presets masteries pour chaque rôle", for every account, new and old):
    /// one ready-made page per role, on the 1.0.0.150 tree (DATA\Talents\TalentTree.xml, ids 211-463, 30 points; each checked with
    /// MasteryPage.Create). The 1.0.0.132 line wrote its presets into AIR 1.52's local preferences (AirCompanion MasteryPresetFiles); AIR 1.70
    /// keeps the pages here, so the presets are given here (<see cref="GivePresets"/>). The pages are this project's choice of usual season 2
    /// pages (bruiser 9/21/0, tank jungle 9/21/0, AP 21/0/9, AD carry 21/9/0, support 0/9/21), not a retail source.
    /// </summary>
    public static readonly (string Name, (int Talent, int Rank)[] Points)[] RolePresets =
    [
        // Brute Force 3, Butcher 1, Alacrity 4, Weapon Expertise 1 / Resistance 3, Hardiness 3, Tough Skin 2, Durability 4, Vigor 1,
        // Indomitable 1, Veteran's Scars 1, Bladed Armor 1, Initiator 1, Honor Guard 3, Juggernaut 1.
        ("Preset Top", [(212, 3), (214, 1), (222, 4), (232, 1),
            (312, 3), (313, 3), (314, 2), (322, 4), (323, 1), (331, 1), (332, 1), (334, 1), (342, 1), (352, 3), (362, 1)]),
        // Brute Force 2, Butcher 2, Alacrity 4, Weapon Expertise 1 / Summoner's Resolve 1 (Smite +10 gold), Resistance 3, Hardiness 3,
        // Tough Skin 2, Durability 4, Indomitable 2, Veteran's Scars 1, Bladed Armor 1, Honor Guard 3, Juggernaut 1.
        ("Preset Jungle", [(212, 2), (214, 2), (222, 4), (232, 1),
            (311, 1), (312, 3), (313, 3), (314, 2), (322, 4), (331, 2), (332, 1), (334, 1), (352, 3), (362, 1)]),
        // Mental Force 4, Sorcery 4, Arcane Knowledge 1, Havoc 3, Blast 4, Archmage 4, Executioner 1 / Summoner's Insight 1 (Flash),
        // Good Hands 2, Expanded Mind 3, Meditation 3.
        ("Preset Mid", [(213, 4), (223, 4), (233, 1), (234, 3), (243, 4), (253, 4), (262, 1),
            (411, 1), (412, 2), (413, 3), (423, 3)]),
        // Brute Force 3, Butcher 1, Alacrity 4, Deadliness 4, Weapon Expertise 1, Lethality 1, Vampirism 3, Sunder 3, Executioner 1 /
        // Resistance 3, Hardiness 3, Durability 3.
        ("Preset ADC", [(212, 3), (214, 1), (222, 4), (231, 4), (232, 1), (241, 1), (242, 3), (252, 3), (262, 1),
            (312, 3), (313, 3), (322, 3)]),
        // Summoner's Resolve 1 (Heal), Resistance 3, Hardiness 3, Durability 2 / Summoner's Insight 1, Expanded Mind 3, Meditation 3,
        // Scout 1, Greed 4, Wealth 2, Awareness 2, Strength of Spirit 1, Intelligence 3, Mastermind 1.
        ("Preset Support", [(311, 1), (312, 3), (313, 3), (322, 2),
            (411, 1), (413, 3), (423, 3), (424, 1), (432, 4), (442, 2), (443, 2), (452, 1), (453, 3), (463, 1)]),
    ];

    /// <summary>The level from which the presets are given: they spend 30 points, and the launch refuses a page over the summoner's level.</summary>
    public const int PresetLevel = 30;

    private readonly object _gate = new();
    private readonly string? _path;
    private readonly string? _presetsPath;
    private readonly Dictionary<long, Page[]> _books;
    /// <summary>The summoners who were given the presets once (mastery-presets.json): a preset page the player deletes stays deleted.</summary>
    private readonly HashSet<long> _presetsGiven;
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public PlatformMasteryBooks(string? directory = null)
    {
        if (directory is null) { _books = []; _presetsGiven = []; return; }
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, "mastery-books.json");
        _books = File.Exists(_path)
            ? JsonSerializer.Deserialize<Dictionary<long, Page[]>>(File.ReadAllText(_path), Json) ?? []
            : [];
        _presetsPath = Path.Combine(directory, "mastery-presets.json");
        _presetsGiven = File.Exists(_presetsPath)
            ? JsonSerializer.Deserialize<HashSet<long>>(File.ReadAllText(_presetsPath), Json) ?? []
            : [];
    }

    /// <summary>
    /// NOT RETAIL (<see cref="RolePresets"/>): once per summoner at level <see cref="PresetLevel"/>, adds the role presets the book lacks (by
    /// name, case ignored) after its pages, up to <see cref="AirLine.MaximumMasteryPages"/>. The current page stays current, a page the player
    /// made is never changed, and a summoner who was given them once is never given them again. Returns how many pages were added.
    /// </summary>
    public int GivePresets(long summonerId, IReadOnlyDictionary<int, int>? matchMasteries, int summonerLevel)
    {
        if (summonerLevel < PresetLevel) return 0;
        lock (_gate)
        {
            if (_presetsGiven.Contains(summonerId)) return 0;
            var pages = For(summonerId, matchMasteries).ToList();
            var names = new HashSet<string>(pages.Select(p => p.Name), StringComparer.OrdinalIgnoreCase);
            var nextId = pages.Max(p => p.PageId) + 1;
            var added = 0;
            foreach (var (name, points) in RolePresets)
            {
                if (names.Contains(name) || pages.Count >= AirLine.MaximumMasteryPages) continue;
                pages.Add(new Page(nextId++, name, false, points.ToDictionary(p => p.Talent, p => p.Rank), DateTime.UtcNow));
                added++;
            }
            if (added > 0)
            {
                var current = pages.FirstOrDefault(p => p.Current) ?? pages[0];
                _books[summonerId] = pages.Select(p => p with { Current = p.PageId == current.PageId }).ToArray();
                Persist();
            }
            _presetsGiven.Add(summonerId);
            PersistPresets();
            return added;
        }
    }

    /// <summary>The summoner's pages, by page id; the stored ones, else the one page made from <paramref name="matchMasteries"/>.</summary>
    public Page[] For(long summonerId, IReadOnlyDictionary<int, int>? matchMasteries)
    {
        lock (_gate)
        {
            if (_books.TryGetValue(summonerId, out var pages) && pages.Length > 0) return pages;
            return [new Page(1, "Mastery Page 1", true, new Dictionary<int, int>(matchMasteries ?? new Dictionary<int, int>()), DateTime.UnixEpoch)];
        }
    }

    /// <summary>Keeps <paramref name="pages"/> as the summoner's book and returns its current page (the first one when none is marked).</summary>
    public Page Save(long summonerId, IReadOnlyList<Page> pages)
    {
        if (pages.Count is 0 || pages.Count > AirLine.MaximumMasteryPages)
            throw new ArgumentException($"A mastery book holds 1 to {AirLine.MaximumMasteryPages} pages.");
        if (pages.Select(p => p.PageId).Distinct().Count() != pages.Count) throw new ArgumentException("Duplicate mastery page id.");
        var current = pages.FirstOrDefault(p => p.Current) ?? pages[0];
        var stored = pages.Select(p => p with { Current = p.PageId == current.PageId }).OrderBy(p => p.PageId).ToArray();
        lock (_gate)
        {
            _books[summonerId] = stored;
            Persist();
        }
        return stored.Single(p => p.Current);
    }

    /// <summary>Marks <paramref name="pageId"/> current and returns it.</summary>
    public Page Select(long summonerId, long pageId, IReadOnlyDictionary<int, int>? matchMasteries)
    {
        var pages = For(summonerId, matchMasteries);
        if (pages.All(p => p.PageId != pageId)) throw new ArgumentException("This mastery page does not exist.");
        return Save(summonerId, pages.Select(p => p with { Current = p.PageId == pageId }).ToArray());
    }

    private void PersistPresets()
    {
        if (_presetsPath is null) return;
        var temporary = _presetsPath + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(_presetsGiven.Order(), Json));
        File.Move(temporary, _presetsPath, overwrite: true);
    }

    private void Persist()
    {
        if (_path is null) return;
        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(_books, Json));
        File.Move(temporary, _path, overwrite: true);
    }

    /// <summary>AIR 1.70's MasteryBookDTO (summonerId, dateString, bookPages of MasteryBookPageDTO).</summary>
    public static AsObject Book(long summonerId, IEnumerable<Page> pages) => AirWire.Object(AirProtocolNames.MasteryBookDTO,
        ("summonerId", (double)summonerId),
        ("dateString", DateTime.UtcNow.ToString("O")),
        ("bookPages", AirWire.List(pages.Select(page => (object)PageDto(summonerId, page)).ToArray())));

    /// <summary>AIR 1.70's MasteryBookPageDTO (pageId, name, current, createDate, summonerId, talentEntries of TalentEntry).</summary>
    public static AsObject PageDto(long summonerId, Page page) => AirWire.Object(AirProtocolNames.MasteryBookPageDTO,
        ("summonerId", (double)summonerId), ("pageId", (double)page.PageId), ("name", page.Name), ("current", page.Current),
        ("createDate", page.CreatedAt),
        ("talentEntries", AirWire.List(page.Talents.Where(t => t.Value > 0).OrderBy(t => t.Key)
            .Select(t => (object)AirWire.Object(AirProtocolNames.TalentEntry, ("talentId", t.Key), ("rank", t.Value))).ToArray())));

    /// <summary>Reads a MasteryBookPageDTO the client sent (its talentEntries' talentId and rank, each rank 1 to 4).</summary>
    public static Page ReadPage(IDictionary<string, object> page, long summonerId)
    {
        if (PlatformServices.Integer(PlatformServices.Field(page, "summonerId")) != summonerId)
            throw new ArgumentException("This mastery page is not yours.");
        var talents = new Dictionary<int, int>();
        foreach (var item in PlatformServices.Items(PlatformServices.Field(page, "talentEntries")))
        {
            var entry = PlatformServices.Fields(item);
            var rank = PlatformServices.Integer(PlatformServices.Field(entry, "rank"));
            if (rank is < 0 or > 4 || !talents.TryAdd(PlatformServices.Integer(PlatformServices.Field(entry, "talentId")), rank))
                throw new ArgumentException("Invalid or duplicate talent.");
        }
        var name = page.TryGetValue("name", out var n) && n is string text ? text : "";
        if (name.Length > 64) throw new ArgumentException("Mastery page name too long.");
        var current = page.TryGetValue("current", out var c) && c is true;
        return new Page(PlatformServices.Integer(PlatformServices.Field(page, "pageId")), name, current, talents, DateTime.UtcNow);
    }
}

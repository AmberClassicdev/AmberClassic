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

    private readonly object _gate = new();
    private readonly string? _path;
    private readonly Dictionary<long, Page[]> _books;
    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    public PlatformMasteryBooks(string? directory = null)
    {
        if (directory is null) { _books = []; return; }
        Directory.CreateDirectory(directory);
        _path = Path.Combine(directory, "mastery-books.json");
        _books = File.Exists(_path)
            ? JsonSerializer.Deserialize<Dictionary<long, Page[]>>(File.ReadAllText(_path), Json) ?? []
            : [];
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

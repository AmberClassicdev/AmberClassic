using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Amberline.Platform;
using Amberline.Tests;
using static Amberline.Tests.Air.HostActivityChecks;
using static Amberline.Tests.Air.HostInviteChecks;
using static Amberline.Tests.Air.HostModeChecks;

namespace Amberline.Tests.Air;

/// <summary>
/// 1.0.0.150 line: each user's own page and the Honor ribbons on Users (<see cref="HostUserPage"/>), on the web app <see cref="HostUsersChecks"/>
/// uses, with made-up logins. No browser and no stock client run.
/// </summary>
public static class HostUserPageChecks
{
    private const string Password = "Synthetic-page-Pw-150";
    private const string Page = HostUserPage.PagePath;

    [Check("server.host150-ribbons", TimeoutSeconds = 120)]
    public static void OneClickGivesARibbonAndAnotherTakesItBack() => RibbonsAsync().GetAwaiter().GetResult();

    private static async Task RibbonsAsync()
    {
        await using var site = await HostUsersChecks.Site.OpenAsync("league-host150-ribbons", userPages: true);
        var kudos = site.Kudos!;
        var file = Path.Combine(site.Loop.Paths.Data, PlatformKudos.BadgesFile);
        var user = site.Accounts.RegisterPublic("ribbon1", Password, "Ribbon One");
        // A crest the host wrote by hand, for a name in another case and for a login this store does not have.
        File.WriteAllText(file, "{\"RIBBON ONE\": [\"HonorableOpponent\"], \"Someone Else\": [\"GreatMentor\"]}");
        var users = await site.PageAsync(HostInvite.UsersPath, HttpStatusCode.OK);
        TestAssert.Equal(1, Regex.Count(users, "aria-pressed=true"), "the crest given by hand shows: " + users);
        TestAssert.True(users.Contains("<th scope=col>Ribbons</th>", StringComparison.Ordinal) && users.Contains("id=own ", StringComparison.Ordinal) &&
            users.Contains("<h1>Users (1)</h1>", StringComparison.Ordinal), "the column, and the host's own login apart from the count");
        TestAssert.Equal(8, Regex.Count(users, "class=\"ribbon "), "four for the user, four for the host");

        async Task Click(PlatformAccount account, string ribbon, bool worn, string expected)
        {
            using var answer = await site.Browser.PostAsync(HostUserPage.RibbonPath, new FormUrlEncodedContent([Token(users),
                new("accountId", account.Id.ToString()), new("ribbon", ribbon), new("worn", worn ? "yes" : "no"), new("from", "users")]));
            TestAssert.Equal(HttpStatusCode.SeeOther, answer.StatusCode, "one click");
            TestAssert.Equal(expected, answer.Headers.Location?.OriginalString, "back to the same row");
        }
        var row = $"{HostInvite.UsersPath}#user-{user.Id}";
        await Click(user, "GreatLeader", true, row);
        await Click(user, "GreatLeader", true, row);
        TestAssert.Equal(9, kudos.Badges(user), "leader beside the one given by hand, once");
        await Click(user, "HonorableOpponent", false, row);
        TestAssert.Equal(1, kudos.Badges(user), "taken back");
        await Click(site.Host, "GreatTeammate", true, HostInvite.UsersPath + "#own");
        TestAssert.Equal(4, kudos.Badges(site.Host), "the host's own login too");
        // A second store reads the same file, as after a restart; the other name's crest was never touched.
        var given = JsonSerializer.Deserialize<Dictionary<string, string[]>>(File.ReadAllText(file))!;
        TestAssert.Equal("GreatMentor", given["Someone Else"].Single(), "the other crests stay");
        TestAssert.Equal(1, new PlatformKudos(site.Loop.Paths.Data).Badges(user), "kept in the file");

        await PostAsync(site.Browser, HostUserPage.RibbonPath, Token(users), HttpStatusCode.BadRequest, Id(user), ("ribbon", "Unknown"), ("worn", "yes"));
        await PostAsync(site.Browser, HostUserPage.RibbonPath, Token(users), HttpStatusCode.NotFound, ("accountId", "99999"), ("ribbon", "GreatLeader"), ("worn", "yes"));
        await PostAsync(site.Browser, HostUserPage.RibbonPath, null, HttpStatusCode.BadRequest, Id(user), ("ribbon", "GreatMentor"), ("worn", "yes"));
        TestAssert.Equal(1, kudos.Badges(user), "none of these changed anything");

        // A damaged file is said and never written over.
        File.WriteAllText(file, "{ not json");
        var refused = await PostAsync(site.Browser, HostUserPage.RibbonPath, Token(users), HttpStatusCode.BadRequest, Id(user), ("ribbon", "GreatMentor"), ("worn", "yes"));
        TestAssert.True(refused.Contains("cannot be read", StringComparison.Ordinal), "the page says why: " + refused);
        TestAssert.Equal("{ not json", File.ReadAllText(file), "the file is left as it is");
    }

    [Check("server.host150-user-names", TimeoutSeconds = 120)]
    public static void ARenamedLoginKeepsEverythingButItsNames() => NamesAsync().GetAwaiter().GetResult();

    private static async Task NamesAsync()
    {
        await using var site = await HostUsersChecks.Site.OpenAsync("league-host150-names", userPages: true);
        var accounts = site.Accounts;
        var user = accounts.RegisterPublic("before1", Password, "Before One");
        accounts.RegisterPublic("other1", Password, "Other One");
        site.Kudos!.SetBadge("Before One", "GreatMentor", true);
        site.LogIn(user);
        var page = await site.PageAsync($"{Page}?id={user.Id}", HttpStatusCode.OK);
        Task<string> Rename(string username, string summoner, HttpStatusCode expected) =>
            PostAsync(site.Browser, Page + "/names", Token(page), expected, Id(user), ("username", username), ("summoner", summoner));

        TestAssert.True((await Rename("other1", "After One", HttpStatusCode.BadRequest)).Contains("already taken", StringComparison.Ordinal), "a taken username");
        TestAssert.True((await Rename("after1", "OTHER one", HttpStatusCode.BadRequest)).Contains("already taken", StringComparison.Ordinal), "a taken summoner name");
        await Rename("a b", "After One", HttpStatusCode.BadRequest);
        TestAssert.Equal("before1", accounts.Find(user.Id)!.Username, "nothing changed");
        TestAssert.Equal(1, site.Sessions.Online().Count, "and nobody was logged out");

        // In a lobby: refused, so no match ever has a roster under the old name.
        var lobby = accounts.Find(user.Id)!;
        site.Games!.Create(lobby, "Waiting", "", 1, 2, AirGameDtos.BlindPickConfigId, "CLASSIC", "NONE");
        TestAssert.True((await Rename("after1", "After One", HttpStatusCode.BadRequest)).Contains("in a lobby or a game", StringComparison.Ordinal), "held by a lobby");
        site.Games.Quit(user.Id);

        await Rename("After1", " After One ", HttpStatusCode.OK);
        var renamed = accounts.Find(user.Id)!;
        TestAssert.True(renamed is { Username: "after1", Summoner: "After One" } && renamed.Loadout.Name == "After One" && renamed.SummonerId == user.SummonerId, "renamed");
        TestAssert.True(accounts.Authenticate("after1", Password)?.Id == user.Id && accounts.Authenticate("before1", Password) is null, "the same password under the new name");
        TestAssert.Equal(0, site.Sessions.Online().Count, "logged out");
        TestAssert.Equal(2, site.Kudos.Badges(renamed), "the ribbon follows the name");
        await Rename("after1", "AFTER One", HttpStatusCode.OK);
        TestAssert.Equal(2, site.Kudos.Badges(accounts.Find(user.Id)!), "also when only the case changes");
        // A freed name's next owner has no ribbon, and neither has the next owner of a deleted login's name.
        TestAssert.Equal(0, site.Kudos.Badges(accounts.RegisterPublic("before1", Password, "Before One")), "the old name is bare");
        site.Records!.SetNote(user.Id, "about them");
        await PostAsync(site.Browser, HostInvite.UsersPath + "/delete", Token(page), HttpStatusCode.OK, Id(user));
        TestAssert.Equal(0, site.Kudos.Badges(accounts.RegisterPublic("after1", Password, "After One")), "a deleted login's ribbon goes with it");
        TestAssert.False(File.ReadAllText(Path.Combine(site.Loop.Paths.Data, HostUserRecords.FileName)).Contains("about them", StringComparison.Ordinal), "and its note");
    }

    [Check("server.host150-user-economy", TimeoutSeconds = 120)]
    public static void BalanceLevelContentAndUnlock() => EconomyAsync().GetAwaiter().GetResult();

    private static async Task EconomyAsync()
    {
        await using var site = await HostUsersChecks.Site.OpenAsync("league-host150-economy", userPages: true);
        var accounts = site.Accounts;
        var user = accounts.RegisterPublic("fresh1", Password, "Fresh One", maxed: false);
        PlatformEconomyState Economy() => PlatformEconomy.For(accounts.Find(user.Id)!);
        var page = await site.PageAsync($"{Page}?id={user.Id}", HttpStatusCode.OK);
        Task<string> Post(string action, HttpStatusCode expected, params (string, string)[] fields) =>
            PostAsync(site.Browser, $"{Page}/{action}", Token(page), expected, [Id(user), .. fields]);
        (string, string) Request() => ("requestId", Guid.NewGuid().ToString());

        var once = Request();
        await Post("currency", HttpStatusCode.OK, once, ("ip", "500"), ("rp", "300"), ("way", "give"));
        await Post("currency", HttpStatusCode.OK, once, ("ip", "500"), ("rp", "300"), ("way", "give"));
        TestAssert.True(Economy() is { Ip: 500, Rp: 300 }, "given once, though the form came twice");
        var take = Request();
        await Post("currency", HttpStatusCode.OK, take, ("ip", "200"), ("rp", "0"), ("way", "take"));
        await Post("currency", HttpStatusCode.OK, take, ("ip", "200"), ("rp", "0"), ("way", "take"));
        await Post("currency", HttpStatusCode.BadRequest, Request(), ("ip", "301"), ("way", "take"));
        await Post("currency", HttpStatusCode.BadRequest, Request(), ("ip", "-1"), ("way", "give"));
        await Post("currency", HttpStatusCode.BadRequest, Request(), ("ip", "0"), ("rp", "0"), ("way", "give"));
        TestAssert.True(Economy() is { Ip: 300, Rp: 300 }, "taken once, never below 0");
        TestAssert.True(site.Pushed.Count > 0 && site.Pushed.All(sent => sent.Account == user.Id), "an open client hears of its balance");

        await Post("level", HttpStatusCode.OK, ("level", "12"));
        await Post("level", HttpStatusCode.BadRequest, ("level", "5"));
        await Post("level", HttpStatusCode.BadRequest, ("level", "31"));
        TestAssert.True(Economy() is { Level: 12, Experience: 0 } && accounts.Find(user.Id)!.Loadout.SummonerLevel == 12, "raised, never lowered");

        var champion = accounts.StoreCatalog.Items.First(item => item.Kind == "CHAMPION");
        await Post("content", HttpStatusCode.OK, ("item", champion.Id));
        await Post("content", HttpStatusCode.BadRequest, ("item", champion.Id));
        await Post("content", HttpStatusCode.BadRequest, ("item", "boost:ip-time"));
        TestAssert.Equal(champion.ContentId, Economy().OwnedChampions!.Single(), "the champion is theirs, once");
        TestAssert.True(Economy() is { Ip: 300, Rp: 300 }, "for nothing");
        if (accounts.StoreCatalog.Items.FirstOrDefault(item => item.Kind == "CHAMPION_SKIN" && item.ChampionId != champion.ChampionId) is { } skin)
            await Post("content", HttpStatusCode.BadRequest, ("item", skin.Id));

        await Post("unlock", HttpStatusCode.BadRequest);
        TestAssert.False(Economy().AllUnlocked, "not without the tick");
        await Post("unlock", HttpStatusCode.OK, ("confirm", "yes"));
        TestAssert.True(Economy() is { AllUnlocked: true, Level: 12, Ip: 300 }, "unlocked, the rest stays");
        accounts.Dispose();
        using var again = new PlatformAccounts(site.Loop.Paths.Data);
        TestAssert.True(PlatformEconomy.For(again.Find(user.Id)!) is { AllUnlocked: true, Level: 12, Ip: 300, Rp: 300 }, "the store reads it back");
    }

    [Check("server.host150-user-suspension", TimeoutSeconds = 120)]
    public static void ASuspendedLoginIsRefusedUntilItsTimeIsOver() => SuspensionAsync().GetAwaiter().GetResult();

    private static async Task SuspensionAsync()
    {
        await using (var site = await HostUsersChecks.Site.OpenAsync("league-host150-suspension", userPages: true))
        {
            var accounts = site.Accounts;
            var user = accounts.RegisterPublic("late1", Password, "Late One");
            var stay = new StaySignedIn(Path.Combine(site.Root, "stay"));
            var kept = stay.Issue(accounts.Find(user.Id)!);
            site.LogIn(user);
            var page = await site.PageAsync($"{Page}?id={user.Id}", HttpStatusCode.OK);
            await PostAsync(site.Browser, Page + "/suspend", Token(page), HttpStatusCode.BadRequest, Id(user), ("hours", "5"));
            var done = await PostAsync(site.Browser, Page + "/suspend", Token(page), HttpStatusCode.OK, Id(user), ("hours", "24"));
            TestAssert.True(done.Contains("Suspended until", StringComparison.Ordinal), done);
            TestAssert.Equal(0, site.Sessions.Online().Count, "logged out");
            TestAssert.True(accounts.Authenticate("late1", Password) is null && stay.AccountFor(kept, accounts.Stored) is null, "neither sign-in lets them in");
            TestAssert.True((await site.PageAsync(HostInvite.UsersPath, HttpStatusCode.OK)).Contains("<span class=mark>Suspended</span>", StringComparison.Ordinal), "marked on Users");
            await PostAsync(site.Browser, Page + "/unsuspend", Token(page), HttpStatusCode.OK, Id(user));
            TestAssert.True(accounts.Authenticate("late1", Password)?.Id == user.Id && stay.AccountFor(kept, accounts.Stored)?.Id == user.Id, "the same password again");
            await PostAsync(site.Browser, Page + "/suspend", Token(page), HttpStatusCode.BadRequest, Id(site.Host), ("hours", "24"));
            TestAssert.True(accounts.Authenticate("host_one", "Synthetic-users-Pw-48") is not null, "never the host's own login");

            // The note is text, whatever it holds.
            var noted = await PostAsync(site.Browser, Page + "/note", Token(page), HttpStatusCode.OK, Id(user), ("note", "</textarea><b>x"));
            TestAssert.True(noted.Contains("&lt;/textarea&gt;&lt;b&gt;x", StringComparison.Ordinal) && !noted.Contains("<b>x", StringComparison.Ordinal), "escaped: " + noted);
            await PostAsync(site.Browser, Page + "/note", Token(page), HttpStatusCode.BadRequest, Id(user), ("note", new string('n', HostUserRecords.MaxNote + 1)));
            TestAssert.Equal("</textarea><b>x", site.Records!.Note(user.Id), "a refused note changes nothing");
        }

        var root = Directory.CreateTempSubdirectory("league-host150-records").FullName;
        try
        {
            var clock = new Clock { Now = new DateTimeOffset(2026, 12, 28, 9, 0, 0, TimeSpan.Zero) };
            new HostUserRecords(root, clock).Suspend(7, TimeSpan.FromHours(1));
            var records = new HostUserRecords(root, clock);
            TestAssert.True(records.IsSuspended(7) && !records.IsSuspended(8), "kept over a restart");
            clock.Now = clock.Now.AddMinutes(59);
            TestAssert.True(records.IsSuspended(7), "until the end");
            clock.Now = clock.Now.AddMinutes(1);
            TestAssert.False(records.IsSuspended(7), "over by itself");
            File.WriteAllText(Path.Combine(root, HostUserRecords.FileName), "{ not json");
            TestAssert.Throws<InvalidDataException>(() => new HostUserRecords(root, clock), "a damaged file never lets everyone in silently");
        }
        finally { Directory.Delete(root, true); }
    }

    [Check("server.host150-user-page", TimeoutSeconds = 120)]
    public static void ThePageShowsTheUserAndTheirGames() => PageAsync().GetAwaiter().GetResult();

    private static async Task PageAsync()
    {
        await using var site = await HostUsersChecks.Site.OpenAsync("league-host150-page", userPages: true);
        var user = site.Accounts.RegisterPublic("games1", Password, "Games <One>");
        var seat = user.Loadout with { PlayerId = (int)user.SummonerId };
        site.Accounts.RecordResult(new PlatformResult(site.Accounts.AllocateGameId(), Guid.NewGuid(), [user.Id],
            JsonSerializer.SerializeToElement(Completed(seat, user)), DateTimeOffset.UtcNow));
        var page = await site.PageAsync($"{Page}?id={user.Id}", HttpStatusCode.OK);
        TestAssert.True(page.Contains("Games &lt;One&gt;", StringComparison.Ordinal) && !page.Contains("Games <One>", StringComparison.Ordinal), "names are escaped");
        TestAssert.True(page.Contains("<td>Won</td>", StringComparison.Ordinal) || page.Contains("<td>Lost</td>", StringComparison.Ordinal), "the game is listed: " + page);
        TestAssert.False(page.Contains("Unlock everything", StringComparison.Ordinal), "a full login has nothing to unlock");
        TestAssert.False((await site.PageAsync($"{Page}?id={site.Host.Id}", HttpStatusCode.OK)).Contains("Suspension", StringComparison.Ordinal), "nor the host a suspension");
        await site.PageAsync($"{Page}?id=99999", HttpStatusCode.NotFound);
        await site.PageAsync($"{Page}?id=x", HttpStatusCode.NotFound);
        site.LogIn(user);
        await PostAsync(site.Browser, Page + "/logout", Token(page), HttpStatusCode.OK, Id(user));
        TestAssert.Equal(0, site.Sessions.Online().Count, "logged out");
        // A browser without the host's session sees nothing.
        using var stranger = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseProxy = false }) { BaseAddress = site.Browser.BaseAddress };
        using var answer = await stranger.GetAsync($"{Page}?id={user.Id}");
        TestAssert.Equal(HttpStatusCode.Forbidden, answer.StatusCode, "behind the gate");
    }

    private static (string, string) Id(PlatformAccount account) => ("accountId", account.Id.ToString(System.Globalization.CultureInfo.InvariantCulture));
}

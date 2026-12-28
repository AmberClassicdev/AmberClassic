using System.Globalization;
using System.Net;
using System.Text.Json;
using Amberline.Network.Sessions;
using Microsoft.AspNetCore.Antiforgery;

namespace Amberline.Platform;

/// <summary>
/// NOT RETAIL, 1.0.0.150 line (owner, 28 December 2026: more options for the logins, and the ribbons in one click): a page for each user under
/// <c>/host/users/account</c>, behind <see cref="HostGate"/>, and the four Honor ribbons (the client's crests, <see cref="PlatformKudos.Crests"/>)
/// as buttons in each row of Users. The page shows who the user is and their last games, and changes their names, their IP and RP, their level,
/// what they own, a suspension with an end, the host's private note, their leaves, and logs them out. New password, Disable and Delete stay on
/// Users. The host's own login has its page too, without the suspension.
/// </summary>
public sealed class HostUserPage(HostLoop loop, PlatformAccounts accounts, PlatformSessions sessions, AirRemoteAccess remoteAccess, PlatformGames? games,
    AirXmppHost? chat, PlatformKudos kudos, HostUserRecords records, Action<long, object>? notify = null)
{
    public const string PagePath = HostInvite.UsersPath + "/account", RibbonPath = HostInvite.UsersPath + "/ribbon";
    /// <summary>Results shown, newest first.</summary>
    public const int ShownGames = 10;
    private const long MaxAmount = 1_000_000;

    /// <summary>The suspensions the page offers, in hours.</summary>
    private static readonly (int Hours, string Text)[] Suspensions =
        [(1, "1 hour"), (24, "1 day"), (72, "3 days"), (168, "7 days"), (720, "30 days")];

    private readonly UserRemoval _removal = new(loop, accounts, games, sessions, remoteAccess, chat);
    // ponytail: the take forms already used, in memory, so a page sent twice takes once; a give is kept with the login (PlatformCurrencyGrant).
    private readonly HashSet<Guid> _taken = [];

    /// <summary>Maps the page and its actions, and answers what Users shows of it.</summary>
    public HostUserExtras Map(WebApplication app)
    {
        app.MapGet(PagePath, (HttpContext context, IAntiforgery antiforgery, string? id) =>
            Find(id) is { } user ? HostMode.Page(Render(Program.RegistrationToken(context, antiforgery), user)) : Gone);
        // One click on Users, or on the page itself (from=account).
        app.MapPost(RibbonPath, (HttpContext context, IAntiforgery antiforgery) => ActAsync(context, antiforgery, (user, form) =>
        {
            var worn = form["worn"].ToString() == "yes";
            kudos.SetBadge(user.Summoner, form["ribbon"].ToString(), worn);
            var name = PlatformKudos.Crests.First(crest => crest.Id == form["ribbon"].ToString()).Name;
            loop.Activity.Add($"{user.Username} {(worn ? "was given" : "lost")} the {name} ribbon");
            return worn ? $"{name} given. It shows from their next champion select." : $"{name} taken back.";
        }, (context, user, form) => form["from"].ToString() == "account" ? null : HostInvite.UsersPath + (user.Id == HostAccount() ? "#own" : $"#user-{user.Id}")));
        Post("names", (user, form) =>
        {
            var (username, summoner) = (form["username"].ToString(), form["summoner"].ToString());
            if (username.Trim().ToLowerInvariant() == user.Username && summoner.Trim() == user.Summoner) return "The names are the same as before.";
            // Checked before anything changes: a ribbon file that cannot be read must not leave the ribbons under the old name.
            kudos.CheckBadges();
            PlatformAccount renamed = user;
            WhenFree(user, () => renamed = accounts.Rename(user.Id, username, summoner));
            kudos.MoveBadges(user.Summoner, renamed.Summoner);
            loop.Activity.Add($"{user.Username} is now {renamed.Username} ({renamed.Summoner})");
            return $"Renamed. They log in as {renamed.Username} and other players see {renamed.Summoner}. Their password is the same." + LogOut(user);
        });
        Post("currency", (user, form) =>
        {
            var ip = Amount(form, "ip", "IP");
            var rp = accounts.Controls.PaidContentOff ? 0 : Amount(form, "rp", "RP");
            if (ip == 0 && rp == 0) throw new UserProblem("Enter an IP or RP amount of more than 0.", "ip");
            if (!Guid.TryParse(form["requestId"], out var request) || request == Guid.Empty) throw new UserProblem(HostSteps.Expired);
            var take = form["way"].ToString() == "take";
            if (take)
                lock (_taken)
                {
                    if (_taken.Contains(request)) return "That was taken already.";
                    try { accounts.TakeCurrency(user.Id, ip, rp); }
                    catch (InvalidOperationException ex) { throw new UserProblem(ex.Message, "ip"); }
                    _taken.Add(request);
                }
            else accounts.GrantCurrency(user.Id, ip, rp, request);
            notify?.Invoke(user.Id, AirDtos.AccountBalanceNotification(accounts.Get(user.Id), accounts.Controls.PaidContentOff));
            var amounts = string.Join(" and ", new[] { ip > 0 ? $"{Number(ip)} IP" : null, rp > 0 ? $"{Number(rp)} RP" : null }.OfType<string>());
            loop.Activity.Add($"{user.Username} {(take ? "lost" : "was given")} {amounts}");
            return $"{amounts} {(take ? "taken" : "given")}.";
        });
        Post("level", (user, form) =>
        {
            if (!int.TryParse(form["level"], NumberStyles.None, CultureInfo.InvariantCulture, out var level)) throw new UserProblem("Choose a level.", "level");
            WhenFree(user, () => accounts.RaiseLevel(user.Id, level));
            loop.Activity.Add($"{user.Username} was raised to level {level}");
            return $"They are level {level} now." + LogOut(user);
        });
        Post("unlock", (user, form) =>
        {
            if (form["confirm"].ToString() != "yes") throw new UserProblem("Tick the box to confirm. This cannot be undone.", "unlock-confirm");
            WhenFree(user, () => accounts.UnlockEverything(user.Id));
            loop.Activity.Add($"{user.Username} was given everything");
            return "They have every champion, skin and rune now." + LogOut(user);
        });
        Post("content", (user, form) =>
        {
            var (updated, item) = accounts.GiveContent(user.Id, form["item"].ToString());
            // The store's own message after a purchase: an open client adds it to what the player owns.
            notify?.Invoke(user.Id, PlatformStore.Fulfillment(item, updated, PlatformEconomy.For(updated), 1, accounts.Controls.PaidContentOff));
            loop.Activity.Add($"{user.Username} was given {item.Name}");
            return $"{item.Name} given.";
        });
        Post("suspend", (user, form) =>
        {
            if (user.Id == HostAccount()) throw new UserProblem("You play with this login, so it cannot be suspended.");
            if (!int.TryParse(form["hours"], NumberStyles.None, CultureInfo.InvariantCulture, out var hours) || Suspensions.All(choice => choice.Hours != hours))
                throw new UserProblem("Choose how long.", "hours");
            var until = records.Suspend(user.Id, TimeSpan.FromHours(hours));
            loop.Activity.Add($"{user.Username} suspended until {Time(until)}");
            return $"Suspended until {Time(until)}." + LogOut(user);
        });
        Post("unsuspend", (user, _) =>
        {
            records.EndSuspension(user.Id);
            loop.Activity.Add($"{user.Username} is no longer suspended");
            return "The suspension is over. They can log in with the same password.";
        });
        Post("note", (user, form) =>
        {
            try { records.SetNote(user.Id, form["note"].ToString()); }
            catch (ArgumentException ex) { throw new UserProblem(ex.Message, "note"); }
            return "Note saved.";
        });
        Post("leaves", (user, _) =>
        {
            accounts.ClearLeaves(user.Id);
            return "Cleared. Their leaves and dodges so far are forgiven.";
        });
        Post("logout", (user, _) => "Done." + LogOut(user));
        return new HostUserExtras(user => $"{PagePath}?id={user.Id}", user => records.IsSuspended(user.Id) ? " <span class=mark>Suspended</span>" : "",
            "Ribbons", (token, user) => Ribbons(token, user, "users"),
            (token, user) => $"<section id=own class=status aria-labelledby=own-title><h2 id=own-title>Your own login</h2>" +
                $"<p><a href=\"{PagePath}?id={user.Id}\"><b>{Html(user.Username)}</b></a> <span class=tip>{Html(user.Summoner)}</span></p>{Ribbons(token, user, "users")}</section>",
            $"<p class=tip>Ribbons, in one click: {string.Join(", ", PlatformKudos.Crests.Select(crest => $"<b>{Look(crest).Letter}</b> {crest.Name}"))}. " +
                "Click again to take one back. Click a name for more options.</p>");

        void Post(string action, Func<PlatformAccount, IFormCollection, string> act) =>
            app.MapPost($"{PagePath}/{action}", (HttpContext context, IAntiforgery antiforgery) => ActAsync(context, antiforgery, act));
    }

    /// <summary>A refused form: what is wrong, and its field on the page (null: none).</summary>
    private sealed class UserProblem(string message, string? field = null) : Exception(message)
    {
        public string? Field { get; } = field;
    }

    /// <summary>
    /// One action: the antiforgery check, the user the form names, then <paramref name="act"/>, which answers the notice. The page comes back
    /// with it, or with the problem and nothing changed; <paramref name="next"/> may name another page to go to instead.
    /// </summary>
    private async Task<IResult> ActAsync(HttpContext context, IAntiforgery antiforgery, Func<PlatformAccount, IFormCollection, string> act,
        Func<HttpContext, PlatformAccount, IFormCollection, string?>? next = null)
    {
        var form = await HostSteps.FormAsync(context, antiforgery);
        if (form is null)
            return HostMode.Page($"<h1>Not saved</h1><p>{HostSteps.Expired}</p><p><a href={HostInvite.UsersPath}>Back to Users</a></p>", StatusCodes.Status400BadRequest);
        if (Find(form["accountId"]) is not { } user) return Gone;
        var token = Program.RegistrationToken(context, antiforgery);
        try
        {
            var done = act(user, form);
            if (next?.Invoke(context, user, form) is { } path)
            {
                context.Response.Headers.Location = path;
                return Results.StatusCode(StatusCodes.Status303SeeOther);
            }
            return accounts.Find(user.Id) is { } now ? HostMode.Page(Render(token, now, done)) : Gone;
        }
        catch (Exception ex) when (ex is UserProblem or ArgumentException or (InvalidOperationException and not ObjectDisposedException) or IOException or UnauthorizedAccessException)
        {
            var (text, field) = ex switch
            {
                UserProblem problem => (problem.Message, problem.Field),
                IOException or UnauthorizedAccessException => ("Amberline could not save this. Try again in a minute.", null),
                ArgumentOutOfRangeException => ("That amount is not possible.", "ip"),
                _ when ex.Message.Contains("balance limit", StringComparison.Ordinal) => ("That is more than a login can hold. Choose a smaller amount.", "ip"),
                _ => HostPages.LoginProblem(ex.Message),
            };
            return accounts.Find(user.Id) is { } now
                ? HostMode.Page(Render(token, now, problem: (text, field), form: form), StatusCodes.Status400BadRequest) : Gone;
        }
    }

    private static readonly IResult Gone = HostMode.Page(
        $"<h1>This user no longer exists.</h1><p><a href={HostInvite.UsersPath}>Back to Users</a></p>", StatusCodes.Status404NotFound);

    private PlatformAccount? Find(string? id) =>
        long.TryParse(id, NumberStyles.None, CultureInfo.InvariantCulture, out var accountId) ? accounts.Find(accountId) : null;

    private long? HostAccount() => HostMode.ReadStrict(loop.Paths.Settings).HostAccount;

    /// <summary>A change of names, level or unlocks waits until no lobby or game holds the login (<see cref="PlatformGames.WhileFree"/>).</summary>
    private void WhenFree(PlatformAccount user, Action change)
    {
        if (games is null) change();
        else if (games.WhileFree(user.Id, change) == FreeOutcome.InGame)
            throw new UserProblem($"{user.Username} is in a lobby or a game. Try again once they have left the lobby or the game has ended.");
    }

    /// <summary>Ends the login's sessions, so its client reads the change at the next login; the sentence the notice adds.</summary>
    private string LogOut(PlatformAccount user) => _removal.LogOut(user.Id) ? " They were logged out."
        : " They were logged out, but Amberline could not save the end of their remote sign-in. Try again in a minute.";

    private static long Amount(IFormCollection form, string field, string currency)
    {
        var text = form[field].ToString().Trim();
        if (text.Length == 0) return 0;
        return long.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var amount) && amount <= MaxAmount ? amount
            : throw new UserProblem($"Choose an {currency} amount from 0 to {Number(MaxAmount)}.", field);
    }

    private static string Html(string text) => WebUtility.HtmlEncode(text);
    private static string Number(long value) => value.ToString("N0", CultureInfo.InvariantCulture);
    private static string Time(DateTimeOffset at) => at.ToLocalTime().ToString("d MMMM yyyy, HH:mm", CultureInfo.InvariantCulture);

    /// <summary>A crest's button: its letter and its colour's class (the client's: gold, blue, green, red).</summary>
    private static (string Letter, string Class) Look(PlatformKudos.Crest crest) => crest.Id switch
    {
        "GreatLeader" => ("L", "leader"), "GreatMentor" => ("M", "mentor"), "GreatTeammate" => ("T", "teammate"), _ => ("H", "opponent"),
    };

    /// <summary>The four ribbons as buttons, pressed when worn: one click gives one or takes it back.</summary>
    private string Ribbons(string token, PlatformAccount user, string from)
    {
        var worn = kudos.Badges(user);
        return "<div class=ribbons>" + string.Concat(PlatformKudos.Crests.Select(crest =>
        {
            var has = (worn & crest.Bit) != 0;
            return $"<form method=post action={RibbonPath}>{token}<input type=hidden name=accountId value={user.Id}><input type=hidden name=from value={from}>" +
                $"<input type=hidden name=ribbon value={crest.Id}><input type=hidden name=worn value={(has ? "no" : "yes")}>" +
                $"<button type=submit class=\"ribbon {Look(crest).Class}\" aria-pressed={(has ? "true" : "false")} title=\"{crest.Name}\">" +
                $"<span aria-hidden=true>{Look(crest).Letter}</span><span class=vh>{crest.Name} for {Html(user.Username)}</span></button></form>";
        })) + "</div>";
    }

    private string Render(string token, PlatformAccount user, string? done = null, (string Text, string? Field)? problem = null, IFormCollection? form = null)
    {
        var own = user.Id == HostAccount();
        var economy = PlatformEconomy.For(user);
        var rpOff = accounts.Controls.PaidContentOff;
        var online = sessions.Online().Any(session => session.AccountId == user.Id);
        var suspended = records.SuspendedUntil(user.Id);
        var leaver = accounts.LeaverStatus(user.Id);
        var dodges = accounts.DodgeStatus(user.Id).Dodges;
        var honor = kudos.Totals(user.SummonerId);
        string? At(string field) => problem?.Field == field ? problem.Value.Text : null;
        string Typed(string field, string fallback) => Html(form?.ContainsKey(field) == true ? form[field].ToString() : fallback);
        string Form(string action, string body, string button) => $"<form method=post action={PagePath}/{action} novalidate>{token}" +
            $"<input type=hidden name=accountId value={user.Id}>{body}<div class={(body.Length == 0 ? "buttons" : "\"buttons under\"")}>{button}</div></form>";
        static string Button(string text) => $"<button type=submit>{text}</button>";
        static string Fact(string name, string value) => $"<tr><th scope=row>{name}</th><td>{value}</td></tr>";
        static string Count(int count, string thing) => $"{count} {thing}{(count == 1 ? "" : "s")}";
        string Select(string id, string label, string name, string options) =>
            $"<label for={id}>{label}</label>{HostPages.FieldError(id, At(id))}<select id={id} name={name}{HostPages.Described(id, false, At(id))}>{options}</select>";

        var facts = Fact("Status", online ? "Online" : accounts.LastSeen(user.Id) is { } seen ? $"Last seen {Time(seen)}" : "Never seen here") +
            Fact("Access", user.AccessRemovedAt is not null ? "Disabled" : suspended is { } end ? $"Suspended until {Time(end)}" : "Can log in") +
            Fact("Level", economy.Level.ToString(CultureInfo.InvariantCulture)) +
            Fact("Balance", $"{Number(economy.Ip)} IP{(rpOff ? "" : $", {Number(economy.Rp)} RP")}") +
            Fact("Owns", economy.AllUnlocked ? "Everything" : $"{Count(economy.OwnedChampions?.Length ?? 0, "champion")}, {Count(economy.OwnedSkins?.Length ?? 0, "skin")}") +
            Fact("Honor received", $"Friendly {honor[PlatformKudos.Friendly]}, Helpful {honor[PlatformKudos.Helpful]}, Teamwork {honor[PlatformKudos.Teamwork]}, " +
                $"Honorable Opponent {honor[PlatformKudos.Honorable]}") +
            Fact("Leaves", $"{leaver.Leaves} in the last {leaver.Games} matchmade games, {dodges} dodges in 24 hours");

        var names = Form("names",
            HostPages.Field("username", "Username", "What they log in with. 3 to 24 letters (a to z), digits or _.", At("username"),
                $"required maxlength=24 autocomplete=off value=\"{Typed("username", user.Username)}\"") +
            HostPages.Field("summoner", "Summoner name", "What other players see.", At("summoner"),
                $"required maxlength={Amberline.Server.MatchRoster.MaxNameLength} autocomplete=off value=\"{Typed("summoner", user.Summoner)}\""),
            Button("Rename"));

        var currency = Form("currency", $"<input type=hidden name=requestId value={Guid.NewGuid()}>" +
            HostPages.Field("ip", "IP", null, At("ip"), $"type=number min=0 max={MaxAmount} value=\"{Typed("ip", "0")}\"", required: null) +
            (rpOff ? "" : HostPages.Field("rp", "RP", null, At("rp"), $"type=number min=0 max={MaxAmount} value=\"{Typed("rp", "0")}\"", required: null)),
            "<button type=submit name=way value=give>Give</button><button type=submit name=way value=take class=secondary>Take</button>");

        var level = economy.Level >= 30 ? "" : "<h2>Level</h2><p>It can only go up. They are logged out to see it.</p>" + Form("level",
            Select("level", "New level", "level", string.Concat(Enumerable.Range(economy.Level + 1, 30 - economy.Level).Reverse().Select(n => $"<option>{n}</option>"))),
            Button("Set level"));

        var content = "";
        if (!economy.AllUnlocked)
        {
            var champions = economy.OwnedChampions ?? [];
            var skins = economy.OwnedSkins ?? [];
            static string Option(PlatformStoreItem item) => $"<option value=\"{Html(item.Id)}\">{Html(item.Name)}</option>";
            string Give(string id, string label, IEnumerable<PlatformStoreItem> items) => string.Concat(items.OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase).Select(Option))
                is { Length: > 0 } options ? Form("content", Select(id, label, "item", options), Button("Give")) : "";
            var catalog = accounts.StoreCatalog.Items;
            content = "<h2>Champions and skins</h2>" +
                Give("champion", "Champion", catalog.Where(item => item.Kind == "CHAMPION" && !champions.Contains(item.ContentId) && accounts.Controls.IsEnabled(item.ChampionId))) +
                Give("skin", "Skin of a champion they own", catalog.Where(item => item.Kind == "CHAMPION_SKIN" && champions.Contains(item.ChampionId) && !skins.Contains(item.ContentId))) +
                "<h2>Unlock everything</h2><p>Every champion, skin and rune, for good. They are logged out to see it.</p>" + Form("unlock",
                    HostPages.FieldError("unlock-confirm", At("unlock-confirm")) +
                    $"<label class=choice><input type=checkbox id=unlock-confirm name=confirm value=yes{HostPages.Described("unlock-confirm", false, At("unlock-confirm"))}>" +
                    "I understand this cannot be undone</label>", Button("Unlock everything"));
        }

        var suspension = own ? "" : "<h2>Suspension</h2>" + (suspended is { } until
            ? $"<p>Suspended until {Time(until)}. They can log in again after that, with the same password.</p>" + Form("unsuspend", "", Button("End it now"))
            : "<p>They are logged out and cannot log in until it ends. The server answers as for a wrong password, without the reason. A game they are in goes on.</p>" + Form("suspend",
                Select("hours", "How long", "hours", string.Concat(Suspensions.Select(choice => $"<option value={choice.Hours}>{choice.Text}</option>"))), Button("Suspend")));

        return $"""
            <h1>{Html(user.Username)}</h1>
            <p><a href={HostInvite.UsersPath}>Back to Users</a></p>
            {(done is null ? "" : $"<p class=notice role=status>{Html(done)}</p>")}{(problem is null ? "" : HostPages.Errors((problem.Value.Text, problem.Value.Field)))}
            <table><tbody>{Fact("Summoner name", Html(user.Summoner))}{facts}</tbody></table>
            <h2>Ribbons</h2><p>One click gives a ribbon, another takes it back. The client shows one, the first of Great Leader, Great Mentor and Great Teammate to their own team, otherwise Honorable Opponent to everyone.</p>
            {Ribbons(token, user, "account")}
            <h2>Names</h2><p>They keep their password, friends and games. They are logged out.</p>
            {names}
            <h2>{(rpOff ? "IP" : "IP and RP")}</h2>
            {currency}
            {level}
            {content}
            {suspension}
            <h2>Private note</h2>
            {Form("note", $"<label for=note>Only you see it <span class=req>(up to {HostUserRecords.MaxNote} characters)</span></label>{HostPages.FieldError("note", At("note"))}" +
                $"<textarea id=note name=note{HostPages.Described("note", false, At("note"))}>\n{Typed("note", records.Note(user.Id) ?? "")}</textarea>", Button("Save note"))}
            <h2>Last games</h2>
            {Games(user)}
            <h2>Other actions</h2>
            <div class=buttons>{Form("logout", "", "<button type=submit class=secondary>Log out</button>")}{(leaver.Leaves == 0 && dodges == 0 ? "" :
                Form("leaves", "", "<button type=submit class=secondary>Forgive leaves</button>"))}</div>
            """;
    }

    private string Games(PlatformAccount user)
    {
        var rows = accounts.ResultsFor(user.Id).Reverse().OrderByDescending(result => result.CompletedAt).Take(ShownGames).Select(result =>
        {
            var match = result.Result.Deserialize<MatchResult>(Amberline.Server.MatchRoster.JsonOptions);
            if (match?.Players.FirstOrDefault(player => !player.IsBot && player.PlayerId == (ulong)user.SummonerId) is not { } played) return "";
            var length = TimeSpan.FromSeconds(match.DurationSeconds);
            return $"<tr><td class=words>{Time(result.CompletedAt)}</td><td>{Html(MapName(match.MapId))}</td><td>{Html(played.Champion)}</td>" +
                $"<td>{(played.Team == match.Winner ? "Won" : "Lost")}{(PlatformAccounts.CountsAsLeave(played) ? " (left)" : "")}</td>" +
                $"<td>{played.Kills}/{played.Deaths}/{played.Assists}</td><td>{(int)length.TotalMinutes}:{length.Seconds:00}</td></tr>";
        }).Where(row => row.Length > 0).ToArray();
        return rows.Length == 0 ? "<p class=empty>No finished games yet.</p>"
            : "<div class=wide role=region tabindex=0 aria-label=\"Last games\"><table><thead><tr><th scope=col>When</th><th scope=col>Map</th><th scope=col>Champion</th>" +
              $"<th scope=col>Result</th><th scope=col>K/D/A</th><th scope=col>Length</th></tr></thead><tbody>{string.Concat(rows)}</tbody></table></div>";
    }

    /// <summary>This line's maps the shared names leave out (<see cref="HostActivity.MapName"/>).</summary>
    private static string MapName(int map) => map switch { 7 => "ARAM map", 10 => "3v3 map", _ => HostActivity.MapName(map) };
}

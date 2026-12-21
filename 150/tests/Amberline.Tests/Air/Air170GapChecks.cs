using System.Collections;
using Amberline.Data;
using Amberline.Host;
using Amberline.Platform;
using Amberline.Server;
using RtmpSharp.IO;

namespace Amberline.Tests.Air;

/// <summary>
/// 1.0.0.150 line: the places where what the platform sent differed from what AIR 1.70 reads, found by reading the 1.70 bundle
/// (19 December 2026). Each check names the client method that reads the value.
/// </summary>
public static class Air170GapChecks
{
    /// <summary>
    /// Champion selection. SpellSelectCommand.onResult stores the answer of selectSpells as the selection's game without a test, so the
    /// answer is the GameDTO. ChampionSelectionControllerNew.onGameUpdated reads the player's own PlayerChampionSelectionDTO on every
    /// GameDTO (UpdateSpellsFromDTOCommand reads its spell1Id), so each seat has a row in every state: here in the TEAM_SELECT game the
    /// others get when a player leaves champion selection, where every pick is cleared. The create box's four spectator choices are
    /// accepted and come back as sent.
    /// </summary>
    [Check("server.air170-selection-answers-and-rows")]
    public static void SelectionAnswersAndRows() => SelectionAsync().GetAwaiter().GetResult();

    private static async Task SelectionAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), "league-air170-gaps-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var accounts = new PlatformAccounts(Path.Combine(root, "accounts"));
            var sessions = new PlatformSessions(accounts);
            var players = new[] { "one", "two", "three" }.Select(name =>
            {
                var account = accounts.RegisterPublic("air170gap" + name, "testing-password", "Gap " + name);
                var session = sessions.Login(name, account.Username, sessions.IssueTicket(account), AirLine.ClientVersion);
                TestAssert.True(sessions.AuthenticateChannel(name, account.Username, session.Token));
                return account;
            }).ToArray();
            await using var manager = NonLaunching(root);
            var games = new PlatformGames(accounts, manager, "127.0.0.1");
            var rpc = new PlatformServices(accounts, sessions, games);
            var pushed = new List<(long Account, AsObject Body)>();
            games.Push = (account, body) => { if (body is AsObject dto) pushed.Add((account, dto)); };

            foreach (var mode in new[] { "NONE", "ALL", "LOBBYONLY", "DROPINONLY" })
            {
                var made = (AsObject)rpc.Route("one", "gameService", "createPracticeGame", [Air170WireChecks.PracticeConfig(
                    "Gap " + mode, "CLASSIC", AirDtos.Maps()[0], 10, AirGameDtos.BlindPickConfigId, "", mode)])!;
                // Without a spectator grid a room is player-only whatever the box said (batch 848).
                TestAssert.Equal("NONE", made["spectatorsAllowed"], "no spectator grid: " + mode);
                rpc.Route("one", "gameService", "quitGame", []);
            }

            var lobby = (AsObject)rpc.Route("one", "gameService", "createPracticeGame", [Air170WireChecks.PracticeConfig(
                "Gap rows", "CLASSIC", AirDtos.Maps()[0], 10, AirGameDtos.BlindPickConfigId, "", "NONE")])!;
            rpc.Route("two", "gameService", "joinGame", [lobby["id"], null]);
            rpc.Route("three", "gameService", "joinGame", [lobby["id"], null]);
            var latest = pushed.Last(p => p.Body.TypeName == AirProtocolNames.GameDTO).Body;
            TestAssert.Equal(3, Rows(latest).Length, "team selection lists every seat");
            rpc.Route("one", "gameService", "startChampionSelection", [lobby["id"], latest["optimisticLock"]]);

            var answer = rpc.Route("two", "gameService", "selectSpells", [4, 14]) as AsObject;
            TestAssert.True(answer is not null && answer.TypeName == AirProtocolNames.GameDTO, "selectSpells answers the GameDTO");
            Air170WireChecks.RequireClientShapes(answer, "selectSpells");
            var own = Rows(answer!).Single(row => (string)row["summonerInternalName"] == AirGameDtos.InternalName(accounts.Get(players[1].Id)));
            TestAssert.Equal(4d, Convert.ToDouble(own["spell1Id"]));
            TestAssert.Equal(14d, Convert.ToDouble(own["spell2Id"]));

            rpc.Route("two", "gameService", "selectChampion", [1]);
            pushed.Clear();
            rpc.Route("three", "gameService", "quitGame", []);
            var back = pushed.Last(p => p.Account == players[1].Id && p.Body.TypeName == AirProtocolNames.GameDTO).Body;
            TestAssert.Equal("TEAM_SELECT", back["gameState"]);
            var rows = Rows(back);
            TestAssert.Equal(2, rows.Length, "each remaining seat keeps its row when the game goes back to team selection");
            TestAssert.True(rows.All(row => Convert.ToInt32(row["championId"]) == 0), "the picks are cleared");
            TestAssert.True(rows.Any(row => (string)row["summonerInternalName"] == AirGameDtos.InternalName(accounts.Get(players[1].Id))),
                "the player's own row is there for onGameUpdated");
            Air170WireChecks.RequireClientShapes(back, "GameDTO back in team selection");
        }
        finally { try { Directory.Delete(root, recursive: true); } catch (IOException) { } }
    }

    private static AsObject[] Rows(AsObject game) => ((IList)game["playerChampionSelections"]).Cast<AsObject>().ToArray();

    /// <summary>
    /// The rune book. In 1.70 SpellBookDTO.defaultPage is computed (the page of bookPages whose current is true) and its setter moves
    /// current to the object it is given, so a defaultPage on the wire takes current off the book's own page: it is not sent, and one
    /// page of bookPages is current. The two rune stats whose category differs from 1.52's in RuneGeneratedData.fillRuneData.
    /// </summary>
    [Check("server.air170-rune-book-has-no-default-page")]
    public static void RuneBookHasNoDefaultPage()
    {
        var root = Path.Combine(Path.GetTempPath(), "league-air170-runes-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var accounts = new PlatformAccounts(Path.Combine(root, "accounts"));
            var account = accounts.RegisterPublic("air170runes", "testing-password", "Air Runes");
            var book = AirDtos.SpellBook(accounts.Get(account.Id));
            Air170WireChecks.RequireClientShapes(book, "SpellBookDTO");
            TestAssert.True(!book.ContainsKey("defaultPage"), "defaultPage is not sent to 1.70");
            var pages = ((IList)book["bookPages"]).Cast<AsObject>().ToArray();
            TestAssert.Equal(1, pages.Count(page => page["current"] is true), "one page of the book is current");
        }
        finally { try { Directory.Delete(root, recursive: true); } catch (IOException) { } }
    }

    /// <summary>The Ranked Teams player is registered by 1.70 as com.riotgames.team.dto.PlayerDTO (1.52: com.riotgames.team.Player).</summary>
    [Check("server.air170-team-player-alias")]
    public static void TeamPlayerAlias()
    {
        TestAssert.Equal("com.riotgames.team.dto.PlayerDTO", AirTeamDtos.PlayerAlias);
        TestAssert.True(Air170WireAuditChecks.Classes.Value.ContainsKey(AirTeamDtos.PlayerAlias), "1.70 registers the alias");
    }

    /// <summary>
    /// Chat. PrivacyListController.block sends &lt;add name='LOL'&gt; with the new item and unblock sends &lt;remove name='LOL'&gt;
    /// (addPrivacyItems, removePrivacyItems); the list read back follows. ChatServiceImpl.updateRosterNote sends a roster set whose item
    /// has a &lt;note&gt;, and RosterItem.note reads it back from the roster item; a later group change keeps it.
    /// </summary>
    [Check("server.air170-chat-block-add-remove-and-friend-note")]
    public static void ChatBlockAndNote() => ChatAsync().GetAwaiter().GetResult();

    private static async Task ChatAsync()
    {
        var directory = Path.Combine(Path.GetTempPath(), "league-air170-chat-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var accounts = new PlatformAccounts(Path.Combine(directory, "accounts"));
            var sessions = new PlatformSessions(accounts);
            var alice = accounts.RegisterPublic("gapalice", "testing-password", "Gap Alice");
            var bob = accounts.RegisterPublic("gapbob", "testing-password", "Gap Bob");
            AirSocialChecks.Authenticate(accounts, sessions, alice, "alice");
            AirSocialChecks.Authenticate(accounts, sessions, bob, "bob");
            var bobJid = AirSocialChecks.Jid(bob);
            await using (var host = new AirXmppHost(accounts, sessions, Path.Combine(directory, "social"), 0) { AutoFriends = false })
            {
                await host.StartAsync();
                await using var a = await AirSocialChecks.SocialClient.ConnectAsync(host.Port, alice, sessions, "alice");
                await using var b = await AirSocialChecks.SocialClient.ConnectAsync(host.Port, bob, sessions, "bob");
                await a.SendAsync($"<presence to='{bobJid}' type='subscribe'/>");
                await b.ReadUntilAsync("type='subscribe'");
                await b.SendAsync($"<presence to='{AirSocialChecks.Jid(alice)}' type='subscribed'/>");
                await a.ReadUntilAsync("subscription='both'");

                await a.SendAsync($"<iq type='set' id='note_1'><query xmlns='jabber:iq:roster'><item name='Gap Bob' jid='{bobJid}'><note>plays &amp; supports</note><group><![CDATA[General]]></group></item></query></iq>");
                await a.ReadUntilAsync("id='note_1'");
                TestAssert.True((await a.RosterAsync("r1")).Contains("<note>plays &amp; supports</note>", StringComparison.Ordinal), "the note comes back in the roster item");
                await a.SendAsync($"<iq type='set' id='group_1'><query xmlns='jabber:iq:roster'><item name='Gap Bob' jid='{bobJid}'><group>Duo</group></item></query></iq>");
                await a.ReadUntilAsync("id='group_1'");
                var moved = await a.RosterAsync("r2");
                TestAssert.True(moved.Contains("<group>Duo</group>", StringComparison.Ordinal) && moved.Contains("<note>plays &amp; supports</note>", StringComparison.Ordinal),
                    "a group change keeps the note");
                TestAssert.True(!(await b.RosterAsync("r3")).Contains("<note>", StringComparison.Ordinal), "the note is its writer's only");

                await a.SendAsync($"<iq type='set' id='privacy_1'><query xmlns='{AirXmppHost.PrivacyNamespace}'><add name='LOL'><item value='{bobJid}' type='jid' action='deny' order='1'/></add></query></iq>");
                await a.ReadUntilAsync("id='privacy_1'");
                await b.ReadUntilAsync("subscription='remove'");
                await a.SendAsync($"<iq type='get' id='privacy_2'><query xmlns='{AirXmppHost.PrivacyNamespace}'><list name='LOL'/></query></iq>");
                await a.ReadUntilAsync("id='privacy_2'");
                TestAssert.True((await a.ReadUntilAsync("</iq>")).Contains(bobJid, StringComparison.Ordinal), "the added item is in the list");
                await a.SendAsync($"<message to='{bobJid}' type='chat'><body>while blocked</body></message>");
                TestAssert.True(!await b.TryReadAsync("while blocked"), "a blocked player gets no chat");

                await a.SendAsync($"<iq type='set' id='privacy_3'><query xmlns='{AirXmppHost.PrivacyNamespace}'><remove name='LOL'><item value='{bobJid}' type='jid' action='deny' order='1'/></remove></query></iq>");
                await a.ReadUntilAsync("id='privacy_3'");
                await a.SendAsync($"<iq type='get' id='privacy_4'><query xmlns='{AirXmppHost.PrivacyNamespace}'><list name='LOL'/></query></iq>");
                await a.ReadUntilAsync("id='privacy_4'");
                TestAssert.True(!(await a.ReadUntilAsync("</iq>")).Contains(bobJid, StringComparison.Ordinal), "the removed item left the list");
            }
            using var persisted = new PlatformSocialStore(Path.Combine(directory, "social"));
            TestAssert.True(!persisted.IsBlocked(alice.Id, bob.Id), "the unblock is kept");
        }
        finally { try { Directory.Delete(directory, recursive: true); } catch (IOException) { } }
    }

    /// <summary>
    /// Owner report, 19 December 2026: Ahri showed no skin in champion selection. The 1.0.0.150 game lays Ahri, Elise, Khazix and Nidalee
    /// out one folder per skin (Skins/Base/Base.inibin, Skins/Skin{NN}/Skin{NN}.inibin, one MeshSkin section each; a texture-only skin
    /// takes its mesh from Skins/Base), where the others keep MeshSkin{n} sections in the character's inibin, and the platform lists only
    /// skins it finds installed. Every skin of AIR 1.70's own catalogue (AirGeneratedContent) is found and sent for every playable
    /// champion, and the four have a mesh to measure. Needs the game's meshes and textures in GAME_DATA_ROOT.
    /// </summary>
    [Check("server.air170-every-catalogue-skin-is-sent")]
    public static void EveryCatalogueSkinIsSent()
    {
        foreach (var (id, name) in AirGameDtos.ChampionNames.OrderBy(pair => pair.Value))
        {
            var expected = Enumerable.Range(1, ChampionCatalog.ById(id)!.SkinCount).Select(index => id * 1000 + index).ToArray();
            TestAssert.Equal(string.Join(",", expected), string.Join(",", AirGameDtos.SkinIds(id, skinsOff: false)), $"{name}: the skins sent to AIR");
        }
        foreach (var name in new[] { "Ahri", "Elise", "Khazix", "Nidalee" })
        {
            TestAssert.True(GameData.Default.Skins(name).Count > 1, $"{name} has skins in its Skins folders");
            TestAssert.True(GameData.Default.SkinHalfWidth(name) > 12.5, $"{name}'s base mesh is read from Skins/Base");
            TestAssert.True(GameData.Default.SkinHalfWidth(name, 1) > 12.5, $"{name}'s skin 1 has a mesh, its own or the base one");
        }
    }

    // An empty stand-in: the settings need an existing file, and these calls start no game server.
    private static GameManager NonLaunching(string root)
    {
        Directory.CreateDirectory(root);
        File.WriteAllBytes(Path.Combine(root, "none.exe"), []);
        return new GameManager(new HostSettings(GameData.Default.Paths.Root, Path.Combine(root, "none.exe"),
            FirstGamePort: PlatformLine.FirstGamePort, MaxGames: 1, BindAddress: "127.0.0.1"), Path.Combine(root, "games"));
    }
}

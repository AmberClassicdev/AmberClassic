using System.Text.Json;
using Amberline.Data;
using Amberline.Host;
using Amberline.Platform;
using Amberline.Server;
using RtmpSharp.IO;
using RtmpSharp.IO.AMF3;

namespace Amberline.Tests.Air;

/// <summary>
/// 1.0.0.150 line: the platform's wire shapes for AIR 1.70.12_10_25_23_35 (lol_air_client 0.0.0.220). The reference is
/// <c>150/tools/air/air170-classes.json</c>, read from the 1.70 bundle (lib/*.dat, mod/*/*.dat) by <c>150/tools/air/dto.py</c>: every class
/// alias the client registers (registerClassAlias), with the fields AMF can set on it (public vars and get/set pairs, the superclasses'
/// included) and the getter-only ones.
/// </summary>
public static class Air170WireChecks
{
    private sealed record ClientClass(string Class, bool Externalizable, Dictionary<string, string> Fields, string[] ReadOnly);

    private static readonly Lazy<Dictionary<string, ClientClass>> Classes = new(() =>
    {
        using var document = JsonDocument.Parse(File.ReadAllText(WorkspaceFiles.Find(Path.Combine("tools", "air", "air170-classes.json"))));
        return document.RootElement.EnumerateObject().ToDictionary(p => p.Name, p => new ClientClass(
            p.Value.GetProperty("class").GetString()!, p.Value.GetProperty("externalizable").GetBoolean(),
            p.Value.GetProperty("fields").EnumerateObject().ToDictionary(f => f.Name, f => f.Value.GetString()!),
            p.Value.GetProperty("readOnly").EnumerateArray().Select(x => x.GetString()!).ToArray()));
    });

    /// <summary>Every typed object under <paramref name="value"/> names a class 1.70 registers, and sets only fields that class can take.</summary>
    private static void RequireClientShapes(object? value, string path)
    {
        switch (value)
        {
            case AsObject typed when typed.IsTyped:
                TestAssert.True(Classes.Value.TryGetValue(typed.TypeName, out var known), $"{path}: AIR 1.70 registers no alias {typed.TypeName}");
                if (!known!.Externalizable)
                    foreach (var (name, field) in typed)
                    {
                        TestAssert.True(known.Fields.ContainsKey(name),
                            $"{path}.{name}: {typed.TypeName} has no settable field {name} in AIR 1.70" + (known.ReadOnly.Contains(name) ? " (getter only)" : ""));
                        RequireClientShapes(field, path + "." + name);
                    }
                break;
            case AsObject untyped:
                foreach (var (name, field) in untyped) RequireClientShapes(field, path + "." + name);
                break;
            case System.Collections.IEnumerable items and not string:
                var index = 0;
                foreach (var item in items) RequireClientShapes(item, $"{path}[{index++}]");
                break;
        }
    }

    private static PlatformAccount Account() => new(1, 1_000_001, "air170", "Air One", "", "",
        new MatchPlayer("Air One", "Annie", Amberline.Core.Team.Order));

    [Check("server.air170-login-shapes")]
    public static void LoginPacketMatches170()
    {
        var account = Account();
        TestAssert.Equal("1.70.12_10_25_23_35", AirLine.ClientVersion);
        var login = AirDtos.LoginData(account);
        RequireClientShapes(login, "LoginDataPacket");
        TestAssert.True(login.ContainsKey("languages") && !login.ContainsKey("langauges"), "1.70 fixed the typo");
        RequireClientShapes(AirDtos.AllSummonerData(account), "AllSummonerData");
        RequireClientShapes(AirDtos.PublicSummonerData(account), "AllPublicSummonerDataDTO");
        RequireClientShapes(AirDtos.SpellBook(account), "SpellBookDTO");
        RequireClientShapes(AirDtos.Talents(account), "SummonerTalentsAndPoints");
        RequireClientShapes(AirGameDtos.ObserverCredentials(7, "key"), "PlayerCredentialsDto");
        TestAssert.True(AirGameDtos.ObserverCredentials(7, "key")["serverIp"] is null,
            "1.70 starts a direct-connect spectator for any non-null serverIp (SpectatorController.startSpectating)");
        RequireClientShapes(PlatformMasteryBooks.Book(account.SummonerId,
            new PlatformMasteryBooks().For(account.SummonerId, new Dictionary<int, int> { [4111] = 1 })), "MasteryBookDTO");
    }

    /// <summary>
    /// 1.70's ClientSystemStatesNotification and BroadcastNotification read <c>readInt()</c> then <c>readUTFBytes(length)</c> (their
    /// readExternal, lib/ClientLibDomain), and assignProps reads these keys and no others.
    /// </summary>
    [Check("server.air170-system-states-int-length-json")]
    public static void SystemStatesAreIntLengthJson()
    {
        var login = Decode(AirDtos.LoginData(Account()));
        using var json = JsonDocument.Parse(((Body170)((AsObject)login)["clientSystemStates"]).Text);
        string[] declared = ["advancedTutorialEnabled", "archivedStatsEnabled", "buddyNotesEnabled", "championTradeThroughLCDS",
            "clientHeartBeatRateSeconds", "displayPromoGamesPlayedEnabled", "enabledQueueIdsList", "freeToPlayChampionIdList",
            "gameMapEnabledDTOList", "inactiveAramSpellIdList", "inactiveChampionIdList", "inactiveClassicSpellIdList", "inactiveOdinSpellIdList",
            "inactiveSpellIdList", "inactiveTutorialSpellIdList", "kudosEnabled", "localeSpecificChatRoomsEnabled", "masteryPageOnServer",
            "maxMasteryPagesOnServer", "minNumPlayersForPracticeGame", "modularGameModeEnabled", "observableCustomGameModes",
            "observableGameModes", "observerModeEnabled", "playerPreferencesSyncing", "practiceGameEnabled", "practiceGameTypeConfigIdList",
            "queueThrottleDTO", "replayServiceAddress", "riotDataServiceDataSendProbability", "runeUniquePerSpellBook", "socialIntegrationEnabled",
            "spectatorSlotLimit", "storeCustomerEnabled", "teamServiceEnabled", "tournamentSendStatsEnabled", "tribunalEnabled",
            "unobtainableChampionSkinIDList"];
        TestAssert.Equal(string.Join(",", declared.Order(StringComparer.Ordinal)),
            string.Join(",", json.RootElement.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal)), "the keys 1.70's assignProps reads");
        TestAssert.False(json.RootElement.GetProperty("playerPreferencesSyncing").GetBoolean());
        TestAssert.True(json.RootElement.GetProperty("masteryPageOnServer").GetBoolean());
        using var broadcast = JsonDocument.Parse(((Body170)Decode(AirDtos.BroadcastNotification("Hello"))).Text);
        TestAssert.Equal("Hello", broadcast.RootElement.GetProperty("broadcastMessages")[0].GetProperty("content").GetString());
    }

    [Check("server.air170-practice-config-mastery-book-rune-book")]
    public static void PracticeConfigMasteryBookAndRuneBook() => PracticeConfigAsync().GetAwaiter().GetResult();

    private static async Task PracticeConfigAsync()
    {
        var root = Path.Combine(Path.GetTempPath(), "league-air170-" + Guid.NewGuid().ToString("N"));
        try
        {
            using var accounts = new PlatformAccounts(Path.Combine(root, "accounts"));
            var account = accounts.RegisterPublic("air170", "testing-password", "Air Seventy");
            var sessions = new PlatformSessions(accounts);
            sessions.Login("c", account.Username, sessions.IssueTicket(account), AirLine.ClientVersion);
            await using var manager = new GameManager(new HostSettings(GameData.Default.Paths.Root, Path.Combine(root, "none.exe"),
                FirstGamePort: PlatformLine.FirstGamePort, MaxGames: 1, BindAddress: "127.0.0.1"), Path.Combine(root, "games"));
            var games = new PlatformGames(accounts, manager, "127.0.0.1");
            var books = new PlatformMasteryBooks(Path.Combine(root, "accounts"));
            var rpc = new PlatformServices(accounts, sessions, games, masteryBooks: books);

            // createPracticeGame takes one PracticeGameConfig in 1.70 (GameServiceImpl.createGame).
            var config = new AsObject(AirProtocolNames.PracticeGameConfig)
            {
                ["gameName"] = "Seventy", ["gamePassword"] = "", ["gameMap"] = AirDtos.Maps()[0], ["maxNumPlayers"] = 10,
                ["gameTypeConfig"] = AirGameDtos.BlindPickConfigId, ["gameMode"] = "CLASSIC", ["allowSpectators"] = "ALL",
            };
            var lobby = (AsObject)rpc.Route("c", "gameService", "createPracticeGame", [config])!;
            RequireClientShapes(lobby, "GameDTO");
            TestAssert.Equal("Seventy", lobby["name"]);
            TestAssert.True(lobby["spectatorsAllowed"] is "ALL" or "NONE", "1.70's GameDTO.spectatorsAllowed is a String");

            // The mastery book: a saved book comes back, its current page becomes the match masteries.
            var me = accounts.Get(account.Id);
            var page = PlatformMasteryBooks.PageDto(me.SummonerId, new PlatformMasteryBooks.Page(2, "Attack", true, new() { [4111] = 1 }, DateTime.UnixEpoch));
            var other = PlatformMasteryBooks.PageDto(me.SummonerId, new PlatformMasteryBooks.Page(1, "Defense", false, new(), DateTime.UnixEpoch));
            var book = PlatformMasteryBooks.Book(me.SummonerId, []);
            book["bookPages"] = AirWire.List([other, page]);
            rpc.Route("c", "masteryBookService", "saveMasteryBook", [Decode(book)]);
            var read = (AsObject)rpc.Route("c", "masteryBookService", "getMasteryBook", [(double)me.SummonerId])!;
            RequireClientShapes(read, "MasteryBookDTO");
            var pages = ((System.Collections.IList)read["bookPages"]).Cast<AsObject>().ToArray();
            TestAssert.Equal("Defense,Attack", string.Join(",", pages.Select(p => p["name"])));
            TestAssert.True(pages[1]["current"] is true);
            TestAssert.Equal(1, accounts.Get(account.Id).Loadout.Masteries![4111], "the current page is the match's masteries");
            TestAssert.Equal(2, new PlatformMasteryBooks(Path.Combine(root, "accounts")).For(me.SummonerId, null).Length, "kept on disk");

            // The rune book: bookPages and current (1.52: spellBookPages, isCurrent).
            var runes = AirDtos.SpellBook(accounts.Get(account.Id));
            var saved = (AsObject)rpc.Route("c", "spellBookService", "saveSpellBook", [Decode(runes)])!;
            RequireClientShapes(saved, "SpellBookDTO");
        }
        finally { try { Directory.Delete(root, recursive: true); } catch (IOException) { } }
    }

    /// <summary>
    /// Honor (PlatformKudos): the JSON commands of KudosServicePlatform and the shapes the client reads (totals and pending counts by kind,
    /// index 0 unused; LcdsResponseString.value), one honor per pair and game, the kinds each side offers, pending counts popped once.
    /// </summary>
    [Check("server.air170-honor-commands")]
    public static void HonorCommands()
    {
        var kudos = new PlatformKudos();
        var giver = Account();
        var roster = new Dictionary<long, string> { [giver.SummonerId] = "Order", [2_000_002] = "Order", [3_000_003] = "Chaos" };
        IReadOnlyDictionary<long, string>? Teams(long game) => game == 7 ? roster : null;
        string Call(string json) => (string)kudos.Call(giver, json, Teams)["value"]!;
        string Give(long receiver, int kind, long game = 7) => Call(
            $"{{\"giverId\":{giver.SummonerId},\"receiverId\":{receiver},\"gameId\":{game},\"kudosType\":{kind},\"commandName\":\"GIVE\"}}");
        var answer = kudos.Call(giver, "{\"commandName\":\"TOTALS\",\"summonerId\":2000002}", Teams);
        TestAssert.Equal(AirProtocolNames.LcdsResponseString, answer.TypeName);
        RequireClientShapes(answer, "LcdsResponseString");
        TestAssert.Equal("{\"totals\":[0,0,0,0,0]}", (string)answer["value"]!);
        TestAssert.Equal("{\"returnCode\":\"SUCCESS\"}", Give(2_000_002, PlatformKudos.Helpful));
        TestAssert.Throws<ArgumentException>(() => Give(2_000_002, PlatformKudos.Friendly), "one honor per player and game");
        TestAssert.Throws<ArgumentException>(() => Give(3_000_003, PlatformKudos.Teamwork), "an opponent gets Honorable Opponent only");
        TestAssert.Throws<ArgumentException>(() => Give(giver.SummonerId, PlatformKudos.Friendly), "not oneself");
        TestAssert.Throws<ArgumentException>(() => Give(3_000_003, PlatformKudos.Honorable, game: 8), "only a game both played");
        Give(3_000_003, PlatformKudos.Honorable);
        TestAssert.Equal("{\"totals\":[0,0,1,0,0]}", Call("{\"commandName\":\"TOTALS\",\"summonerId\":2000002}"));
        TestAssert.Equal("0,0,0,0,1", string.Join(",", kudos.Totals(3_000_003)));
        var pending = kudos.PendingForLogin(3_000_003)!;
        RequireClientShapes(pending, "PendingKudosDTO");
        TestAssert.Equal("0,0,0,0,1", string.Join(",", ((System.Collections.IEnumerable)pending["pendingCounts"]!).Cast<object>()));
        TestAssert.True(kudos.PendingForLogin(3_000_003) is null, "shown once");
        TestAssert.Equal("0,0,1,0,0", string.Join(",", kudos.PopPending(2_000_002)!));
        TestAssert.Equal("{\"pendingCounts\":[0,0,0,0,0]}", Call("{\"commandName\":\"POP_PENDING_KUDOS_COUNTS\"}"));
    }

    /// <summary>
    /// The one argument 1.70 sends to <c>gameService.createPracticeGame</c> (GameServiceImpl.createGame), built from the seven values 1.52
    /// sent as arguments: name, mode, map, players, game type config, password, spectators.
    /// </summary>
    internal static AsObject PracticeConfig(string name, string mode, object map, int players, int typeConfig, string? password, string spectators) =>
        new(AirProtocolNames.PracticeGameConfig)
        {
            ["gameName"] = name, ["gamePassword"] = password, ["gameMap"] = map, ["maxNumPlayers"] = players,
            ["gameTypeConfig"] = typeConfig, ["gameMode"] = mode, ["allowSpectators"] = spectators,
        };

    /// <summary>The client's side of a 1.70 externalizable JSON body: a 32-bit length, then that many UTF-8 bytes.</summary>
    internal sealed class Body170 : IExternalizable
    {
        public string Text { get; private set; } = "";
        public void ReadExternal(IDataInput input) => Text = input.ReadUtf(input.ReadInt32());
        public void WriteExternal(IDataOutput output) => throw new NotSupportedException();
    }

    internal static object Decode(object value)
    {
        var context = new SerializationContext();
        context.Register(typeof(Body170));
        context.RegisterAlias(typeof(Body170), AirProtocolNames.ClientSystemStatesNotification, false);
        context.RegisterAlias(typeof(Body170), AirProtocolNames.BroadcastNotification, false);
        using var buffer = new MemoryStream();
        using (var writer = new AmfWriter(buffer, new SerializationContext())) writer.WriteAmf3Item(value);
        using var reader = new AmfReader(new MemoryStream(buffer.ToArray()), context);
        return reader.ReadAmf3Item();
    }
}

using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Simulation.BehaviorTrees;
using Amberline.Simulation.Buffs;
using Amberline.Simulation.Bots;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Items;
using Amberline.Simulation.Neutral;
using Amberline.Simulation.Pets;
using Amberline.Simulation.Runtime;
using Amberline.Simulation.Spells;
using Amberline.Simulation.Stats;

namespace Amberline.Network.Sessions;

internal sealed class ProductionShopService : ISessionShopService
{
    private readonly ShopService _shop;
    public ProductionShopService(ShopService shop) => _shop = shop;
    public bool Dispatch(SessionParticipant participant, Entity hero, ReadOnlyMemory<byte> plaintext)
    {
        try
        {
            var payload = plaintext.Span;
            if (payload.Length == 0) return false;
            return payload[0] switch
            {
                0x61 => _shop.Open(hero, ItemsPackets.ParseShopOpen(payload)).Accepted,
                0x88 => _shop.Buy(hero, ItemsPackets.ParseBuyItem(payload)).Accepted,
                0x09 => _shop.Sell(hero, ItemsPackets.ParseRemoveItem(payload)).Accepted,
                0x23 => _shop.Swap(hero, ItemsPackets.ParseSwapItem(payload)).Accepted,
                _ => false,
            };
        }
        catch (Exception exception) when (exception is ArgumentException or
                                           InvalidOperationException or OverflowException)
        { return false; }
    }
}

/// <summary>
/// DIAGNOSTICS: the client's native cheat request (0xB6: experience or gold for the sender's own hero) is playtest tooling here.
/// The shipped GamePermanent.cfg [NetConfig] CheatsDisabled is 0 in the client's defaults, but a live retail server ran with
/// cheats off; this server leaves them on for every seat. The notes are in docs/network/duel-implementation.md.
/// </summary>
internal sealed class ProductionCheatService : ISessionCheatService
{
    private const byte AddExperience = 0;
    private const byte AddGold = 1;
    private readonly CombatService _combat;

    public ProductionCheatService(CombatService combat) =>
        _combat = combat ?? throw new ArgumentNullException(nameof(combat));

    public bool Dispatch(SessionParticipant participant, Entity hero,
        ReadOnlyMemory<byte> plaintext)
    {
        ArgumentNullException.ThrowIfNull(participant);
        ArgumentNullException.ThrowIfNull(hero);
        // DIAGNOSTICS: the playtest cheat packet. A seat without CanCheat is refused silently, like any rejected request.
        if (!participant.CanCheat) return false;
        var payload = plaintext.Span;
        if (payload.Length != 16 || payload[0] != 0xB7 || !hero.Alive)
            return false;

        var target = BinaryPrimitives.ReadUInt32LittleEndian(payload[8..12]);
        var amount = BitConverter.Int32BitsToSingle(
            BinaryPrimitives.ReadInt32LittleEndian(payload[12..16]));
        if (target != hero.NetId || payload[5] is not (AddExperience or AddGold) ||
            !float.IsFinite(amount) || amount <= 0.0f)
            return false;
        var current = payload[5] == AddGold ? hero.Gold : hero.Experience;
        if (!double.IsFinite(current) || current < 0.0 ||
            amount > float.MaxValue - current)
            return false;
        return _combat.AwardHeroProgress(hero,
            gold: payload[5] == AddGold ? amount : 0.0,
            experience: payload[5] == AddExperience ? amount : 0.0);
    }
}

/// <summary>
/// Relays chat on channel 5 (all and team). DIAGNOSTICS: the slash commands it answers privately (/cheats /gold /level /cooldowns
/// /god /mana /revive /win /speed /dummy /debug /fog /clientspeed /deterministic, and .mark) are this server's playtest tools; retail has none of them. The stock client's
/// own slash commands (/pause, /resume, /surrender, /ff, /nosurrender, /noff) are sent as packets and never reach chat.
/// </summary>
internal sealed class ProductionChatService : ISessionChatService
{
    private const int MaxTextBytes = ChatPackets.MaxTextBytes;
    private readonly CombatService _combat;
    private readonly ProtocolSpellEffectSink _effects;
    private readonly ProductionSimulationSpeed _speed;
    private readonly WorldState _world;
    private readonly HeroStatsService _stats;
    private readonly NavigationGrid _navigation;
    private readonly GameData _data;
    private readonly PlaytestDiagnostics _playtest;

    /// <summary>NOT RETAIL (Amber Classic): a person's relayed chat line (sender, team line, text), for the bot brains.</summary>
    public Action<SessionParticipant, bool, string>? Heard { get; set; }

    /// <summary>
    /// NOT RETAIL (Amber Classic): where a "!bug" line goes (<see cref="DuelSession.BugReported"/>), read when the line arrives; null, or a
    /// null result: this server collects no reports, and the player is told so.
    /// </summary>
    public Func<Action<BugReport>?>? BugReports { get; set; }

    /// <summary>NOT RETAIL: the map id and mode a bug report names.</summary>
    public int MapId { get; set; } = GameMaps.Normal;
    public string Mode { get; set; } = GameMaps.ClassicMode;

    /// <summary>NOT RETAIL: the in-game clock a bug report names, null before the match starts.</summary>
    public Func<double?>? HudSeconds { get; set; }

    /// <summary>The game clock packet at the current HUD time, null before the match starts (/clientspeed sets the client's clock again).</summary>
    public Func<PlaintextPacket?>? Clock { get; set; }

    public ProductionChatService(CombatService combat, ProtocolSpellEffectSink effects,
        ProductionSimulationSpeed speed, WorldState world, HeroStatsService stats,
        NavigationGrid navigation, GameData data, PlaytestDiagnostics playtest)
    {
        _combat = combat ?? throw new ArgumentNullException(nameof(combat));
        _effects = effects ?? throw new ArgumentNullException(nameof(effects));
        _speed = speed ?? throw new ArgumentNullException(nameof(speed));
        _world = world;
        _stats = stats;
        _navigation = navigation;
        _data = data;
        _playtest = playtest;
    }

    public IReadOnlyList<SessionOutboundPacket> Dispatch(SessionParticipant participant,
        ReadOnlyMemory<byte> plaintext, IReadOnlyList<SessionParticipant> participants,
        bool allowCommands = true)
    {
        ArgumentNullException.ThrowIfNull(participant);
        ArgumentNullException.ThrowIfNull(participants);
        if (!TryParse(plaintext.Span, out var teamChat, out var text))
            return Array.Empty<SessionOutboundPacket>();

        // NOT RETAIL (Amber Classic, the owner, 30 December 2026): "!bug <text>" goes to the bug-report forum, never to the other players.
        // Only the sender gets an answer. Any case of "!bug"; no wait between two reports; paused or not.
        if (!participant.IsBot && text.Length >= BugReport.Prefix.Length &&
            System.Text.Encoding.ASCII.GetString(text, 0, BugReport.Prefix.Length).Equals(BugReport.Prefix, StringComparison.OrdinalIgnoreCase))
        {
            var answer = ReportBug(participant, text);
            return participant.ConnectionId is long reporterConnection
                ? [new SessionOutboundPacket(reporterConnection,
                    ChatPackets.Envelope(participant.ClientId, teamChat, System.Text.Encoding.ASCII.GetBytes(answer)))]
                : Array.Empty<SessionOutboundPacket>();
        }

        // DIAGNOSTICS: Private owner diagnostics; retail has no .mark command.
        // This is independent of cheat permission and remains usable while paused.
        var message = text[0] == (byte)'.' ? System.Text.Encoding.UTF8.GetString(text) : string.Empty;
        if (message.StartsWith(".mark", StringComparison.OrdinalIgnoreCase))
        {
            var hud = participant.Hero is { } hero ? _playtest.Mark(hero, message[5..].TrimStart()) : null;
            var stamp = hud is double seconds ? $"{(int)seconds / 60}:{(int)seconds % 60:00}" : "--:--";
            var reply = System.Text.Encoding.ASCII.GetBytes(participant.Hero is null
                ? "[mark] champion not spawned" : $"[mark {stamp}] noted");
            return participant.ConnectionId is long markerConnection
                ? [new SessionOutboundPacket(markerConnection,
                    ChatPackets.Envelope(participant.ClientId, teamChat, reply))]
                : Array.Empty<SessionOutboundPacket>();
        }

        if (text.Length > 0 && text[0] == (byte)'/')
        {
            if (text.Any(value => value > 0x7F))
                return participant.ConnectionId is long invalidConnectionId
                    ? [new SessionOutboundPacket(invalidConnectionId,
                        ChatPackets.Envelope(participant.ClientId, teamChat,
                            "Invalid command."u8))]
                    : Array.Empty<SessionOutboundPacket>();
            // The packets of a debug command go to the author's own connection only, after the reply.
            var debug = new List<PlaintextPacket>();
            var reply = allowCommands ? HandleCommand(participant, text, debug) : "The match is paused."u8.ToArray();
            return participant.ConnectionId is long connectionId
                ? [new SessionOutboundPacket(connectionId,
                    ChatPackets.Envelope(participant.ClientId, teamChat, reply)),
                    .. debug.Select(packet => new SessionOutboundPacket(connectionId, packet))]
                : Array.Empty<SessionOutboundPacket>();
        }

        if (!participant.IsBot && Heard is { } heard)
        {
            try { heard(participant, teamChat, System.Text.Encoding.UTF8.GetString(text)); }
            catch (Exception ex) when (ex is not OutOfMemoryException) { }
        }
        var outputs = new List<SessionOutboundPacket>();
        foreach (var recipient in participants)
        {
            if (recipient.ConnectionId is not long connectionId ||
                (teamChat && recipient.Team != participant.Team))
                continue;
            outputs.Add(new SessionOutboundPacket(connectionId,
                ChatPackets.Envelope(participant.ClientId, teamChat, text)));
        }
        return outputs;
    }

    /// <summary>The answer to a "!bug" line, after the report (if any) is handed on.</summary>
    private string ReportBug(SessionParticipant participant, byte[] text)
    {
        var report = System.Text.Encoding.UTF8.GetString(text, BugReport.Prefix.Length, text.Length - BugReport.Prefix.Length).Trim();
        if (report.Length < BugReport.MinimumLength)
            return "Bug report not sent: write at least 3 characters after !bug.";
        if (report.Length > BugReport.MaximumLength) report = report[..BugReport.MaximumLength];
        if (BugReports?.Invoke() is not { } sink) return "Bug reports are not collected on this server.";
        int? seconds = HudSeconds?.Invoke() is double hud && double.IsFinite(hud) ? (int)Math.Max(0.0, hud) : null;
        try { sink(new BugReport(report, participant.Name, participant.ChampionName, BugReport.MapName(MapId, Mode), Mode, seconds)); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { return "Bug report not sent: the server could not record it."; }
        return "Bug report sent, thanks.";
    }

    private byte[] HandleCommand(SessionParticipant participant, byte[] text, List<PlaintextPacket> debug)
    {
        if (_combat.GameOver) return "The match has ended."u8.ToArray();
        var hero = participant.Hero;
        var commandText = System.Text.Encoding.ASCII.GetString(text);
        var parts = commandText.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length is < 1 or > 2)
            return "Invalid command."u8.ToArray();
        // DIAGNOSTICS: every slash command here is a playtest cheat. A seat without CanCheat gets the answer an unknown command gets.
        if (!participant.CanCheat) return "Unknown command."u8.ToArray();
        var command = parts[0].ToLowerInvariant();
        var argument = parts.Length == 2 ? parts[1] : null;
        return command switch
        {
            "/cheats" => argument is null
                ? "Cheats: /gold [n] /level [n] /cooldowns [on|off] /god [on|off] /mana [on|off] /revive /win /speed [n] /dummy /debug /help"u8.ToArray()
                : "Use /cheats without arguments."u8.ToArray(),
            "/gold" => Gold(hero, argument),
            "/level" => Level(hero, argument),
            "/cooldowns" => Cooldowns(hero, argument),
            "/god" => God(hero, argument),
            "/mana" => Mana(hero, argument),
            "/revive" => Revive(hero, argument),
            "/win" => Win(hero, argument),
            "/speed" => Speed(argument),
            "/dummy" => Dummy(hero, argument),
            "/debug" => argument is null
                ? "Debug, your client only: /fog [on|off] /clientspeed [0.1-10] /deterministic"u8.ToArray()
                : "Use /debug without arguments."u8.ToArray(),
            "/fog" => Fog(argument, debug),
            "/clientspeed" => ClientSpeed(argument, debug),
            "/deterministic" => Deterministic(argument, debug),
            _ => "Unknown command."u8.ToArray(),
        };
    }

    private byte[] Dummy(Entity? hero, string? argument)
    {
        if (hero is null || !hero.Alive) return "A living champion is required."u8.ToArray();
        var team = argument?.ToLowerInvariant() switch
        {
            null => hero.Team == Team.Order ? Team.Chaos : Team.Order,
            "chaos" => Team.Chaos,
            "order" => Team.Order,
            _ => Team.Neutral,
        };
        if (team == Team.Neutral) return "Usage: /dummy [chaos|order]"u8.ToArray();
        if (_world.Allocator.Next(UnitType.Hero) >= NetIdAllocator.RangeFor(UnitType.Hero).Ceiling)
            return "No champion IDs remain for another dummy in this match."u8.ToArray();
        var position = _navigation.ProjectToMovementFloor(hero.Position +
            new Position2(hero.Facing.X * 350, hero.Facing.Z * 350));
        var champion = _data.Champion("Ezreal");
        var dummy = new Entity(_world.Allocate(UnitType.Hero), EntityKind.Hero, UnitType.Hero, team, position)
        {
            Name = "Training Dummy", ChampionName = "Ezreal", Level = 18,
            IsTrainingDummy = true, HeroAutoAcquire = false,
            Radius = champion.PathfindingRadius, SelectionRadius = champion.SelectionRadius,
            CombatRadius = champion.CombatRadius,
            SkillPoints = 0,
        };
        _stats.Refresh(dummy, push: false);
        dummy.Health = dummy.MaxHealth;
        dummy.Mana = dummy.MaxMana;
        _world.Register(dummy);
        return System.Text.Encoding.ASCII.GetBytes($"Level 18 Ezreal dummy spawned for {team}.");
    }

    private byte[] Gold(Entity? hero, string? argument)
    {
        if (hero is null || !hero.Alive) return "Invalid gold amount."u8.ToArray();
        var amount = 10000.0;
        if (argument is not null &&
            (!double.TryParse(argument, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out amount) ||
             !double.IsFinite(amount)))
            return "Invalid gold amount."u8.ToArray();
        if (amount <= 0.0 || !double.IsFinite(hero.Gold) || hero.Gold < 0.0 ||
            amount > float.MaxValue - hero.Gold || !_combat.AwardHeroProgress(hero, gold: amount))
            return "Invalid gold amount."u8.ToArray();
        return "Gold granted."u8.ToArray();
    }

    private byte[] Level(Entity? hero, string? argument)
    {
        if (hero is null || !hero.Alive) return "Cannot level now."u8.ToArray();
        var target = hero.Level + 1;
        if (argument is not null && !int.TryParse(argument,
            System.Globalization.NumberStyles.Integer,
            System.Globalization.CultureInfo.InvariantCulture, out target))
            return "Invalid level."u8.ToArray();
        target = Math.Min(18, target);
        if (target < 1 || target <= hero.Level || !double.IsFinite(hero.Experience) ||
            hero.Experience < 0.0)
            return "Invalid level."u8.ToArray();
        var required = ProgressionRules.ExperienceThreshold(target) - hero.Experience;
        if (required <= 0.0 || required > float.MaxValue - hero.Experience ||
            !_combat.AwardHeroProgress(hero, experience: required))
            return "Invalid level."u8.ToArray();
        return "Level granted."u8.ToArray();
    }

    private byte[] Cooldowns(Entity? hero, string? argument)
    {
        if (hero is null) return "Cannot change cooldowns now."u8.ToArray();
        bool enabled;
        if (argument is null) enabled = !hero.CooldownsDisabled;
        else if (argument.Equals("on", StringComparison.OrdinalIgnoreCase)) enabled = true;
        else if (argument.Equals("off", StringComparison.OrdinalIgnoreCase)) enabled = false;
        else return "Use /cooldowns on or off."u8.ToArray();

        hero.CooldownsDisabled = enabled;
        if (enabled)
        {
            for (var index = 0; index < hero.SpellCooldowns.Count; index++)
            {
                hero.SpellCooldowns[index] = 0.0;
                _effects.SendCooldown(hero, index, 0.0);
            }
            for (var index = 0; index < hero.SummonerCooldowns.Count; index++)
            {
                hero.SummonerCooldowns[index] = 0.0;
                _effects.SendCooldown(hero, index, 0.0, summoner: true);
            }
            for (var index = 0; index < hero.ItemCooldowns.Count; index++)
            {
                hero.ItemCooldowns[index] = 0.0;
                _effects.SendCooldown(hero, index + 4, 0.0);
            }
        }
        return enabled ? "Cooldowns disabled."u8.ToArray() : "Cooldowns enabled."u8.ToArray();
    }

    private byte[] Mana(Entity? hero, string? argument)
    {
        if (hero is null) return "Cannot change resources now."u8.ToArray();
        bool enabled;
        if (argument is null) enabled = !hero.UnlimitedResource;
        else if (argument.Equals("on", StringComparison.OrdinalIgnoreCase)) enabled = true;
        else if (argument.Equals("off", StringComparison.OrdinalIgnoreCase)) enabled = false;
        else return "Use /mana on or off."u8.ToArray();
        hero.UnlimitedResource = enabled;
        if (enabled) hero.Mana = hero.MaxMana;
        _effects.SendStats(hero);
        return enabled ? "Unlimited mana/energy enabled."u8.ToArray() : "Unlimited mana/energy disabled."u8.ToArray();
    }

    private byte[] Win(Entity? hero, string? argument)
    {
        if (argument is not null) return "Use /win without arguments."u8.ToArray();
        if (hero is null || hero.Team is not (Team.Order or Team.Chaos) || _world is null)
            return "Cannot finish this match."u8.ToArray();
        var enemyTeam = hero.Team == Team.Order ? Team.Chaos : Team.Order;
        var nexus = _world.Entities.Values.FirstOrDefault(unit =>
            unit.Kind == EntityKind.Nexus && unit.Team == enemyTeam && unit.Alive);
        return nexus is not null && _combat.Kill(nexus, hero.NetId)
            ? "Victory triggered."u8.ToArray() : "Cannot finish this match."u8.ToArray();
    }

    private byte[] Revive(Entity? hero, string? argument)
    {
        if (argument is not null) return "Use /revive without arguments."u8.ToArray();
        if (hero is null) return "Cannot revive now."u8.ToArray();
        if (hero.Alive) return "Already alive."u8.ToArray();
        return _combat.RespawnImmediately(hero)
            ? "Revived."u8.ToArray()
            : "Cannot revive now."u8.ToArray();
    }

    private static byte[] God(Entity? hero, string? argument)
    {
        if (hero is null) return "Cannot change god mode now."u8.ToArray();
        if (argument is null) hero.GodMode = !hero.GodMode;
        else if (argument.Equals("on", StringComparison.OrdinalIgnoreCase)) hero.GodMode = true;
        else if (argument.Equals("off", StringComparison.OrdinalIgnoreCase)) hero.GodMode = false;
        else return "Use /god on or off."u8.ToArray();
        return System.Text.Encoding.ASCII.GetBytes(hero.GodMode ?
            "God mode enabled." : "God mode disabled.");
    }

    private byte[] Speed(string? argument)
    {
        if (argument is null)
            return System.Text.Encoding.ASCII.GetBytes($"Speed is {_speed.Multiplier:g}x.");
        if (!double.TryParse(argument, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out var value) ||
            !_speed.TrySet(value))
            return "Speed must be a number from 0.1 to 10."u8.ToArray();
        _speed.ClockResyncPending = true;
        return System.Text.Encoding.ASCII.GetBytes($"Speed set to {value:g}x.");
    }

    // The three debug commands drive functions the 1.0.0.150 client already has. The server keeps no state for them: a client that is
    // started again has all three off.
    private static byte[] Fog(string? argument, List<PlaintextPacket> debug)
    {
        switch (argument?.ToLowerInvariant())
        {
            case null:
                debug.Add(SpawnPackets.ToggleFow());
                return "Fog of war display switched."u8.ToArray();
            case "on":
                debug.Add(SpawnPackets.SetFowStatus(true));
                return "Fog of war shown."u8.ToArray();
            case "off":
                debug.Add(SpawnPackets.SetFowStatus(false));
                return "Fog of war hidden. /fog on brings it back."u8.ToArray();
            default:
                return "Use /fog on or off."u8.ToArray();
        }
    }

    private byte[] ClientSpeed(string? argument, List<PlaintextPacket> debug)
    {
        var value = 1.0;
        if (argument is not null &&
            (!double.TryParse(argument, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out value) || value is not (>= 0.1 and <= 10.0)))
            return "Client speed must be a number from 0.1 to 10."u8.ToArray();
        debug.Add(SpawnPackets.SetFrequency((float)value));
        // Another speed has moved the client's clock away from the server's: the clock is set again with every change.
        if (Clock?.Invoke() is { } clock) debug.Add(clock);
        return System.Text.Encoding.ASCII.GetBytes(value == 1.0
            ? "Client speed is normal (1x)."
            : FormattableString.Invariant($"Client speed set to {value:g}x. /clientspeed brings 1x back."));
    }

    private static byte[] Deterministic(string? argument, List<PlaintextPacket> debug)
    {
        if (argument is null)
            return "Cannot be undone: only closing the game ends it. A 25 or 30 FPS cap may freeze it. /deterministic confirm"u8.ToArray();
        if (!argument.Equals("confirm", StringComparison.OrdinalIgnoreCase)) return "Use /deterministic confirm."u8.ToArray();
        debug.Add(SpawnPackets.StartGameDeterministic());
        return "Deterministic mode sent. Close the game and reconnect to end it."u8.ToArray();
    }

    private static bool TryParse(ReadOnlySpan<byte> payload, out bool teamChat,
        out byte[] text)
    {
        teamChat = false;
        text = Array.Empty<byte>();
        if (payload.Length < 13) return false;
        var team = BinaryPrimitives.ReadUInt32LittleEndian(payload[4..8]);
        var length = BinaryPrimitives.ReadInt32LittleEndian(payload[8..12]);
        var messageBytes = 13 + length;
        if (team is not (0u or 1u) || length is < 1 or > MaxTextBytes ||
            payload.Length < messageBytes ||
            payload[12 + length] != 0 ||
            payload[messageBytes..].IndexOfAnyExcept((byte)0) >= 0)
            return false;
        var value = payload.Slice(12, length);
        if (value.IndexOf((byte)0) >= 0) return false;
        teamChat = team != 0;
        text = value.ToArray();
        return true;
    }

}

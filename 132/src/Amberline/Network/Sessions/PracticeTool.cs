using System.Globalization;
using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Data;
using Amberline.Simulation.Buffs;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Items;
using Amberline.Simulation.Minions;
using Amberline.Simulation.Movement;
using Amberline.Simulation.Neutral;
using Amberline.Simulation.Spells;
using Amberline.Simulation.Spells.Bb;
using Amberline.Simulation.Stats;

namespace Amberline.Network.Sessions;

/// <summary>
/// NOT RETAIL (Amber Classic practice tool, owner's request of 18 December 2026): the chat commands of a practice game, for the seats that may
/// cheat (every human seat of a custom game named with "[practice]", PlatformGames). Each command answers privately with one or more chat
/// lines of at most 128 bytes. The 2012 client has no practice panel, so the chat is the whole interface.
/// <para>
/// What the commands cannot know: the server never sees the cursor, so <c>/tp</c> goes to the seat's last map ping. A dummy or a champion that
/// was not in the game at the loading screen is drawn only if the client loads its files on the fly; this is not verified.
/// </para>
/// </summary>
internal sealed class PracticeTool
{
    private const string DummyStatsBuff = "PracticeDummyStats";
    private const double DummyReviveSeconds = 2.0;
    private const double DummyWalk = 350.0;
    private const double DamageWindow = 60.0;
    internal const int MaxDummiesPerTeam = 6;

    private readonly WorldState _world;
    private readonly GameData _data;
    private readonly CombatService _combat;
    private readonly HeroStatsService _stats;
    private readonly ProtocolSpellEffectSink _effects;
    private readonly NavigationGrid _navigation;
    private readonly BuffLifecycle _buffs;
    private readonly ShopService _shop;
    private readonly WaveScheduler? _waves;
    private readonly JungleScheduler? _jungle;
    private readonly HeroAttackOrderSystem _orders;
    private readonly SpellSystem _spells;
    private readonly Func<Entity, string, string?> _swapChampion;
    private readonly Func<Entity, string?> _resetForm;

    private readonly Dictionary<uint, DummyState> _dummies = new();
    private readonly List<DamageRecord> _damage = new();
    private bool _dummyAttack;
    private bool _dummyMove;
    private bool _dummyRevive = true;
    private int _dummyLevel = 18;
    private double? _dummyHealth;
    private double? _dummyArmor;
    private double? _dummyResist;

    public PracticeTool(WorldState world, GameData data, CombatService combat, HeroStatsService stats, ProtocolSpellEffectSink effects,
        NavigationGrid navigation, BuffLifecycle buffs, ShopService shop, WaveScheduler? waves, JungleScheduler? jungle,
        HeroAttackOrderSystem orders, SpellSystem spells, Func<Entity, string, string?> swapChampion, Func<Entity, string?> resetForm)
    {
        _world = world;
        _data = data;
        _combat = combat;
        _stats = stats;
        _effects = effects;
        _navigation = navigation;
        _buffs = buffs;
        _shop = shop;
        _waves = waves;
        _jungle = jungle;
        _orders = orders;
        _spells = spells;
        _swapChampion = swapChampion;
        _resetForm = resetForm;
        combat.DamageDealt += (source, target, amount, kind, time) =>
        {
            _damage.Add(new DamageRecord(OwnerOf(source), target.NetId, target.IsTrainingDummy, amount, kind, time));
            if (_damage.Count > 4096 || _damage[0].Time < time - DamageWindow) _damage.RemoveAll(record => record.Time < time - DamageWindow);
        };
    }

    public static readonly string[] Help =
    [
        "[Practice] /waves on|off  /wave  /clear [minions|monsters|dummies|all]  /camps  /turrets on|off  /vision on|off",
        "/dummy [enemy|ally] [champion]  /dummy attack|move|revive on|off  /dummy level|hp|armor|mr <n>  /dummy clear",
        "/item <id>  /heal  /hp <percent>  /skills reset  /champ <name>  /form reset  /tp (last ping)  /tp base  /damage [seconds|reset]",
        "/summoner 1|2 <spell>: flash ignite heal ghost exhaust smite cleanse clairvoyance clarity teleport revive surge promote",
        "Also: /gold [n]  /level [n]  /cooldowns on|off  /mana on|off  /god on|off  /revive  /speed [n]  /win",
    ];

    private static readonly HashSet<string> Commands = new(StringComparer.OrdinalIgnoreCase)
    {
        "/help", "/practice", "/waves", "/wave", "/clear", "/camps", "/turrets", "/vision", "/dummy", "/item", "/heal", "/hp", "/skills",
        "/champ", "/form", "/tp", "/damage", "/summoner",
    };

    public static bool Handles(string command) => Commands.Contains(command);

    /// <summary>The answer lines of one command (its words after the slash command itself in <paramref name="args"/>).</summary>
    public IReadOnlyList<string> Run(SessionParticipant participant, string command, string[] args)
    {
        var hero = participant.Hero;
        var now = _combat.CurrentTime;
        try
        {
            return command.ToLowerInvariant() switch
            {
                "/help" or "/practice" => Help,
                "/waves" => [Waves(args)],
                "/wave" => [_waves?.SpawnWaveNow(now) == true ? "A wave is on its way." : "No lane waves on this map."],
                "/clear" => [Clear(args)],
                "/camps" => [Camps(now)],
                "/turrets" => [Turrets(args)],
                "/vision" => [Vision(hero, args)],
                "/dummy" => [Dummy(hero, args)],
                "/item" => [Item(hero, args)],
                "/heal" => [Heal(hero)],
                "/hp" => [Health(hero, args)],
                "/skills" => [Skills(hero, args)],
                "/champ" => [Champion(hero, args)],
                "/form" => [Form(hero, args)],
                "/summoner" => [Summoner(hero, args)],
                "/tp" => [Teleport(participant, hero, args)],
                "/damage" => Damage(hero, args, now),
                _ => ["Unknown command."],
            };
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return [Fit($"{command} failed: {ex.GetType().Name}: {ex.Message}")];
        }
    }

    // ------------------------------------------------------------------------------------------------------------
    // Map
    // ------------------------------------------------------------------------------------------------------------

    private string Waves(string[] args)
    {
        if (_waves is null) return "No lane waves on this map.";
        if (Switch(args, !_waves.WavesHeld) is not { } on) return "Use /waves on or off.";
        if (on) _waves.ReleaseWaves(_combat.CurrentTime);
        else _waves.WavesHeld = true;
        return on ? "Minion waves on." : "Minion waves off (the minions on the map stay; /clear minions removes them).";
    }

    private string Clear(string[] args)
    {
        var what = args.Length == 0 ? "minions" : args[0].ToLowerInvariant();
        if (what is not ("minions" or "monsters" or "dummies" or "all")) return "Use /clear minions, monsters, dummies or all.";
        var units = _world.Entities.Values.Where(unit => unit.Alive && (
            (what is "minions" or "all") && unit.Kind == EntityKind.Minion && unit.UnitType == UnitType.Minion ||
            (what is "monsters" or "all") && unit.Kind == EntityKind.Neutral ||
            (what is "dummies" or "all") && unit.IsTrainingDummy)).ToArray();
        if (what is "dummies" or "all") _dummies.Clear();
        var count = units.Count(unit => _combat.Kill(unit));
        return $"{count} unit(s) removed.";
    }

    private string Camps(double now)
    {
        if (_jungle is null) return "No camps on this map.";
        var count = _jungle.RespawnAllNow(now);
        return count == 0 ? "No camp is waiting to respawn." : $"{count} camp(s) respawn now.";
    }

    private string Turrets(string[] args)
    {
        if (Switch(args, _combat.TurretsDisabled) is not { } on) return "Use /turrets on or off.";
        _combat.TurretsDisabled = !on;
        return on ? "Turrets attack again." : "Turrets attack nothing (the fountain still does).";
    }

    private string Vision(Entity? hero, string[] args)
    {
        if (hero is null) return "No champion.";
        if (Switch(args, !_world.PracticeRevealAll.Contains(hero.Team)) is not { } on) return "Use /vision on or off.";
        if (on) _world.PracticeRevealAll.Add(hero.Team);
        else _world.PracticeRevealAll.Remove(hero.Team);
        return on ? "Your team sees the whole map." : "Normal vision.";
    }

    // ------------------------------------------------------------------------------------------------------------
    // Dummies
    // ------------------------------------------------------------------------------------------------------------

    private string Dummy(Entity? hero, string[] args)
    {
        var first = args.Length == 0 ? null : args[0].ToLowerInvariant();
        switch (first)
        {
            case "clear":
                return Clear(["dummies"]);
            case "attack" or "move" or "revive":
            {
                var current = first == "attack" ? _dummyAttack : first == "move" ? _dummyMove : _dummyRevive;
                if (Switch(args[1..], !current) is not { } on) return $"Use /dummy {first} on or off.";
                if (first == "attack") _dummyAttack = on;
                else if (first == "move") _dummyMove = on;
                else _dummyRevive = on;
                foreach (var dummy in LiveDummies()) Configure(dummy);
                return $"Dummy {first}: {(on ? "on" : "off")}.";
            }
            case "level" or "hp" or "armor" or "mr":
            {
                if (args.Length != 2 || !double.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ||
                    !double.IsFinite(value)) return $"Use /dummy {first} <number>.";
                switch (first)
                {
                    case "level" when value is >= 1 and <= 18: _dummyLevel = (int)value; break;
                    case "hp" when value is >= 1 and <= 100000: _dummyHealth = value; break;
                    case "armor" when value is >= 0 and <= 10000: _dummyArmor = value; break;
                    case "mr" when value is >= 0 and <= 10000: _dummyResist = value; break;
                    default: return "Value out of range.";
                }
                foreach (var dummy in LiveDummies()) Configure(dummy);
                return $"Dummy {first} set to {value.ToString(CultureInfo.InvariantCulture)}.";
            }
        }
        if (hero is null || !hero.Alive) return "A living champion is required.";
        var team = hero.Team == Team.Order ? Team.Chaos : Team.Order;
        var rest = args;
        if (first is "order" or "chaos" or "enemy" or "ally")
        {
            team = first switch
            {
                "order" => Team.Order,
                "chaos" => Team.Chaos,
                "ally" => hero.Team,
                _ => team,
            };
            rest = args[1..];
        }
        var champion = rest.Length == 0 ? "Ezreal" : rest[0];
        if (rest.Length > 1) return "Usage: /dummy [enemy|ally|order|chaos] [champion]";
        // Owner's decision of 19 December 2026 (game dcd6bd3c stopped at 4:19): every dummy that hit a dying champion counted as an assist, and
        // the death packet takes at most 11 (CombatPackets.ChampionDie, the client asserts below 12), so the throw ended the game. Five real
        // champions and six dummies of one team stay within it. A dead dummy still counts (it revives); /dummy clear removes them.
        if (_dummies.Keys.Select(_world.Get).Count(unit => unit is not null && unit.Team == team) >= MaxDummiesPerTeam)
            return $"At most {MaxDummiesPerTeam} dummies per team. /dummy clear removes them.";
        if (ChampionName(champion) is not { } name) return Fit($"Unknown champion: {champion}");
        if (_world.Allocator.Next(UnitType.Hero) >= NetIdAllocator.RangeFor(UnitType.Hero).Ceiling)
            return "No champion IDs remain for another dummy in this match.";
        var position = _navigation.ProjectToMovementFloor(hero.Position + new Position2(hero.Facing.X * 350, hero.Facing.Z * 350));
        var data = _data.Champion(name);
        var created = new Entity(_world.Allocate(UnitType.Hero), EntityKind.Hero, UnitType.Hero, team, position)
        {
            Name = "Training Dummy", ChampionName = name, Level = _dummyLevel,
            IsTrainingDummy = true, HeroAutoAcquire = false,
            Radius = data.PathfindingRadius, SelectionRadius = data.SelectionRadius, CombatRadius = data.CombatRadius,
            SkillPoints = 0, RespawnPoint = position,
        };
        _stats.Refresh(created, push: false);
        created.Health = created.MaxHealth;
        created.Mana = created.MaxMana;
        _world.Register(created);
        _dummies[created.NetId] = new DummyState(position, hero.Facing);
        Configure(created);
        return Fit($"{name} dummy (level {_dummyLevel}) spawned for {team}.");
    }

    private IEnumerable<Entity> LiveDummies() =>
        _dummies.Keys.Select(_world.Get).Where(unit => unit is { Alive: true }).Cast<Entity>().ToArray();

    /// <summary>The dummy settings on one dummy: its level, the attack switch and the stats buff (hp, armor, mr as totals).</summary>
    private void Configure(Entity dummy)
    {
        dummy.HeroAutoAcquire = _dummyAttack;
        if (!_dummyAttack) { dummy.Target = null; dummy.AttackTarget = null; }
        dummy.Level = _dummyLevel;
        foreach (var held in dummy.Buffs.Where(buff => buff.Name == DummyStatsBuff).ToArray()) _buffs.RemoveBuff(dummy, held.Slot);
        _stats.Refresh(dummy, push: false);
        var payload = new BuffPayload();
        if (_dummyHealth is { } health) payload.MaxHp = health - dummy.MaxHealth;
        if (_dummyArmor is { } armor) payload.Armor = armor - dummy.Armor;
        if (_dummyResist is { } resist) payload.SpellBlock = resist - dummy.SpellBlock;
        if (_dummyHealth is not null || _dummyArmor is not null || _dummyResist is not null)
            _buffs.AddBuff(dummy, DummyStatsBuff, BuffType.Internal, 1e9, dummy.NetId, payload, canMitigateDuration: false);
        _stats.Refresh(dummy, push: false);
        dummy.Health = dummy.MaxHealth;
        if (_effects.IsReferenceReady(dummy)) _effects.SendStats(dummy);
    }

    /// <summary>
    /// The line every seat that may cheat gets once its champion is in the game (the first line of /help holds the same mark, so typing /help
    /// also shows the panel's button). The chat panel the player tool adds to the client's HudChat.gfx
    /// (HudPracticePanel) shows its Practice button when a line holds "[Practice]".
    /// </summary>
    /// <summary>
    /// A player's relayed chat line with every "[practice]" (any case) turned into "(practice)": the client's practice panel shows its
    /// button when a chat line holds "[Practice]" (<c>HudPracticePanel</c>), so only the server's own lines may carry it. Without this, a
    /// player typing it would show the button to everyone in the game (the commands behind it stay refused for a seat that may not cheat).
    /// </summary>
    public static byte[] Defuse(byte[] text)
    {
        var marker = "[practice]"u8;
        byte[]? copy = null;
        for (var at = 0; at + marker.Length <= text.Length; at++)
        {
            var match = true;
            for (var k = 0; k < marker.Length && match; k++)
                match = (text[at + k] | (k is > 0 and < 9 ? 0x20 : 0)) == marker[k];
            if (!match) continue;
            copy ??= (byte[])text.Clone();
            copy[at] = (byte)'(';
            copy[at + marker.Length - 1] = (byte)')';
        }
        return copy ?? text;
    }

    public const string Greeting = "[Practice] Practice tool ready: the Practice button above the chat, or /help.";

    /// <summary>NOT RETAIL: sends a private chat line to one seat (set by the match composition).</summary>
    public Action<SessionParticipant, string>? Whisper { get; set; }

    /// <summary>The seats of the game (set by the match composition), for the greeting.</summary>
    public IReadOnlyList<SessionParticipant>? Participants { get; set; }

    private readonly HashSet<ulong> _greeted = new();

    /// <summary>Once per bot tick: the greeting, dead dummies come back after two seconds (when revive is on), walking dummies turn at each end.</summary>
    public void Tick()
    {
        if (Participants is { } seats && Whisper is { } whisper)
            foreach (var seat in seats)
                if (seat.CanCheat && !seat.IsBot && seat.Ready && seat.Hero is not null && _greeted.Add(seat.PlayerId))
                    whisper(seat, Greeting);
        if (_dummies.Count == 0 || _combat.GameOver) return;
        var now = _combat.CurrentTime;
        foreach (var (netId, state) in _dummies.ToArray())
        {
            if (_world.Get(netId) is not { } dummy) { _dummies.Remove(netId); continue; }
            if (!dummy.Alive)
            {
                if (!_dummyRevive) continue;
                state.DiedAt ??= now;
                if (now - state.DiedAt.Value < DummyReviveSeconds) continue;
                state.DiedAt = null;
                dummy.RespawnPoint = state.Home;
                dummy.RespawnAt = Math.Max(1.0, now);
                if (_combat.RespawnImmediately(dummy)) Configure(dummy);
                continue;
            }
            if (!_dummyMove || dummy.Target is not null || dummy.AttackTarget is not null || dummy.Waypoints.Count > 0) continue;
            // Back and forth across the facing of the champion that spawned it, DummyWalk each side of its home.
            state.Out = !state.Out;
            var side = new Position2(-state.Facing.Z, state.Facing.X);
            var goal = state.Home + new Position2(side.X * DummyWalk * (state.Out ? 1 : -1), side.Z * DummyWalk * (state.Out ? 1 : -1));
            _orders.StartMove(dummy, _navigation.ProjectToMovementFloor(goal));
        }
    }

    // ------------------------------------------------------------------------------------------------------------
    // Own champion
    // ------------------------------------------------------------------------------------------------------------

    private string Item(Entity? hero, string[] args)
    {
        if (hero is null) return "No champion.";
        if (args.Length != 1 || !int.TryParse(args[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var id)) return "Use /item <id>.";
        var result = _shop.Grant(hero, id);
        return result.Accepted ? Fit($"Item {id} given.") : Fit($"Item {id} refused: {result.Reason}.");
    }

    private string Heal(Entity? hero)
    {
        if (hero is null || !hero.Alive) return "A living champion is required.";
        hero.Health = hero.MaxHealth;
        hero.Mana = hero.MaxMana;
        _effects.SendStats(hero);
        return "Health and mana full.";
    }

    private string Health(Entity? hero, string[] args)
    {
        if (hero is null || !hero.Alive) return "A living champion is required.";
        if (args.Length != 1 || !double.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out var percent) ||
            percent is <= 0 or > 100) return "Use /hp <percent from 1 to 100>.";
        hero.Health = Math.Max(1.0, hero.MaxHealth * percent / 100.0);
        _effects.SendStats(hero);
        return Fit($"Health set to {percent.ToString(CultureInfo.InvariantCulture)}%.");
    }

    private string Skills(Entity? hero, string[] args)
    {
        if (hero is null) return "No champion.";
        if (args.Length != 1 || !args[0].Equals("reset", StringComparison.OrdinalIgnoreCase)) return "Use /skills reset.";
        ResetSkills(hero);
        return $"Skills reset: {hero.SkillPoints} point(s) to spend.";
    }

    /// <summary>Every champion spell back to rank 0, one skill point per level, the ranks sent to the client.</summary>
    internal void ResetSkills(Entity hero)
    {
        ClearSkills(hero);
        SendSkills(hero);
    }

    /// <summary>Every champion spell back to rank 0 and one skill point per level, nothing sent (/champ resets before the new champion's script runs).</summary>
    internal static void ClearSkills(Entity hero)
    {
        hero.SkillPoints = hero.Level;
        for (var slot = 0; slot < SpellSystem.ChampionSlotCount && slot < hero.SpellRanks.Count; slot++)
        {
            hero.SpellRanks[slot] = 0;
            if (slot < hero.SpellCooldowns.Count) hero.SpellCooldowns[slot] = 0.0;
        }
    }

    /// <summary>The ranks the hero holds now and its skill points, to the client, and the stat block.</summary>
    internal void SendSkills(Entity hero)
    {
        if (!_effects.IsReferenceReady(hero)) return;
        for (var slot = 0; slot < SpellSystem.ChampionSlotCount && slot < hero.SpellRanks.Count; slot++)
            _effects.SendUpgrade(hero, slot, hero.SpellRanks[slot], hero.SkillPoints);
        _stats.Refresh(hero, push: true);
    }

    private string Champion(Entity? hero, string[] args)
    {
        if (hero is null || !hero.Alive) return "A living champion is required.";
        if (args.Length != 1) return "Use /champ <name>.";
        if (ChampionName(args[0]) is not { } name) return Fit($"Unknown champion: {args[0]}");
        if (string.Equals(name, hero.ChampionName, StringComparison.OrdinalIgnoreCase)) return Fit($"You already play {name}.");
        return _swapChampion(hero, name) is { } refusal ? Fit(refusal) : Fit($"You now play {name}. Skills reset.");
    }

    /// <summary>
    /// <c>/form reset</c> (owner's request of 19 December 2026): the champion's own model again, after a stance that pushed another one and never
    /// takes it off (Udyr). The stance itself (its buff) stays until another stance is cast. A transformation that carries its spells is refused.
    /// </summary>
    private string Form(Entity? hero, string[] args)
    {
        if (hero is null) return "No champion.";
        if (args.Length > 1 || args.Length == 1 && !args[0].Equals("reset", StringComparison.OrdinalIgnoreCase)) return "Use /form reset.";
        return _resetForm(hero) is { } refusal ? Fit(refusal) : Fit($"{hero.ChampionName} is back to the base form.");
    }

    /// <summary>
    /// <c>/summoner 1|2 &lt;spell&gt;</c>: puts a summoner spell in the seat's own slot (D is 1, F is 2), ready at once. The same change as
    /// <c>BBSetSpell</c> on the summoner book (<c>BbNativeHandlers.SetSummonerSpell</c>, Teleport's swap): the slot's name, a zero cooldown, and
    /// 0x35 with the summoner bit; the next cast binds the new script (<c>BbSummonerModule.Binding</c> follows the slot's name).
    /// Fortify and Rally (retired in 1.0.0.132, their cast is refused) and Garrison (Crystal Scar only) are not offered. Not verified in the
    /// client: that it draws the icon and casts a spell that was not in its loadout at the loading screen.
    /// </summary>
    private string Summoner(Entity? hero, string[] args)
    {
        if (hero is null) return "A champion is required.";
        if (args.Length != 2 || !int.TryParse(args[0], NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number is < 1 or > 2)
            return "Use /summoner 1|2 <spell> (1 is D, 2 is F).";
        var slot = number - 1;
        var name = SummonerLoadout.TryCanonicalFromDisplay(args[1]);
        if (name is null || SummonerLoadout.RetiredNames.Contains(name, StringComparer.OrdinalIgnoreCase) || name == SummonerLoadout.DominionNames[0])
            return Fit($"Unknown summoner spell: {args[1]}");
        while (hero.SummonerSpells.Count < 2) hero.SummonerSpells.Add(string.Empty);
        while (hero.SummonerCooldowns.Count < 2) hero.SummonerCooldowns.Add(0.0);
        if (hero.SummonerSpells.Any(spell => spell == "TeleportCancel")) return "Wait for Teleport to end.";
        var other = hero.SummonerSpells[1 - slot];
        if (other.Length > 0 && string.Equals(SummonerLoadout.TryCanonicalFromDisplay(other) ?? other, name, StringComparison.OrdinalIgnoreCase))
            return Fit($"{SummonerLoadout.DisplayName(name)} is already in slot {2 - slot}.");
        hero.SummonerSpells[slot] = name;
        hero.SummonerCooldowns[slot] = 0.0;
        if (_effects.IsReferenceReady(hero))
        {
            _effects.SendSpellName(hero, name, slot, summoner: true);
            _effects.SendCooldown(hero, slot, 0.0, summoner: true);
        }
        _spells.SummonerScripts?.UpdateTooltips(hero);
        return Fit($"Slot {number} is now {SummonerLoadout.DisplayName(name)}.");
    }

    private string Teleport(SessionParticipant participant, Entity? hero, string[] args)
    {
        if (hero is null || !hero.Alive) return "A living champion is required.";
        Position2 point;
        if (args.Length == 1 && args[0].Equals("base", StringComparison.OrdinalIgnoreCase))
            point = MapDefinitions.TeamSpawn(hero.Team == Team.Chaos ? Team.Chaos : Team.Order);
        else if (args.Length == 0 && participant.LastPing is { } ping) point = ping;
        else if (args.Length == 0) return "Ping the map first (alt + click), then type /tp.";
        else return "Use /tp (to your last ping) or /tp base.";
        if (_navigation.NearestMovementFloor(point, maxCells: 30) is not { } floor) return "No ground near that point.";
        // The same teleport as BBTeleportToPosition (BbScriptMoves.Teleport): the unit is set down at once and the client gets the teleport packet.
        var launch = hero.Position;
        var landing = _spells.Movement.ClientAnchor(floor);
        hero.ForcedMove = null;
        hero.Position = landing;
        hero.ForcedMoveGrace = 0.5;
        hero.Waypoints.Clear();
        hero.Target = null;
        hero.AttackTarget = null;
        hero.AnchorPath = [landing];
        hero.LastAnchorTime = _spells.CurrentTime;
        _spells.Movement.Teleported(hero);
        var staging = _spells.ShortTeleportStaging(hero, launch, landing);
        hero.TeleportId = unchecked((byte)(hero.TeleportId + (staging is null ? 1 : 2)));
        if (_effects.IsReferenceReady(hero)) _effects.SendTeleport(hero, landing, hero.TeleportId, _world.Clock.SyncId(), staging);
        return "Teleported.";
    }

    // ------------------------------------------------------------------------------------------------------------
    // Damage meter
    // ------------------------------------------------------------------------------------------------------------

    private IReadOnlyList<string> Damage(Entity? hero, string[] args, double now)
    {
        if (hero is null) return ["No champion."];
        if (args.Length == 1 && args[0].Equals("reset", StringComparison.OrdinalIgnoreCase))
        {
            _damage.RemoveAll(record => record.Source == hero.NetId || record.Target == hero.NetId);
            return ["Damage meter reset."];
        }
        var seconds = 10.0;
        if (args.Length == 1 && (!double.TryParse(args[0], NumberStyles.Float, CultureInfo.InvariantCulture, out seconds) ||
                                 seconds is < 1 or > DamageWindow))
            return [$"Use /damage [1-{DamageWindow:0}] or /damage reset."];
        var since = now - seconds;
        var dealt = _damage.Where(record => record.Source == hero.NetId && record.Time >= since).ToArray();
        var taken = _damage.Where(record => record.Target == hero.NetId && record.Time >= since).ToArray();
        double Sum(IEnumerable<DamageRecord> records) => records.Sum(record => record.Amount);
        var attacks = Sum(dealt.Where(record => record.Kind == DamageSourceKind.Basic));
        var spells = Sum(dealt.Where(record => record.Kind is DamageSourceKind.Spell or DamageSourceKind.SpellAoe or DamageSourceKind.SpellPersist));
        var total = Sum(dealt);
        var first = dealt.Length == 0 ? now : dealt.Min(record => record.Time);
        var span = Math.Max(1.0, now - first);
        return
        [
            Fit($"Last {seconds:0}s dealt {total:0} ({total / span:0.#}/s over {span:0.#}s): attacks {attacks:0}, spells {spells:0}, other {total - attacks - spells:0}"),
            Fit($"To champions {Sum(dealt.Where(record => !record.ToDummy && IsHero(record.Target))):0}, to dummies {Sum(dealt.Where(record => record.ToDummy)):0}; taken {Sum(taken):0}"),
        ];
    }

    private bool IsHero(uint netId) => _world.Get(netId) is { UnitType: UnitType.Hero };

    /// <summary>A pet's damage is its owner's (Tibbers, Shaco's clone, Heimerdinger's turrets).</summary>
    private uint OwnerOf(Entity source) => source.OwnerNetId != 0 ? source.OwnerNetId : source.NetId;

    // ------------------------------------------------------------------------------------------------------------
    // Helpers
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>The shipped champion a typed name means (case and spaces ignored: "lee sin", "LeeSin"), or null.</summary>
    private string? ChampionName(string typed)
    {
        var wanted = new string(typed.Where(char.IsLetter).ToArray());
        if (wanted.Length == 0) return null;
        if (Aliases.TryGetValue(wanted, out var alias)) wanted = alias;
        var known = ChampionCatalog.PlayableNames.FirstOrDefault(name => string.Equals(name, wanted, StringComparison.OrdinalIgnoreCase));
        return known is not null && _data.OptionalChampion(known) is not null ? known : null;
    }

    /// <summary>The display names whose character name differs (the client's files name Wukong MonkeyKing, Nunu and Willump Nunu, Cho'Gath Chogath).</summary>
    private static readonly Dictionary<string, string> Aliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Wukong"] = "MonkeyKing", ["DrMundo"] = "DrMundo", ["Mundo"] = "DrMundo", ["Jarvan"] = "JarvanIV", ["JarvanIV"] = "JarvanIV",
        ["Yi"] = "MasterYi", ["TF"] = "TwistedFate", ["MF"] = "MissFortune", ["Fiddle"] = "FiddleSticks", ["Fiddlesticks"] = "FiddleSticks",
    };

    private static bool? Switch(string[] args, bool toggled)
    {
        if (args.Length == 0) return toggled;
        if (args.Length != 1) return null;
        if (args[0].Equals("on", StringComparison.OrdinalIgnoreCase)) return true;
        if (args[0].Equals("off", StringComparison.OrdinalIgnoreCase)) return false;
        return null;
    }

    /// <summary>The line cut to the chat's 128 bytes of ASCII.</summary>
    internal static string Fit(string line)
    {
        var ascii = new string(line.Select(c => c is >= ' ' and <= '~' ? c : '?').ToArray());
        return ascii.Length <= 128 ? ascii : ascii[..128];
    }

    private sealed class DummyState(Position2 home, Position2 facing)
    {
        public Position2 Home { get; } = home;
        public Position2 Facing { get; } = facing;
        public double? DiedAt { get; set; }
        public bool Out { get; set; }
    }

    private readonly record struct DamageRecord(uint Source, uint Target, bool ToDummy, double Amount, DamageSourceKind Kind, double Time);
}

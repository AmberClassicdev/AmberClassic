using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;

namespace Amberline.Simulation.Combat;

/// <summary>Event-source values used by the patch-126 ParamsDamage record.</summary>
public enum DeathRecapEventSource : byte
{
    Spell = 0,
    Item = 1,
    Buff = 2,
    Character = 3,
    BasicAttack = 4,
    Cheat = 5,
}

/// <summary>Compact source-type values used by the patch-126 death recap.</summary>
public enum DeathRecapSourceType : byte
{
    Hero = 0,
    Minion = 1,
    Tower = 2,
    Pet = 3,
    Clone = 4,
    Unknown = 5,
}

/// <summary>
/// Typed origin metadata supplied by a damage producer. A named spell, item,
/// or buff must provide its own hash at the hit boundary; this type deliberately
/// has no last-cast lookup or other asynchronous inference.
/// Learned ranks are captured at the damage boundary and written unchanged to
/// the compact native field. The HUD uses that field for event prose, where
/// the matched consumer sign-extends its three bits; that display quirk does
/// not gate the underlying recap row.
/// </summary>
public readonly record struct DeathRecapOrigin(
    DeathRecapEventSource EventSource,
    DeathRecapEventSource ParentEventSource,
    uint SourceScriptNameHash,
    uint ParentScriptNameHash,
    uint ParentCasterNetId,
    byte ParentTeam,
    DeathRecapSourceType ParentSourceType,
    byte SourceSpellLevel = 0,
    // Patch 150: read off the running scripts by RecapContext, with Riot's own naming of the row and its root.
    bool Resolved = false)
{
    // A champion's row is named by what the scripts' damage carries (BbHookFrame.SpellSlot/SpellRank and
    // BbSpellHost.RecapOrigin, batches 148/149/154): ChampionSpell hashes the shipped spell name of the slot the
    // cast ran from. The hand-written per-champion rows that named the same spells by hand (Annie's and Blitzcrank's
    // direct R aliases and the fixed Ezreal/Orianna/Annie/Blitzcrank hashes) are gone with them, as Lee Sin's was in
    // batch 105: ChampionSpell(lee, 3, rank) already produced the identical hash.
    public static readonly uint SummonerDotHash =
        ProtocolEncoding.HashString("SummonerDot");
    public static readonly uint SummonerSmiteHash =
        ProtocolEncoding.HashString("SummonerSmite");
    public static readonly uint OriannaSpellSwordHash =
        ProtocolEncoding.HashString("OrianaSpellSword");

    private static readonly IReadOnlyDictionary<uint, string> SummonerSpellOwners =
        new Dictionary<uint, string>
        {
            [SummonerDotHash] = "SummonerDot",
            [SummonerSmiteHash] = "SummonerSmite",
        };

    // The client's item name map hashes the decimal item number.
    // These are the shipped items whose damage producers supply this origin.
    private static readonly HashSet<uint> ItemHashes = new[]
        { 3077, 3091, 3114, 3126, 3131, 3106, 3128, 3144, 3146, 3123,
          3068, 3075, 3154, 3087, 3178, 3180, 3184, 3186 }
        .Select(id => ProtocolEncoding.HashString(id.ToString(System.Globalization.CultureInfo.InvariantCulture)))
        .ToHashSet();

    internal static readonly IReadOnlyList<string> ChampionNames =
        ChampionCatalog.PlayableNames.Order(StringComparer.Ordinal).ToArray();

    /// <summary>Reads the tables below now (every champion's record), not inside the step of the match's first champion spell.</summary>
    internal static void Prepare()
    {
        _ = SpellOwners.Value;
        _ = SpellMaxRanks.Value;
        _ = FormSpellOwners.Value;
        _ = BuffOwners.Value;
        _ = WorldScripts.Value;
    }

    private static readonly Lazy<Dictionary<uint, string>> SpellOwners = new(() =>
        ChampionNames
            .SelectMany(champion => GameData.Default.Champion(champion).SpellNames
                .Where(name => !string.IsNullOrWhiteSpace(name))
                .Select(name => (Hash: ProtocolEncoding.HashString(name), Champion: champion)))
            .ToDictionary(pair => pair.Hash, pair => pair.Champion));

    // The champion spell catalogs use the retail spellbook limits (GameData.SpellMaxLevel: rank-five Q/W/E, rank-three R, or the
    // character's Data*MaxLevels). The transformed Cougar entries are all rank-three. Keep these limits beside the shipped names rather
    // than inferring them from mana-array lengths.
    private static readonly Lazy<Dictionary<uint, int>> SpellMaxRanks = new(() =>
        ChampionNames
            .SelectMany(champion => GameData.Default.Champion(champion).SpellNames
                .Select((name, slot) => (Name: name, Slot: slot))
                .Where(pair => !string.IsNullOrWhiteSpace(pair.Name))
                .Select(pair => (Hash: ProtocolEncoding.HashString(pair.Name),
                    MaxRank: GameData.Default.SpellMaxLevel(champion, pair.Slot))))
            .Concat(GameData.Default.Champion("Nidalee_Cougar").SpellNames
                .Where(name => name is "Takedown" or "Pounce" or "Swipe")
                .Select(name => (Hash: ProtocolEncoding.HashString(name), MaxRank: 3)))
            .ToDictionary(pair => pair.Hash, pair => pair.MaxRank));

    // Cougar Q/W/E are separate shipped spell records. Keep them out of the
    // human ChampionSpell lookup so a transformed cast cannot be mislabeled
    // with JavelinToss, Bushwhack, or PrimalSurge.
    private static readonly Lazy<Dictionary<uint, string>> FormSpellOwners = new(() =>
        GameData.Default.Champion("Nidalee_Cougar").SpellNames
            .Where(name => name is "Takedown" or "Pounce" or "Swipe")
            .Select(name => (Hash: ProtocolEncoding.HashString(name), Champion: "Nidalee"))
            .ToDictionary(pair => pair.Hash, pair => pair.Champion));

    // These scripts are shipped buff producers rather than castable entries.
    // Keep this catalog explicit so a proc cannot smuggle an arbitrary hash
    // into the Buff event-source branch.
    private static readonly Lazy<Dictionary<uint, string>> BuffOwners = new(() =>
        new[] { (Hash: OriannaSpellSwordHash, Champion: "Orianna") }
            .ToDictionary(pair => pair.Hash, pair => pair.Champion));

    // Shipped TargetExecute scripts versus buff-deactivation/periodic damage.
    // Use the character root, as for the existing named producers; do not
    // invent an upstream cast parent for a buff callback.
    private static readonly Lazy<Dictionary<uint, (string Name, DeathRecapEventSource Event)>> WorldScripts = new(() =>
        // Batch 781: the 1.0.0.132 Dragon burns with DragonBurning (CharScriptDragon's CharOnHitUnit; Spells/DragonBurning.luaobj is Burning
        // plus IsDeathRecapSource); Burning stays the red buff's (BlessingoftheLizardElder).
        new[] { "WormAttack", "SweepingBlow", "WrathDamage", "Propel", "Burning", "DragonBurning", "SummonerFortify" }
            // Batch 192: a shipped spell with no client buff (SweepingBlow) is a known origin too. The client-buff gate alone left its
            // damage Unclassified, so the Sweep dropped out of the death recap; its name is the script's own, as for WormAttack.
            .Where(name => GameData.Default.ClientKnowsBuff(name) || GameData.Default.HasSpell(name))
            .ToDictionary(ProtocolEncoding.HashString, name => (name,
                name is "WormAttack" or "SweepingBlow"
                    ? DeathRecapEventSource.Spell : DeathRecapEventSource.Buff)));

    public static DeathRecapOrigin WorldScript(Entity caster, string scriptName)
    {
        var hash = ProtocolEncoding.HashString(scriptName);
        if (!WorldScripts.Value.TryGetValue(hash, out var script)) return Unclassified;
        var type = WorldScriptSourceType(caster, script.Name);
        var origin = new DeathRecapOrigin(script.Event, DeathRecapEventSource.Character,
            hash, 0, caster.NetId, (byte)caster.Team, type);
        return origin.IsSafeForSource(caster, type) ? origin : Unclassified;
    }

    private static DeathRecapSourceType WorldScriptSourceType(Entity source, string scriptName) =>
        scriptName switch
        {
            "WormAttack" or "SweepingBlow" or "WrathDamage" or "Propel"
                when source.Kind == EntityKind.Neutral && source.UnitType == UnitType.Monster &&
                     source.Team == Team.Neutral && source.Name == "Worm" => DeathRecapSourceType.Minion,
            "DragonBurning" when source.Kind == EntityKind.Neutral && source.UnitType == UnitType.Monster &&
                                 source.Team == Team.Neutral && source.Name == "Dragon" => DeathRecapSourceType.Minion,
            "Burning" when source.Kind == EntityKind.Hero && source.UnitType == UnitType.Hero &&
                           source.Team is Team.Order or Team.Chaos => DeathRecapSourceType.Hero,
            "SummonerFortify" when source.UnitType == UnitType.Turret &&
                                  source.Team is Team.Order or Team.Chaos => DeathRecapSourceType.Tower,
            _ => DeathRecapSourceType.Unknown,
        };

    private static readonly HashSet<string> PetGuides = new(StringComparer.OrdinalIgnoreCase)
        { "MordekaiserCotGGuide", "HallucinateGuide", "YorickReviveAllyGuide", "InfernalGuardianGuide" };

    public static DeathRecapOrigin ChampionSpell(Entity caster, int slot, int rank)
    {
        if (slot is < 0 or > 3 || caster.Team is not (Team.Order or Team.Chaos))
            return Unclassified;
        var names = GameData.Default.Champion(caster.ChampionName).SpellNames;
        if (slot >= names.Count || string.IsNullOrEmpty(names[slot])) return Unclassified;
        // The name the slot holds now: a character layer a script pushed with its spells (Nidalee's cougar) replaces the champion's own, and
        // the spell is then one of the form's (Takedown, Pounce, Swipe) with the level the slot's rank gives it.
        // NOT RETAIL (1.0.0.150): while a pet lives, the 1.0.0.141 guides (MordekaiserCotGGuide, HallucinateGuide, YorickReviveAllyGuide, InfernalGuardianGuide) hold
        // the R slot (150/scripts/Patches); the pet's hits stay the ultimate's that summoned it, not the guide's.
        if (slot < caster.ActiveSpellNames.Count && !string.IsNullOrEmpty(caster.ActiveSpellNames[slot]) &&
            !string.Equals(caster.ActiveSpellNames[slot], names[slot], StringComparison.Ordinal) &&
            !PetGuides.Contains(caster.ActiveSpellNames[slot]))
            return ChampionFormSpell(caster, caster.ActiveSpellNames[slot], rank);
        var hash = ProtocolEncoding.HashString(names[slot]);
        if (!SpellOwners.Value.TryGetValue(hash, out var champion) || champion != caster.ChampionName ||
            !SpellMaxRanks.Value.TryGetValue(hash, out var maxRank) || rank is < 1 || rank > maxRank)
            return Unclassified;
        return new(DeathRecapEventSource.Spell, DeathRecapEventSource.Character,
            hash, 0, caster.NetId, (byte)caster.Team, DeathRecapSourceType.Hero, (byte)rank);
    }

    /// <summary>
    /// Creates a catalog-backed origin for a transformed champion spell whose
    /// active name is not in the human champion spellbook.
    /// </summary>
    public static DeathRecapOrigin ChampionFormSpell(Entity caster, string spellName, int rank)
    {
        ArgumentNullException.ThrowIfNull(caster);
        if (rank is < 1 or > 5 || caster.Team is not (Team.Order or Team.Chaos) ||
            !string.Equals(caster.ChampionName, "Nidalee", StringComparison.OrdinalIgnoreCase))
            return Unclassified;
        var names = GameData.Default.Champion("Nidalee_Cougar").SpellNames;
        if (!names.Contains(spellName, StringComparer.Ordinal) ||
            !FormSpellOwners.Value.TryGetValue(ProtocolEncoding.HashString(spellName), out var champion) ||
            !string.Equals(champion, caster.ChampionName, StringComparison.OrdinalIgnoreCase) ||
            !SpellMaxRanks.Value.TryGetValue(ProtocolEncoding.HashString(spellName), out var maxRank))
            return Unclassified;
        // Reconstruction: the form's spells have three ranks while their slots keep the human spell's rank (up to five): the level of the
        // recap row is the slot's rank, capped at the form spell's last.
        rank = Math.Min(rank, maxRank);
        return new(DeathRecapEventSource.Spell, DeathRecapEventSource.Character,
            ProtocolEncoding.HashString(spellName), 0, caster.NetId, (byte)caster.Team,
            DeathRecapSourceType.Hero, (byte)rank);
    }

    public static DeathRecapOrigin Item(Entity caster, int itemId)
    {
        var hash = ProtocolEncoding.HashString(itemId.ToString(System.Globalization.CultureInfo.InvariantCulture));
        var type = caster.Kind == EntityKind.ShacoClone ? DeathRecapSourceType.Clone : DeathRecapSourceType.Hero;
        if (!ItemHashes.Contains(hash) || (caster.UnitType != UnitType.Hero && caster.Kind != EntityKind.ShacoClone) ||
            caster.Team is not (Team.Order or Team.Chaos)) return Unclassified;
        return new(DeathRecapEventSource.Item, DeathRecapEventSource.Character,
            hash, 0, caster.NetId, (byte)caster.Team, type);
    }

    public static DeathRecapOrigin BasicAttack(byte parentTeam, DeathRecapSourceType sourceType) =>
        new(DeathRecapEventSource.BasicAttack, DeathRecapEventSource.BasicAttack,
            0, 0, 0, parentTeam, sourceType);

    /// <summary>
    /// The origin of the damage a hero's own buff script deals when that script is a catalog-backed buff producer (Orianna's Clockwork
    /// Windup proc: OrianaSpellSword), else null (the recap then names nothing). The catalog is explicit on purpose, see <c>BuffOwners</c>.
    /// </summary>
    public static DeathRecapOrigin? BuffProducer(Entity caster, string scriptName)
    {
        ArgumentNullException.ThrowIfNull(caster);
        var hash = ProtocolEncoding.HashString(scriptName);
        if (caster.UnitType != UnitType.Hero || caster.NetId == 0 || !BuffOwners.Value.TryGetValue(hash, out var champion) ||
            !string.Equals(caster.ChampionName, champion, StringComparison.OrdinalIgnoreCase)) return null;
        byte team;
        switch (caster.Team)
        {
            case Team.Order: team = 0; break;
            case Team.Chaos: team = 1; break;
            default: return null;
        }
        return new(DeathRecapEventSource.Buff, DeathRecapEventSource.Character,
            hash, 0, caster.NetId, team, DeathRecapSourceType.Hero);
    }

    // Reconstruction: the spell a pet casts from its own slot is named in the recap after the owner's spell that made the pet, at the owner's
    // rank when the damage lands (the hand-written Jack in the Box did the same: JackInTheBox, W). The catalog is explicit on purpose.
    private static readonly IReadOnlyDictionary<string, (string Champion, int Slot)> PetSpellParents =
        new Dictionary<string, (string, int)>(StringComparer.Ordinal) { ["ShacoBoxSpell"] = ("Shaco", 1) };

    /// <summary>The origin of the damage a hero's pet deals with a spell of its own (ShacoBoxSpell), else null: the owner's spell that made the pet.</summary>
    public static DeathRecapOrigin? PetSpell(Entity owner, string scriptName)
    {
        ArgumentNullException.ThrowIfNull(owner);
        if (owner.UnitType != UnitType.Hero || !PetSpellParents.TryGetValue(scriptName, out var parent) ||
            !string.Equals(owner.ChampionName, parent.Champion, StringComparison.OrdinalIgnoreCase) ||
            parent.Slot >= owner.SpellRanks.Count) return null;
        return ChampionSpell(owner, parent.Slot, owner.SpellRanks[parent.Slot]);
    }

    public static DeathRecapOrigin SummonerSpell(Entity caster, string spellName)
    {
        ArgumentNullException.ThrowIfNull(caster);
        ArgumentNullException.ThrowIfNull(spellName);
        if (caster.NetId == 0 || caster.Team is not (Team.Order or Team.Chaos))
            return Unclassified;
        var hash = ProtocolEncoding.HashString(spellName);
        return SummonerSpellOwners.ContainsKey(hash)
            ? new(DeathRecapEventSource.Spell, DeathRecapEventSource.Character,
                hash, 0, caster.NetId, (byte)caster.Team, DeathRecapSourceType.Hero)
            : Unclassified;
    }

    public static DeathRecapOrigin SummonerDot(Entity caster) =>
        SummonerSpell(caster, "SummonerDot");

    public static DeathRecapOrigin SummonerSmite(Entity caster) =>
        SummonerSpell(caster, "SummonerSmite");

    /// <summary>
    /// Explicitly suppresses recap classification for a damage boundary that
    /// has no proven native origin. This is distinct from a null origin:
    /// CombatService may infer BasicAttack only for its actual auto-attack
    /// producer when the origin is null.
    /// </summary>
    public static DeathRecapOrigin Unclassified => default;

    public bool IsSafe
    {
        get
        {
            if (ParentTeam > 2 || ParentSourceType > DeathRecapSourceType.Clone ||
                SourceSpellLevel > 7)
                return Resolved && ParentTeam <= 2 && ParentSourceType == DeathRecapSourceType.Unknown && SourceSpellLevel <= 7;
            if (Resolved) return true;
            if (EventSource == DeathRecapEventSource.BasicAttack)
                return ParentEventSource == DeathRecapEventSource.BasicAttack &&
                    SourceScriptNameHash == 0 && ParentScriptNameHash == 0 &&
                    ParentCasterNetId == 0 && SourceSpellLevel == 0;

            if (WorldScripts.Value.TryGetValue(SourceScriptNameHash, out var script))
                return EventSource == script.Event && ParentEventSource == DeathRecapEventSource.Character &&
                    ParentScriptNameHash == 0 && ParentCasterNetId != 0 && SourceSpellLevel == 0 &&
                    (script.Name == "SummonerFortify"
                        ? ParentSourceType == DeathRecapSourceType.Tower && ParentTeam <= 1
                        : ParentSourceType == DeathRecapSourceType.Minion && ParentTeam == 2 ||
                          script.Name == "Burning" && ParentSourceType == DeathRecapSourceType.Hero && ParentTeam <= 1);

            if (EventSource == DeathRecapEventSource.Item)
                return ParentEventSource == DeathRecapEventSource.Character && ParentScriptNameHash == 0 &&
                    ParentCasterNetId != 0 && ParentTeam <= 1 &&
                    ParentSourceType is DeathRecapSourceType.Hero or DeathRecapSourceType.Clone &&
                    SourceSpellLevel == 0 && ItemHashes.Contains(SourceScriptNameHash);

            if (EventSource == DeathRecapEventSource.Buff)
                return ParentEventSource == DeathRecapEventSource.Character && ParentScriptNameHash == 0 &&
                    ParentCasterNetId != 0 && ParentTeam <= 1 && ParentSourceType == DeathRecapSourceType.Hero &&
                    SourceSpellLevel == 0 && BuffOwners.Value.ContainsKey(SourceScriptNameHash);

            // This is deliberately a bounded first producer batch. The stock
            // Spell branch requires a catalog-backed source hash; its
            // Character parent branch formats as Passive, which the stock
            // recap formatter replaces with SpellName. Do not accept an
            // arbitrary nonzero hash or a guessed parent pairing here.
            if (EventSource != DeathRecapEventSource.Spell ||
                ParentEventSource != DeathRecapEventSource.Character ||
                ParentScriptNameHash != 0 || ParentCasterNetId == 0 ||
                ParentTeam > 1 || ParentSourceType != DeathRecapSourceType.Hero)
                return false;
            if (SummonerSpellOwners.ContainsKey(SourceScriptNameHash))
                return SourceSpellLevel == 0;
            return SpellMaxRanks.Value.TryGetValue(SourceScriptNameHash, out var maxRank) &&
                SourceSpellLevel >= 1 && SourceSpellLevel <= maxRank &&
                (SpellOwners.Value.ContainsKey(SourceScriptNameHash) ||
                 FormSpellOwners.Value.ContainsKey(SourceScriptNameHash));
        }
    }

    /// <summary>Validates producer ownership against the live source entity.</summary>
    public bool IsSafeForSource(Entity source, DeathRecapSourceType sourceType)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!IsSafe) return false;
        if (Resolved) return true;
        if (WorldScripts.Value.TryGetValue(SourceScriptNameHash, out var script))
            return ParentCasterNetId == source.NetId && ParentTeam == (byte)source.Team &&
                ParentSourceType == sourceType && sourceType == WorldScriptSourceType(source, script.Name);
        if (EventSource == DeathRecapEventSource.BasicAttack)
            return source.Team switch
            {
                Team.Order => ParentTeam == 0,
                Team.Chaos => ParentTeam == 1,
                Team.Neutral => ParentTeam == 2,
                _ => false,
            } && ParentSourceType == sourceType;
        if (EventSource == DeathRecapEventSource.Item)
            return (sourceType == DeathRecapSourceType.Hero ||
                    sourceType == DeathRecapSourceType.Clone && source.Kind == EntityKind.ShacoClone) &&
                ParentSourceType == sourceType && ParentCasterNetId == source.NetId &&
                ParentTeam == (byte)source.Team;
        if (EventSource == DeathRecapEventSource.Buff)
            return sourceType == DeathRecapSourceType.Hero && ParentCasterNetId == source.NetId &&
                ParentTeam == (source.Team == Team.Order ? 0 : source.Team == Team.Chaos ? 1 : byte.MaxValue) &&
                BuffOwners.Value.TryGetValue(SourceScriptNameHash, out var buffChampion) &&
                string.Equals(source.ChampionName, buffChampion, StringComparison.OrdinalIgnoreCase);
        if (EventSource != DeathRecapEventSource.Spell ||
            sourceType != DeathRecapSourceType.Hero || ParentCasterNetId != source.NetId ||
            ParentTeam != (source.Team == Team.Order ? 0 : source.Team == Team.Chaos ? 1 : byte.MaxValue))
            return false;
        if (SummonerSpellOwners.ContainsKey(SourceScriptNameHash)) return true;
        return (SpellOwners.Value.TryGetValue(SourceScriptNameHash, out var champion) ||
                FormSpellOwners.Value.TryGetValue(SourceScriptNameHash, out champion)) &&
            string.Equals(source.ChampionName, champion, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>What a recap row tells: damage taken, a buff received or health given back.</summary>
public enum DeathRecapEvent : byte
{
    Damage = 0,
    Buff = 1,
    Heal = 2,
}

/// <summary>One final-resolved damage contribution for a victim, a buff it received or a heal.</summary>
/// <param name="ProjectToParentWhenAttackerUnavailable">
/// A validated named pet or clone spell may use its live owner as the recap
/// wire source when the actual attacker retires before delivery. The actual
/// attacker remains in this history record.
/// </param>
public readonly record struct DeathRecapRecord(
    double Timestamp,
    uint VictimNetId,
    uint AttackerNetId,
    double PhysicalDamage,
    double MagicalDamage,
    double TrueDamage,
    DeathRecapOrigin Origin,
    bool ProjectToParentWhenAttackerUnavailable = false,
    DeathRecapEvent Event = DeathRecapEvent.Damage,
    double Healed = 0.0)
{
    public double TotalDamage => PhysicalDamage + MagicalDamage + TrueDamage;
}

/// <summary>
/// Immutable state captured at one hero death. It remains available while the
/// hero is dead so a new ready connection can receive it independently.
/// </summary>
public sealed class DeathRecapSnapshot
{
    public DeathRecapSnapshot(
        long generation,
        uint victimNetId,
        uint killerNetId,
        double timeWindow,
        DeathRecapSourceType killerSourceType,
        IReadOnlyList<DeathRecapRecord> records)
    {
        if (generation <= 0) throw new ArgumentOutOfRangeException(nameof(generation));
        if (victimNetId == 0) throw new ArgumentOutOfRangeException(nameof(victimNetId));
        if (!double.IsFinite(timeWindow) || timeWindow < 0.0)
            throw new ArgumentOutOfRangeException(nameof(timeWindow));
        ArgumentNullException.ThrowIfNull(records);
        Generation = generation;
        VictimNetId = victimNetId;
        KillerNetId = killerNetId;
        TimeWindow = timeWindow;
        KillerSourceType = killerSourceType;
        Records = records.ToArray();
    }

    public long Generation { get; }
    public uint VictimNetId { get; }
    public uint KillerNetId { get; }
    public double TimeWindow { get; }
    public DeathRecapSourceType KillerSourceType { get; }
    public IReadOnlyList<DeathRecapRecord> Records { get; }
}

/// <summary>
/// What happened to one champion since its last death, and the part of it a recap tells. Read off the 2 447 recaps of Riot's 1.0.0.148 to
/// 1.0.0.151 replays (118 of them 1.0.0.150), with the two numbers of Game.cfg (<c>DeathRecapMinimumTimeWindow</c> 15,
/// <c>DeathRecapExtensionTimeWindow</c> 5): going back from the death, a hit or a heal at most 15 s old counts, and each one that counts
/// reaches 5 s further back. The time sent is the age of the oldest one counted (2 304 of the 2 447; some of the others are cut at
/// 60 rows or come from replays without the damage packets, the rest is not explained). Buffs do not reach further back, but every one inside the reach is a row.
/// </summary>
internal sealed class DeathRecapHistory
{
    public const double MinimumWindowSeconds = 15.0;
    public const double ExtensionSeconds = 5.0;
    /// <summary>No recap of Riot's has more rows: the collection ends at the first event that would need a 61st.</summary>
    public const int MaximumRows = 60;
    private const int TrimAt = 1024;

    private readonly record struct Key(DeathRecapEvent Event, uint Attacker, DeathRecapOrigin Origin);

    // Hits and heals, oldest first.
    private readonly List<DeathRecapRecord> _events = new();
    // Only the last time a buff was given matters: its row carries that time and no amount.
    private readonly Dictionary<Key, DeathRecapRecord> _buffs = new();

    public void Add(DeathRecapRecord record, double now)
    {
        if (record.Event == DeathRecapEvent.Buff) _buffs[KeyOf(record)] = record;
        else _events.Add(record);
        if (_events.Count + _buffs.Count >= TrimAt && (_events.Count + _buffs.Count) % TrimAt == 0) Trim(now);
    }

    /// <summary>The recap of a death now: the time it covers and its rows, the newest first.</summary>
    public (double Window, IReadOnlyList<DeathRecapRecord> Rows) Snapshot(double now)
    {
        var (first, reach) = Reach(now);
        var events = _events.Skip(first).Concat(_buffs.Values.Where(buff => now - buff.Timestamp <= reach))
            .Select((record, order) => (record, order))
            .OrderByDescending(item => item.record.Timestamp).ThenByDescending(item => item.order);
        var rows = new List<DeathRecapRecord>();
        var index = new Dictionary<Key, int>();
        var window = 0.0;
        foreach (var (record, _) in events)
        {
            var key = KeyOf(record);
            if (index.TryGetValue(key, out var row))
                rows[row] = rows[row] with
                {
                    PhysicalDamage = rows[row].PhysicalDamage + record.PhysicalDamage,
                    MagicalDamage = rows[row].MagicalDamage + record.MagicalDamage,
                    TrueDamage = rows[row].TrueDamage + record.TrueDamage,
                    Healed = rows[row].Healed + record.Healed,
                };
            else
            {
                if (rows.Count == MaximumRows) break;
                index[key] = rows.Count;
                rows.Add(record);
            }
            if (record.Event != DeathRecapEvent.Buff) window = now - record.Timestamp;
        }
        return (window, rows);
    }

    // The hits of minions and towers are one row per source whichever of them struck (the last one is named); everyone else has rows of its own.
    private static Key KeyOf(DeathRecapRecord record)
    {
        var crowd = record.Event == DeathRecapEvent.Damage &&
                    record.Origin.ParentSourceType is DeathRecapSourceType.Minion or DeathRecapSourceType.Tower;
        return new Key(record.Event, crowd ? 0 : record.AttackerNetId,
            crowd ? record.Origin with { ParentCasterNetId = 0 } : record.Origin);
    }

    private (int First, double Reach) Reach(double now)
    {
        var reach = MinimumWindowSeconds;
        var first = _events.Count;
        while (first > 0 && now - _events[first - 1].Timestamp is var age && age <= reach)
        {
            reach = Math.Max(reach, age + ExtensionSeconds);
            first--;
        }
        return (first, reach);
    }

    // What is out of reach now stays so: later hits only come after it.
    private void Trim(double now)
    {
        var (first, reach) = Reach(now);
        _events.RemoveRange(0, first);
        foreach (var (key, _) in _buffs.Where(buff => now - buff.Value.Timestamp > reach).ToArray()) _buffs.Remove(key);
    }
}

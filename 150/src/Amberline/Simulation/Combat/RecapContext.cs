using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Scripting.BuildingBlocks;
using Amberline.Scripting.BuildingBlocks.Runtime;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Simulation.Combat;

/// <summary>
/// Patch 150: who a death recap row names. Riot's row holds the script that dealt the damage, added the buff or healed (its event source), and
/// the script at the root of its chain (the parent: the spell the player cast, the passive, the item), with the unit that owns the root. The
/// rules below were read off the 2 447 recaps (packet 0x21) of the 1.0.0.148 to 1.0.0.151 spectator replays, 118 of them 1.0.0.150:
/// <list type="bullet">
/// <item>a script whose <c>IsDeathRecapSource</c> is true is its own root (2 207 of 2 249 damage and heal rows);</item>
/// <item>any other spell takes the root of the chain that cast it, and a cast nothing else started is its own root;</item>
/// <item>a spell's missile hooks start a chain of their own: the orb Ahri's flight sends back is a cast of <c>AhriOrbMissile</c>. Only the
/// shipped scripts follow it: the ones written for this server do in these hooks what Riot's did elsewhere (Varus's and Diana's rows);</item>
/// <item>a hook of a buff or an item that runs inside a spell takes that spell's root (Burning under an attack spell), except the hooks of the
/// unit that is hit (Thornmail, KatarinaQMark, LeonaSunlight). Otherwise a buff has the root of the run that added it, an item is
/// <c>(Item, its number)</c>. A character script is <c>(Character, CharScript...)</c> even inside a spell, but for <c>CharOnHitUnit</c> (Amumu's and
/// Twitch's attacks), and a talent <c>(Character, its number)</c>;</item>
/// <item>a basic attack is <c>(BasicAttack, 0)</c> with the parent <c>(BasicAttack, 0xFFFFFFFF)</c>, or its attack spell when that has a script.</item>
/// </list>
/// The stack follows the running hooks on the match's thread, across the script engines of a match (champions, items, units); a missile, a
/// channel and a buff keep the root they started with (<see cref="Capture"/>, <see cref="KeepBuff"/>).
/// </summary>
internal static class RecapContext
{
    /// <summary>The parent script hash of a basic attack that has no script.</summary>
    public const uint NoScript = 0xFFFFFFFF;
    private const byte NoLevel = 7;

    /// <summary>The root of a chain: its script and the unit it belongs to.</summary>
    internal sealed record Root(DeathRecapEventSource Source, uint Hash, string Name, uint CasterNetId, byte Team, DeathRecapSourceType Type);

    private sealed class Entry
    {
        public Root? Root;
        /// <summary>A spell or a scripted attack is running: the hooks it sets off belong to it.</summary>
        public bool InSpell;
        /// <summary>The swing a <see cref="CombatService"/> hit resolves, not a script's run.</summary>
        public Entity? Swing;
        public DeathRecapEventSource Source;
        public string? Name;
        public byte Level = NoLevel;
    }

    [ThreadStatic] private static Stack<Entry>? _stack;
    private static Stack<Entry> Stack => _stack ??= new();
    private static Entry? Top => _stack is { Count: > 0 } stack ? stack.Peek() : null;

    private static readonly ConditionalWeakTable<BbBuffInstance, Root> BuffRoots = new();
    private static readonly ConditionalWeakTable<BbTable, Root> ChannelRoots = new();
    private static readonly ConditionalWeakTable<ScriptAttackOverride, Root> AttackRoots = new();
    private static readonly ConditionalWeakTable<BbScript, object> Flags = new();

    internal readonly struct Run : IDisposable
    {
        private readonly bool _pushed;
        internal Run(bool pushed) => _pushed = pushed;
        public void Dispose() { if (_pushed) _stack!.Pop(); }
    }

    // ------------------------------------------------------------------------------------------------------------
    // What runs
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>A hook starts; the returned value ends it.</summary>
    public static Run Enter(BbScript script, string hook, BbHookFrame frame, BbTable? instanceVars)
    {
        var top = Top;
        var name = script.Name;
        var caster = frame.Caster ?? frame.Owner;
        var entry = new Entry
        {
            Name = name, Source = SourceOf(name), Level = frame.SpellRank >= 1 ? (byte)Math.Min(frame.SpellRank - 1, 6) : NoLevel,
        };
        if (frame.ItemActive && entry.Source == DeathRecapEventSource.Spell) entry.Source = DeathRecapEventSource.Item;
        var channel = hook.StartsWith("Channeling", StringComparison.Ordinal);
        var spell = frame.CastRunning || channel || hook.StartsWith("SpellOnMissile", StringComparison.Ordinal);
        entry.InSpell = spell || frame.IsAttackOverride || top?.InSpell == true;
        if (frame.IsAttackOverride && frame.SpellSlot < 0)
        {
            // The unit's own attack spell. A champion's is a spell, a pet's is a basic attack; both have the attack as parent.
            entry.Level = 0;
            if (caster?.UnitType != UnitType.Hero) entry.Source = DeathRecapEventSource.BasicAttack;
            entry.Root = RootOf(DeathRecapEventSource.BasicAttack, name, caster);
        }
        else if (IsRoot(script)) entry.Root = RootOf(entry.Source, name, caster);
        else if (frame.IsAttackOverride) entry.Root = InheritingAttacks.Contains(name) && top?.Root is { } armed ? armed : RootOf(entry.Source, name, caster);
        else if (hook.StartsWith("SpellOnMissile", StringComparison.Ordinal) && !Written.Value.Contains(name))
            entry.Root = RootOf(entry.Source, name, caster);
        else if (spell)
        {
            entry.Root = top?.Root;
            if (channel && instanceVars is not null)
            {
                if (ChannelRoots.TryGetValue(instanceVars, out var started)) entry.Root = started;
                else if (entry.Root is not null) ChannelRoots.AddOrUpdate(instanceVars, entry.Root);
            }
            entry.Root ??= RootOf(entry.Source, name, caster);
        }
        else if (top is { InSpell: true, Root: { } running } && !IsVictimHook(hook) &&
                 (hook == "CharOnHitUnit" && !Written.Value.Contains(name) || !hook.StartsWith("Char", StringComparison.Ordinal)))
            entry.Root = running;
        else if (frame.Buff is { } buff)
            entry.Root = BuffRoots.TryGetValue(buff, out var kept) ? kept : RootOf(SourceOf(buff.Name), buff.Name, caster);
        else entry.Root = RootOf(entry.Source, name, frame.Owner ?? caster);
        // The rank is the running cast's. Riot's rows have none (7) where no cast runs: the end of a dash (XenZhaoSweep, KhazixE, RocketJump), a
        // missile's own hooks, a passive's buff, and the casts these start (AhriOrbDamageSilence, LuluPassiveMissile, DianaOrbsMissile).
        if (hook.StartsWith("BuffOnMove", StringComparison.Ordinal) || hook.StartsWith("SpellOnMissile", StringComparison.Ordinal) ||
            entry.Root?.Source == DeathRecapEventSource.Character || Roots.Contains(name) ||
            spell && top is { Swing: null, Level: NoLevel }) entry.Level = NoLevel;
        Stack.Push(entry);
        return new Run(true);
    }

    private static bool IsVictimHook(string hook) =>
        hook.EndsWith("OnBeingHit", StringComparison.Ordinal) || hook.EndsWith("OnBeingSpellHit", StringComparison.Ordinal) ||
        hook.EndsWith("OnTakeDamage", StringComparison.Ordinal) || hook.EndsWith("OnPreDamage", StringComparison.Ordinal) ||
        hook.EndsWith("OnPreMitigationDamage", StringComparison.Ordinal) || hook.EndsWith("OnDodge", StringComparison.Ordinal);

    /// <summary>A talent of the hero's page adds a buff (<see cref="BbLoadoutHooks"/>, which runs the talents outside the script router).</summary>
    public static Run EnterTalent(int id, Entity hero)
    {
        var name = id.ToString(System.Globalization.CultureInfo.InvariantCulture);
        Stack.Push(new Entry { Name = name, Source = DeathRecapEventSource.Character, Root = RootOf(DeathRecapEventSource.Character, name, hero) });
        return new Run(true);
    }

    /// <summary>A basic attack is landing (<see cref="CombatService.ApplyHit"/>); <see cref="NameSwing"/> names its attack spell.</summary>
    public static Run EnterSwing(Entity attacker)
    {
        Stack.Push(new Entry
        {
            Swing = attacker, Source = DeathRecapEventSource.BasicAttack,
            Root = RootOf(DeathRecapEventSource.BasicAttack, string.Empty, attacker),
        });
        if (attacker.UnitType != UnitType.Hero) NameSwing(attacker, attacker.StatCharacterName + "BasicAttack", scripted: false);
        return new Run(true);
    }

    /// <summary>The swing that is landing was fired by a script's attack override.</summary>
    public static void NameSwing(Entity attacker, ScriptAttackOverride attack)
    {
        if (Top is not { } swing || !ReferenceEquals(swing.Swing, attacker)) return;
        swing.InSpell = true;
        swing.Name = attack.SpellName;
        swing.Source = SourceOf(attack.SpellName);
        swing.Level = (byte)Math.Clamp(attack.Level - 1, 0, 6);
        swing.Root = InheritingAttacks.Contains(attack.SpellName) && AttackRoots.TryGetValue(attack, out var armed)
            ? armed : RootOf(swing.Source, attack.SpellName, attacker);
    }

    /// <summary>The swing that is landing is the champion's own attack spell, when Riot's server ran a script for it.</summary>
    public static void NameSwing(Entity attacker, string attackSpell, bool scripted)
    {
        if (Top is not { } swing || !ReferenceEquals(swing.Swing, attacker) || !scripted && !ScriptedAttacks.Contains(attackSpell)) return;
        swing.InSpell = true;
        // A champion's attack script is a spell, a pet's is a basic attack.
        swing.Source = attacker.UnitType == UnitType.Hero ? DeathRecapEventSource.Spell : DeathRecapEventSource.BasicAttack;
        swing.Name = AttackSources.GetValueOrDefault(attackSpell, attackSpell);
        swing.Level = 0;
        swing.Root = RootOf(DeathRecapEventSource.BasicAttack, attackSpell, attacker);
    }

    /// <summary>A chain to go on with later: its root, and whether a cast with a rank runs it.</summary>
    internal sealed record Chain(Root Root, bool Ranked);

    /// <summary>What runs now, for a missile or a later part of it.</summary>
    public static Chain? Capture() => Top is { Root: { } root } top ? new Chain(root, top.Level != NoLevel) : null;

    /// <summary>The later part of a chain runs (a missile's step): what it sets off keeps the captured root.</summary>
    public static Run Resume(Chain? chain)
    {
        if (chain is null) return default;
        Stack.Push(new Entry { Root = chain.Root, InSpell = true, Level = chain.Ranked ? (byte)0 : NoLevel });
        return new Run(true);
    }

    /// <summary>A buff was added or renewed by the running hook: its own hooks keep that hook's root.</summary>
    public static void KeepBuff(BbBuffInstance instance)
    {
        if (Top?.Root is { } root) BuffRoots.AddOrUpdate(instance, root);
    }

    /// <summary>A script made this spell the unit's attack.</summary>
    public static void KeepAttack(ScriptAttackOverride attack)
    {
        if (Top?.Root is { } root) AttackRoots.AddOrUpdate(attack, root);
    }

    // ------------------------------------------------------------------------------------------------------------
    // The rows
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>The origin of a hit or a heal made now, or null when no script and no swing is running.</summary>
    public static DeathRecapOrigin? Current()
    {
        if (Top is not { Root: { } root } top) return null;
        if (top.Swing is not null && top.Name is null)
            return Origin(DeathRecapEventSource.BasicAttack, 0, root, NoLevel);
        // A script name the client has no entry for (one written for this server) cannot be drawn: the row takes its root's.
        if (top.Name is { } name && Known(top.Source, name)) return Origin(top.Source, HashOf(name), root, top.Level);
        return root.Name.Length > 0 && Known(root.Source, root.Name) ? Origin(root.Source, root.Hash, root, top.Level) : null;
    }

    /// <summary>The origin of a buff added now, or null for a buff the client does not know.</summary>
    public static DeathRecapOrigin? Buff(string name, Entity caster, bool ownRoot)
    {
        var source = SourceOf(name);
        if (!Known(source, name)) return null;
        return ((ownRoot ? null : Top?.Root) ?? RootOf(source, name, caster)) is { } root ? Origin(source, HashOf(name), root, 0) : null;
    }

    // A root the client has no entry for gives its place to the row's own script.
    private static DeathRecapOrigin Origin(DeathRecapEventSource source, uint hash, Root root, byte level) =>
        root.Name.Length == 0 || Known(root.Source, root.Name)
            ? new(source, root.Source, hash, root.Hash, root.CasterNetId, root.Team, root.Type, level, Resolved: true)
            : new(source, source, hash, hash, root.CasterNetId, root.Team, root.Type, level, Resolved: true);

    private static Root? RootOf(DeathRecapEventSource source, string name, Entity? caster)
    {
        if (caster is null || caster.NetId == 0) return null;
        // Pix's bolts are Lulu's own (46 of 46).
        var pix = name == "LuluPassiveMissile" && caster.OwnerNetId != 0;
        var type = pix ? DeathRecapSourceType.Hero : CombatService.RecapTypeOf(caster);
        return new Root(source, name.Length == 0 ? NoScript : HashOf(name), name, pix ? caster.OwnerNetId : caster.NetId,
            caster.Team switch { Team.Order => 0, Team.Chaos => 1, _ => 2 }, type);
    }

    private static readonly ConcurrentDictionary<string, uint> Hashes = new(StringComparer.Ordinal);
    private static uint HashOf(string name) => Hashes.GetOrAdd(name, static key => ProtocolEncoding.HashString(key));

    // The client reads a name back from its hash by the event source (0x459190): a spell, an item or a buff it has no entry for is an assert, a
    // character and an attack are fixed texts.
    private static readonly ConcurrentDictionary<(DeathRecapEventSource, string), bool> KnownNames = new();
    private static bool Known(DeathRecapEventSource source, string name) => KnownNames.GetOrAdd((source, name), static key => key.Item1 switch
    {
        DeathRecapEventSource.Character or DeathRecapEventSource.BasicAttack => true,
        DeathRecapEventSource.Buff => GameData.Default.ClientKnowsBuff(key.Item2),
        _ => IsNumber(key.Item2) || GameData.Default.ClientKnowsBuff(key.Item2) || GameData.Default.HasSpell(key.Item2),
    });

    private static bool IsNumber(string name) => name.Length > 0 && name.All(char.IsAsciiDigit);

    private static DeathRecapEventSource SourceOf(string name) =>
        // Item numbers have four digits, talent numbers two or three.
        IsNumber(name) ? name.Length >= 4 ? DeathRecapEventSource.Item : DeathRecapEventSource.Character
        : name.StartsWith("CharScript", StringComparison.Ordinal) ? DeathRecapEventSource.Character
        : ItemScripts.Contains(name) ? DeathRecapEventSource.Item
        : BuffScripts.Contains(name) ? DeathRecapEventSource.Buff
        : DeathRecapEventSource.Spell;

    /// <summary>The scripts written for this server (150/scripts): their hooks are not always the ones Riot's used.</summary>
    private static readonly Lazy<HashSet<string>> Written = new(static () => GameDataPaths.AuthoredScripts("Spells")
        .Concat(GameDataPaths.AuthoredScripts("Characters")).Select(static file => Path.GetFileNameWithoutExtension(file.Name))
        .ToHashSet(StringComparer.OrdinalIgnoreCase));

    internal static bool IsRoot(BbScript script) =>
        (bool)Flags.GetValue(script, static key =>
            key.Global("IsDeathRecapSource") is BbValue.Bool { Value: true } && key.Name != CastOfItself || Roots.Contains(key.Name));

    // ------------------------------------------------------------------------------------------------------------
    // Names read off the replays, where the shipped files do not say it
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>Scripts Riot's rows name as their own root though the files at hand do not set <c>IsDeathRecapSource</c>.</summary>
    private static readonly HashSet<string> Roots = new(StringComparer.OrdinalIgnoreCase)
    {
        "CaitlynHeadshotMissile", "DianaOrbsMissile", "JayceShockBlastMis", "JayceShockBlastWallMis", "LuxLightstrikeKugel", "MaokaiDrain3",
        "MonkeyKingNimbusKick", "ZiggsW",
    };

    /// <summary>The one script that sets <c>IsDeathRecapSource</c> and whose rows name its cast all the same (42 of 42).</summary>
    private const string CastOfItself = "OlafAxeThrowDamage";

    /// <summary>Attack overrides whose rows keep the root of the spell that armed them; every other one is its own root.</summary>
    private static readonly HashSet<string> InheritingAttacks = new(StringComparer.OrdinalIgnoreCase)
        { "LeonaShieldOfDaybreakAttack", "RenektonExecute", "RenektonSuperExecute", "JayceHyperChargeMeleeAttack" };

    /// <summary>Attack spells Riot's server ran a script for that no script engine runs here (the others' scripts do).</summary>
    private static readonly HashSet<string> ScriptedAttacks = new(StringComparer.OrdinalIgnoreCase)
    {
        "AmumuBasicAttack", "AmumuBasicAttack2", "AnnieTibbersBasicAttack", "ChogathBasicAttack", "ChogathBasicAttack2", "DravenBasicAttack", "DravenBasicAttack2",
        "DravenCritAttack", "EliseSpiderlingBasicAttack", "FioraBasicAttack", "FioraBasicAttack2", "GangplankBasicAttack", "GangplankBasicAttack2", "GravesBasicAttack",
        "GravesCritAttack", "JayceBasicAttack", "JayceBasicAttack2", "KhazixBasicAttack", "KhazixBasicAttack2",
        "SorakaBasicAttack",
        "SorakaBasicAttack2", "SyndraBasicAttack", "SyndraBasicAttack2", "TryndamereBasicAttack2", "TryndamereCritAttack",
        "TwistedFateBasicAttack", "TwistedFateBasicAttack2", "TwistedFateBasicAttack3", "TwistedFateBasicAttack4", "ZiggsBasicAttack",
        "ZiggsBasicAttack2",
    };

    /// <summary>The attack spells whose damage a second script deals.</summary>
    private static readonly Dictionary<string, string> AttackSources = new(StringComparer.OrdinalIgnoreCase)
    {
        ["DravenBasicAttack"] = "DravenAttackP_R", ["DravenBasicAttack2"] = "DravenAttackP_L", ["DravenCritAttack"] = "DravenAttackP_RC",
    };

    /// <summary>Scripts of an item's active or of its buff: event source Item.</summary>
    private static readonly HashSet<string> ItemScripts = new(StringComparer.OrdinalIgnoreCase)
    {
        "RegenerationPotion", "FlaskOfCrystalWater", "GuardianAngel", "Recall", "DeathfireGrasp", "SwordOfFeastAndFamine", "MorellosTome",
        "SightWard", "HextechGunblade", "YoumusBlade", "RanduinsOmen", "PotionOfGiantStrength", "PotionOfBrilliance", "Mourning",
        "ZhonyasHourglass", "ShurelyasCrest", "WriggleLantern", "BilgewaterCutlass",
    };

    /// <summary>Scripts with the event source Buff.</summary>
    private static readonly HashSet<string> BuffScripts = new(StringComparer.OrdinalIgnoreCase)
    {
        "Stun", "Silence", "Root", "Fear", "Flee", "NearSight", "TeleportMarker", "KhazixQAlone", "RivenTriCleaveBuffered",
        "RivenTriCleaveBufferLock", "EternalThirstBuff", "RengarLeapDummy", "TrundlePainShred", "HextechGunbladeDebuff", "AhriOrbVamp",
        "LightningRodReady", "VarusQHit", "EvelynnRShield", "FizzTrickSlamSoundDummy", "KogmawVoidOozeProtect", "SwordOfFeastAndFamineSelf",
    };
}

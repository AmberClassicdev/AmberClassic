using Amberline.Core;
using Amberline.Network.Protocol;
using Amberline.Simulation.Combat;

namespace Amberline.Tests.Network;

/// <summary>What the recap checks read: the damage rows of a recap, and the origin a row of Riot's has for a script.</summary>
internal static class RecapRows
{
    /// <summary>The damage rows, oldest first (the recap lists its rows newest first, buffs and heals among them).</summary>
    public static DeathRecapRecord[] Damage(this DeathRecapSnapshot snapshot) =>
        snapshot.Records.Where(row => row.Event == DeathRecapEvent.Damage).Reverse().ToArray();

    /// <summary>A spell's row: its script, the script at the root of its chain, the root's unit, and the cast's rank counted from 0.</summary>
    public static DeathRecapOrigin Spell(Entity caster, string script, int rank, string? root = null) =>
        Row(caster, DeathRecapEventSource.Spell, script, DeathRecapEventSource.Spell, root ?? script, (byte)(rank - 1));

    public static DeathRecapOrigin Row(Entity caster, DeathRecapEventSource source, string script, DeathRecapEventSource rootSource,
        string root, byte level, DeathRecapSourceType type = DeathRecapSourceType.Hero) =>
        new(source, rootSource, ProtocolEncoding.HashString(script), ProtocolEncoding.HashString(root), caster.NetId,
            caster.Team switch { Team.Order => 0, Team.Chaos => 1, _ => 2 }, type, level, Resolved: true);

    /// <summary>Every row in words, for a failure's message.</summary>
    public static string Text(this DeathRecapSnapshot snapshot) => string.Join("; ", snapshot.Records.Select(row =>
        $"{row.Event} {row.Origin.EventSource}/{row.Origin.SourceScriptNameHash:x8} of {row.Origin.ParentEventSource}/{row.Origin.ParentScriptNameHash:x8} " +
        $"level {row.Origin.SourceSpellLevel} by {row.AttackerNetId:x} amount {row.TotalDamage:0.##} at {row.Timestamp:0.00}"));
}

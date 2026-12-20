using System.Globalization;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Replication;

namespace Amberline.Simulation.Spells;

/// <summary>
/// 1.0.0.150: the sight a missile in flight gives its caster's team, <c>SpellData*MissilePerceptionBubbleRadius</c>. Nine 150 records set
/// it: AsheSpiritOfTheHawk 1500, AsheSpiritOfTheHawkCast 1400, CaitlynAceintheHoleMissile 1500, DravenR and DravenRCast 650,
/// EnchantedCrystalArrow 750, EzrealTrueshotBarrage 650, LuxLightStrikeKugel 750 and ViktorDeathRayFixMissile 750. The client makes the
/// bubble itself from the record (<c>obj_SpellMissile::InitializePerceptionBubble</c> in the 1.0.0.150 executable), so the server sends
/// no bubble packet for it: this is the server's side only, a team sight provider at the missile's place while it flies, which is what
/// lets the team's clients be told of the enemy units the missile passes. The client's routine (0x8fd8ec) gives its bubble the flags
/// IsUnit (bit 2) and, in bit 0, the record's <c>MissilePerceptionBubbleRevealsStealth</c>, which is 0 in all 1022 records of the 150
/// client that carry it: the provider is a unit's bubble (line-of-sight mask) and reveals no stealth.
/// </summary>
internal sealed class MissileSight150
{
    private static readonly uint Key = InibinReader.KeyHash("SpellData*MissilePerceptionBubbleRadius");
    private readonly Dictionary<string, double> _radius = new(StringComparer.OrdinalIgnoreCase);
    private readonly WorldState _world;
    private readonly GameData _data;

    public MissileSight150(WorldState world, GameData data)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _data = data ?? throw new ArgumentNullException(nameof(data));
    }

    /// <summary>The record's radius, 0 when the spell has no record or no such entry.</summary>
    public double RadiusOf(string spellName)
    {
        if (string.IsNullOrEmpty(spellName)) return 0.0;
        if (_radius.TryGetValue(spellName, out var known)) return known;
        var radius = 0.0;
        try
        {
            if (_data.Spell(spellName).Raw.TryGetValue(Key, out var value))
            {
                if (value.Kind == InibinValueKind.String)
                    double.TryParse(value.AsString(), NumberStyles.Float, CultureInfo.InvariantCulture, out radius);
                else if (value.IsNumeric) radius = value.AsDouble();
            }
        }
        catch (InibinException)
        {
            // No record: a script-made flight, which has no sight of its own.
        }
        if (!double.IsFinite(radius) || radius < 0.0) radius = 0.0;
        _radius[spellName] = radius;
        return radius;
    }

    /// <summary>One provider for each launched missile of <paramref name="team"/> whose record gives it sight.</summary>
    public IEnumerable<VisionProvider> Providers(SpellSystem? spells, Team team)
    {
        if (spells is null) yield break;
        foreach (var projectile in spells.SharedProjectiles)
        {
            var flight = projectile.Snapshot;
            if (!flight.Launched || flight.MissileNetId == 0) continue;
            var radius = RadiusOf(flight.SpellName);
            if (radius <= 0.0 || _world.Get(flight.CasterNetId) is not { } caster || caster.Team != team) continue;
            if (!double.IsFinite(flight.Position.X) || !double.IsFinite(flight.Position.Z)) continue;
            yield return new VisionProvider(flight.Position, radius);
        }
    }
}

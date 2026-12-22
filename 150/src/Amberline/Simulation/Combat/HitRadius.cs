using Amberline.Core;
using Amberline.Simulation.Buffs;

namespace Amberline.Simulation.Combat;

/// <summary>
/// 1.0.0.150: the radius a unit is hit at and reaches from: the <c>GameplayCollisionRadius</c> of the character it shows (a pushed layer's, whether
/// or not the layer carries its spells) times its model scale coefficient. <see cref="Entity.CombatRadius"/> alone is the value of its own record
/// at scale 1.
/// <para>
/// Measured on Riot's 150 and 151 replays, attacks at the edge of their range (distance less range less both record radii): Cho'Gath with six
/// Feasts (scale 1.66, +53 expected) up to +39 as the attacker and +41 to +58 as the target; Renekton in Dominus (1.2, +16 expected) +16; Nasus in
/// Fury of the Sands (1.3, +24 expected) +15; Shyvana's dragon form, a layer without spells (80 for 50, +30 expected) +28. The skin's own
/// <c>SkinScale</c> has no part in it (Brand 1.9 and Shaco 1.85: 0). The client's bounding-radius getter is the same product.
/// Not measured: the smaller layers (Lulu's critters, 50) and units shrunk below 1; they follow the same rule.
/// </para>
/// </summary>
public static class HitRadius
{
    public static double Of(Entity unit) => unit.UnitType is UnitType.Turret or UnitType.Structure
        ? unit.CombatRadius
        : (unit.ScriptCharacterData?.CombatRadius ?? unit.CombatRadius) * ModelScale.Of(unit);
}

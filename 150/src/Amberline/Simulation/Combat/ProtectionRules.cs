using Amberline.Core;

namespace Amberline.Simulation.Combat;

/// <summary>
/// Map1 structure protection state machine, and Map3's in ARAM (<see cref="RecomputeAram"/>). The 1.0.0.150 line's copy: the host's
/// ARAM ladder (Amber Classic's, by distance to the nexus) is replaced by the port of Map3's own script.
/// </summary>
public static class ProtectionRules
{
    public static void Recompute(WorldState world, bool engaged, Action<Entity>? changed = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        if (Maps.TowerDefense.TowerDefenseMode.Enabled)
        {
            // Personal tower defense mode: the map's own buildings are scenery, the lives are the mode's.
            foreach (var structure in world.Entities.Values.Where(entity => IsTurret(entity) && entity.Name.StartsWith("Turret_", StringComparison.Ordinal) ||
                                                                              entity.Kind is EntityKind.Inhibitor or EntityKind.Nexus).ToArray())
                Set(structure, true, changed);
            return;
        }
        if (!engaged) return;
        // Batch 563: the Basic Tutorial's structures are the TutorialScript's (OnTutorialInit pairs SetInvulnerable with SetTargetable on
        // each, TutorialScript.txt proto 0.3 pc 0080-0123, and later events release them). This ladder is Map1's LevelScript port, so on
        // map 3 it only reports what the script left.
        if (GameMaps.AramMatch)
        {
            RecomputeAram(world, changed);
            return;
        }
        if (MapDefinitions.OnTutorial)
        {
            foreach (var structure in world.Entities.Values.Where(entity =>
                         IsTurret(entity) || entity.Kind is EntityKind.Inhibitor or EntityKind.Nexus).ToArray())
            {
                if (structure.ProtectionSent == structure.Protected) continue;
                structure.ProtectionSent = structure.Protected;
                changed?.Invoke(structure);
            }
            return;
        }

        var byName = world.Entities.Values
            .Where(entity => !string.IsNullOrEmpty(entity.Name) &&
                             (entity.Kind is EntityKind.Turret or EntityKind.Inhibitor or
                              EntityKind.Nexus || entity.UnitType is UnitType.Turret or UnitType.Structure))
            .GroupBy(entity => entity.Name, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);

        foreach (var turret in world.Entities.Values.Where(IsTurret))
        {
            var tier = MapDefinitions.TurretTiers.TryGetValue(turret.Name, out var value)
                ? value : TurretTier.Outer;
            // Nexus turrets are computed once from team inhibitor state below.
            // Setting them false here would emit a false/true pair every scan.
            if (tier == TurretTier.Nexus) continue;
            var protectedState = tier switch
            {
                TurretTier.Outer => false,
                TurretTier.Fountain => true,
                TurretTier.Inner or TurretTier.Inhibitor =>
                    MapDefinitions.TurretFront.TryGetValue(turret.Name, out var frontName) &&
                    byName.TryGetValue(frontName, out var front) && front.Alive,
                _ => false,
            };
            Set(turret, protectedState, changed);
        }

        foreach (var inhibitor in world.Entities.Values.Where(entity => entity.Kind == EntityKind.Inhibitor))
        {
            var guard = MapDefinitions.TurretGuardsInhibitor
                .FirstOrDefault(pair => string.Equals(pair.Value, inhibitor.Name, StringComparison.Ordinal)).Key;
            var protectedState = false;
            if (!string.IsNullOrEmpty(guard))
            {
                var cursor = guard;
                for (var depth = 0; depth < 3 && cursor is not null; depth++)
                {
                    if (byName.TryGetValue(cursor, out var turret) && turret.Alive)
                    {
                        protectedState = true;
                        break;
                    }

                    cursor = MapDefinitions.TurretFront.TryGetValue(cursor, out var next) ? next : null;
                }
            }

            Set(inhibitor, protectedState, changed);
        }

        // Map1/LevelScript.luaobj (Map4's has the same three steps for its one HQ tower):
        // HandleDestroyedObject (proto 0.14) releases the team's HQ towers (HQ_TOWER1/2) when a
        // dampener dies, and the nexus too when both HQ towers are already gone; DeactivateCorrectStructure
        // (proto 0.7) releases the nexus when the second HQ tower dies; and the dampener respawn
        // handler (proto 0.13) runs ApplyBarracksRespawnReductions (proto 0.12), which re-locks the HQ
        // and every standing HQ tower once the team's barracks count is back to 3 (pc 0147-0198 and
        // 0340-0390). So the HQ towers are locked while every dampener stands, and the nexus while every
        // dampener stands or an HQ tower does. A fallen HQ tower is never re-locked: GetTurret answers Nil
        // for it. Batch 764: the 16 October latch read proto 0.13 alone and kept the releases for good.
        foreach (var team in new[] { Team.Order, Team.Chaos })
        {
            var inhibitors = world.Entities.Values
                .Where(entity => entity.Kind == EntityKind.Inhibitor && entity.Team == team)
                .ToArray();
            // A world without dampeners has nothing to guard its HQ towers.
            var dampenersStand = inhibitors.Length > 0 && inhibitors.All(entity => entity.Alive);
            var nexusTurrets = world.Entities.Values.Where(entity => IsTurret(entity) &&
                entity.Team == team && MapDefinitions.TurretTiers.TryGetValue(entity.Name, out var tier) &&
                tier == TurretTier.Nexus).ToArray();
            foreach (var turret in nexusTurrets) Set(turret, turret.Alive && dampenersStand, changed);

            var nexusProtected = dampenersStand || nexusTurrets.Any(entity => entity.Alive);
            foreach (var nexus in world.Entities.Values.Where(entity => entity.Kind == EntityKind.Nexus && entity.Team == team))
                Set(nexus, nexusProtected, changed);
        }
    }

    public static void Engage(WorldState world, Action<Entity>? changed = null) => Recompute(world, true, changed);

    /// <summary>
    /// 1.0.0.150 ARAM (Map3 in the mode ARAM, <see cref="GameMaps.IsAram"/>): the port of Map3's own LevelScript ladder, recomputed from world
    /// state as Summoner's Rift's is. Map3's tower ids are FRONT_TOWER 4, MID_TOWER 3, BACK_TOWER 2 and BACK_TOWER2 1 on its one lane
    /// (<see cref="MapDefinitions.ProvingGroundsTierOf"/>: Outer, Inhibitor, Nexus, Nexus) and 0 for the fountain shrines.
    /// <list type="bullet">
    /// <item>AllowDamageOnBuildings (10 s after the start) leaves the front tower open and locks the mid and back towers; the shrines are
    /// never released (no handler names tower 0).</item>
    /// <item>DeactivateCorrectStructure, outside the tutorial: the front tower's death releases the mid tower, the mid tower's death the
    /// dampener, and the second back tower's death the HQ.</item>
    /// <item>HandleDestroyedObject, for a dampener outside the tutorial, releases the back towers (and the HQ when both are gone), and
    /// ApplyBarracksRespawnReductions locks the HQ and the standing back towers again when the dampener is back. Reconstruction: the shipped
    /// handler asks GetTurret(team, CENTER_LANE, BACK_TOWER) twice and never for BACK_TOWER2, so read literally the tower with id 1 would stay
    /// locked; Summoner's Rift's handler releases both HQ towers, and so does this ladder.</item>
    /// </list>
    /// So, per team: the mid tower is protected while the front tower stands; the dampener while the mid tower stands; the back towers while
    /// the dampener stands; the HQ while the dampener stands or a back tower does.
    /// </summary>
    internal static void RecomputeAram(WorldState world, Action<Entity>? changed)
    {
        var tiers = MapDefinitions.TurretTiers;
        foreach (var team in new[] { Team.Order, Team.Chaos })
        {
            var turrets = world.Entities.Values.Where(entity => IsTurret(entity) && entity.Team == team).ToArray();
            TurretTier TierOf(Entity turret) => tiers.TryGetValue(turret.Name, out var tier) ? tier : TurretTier.Outer;
            var frontStands = turrets.Any(turret => turret.Alive && TierOf(turret) == TurretTier.Outer);
            var midStands = turrets.Any(turret => turret.Alive && TierOf(turret) == TurretTier.Inhibitor);
            var inhibitors = world.Entities.Values.Where(entity => entity.Kind == EntityKind.Inhibitor && entity.Team == team).ToArray();
            var dampenerStands = inhibitors.Length > 0 && inhibitors.All(entity => entity.Alive);
            foreach (var turret in turrets)
                Set(turret, TierOf(turret) switch
                {
                    TurretTier.Fountain => true,
                    TurretTier.Inhibitor => frontStands,
                    TurretTier.Nexus => turret.Alive && dampenerStands,
                    _ => false,
                }, changed);
            foreach (var inhibitor in inhibitors) Set(inhibitor, midStands, changed);
            var nexusProtected = dampenerStands || turrets.Any(turret => turret.Alive && TierOf(turret) == TurretTier.Nexus);
            foreach (var nexus in world.Entities.Values.Where(entity => entity.Kind == EntityKind.Nexus && entity.Team == team))
                Set(nexus, nexusProtected, changed);
        }
    }

    private static bool IsTurret(Entity entity) => entity.Kind == EntityKind.Turret || entity.UnitType == UnitType.Turret;

    private static void Set(Entity entity, bool value, Action<Entity>? changed)
    {
        // A structure's targetability is the same bit, and the ladder owns both. Map1's shipped
        // AllowDamageOnBuildings always moves them together (LevelScript.txt:1643-1660 pairs
        // SetInvulnerable(t,true) with SetNotTargetableToTeam(t,true,enemyTeam) on every guarded
        // tower, and SetInvulnerable(t,false) with SetTargetable(t,true) on the released front
        // tower), and ProtocolCombatTransport / MatchRuntime / ReplicationTruth already report
        // IsTargetableToTeam from Protected alone (SFlagNontargetableEnemy vs SFlagTargetableToAll).
        // Reconciling here is what undoes a script SetNotTargetableToTeam that outlives the
        // guard it was written for: AllowDamageOnBuildings re-arms every tower at 10s, so a tower
        // this ladder has since released would otherwise stay locked out of minion target scans.
        entity.NotTargetableToAlly = false;
        entity.NotTargetableToEnemy = value;
        entity.Protected = value;
        // The level script's SetInvulnerable writes Protected before this ladder runs (LevelScriptHost), so a comparison with
        // Protected swallowed the engage protection of the inner towers: the server held them protected while the clients
        // kept the unprotected state they were last sent. The transition is judged against what the clients were sent.
        if (entity.ProtectionSent == value) return;
        entity.ProtectionSent = value;
        changed?.Invoke(entity);
    }
}

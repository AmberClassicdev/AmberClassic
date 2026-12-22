using Amberline.Scripting.BuildingBlocks.Runtime;
using Amberline.Core;

namespace Amberline.Simulation.Spells.Bb;

/// <summary>
/// NOT RETAIL: natives only the scripts written for Amberline call (150/scripts). The shipped scripts carry their numbers as literals; a script
/// written for Amberline reads them from the player's own spell data at run time instead, so no number of the client's files is copied into it.
/// </summary>
internal sealed partial class BbNativeHandlers
{
    private static readonly HashSet<string> Authored150Bound = new(StringComparer.Ordinal) { "BBGetSpellEffect", "BBGetSpellCoefficient", "BBTurnLineMissile", "BBGetAttackTarget", "BBGateCrossing150", "BBIsLargeMinion", "BBPredictUnitPosition", "BBGetAttackRange150", "BBGetOrbitCenter150", "BBSpotSeenByTeam150", "BBEndChargeCast150", "BBLeapAttack150" };

    private bool ExecuteAuthored150(BbCall call)
    {
        switch (call.Function)
        {
            case "BBGetSpellEffect": GetSpellEffect(call); return true;
            case "BBGetSpellCoefficient": GetSpellCoefficient(call); return true;
            case "BBTurnLineMissile": TurnLineMissile(call); return true;
            case "BBGetAttackTarget": GetAttackTarget(call); return true;
            case "BBGateCrossing150": GateCrossing150(call); return true;
            case "BBIsLargeMinion": IsLargeMinion(call); return true;
            case "BBGetAttackRange150": GetAttackRange150(call); return true;
            case "BBPredictUnitPosition": PredictUnitPosition(call); return true;
            case "BBGetOrbitCenter150": GetOrbitCenter150(call); return true;
            case "BBSpotSeenByTeam150": SpotSeenByTeam150(call); return true;
            case "BBEndChargeCast150": EndChargeCast150(call); return true;
            case "BBLeapAttack150": LeapAttack150(call); return true;
            default: return false;
        }
    }

    /// <summary>
    /// NOT RETAIL <c>BBEndChargeCast150</c> (<c>OwnerVar</c>, <c>SlotNumber</c>, <c>AimVar</c>): tells the clients that the charged cast of that champion slot
    /// ends here, aimed at <c>AimVar</c> (the cast answer flagged isEndCharge, <see cref="Network.Protocol.SpellPackets.CastSpellAnswerEndCharge"/>).
    /// Varus's Piercing Arrow (150/scripts) calls it at the release, after the arrow: Riot's 1.0.0.151 servers sent it there, and the 1.0.0.150
    /// client keeps the bow drawn and its cast bar up until it comes. The shipped scripts have no charged spell and no such block.
    /// <c>Failed = true</c>: the charge ended without a shot (the hold ran out, a stun, a silence, a taunt); Riot's servers sent the unit's stop (0x33 on the 150
    /// wire) and no such answer.
    /// </summary>
    private void EndChargeCast150(BbCall call)
    {
        var owner = Unit(call, "OwnerVar");
        if (owner is null) return;
        if (Flag(call, "Failed", false))
        {
            if (Spells.Effects.IsReferenceReady(owner)) Spells.Effects.SendStopAttack(owner);
            return;
        }
        var aim = PositionOf(PositionOperand(call, "AimVar"));
        if (aim is null) return;
        Spells.Effects.SendEndChargeCast(owner, (int)Sum(call, "SlotNumber"), aim.Value);
    }

    /// <summary>
    /// NOT RETAIL <c>BBSpotSeenByTeam150</c> (<c>ViewerVar</c>, <c>TargetVar</c>, the output <c>Result</c>): whether the sight of the viewer's team
    /// (fog of war, brush, terrain) covers the spot the target stands on, whatever the target's stealth. Evelynn's Shadow Walk (150/scripts): a
    /// nearby enemy champion reveals her only where his team would see her unstealthed; in a bush or in fog she stays hidden (the Evelynn page of
    /// the 2012 wiki: "The red eye will not appear above the enemy champion if Evelynn is in the fog of war for the enemy"). BBCanSeeTarget
    /// answers with stealth counted, so it cannot ask that.
    /// </summary>
    private void SpotSeenByTeam150(BbCall call)
    {
        var viewer = Unit(call, "ViewerVar");
        var target = Unit(call, "TargetVar");
        StoreOut(call, "Result", viewer is not null && target is not null && Spells.TeamSeesSpot(viewer.Team, target));
    }

    /// <summary>
    /// <c>BBGetOrbitCenter150</c>: <c>PositionVar</c> = the centre of the circle of radius <c>Radius</c> (<c>RadiusVar</c>) that passes through
    /// <c>UnitVar</c>'s position and the point <c>EndVar</c>, on the side from which a circle missile with a positive
    /// <c>CircleMissileAngularVelocity</c> reaches the point along the shorter arc. A radius under half the distance is raised to it (the two
    /// points are then opposite ends of the circle). NOT RETAIL. Diana's Crescent Strike (150/scripts): DianaArc's record gives the arc's
    /// radius (480) and the building blocks have neither a square root nor an arc cosine to place its centre.
    /// </summary>
    private void GetOrbitCenter150(BbCall call)
    {
        var unit = Unit(call, "UnitVar");
        if (unit is null) return;
        var start = unit.Position;
        var end = SpawnPosition(call, "EndVar");
        var dx = end.X - start.X;
        var dz = end.Z - start.Z;
        var distance = Math.Sqrt(dx * dx + dz * dz);
        if (distance < 1e-6)
        {
            StoreOut(call, "Position", _host.Point(start));
            return;
        }
        var radius = Math.Max(Sum(call, "Radius"), distance / 2.0);
        var height = Math.Sqrt(Math.Max(0.0, radius * radius - distance * distance / 4.0));
        var middle = new Position2((start.X + end.X) / 2.0, (start.Z + end.Z) / 2.0);
        var center = new Position2(middle.X - dz / distance * height, middle.Z + dx / distance * height);
        // Counter-clockwise from the start to the end round this centre (the way a positive angular velocity turns)?
        var turn = (start.X - center.X) * (end.Z - center.Z) - (start.Z - center.Z) * (end.X - center.X);
        if (turn <= 0) center = new Position2(middle.X + dz / distance * height, middle.Z - dx / distance * height);
        StoreOut(call, "Position", _host.Point(center));
    }

    /// <summary>
    /// <c>BBGetAttackTarget</c>: <c>DestVar</c> (in <c>DestVarTable</c>) = the live unit <c>UnitVar</c> is ordered to attack, else <c>Nothing</c>. Rengar's
    /// Unseen Predator (150/scripts) leaps at the target of an attack order he gives from the brush, before he is in range; the shipped scripts
    /// have no getter for that order.
    /// </summary>
    private void GetAttackTarget(BbCall call)
    {
        var unit = Unit(call, "UnitVar");
        var target = unit?.AttackTarget is { } id ? Spells.World.Get(id) : null;
        StoreOut(call, "Dest", target is { Alive: true } ? target : BbScope.NothingUnit);
    }

    /// <summary>
    /// NOT RETAIL <c>BBLeapAttack150</c> (<c>AttackerVar</c>, <c>TargetVar</c>): <c>AttackerVar</c>'s basic attack lands on <c>TargetVar</c> at once,
    /// without a windup or an attack packet (<see cref="Combat.CombatService.LeapAttack150"/>). Rengar's Unseen Predator (150/scripts) calls it
    /// where his leap lands: Riot's server dealt the attack's damage there. The shipped scripts have no native that makes a unit attack.
    /// </summary>
    private void LeapAttack150(BbCall call)
    {
        if (Unit(call, "AttackerVar") is not { } attacker || Unit(call, "TargetVar") is not { } target) return;
        Spells.Combat.LeapAttack150(attacker, target);
    }

    /// <summary>
    /// <c>BBIsLargeMinion</c>: <c>DestVar</c> (in <c>DestVarTable</c>) = true when <c>UnitVar</c> is a lane siege or super minion, else false.
    /// Fiora's Riposte (150 tooltip: "Works against champions, monsters, and large minions.") parries the large minions; the shipped compare
    /// operations tell a minion from a champion but not a large minion from a small one.
    /// </summary>
    /// <summary>
    /// <c>BBGetAttackRange150</c>: <c>DestVar</c> (in <c>DestVarTable</c>) = the attack range of <c>UnitVar</c> (its base range with every bonus, the
    /// one its attacks use), 0 without a unit. NOT RETAIL. Tristana's Explosive Shot reaches as far as her attacks from 1.0.0.150 (patch notes:
    /// "Cast range now matches her attack range (including per level increases from Draw a Bead)"); GetStat has only the flat bonus of buffs.
    /// </summary>
    private void GetAttackRange150(BbCall call)
    {
        var unit = Unit(call, "UnitVar");
        call.Table("DestVarTable", create: true)[call.Value("DestVar")] = unit?.AttackRange ?? 0.0;
    }

    private void IsLargeMinion(BbCall call)
    {
        var unit = Unit(call, "UnitVar");
        StoreOut(call, "Dest", unit?.MinionType is MinionType.Siege or MinionType.Super);
    }

    /// <summary>
    /// <c>BBPredictUnitPosition</c>: <c>PositionVar</c> = where <c>UnitVar</c> will be after <c>Time</c> (<c>TimeVar</c>) seconds if it keeps walking its
    /// current path at its current movement speed (the end of the path if it gets there first), and <c>MovingVar</c> = whether it has a path
    /// to walk. Draven's Spinning Axe lands "at a location determined by Draven's current movement direction and speed" (wiki, December 2012).
    /// </summary>
    private void PredictUnitPosition(BbCall call)
    {
        var unit = Unit(call, "UnitVar");
        if (unit is null) return;
        var position = unit.Position;
        var left = Math.Max(0, Sum(call, "Time")) * Math.Max(0, unit.Speed);
        var moving = false;
        foreach (var point in unit.Waypoints)
        {
            var dx = point.X - position.X;
            var dz = point.Z - position.Z;
            var length = Math.Sqrt(dx * dx + dz * dz);
            if (length < 1e-6) continue;
            moving = true;
            if (length >= left)
            {
                position = new Position2(position.X + dx / length * left, position.Z + dz / length * left);
                left = 0;
                break;
            }
            position = point;
            left -= length;
        }
        StoreOut(call, "Position", _host.Point(position));
        StoreOut(call, "Moving", moving);
    }

    /// <summary>
    /// <c>BBGetSpellEffect</c> with <c>DataField</c> (<c>CastRadius</c>, <c>CastRange</c>, <c>LineWidth</c>, <c>Coefficient</c> ...): that number of the
    /// spell's <c>SpellData</c> section instead of an effect amount (0 when absent or not a number); with <c>DataFieldByLevel = true</c>, the
    /// field of the level (<c>Cooldown3</c>) when the data has it.
    /// <para>
    /// Without <c>DataField</c>, <c>DestVar</c> (in <c>DestVarTable</c>) = <c>SpellData*Effect&lt;Effect&gt;Level&lt;level&gt;Amount</c> of the spell
    /// <c>SpellName</c> (default: the running script's), at the level <c>Level</c> (the shared number getter: <c>Level</c>, <c>LevelVar</c>), else the
    /// scope's level, else 1. A level past the spell's last rank reads the last rank; an effect the spell lacks reads 0.
    /// </para>
    /// </summary>
    private void GetSpellEffect(BbCall call)
    {
        var name = call.Value("SpellName") as string ?? _host.Frame.ScriptName;
        var effect = (int)Sum(call, "Effect");
        var level = call.Has("Level") || call.Has("LevelVar") ? (int)Sum(call, "Level") : call.Scope.Level is { } scoped ? (int)scoped : 1;
        var amount = 0.0;
        if (call.Value("DataField") is string field)
        {
            // DataFieldByLevel = true reads the field of the level first (Cooldown3, ManaCost3, CastRange3), then the plain field.
            if (Spells.Data.HasSpell(name))
            {
                var raw = Spells.Data.Spell(name).Raw;
                foreach (var key in call.Value("DataFieldByLevel") is true ? new[] { field + Math.Max(level, 1), field } : new[] { field })
                    if (raw.TryGetValue(Amberline.Data.InibinReader.KeyHash("SpellData*" + key), out var value) && value.IsNumeric)
                    {
                        amount = value.AsDouble();
                        break;
                    }
            }
        }
        else if (Spells.Data.HasSpell(name))
        {
            // Read from the raw section, not SpellData.Effects: Effects keeps ManaCost's rank count, which is 0 for a spell with no mana cost
            // (every Katarina spell), and drops an effect whose padded ranks are missing (KatarinaR's Effect1 has three). The highest rank at or
            // below the level that holds a number wins; the compiler pads unused ranks with a boolean, which is not a number.
            var raw = Spells.Data.Spell(name).Raw;
            for (var rank = Math.Clamp(level, 1, 6); rank >= 1; rank--)
            {
                if (!raw.TryGetValue(Amberline.Data.InibinReader.KeyHash($"SpellData*Effect{effect}Level{rank}Amount"), out var value)) continue;
                if (value.IsNumeric) { amount = value.AsDouble(); break; }
                if (value.Kind == Amberline.Data.InibinValueKind.String && Amberline.Data.InibinValue.TryAtofPrefix(value.AsString(), out var prefix))
                {
                    amount = prefix;
                    break;
                }
            }
        }
        call.Table("DestVarTable", create: true)[call.Value("DestVar")] = amount;
    }

    /// <summary>
    /// <c>BBGetSpellCoefficient</c>: <c>DestVar</c> (in <c>DestVarTable</c>) = <c>SpellData*Coefficient</c> (<c>Coefficient = 1</c>, the default) or
    /// <c>SpellData*Coefficient2</c> (<c>Coefficient = 2</c>) of the spell <c>SpellName</c> (default: the running script's); 0 for a spell with no data.
    /// </summary>
    private void GetSpellCoefficient(BbCall call)
    {
        var name = call.Value("SpellName") as string ?? _host.Frame.ScriptName;
        var which = call.Has("Coefficient") ? (int)Sum(call, "Coefficient") : 1;
        var amount = 0.0;
        if (Spells.Data.HasSpell(name))
        {
            var spell = Spells.Data.Spell(name);
            amount = which == 2 ? spell.Coefficient2 : spell.Coefficient;
        }
        call.Table("DestVarTable", create: true)[call.Value("DestVar")] = amount;
    }

    /// <summary>
    /// <c>BBTurnLineMissile</c> (<c>MissileID</c>/<c>MissileIDVar</c>, as <c>BBDestroyMissile</c>): a line missile whose spell has
    /// <c>LineMissileBounces</c> turns back toward its caster at its next step, as it does at the end of its range (the hit list is emptied).
    /// Draven's Whirling Death turns on the first champion it strikes or on the recast; the shipped scripts have no native for it (the
    /// 1.0.0.150 client's DravenR and DravenRCast carry no code). A missile that is gone, already returning or not a line is left as it is.
    /// <c>Lead</c>: a line whose spell sets <c>LineMissileUsesAccelerationForBounce</c> keeps flying that far, braking, before it turns
    /// (BbLineMissile); the clients are told the new end point (ChangeMissileTarget).
    /// </summary>
    private void TurnLineMissile(BbCall call)
    {
        // NOT RETAIL: with SpellName and OwnerVar, every live missile of that spell launched by that unit turns, whatever id a script kept. Draven's
        // recast used to read the id a BuffOnLaunchMissile stored, and that hook fires for any missile of the hero (an attack or the axe's return
        // thrown between the buff and the axes' launch), so the id could be another missile's and the recast turned nothing.
        if (call.Value("SpellName") is string spellName && Unit(call, "OwnerVar") is { } owner)
        {
            var lead = Sum(call, "Lead");
            foreach (var flight in _host.Router.Missiles.Live)
                if (ReferenceEquals(flight.Caster, owner) && string.Equals(flight.SpellName, spellName, StringComparison.OrdinalIgnoreCase))
                    flight.RequestTurn(lead);
            return;
        }
        var id = IdParam(call, "MissileID");
        if (id != 0 && _host.Router.Missiles.Find(id) is { } missile) missile.RequestTurn(Sum(call, "Lead"));
    }

    /// <summary>
    /// NOT RETAIL <c>BBGateCrossing150</c>: a gate is a segment of half length <c>HalfWidth</c> centred on <c>GateVar</c>, across the direction from
    /// <c>GateFacingVar</c> to <c>GateVar</c> (the point Jayce cast his Acceleration Gate from, so the gate stands across his aim). The path is the segment
    /// <c>FromVar</c> to <c>ToVar</c>. Writes <c>CrossedVar</c> (whether the path touches the gate), <c>CrossingVar</c> (where, when it does) and
    /// <c>DistanceVar</c> (the distance from <c>ToVar</c> to the gate segment). The shipped scripts have no vector natives; the 1.0.0.150 client ships
    /// Jayce's scripts without code, so how the retail gate met the orb is not known (the RiotZed public source intersects the two segments, as here).
    /// </summary>
    private void GateCrossing150(BbCall call)
    {
        var from = PositionOf(PositionOperand(call, "FromVar"));
        var to = PositionOf(PositionOperand(call, "ToVar"));
        var center = PositionOf(PositionOperand(call, "GateVar"));
        var facing = PositionOf(PositionOperand(call, "GateFacingVar"));
        if (from is not { } a || to is not { } b || center is not { } c || facing is not { } f)
            throw new BbRuntimeException("BBGateCrossing150 needs FromVar, ToVar, GateVar and GateFacingVar");
        var half = Sum(call, "HalfWidth");
        double dx = c.X - f.X, dz = c.Z - f.Z;
        var length = Math.Sqrt(dx * dx + dz * dz);
        if (length < 1e-6) { dx = 0.0; dz = 1.0; } else { dx /= length; dz /= length; }
        // The gate runs along the perpendicular of the aim.
        var g1 = new Position2(c.X - dz * half, c.Z + dx * half);
        var g2 = new Position2(c.X + dz * half, c.Z - dx * half);
        StoreOut(call, "Distance", SegmentDistance(b, g1, g2));
        double rx = b.X - a.X, rz = b.Z - a.Z, sx = g2.X - g1.X, sz = g2.Z - g1.Z;
        var denominator = rx * sz - rz * sx;
        var crossed = false;
        if (Math.Abs(denominator) > 1e-9)
        {
            double qx = g1.X - a.X, qz = g1.Z - a.Z;
            var t = (qx * sz - qz * sx) / denominator;
            var u = (qx * rz - qz * rx) / denominator;
            if (t is >= 0.0 and <= 1.0 && u is >= 0.0 and <= 1.0)
            {
                crossed = true;
                StoreOut(call, "Crossing", _host.Point(new Position2(a.X + rx * t, a.Z + rz * t)));
            }
        }
        StoreOut(call, "Crossed", crossed);
    }

    private static double SegmentDistance(Position2 p, Position2 a, Position2 b)
    {
        double vx = b.X - a.X, vz = b.Z - a.Z;
        var squared = vx * vx + vz * vz;
        var t = squared < 1e-9 ? 0.0 : Math.Clamp(((p.X - a.X) * vx + (p.Z - a.Z) * vz) / squared, 0.0, 1.0);
        double ex = p.X - (a.X + vx * t), ez = p.Z - (a.Z + vz * t);
        return Math.Sqrt(ex * ex + ez * ez);
    }
}

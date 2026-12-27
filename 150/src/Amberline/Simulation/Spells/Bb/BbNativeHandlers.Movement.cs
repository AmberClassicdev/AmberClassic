using Amberline.Core;
using Amberline.Scripting.BuildingBlocks.Runtime;

namespace Amberline.Simulation.Spells.Bb;

/// <summary>
/// The movement family of the BuildingBlocks natives (Phase 3, W22): <c>BBMove</c>, <c>BBMoveAway</c>, <c>BBMoveToUnit</c>,
/// <c>BBStopMove</c>, <c>BBStopMoveBlock</c>, <c>BBStartTrackingCollisions</c>, <c>BBTeleportToPosition</c>,
/// <c>BBTeleportToKeyLocation</c>, <c>BBModifyPosition</c> and the random-point reads the knock-up scripts feed them with.
/// The client registers the four move natives as bare returns, so their server bodies are not in the stock files: every parameter reading below is a
/// Reconstruction from the 56 + 10 + 3 shipped call sites, checked against the hand-written ports of the same scripts (Vayne's Tumble
/// and Condemn, Blitzcrank's pull and Power Fist, Lee Sin's dashes and kick, Janna's Howling Gale, Nidalee's Pounce). The motion itself
/// is the existing movement system's <see cref="ForcedMoveState"/>; <see cref="BbScriptMoves"/> starts, announces and ends it.
/// </summary>
internal sealed partial class BbNativeHandlers
{
    private static readonly HashSet<string> MovementBound = new(StringComparer.Ordinal)
    {
        "BBMove", "BBMoveAway", "BBMoveToUnit", "BBStopMove", "BBStopMoveBlock", "BBStartTrackingCollisions",
        "BBTeleportToPosition", "BBTeleportToKeyLocation", "BBModifyPosition",
        "BBGetRandomPointInAreaUnit", "BBGetRandomPointInAreaPosition", "BBIsPathable", "BBGetGroundHeight", "BBGetNearestPassablePosition",
    };

    private bool ExecuteMovement(BbCall call)
    {
        switch (call.Function)
        {
            case "BBMove": Move(call); return true;
            case "BBMoveAway": MoveAway(call); return true;
            case "BBMoveToUnit": MoveToUnit(call); return true;
            case "BBStopMove" or "BBStopMoveBlock":
                // The stop-move-block native takes Target alone; BBStopMove (a stub) the same. Reconstruction: both end the unit's
                // displacement where it stands.
                if (Unit(call, "TargetVar") is { } stopped) _host.Moves.Stop(stopped);
                return true;
            case "BBStartTrackingCollisions":
                // The native parses Target and Value and nothing else: the body is server-only.
                if (Unit(call, "TargetVar") is { } tracked) _host.Moves.SetCollisionTracking(tracked, Flag(call, "Value", false));
                return true;
            case "BBTeleportToPosition": TeleportToPosition(call); return true;
            case "BBTeleportToKeyLocation": TeleportToKeyLocation(call); return true;
            case "BBModifyPosition": ModifyPosition(call); return true;
            case "BBGetRandomPointInAreaUnit": RandomPointInArea(call, aroundUnit: true); return true;
            case "BBGetRandomPointInAreaPosition": RandomPointInArea(call, aroundUnit: false); return true;
            case "BBIsPathable": IsPathable(call); return true;
            case "BBGetGroundHeight": GetGroundHeight(call); return true;
            case "BBGetNearestPassablePosition": GetNearestPassablePosition(call); return true;
            default: return false;
        }
    }

    // ------------------------------------------------------------------------------------------------------------
    // Parameter helpers
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>The value of a variable parameter: <c>vars[XVarTable][XVar]</c> (the root scope when no table is named).</summary>
    private static object? TargetOf(BbCall call, string key) => call.Table(key + "Table", create: false)[call.Value(key)];

    private static Position2 PositionOf(object? value, string what) => value switch
    {
        Entity unit => unit.Position,
        BbTable point => BbSpellHost.Ground(point),
        _ => throw new BbRuntimeException($"{what} has no position"),
    };

    /// <summary>
    /// <c>MovementType</c>, <c>MovementOrdersType</c> and <c>MovementOrdersFacing</c>: an absent key reads the enum's first value
    /// (FURTHEST_WITHIN_RANGE, CANCEL_ORDER, FACE_MOVEMENT_DIRECTION), which 17 of the 56 <c>BBMove</c> sites rely on.
    /// </summary>
    private static (BbQueryMode Type, bool Postpone, bool Face) MoveOptions(BbCall call) =>
        (call.Value("MovementType") is double type ? (BbQueryMode)(int)type : BbQueryMode.FURTHEST_WITHIN_RANGE,
         call.Value("MovementOrdersType") is double order && (BbOrderMode)(int)order == BbOrderMode.POSTPONE_CURRENT_ORDER,
         !(call.Value("MovementOrdersFacing") is double facing && (BbFacing)(int)facing == BbFacing.KEEP_CURRENT_FACING));

    // ------------------------------------------------------------------------------------------------------------
    // BBMove, BBMoveAway, BBMoveToUnit
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// <c>BBMove</c>: <c>Unit</c> dashes toward <c>Target</c> (a point, or a unit) at <c>Speed</c> with the arc <c>Gravity</c>.
    /// <c>MoveBackBy</c> stops that far short of the target, <c>MovementType</c> picks the landing rule (see <see cref="BbScriptMoves.Start"/>),
    /// <c>MovementOrdersType</c> cancels or postpones the hero's order and <c>MovementOrdersFacing</c> turns the unit along the move or leaves its facing.
    /// <para>
    /// <c>IdealDistance</c> above 0 is the length <c>Speed</c> is given for: a move of another length scales its speed by requested / ideal, so it
    /// always lasts ideal / speed (<see cref="IdealSpeed"/>). Reconstruction (batch 659, the community report of 3 November 2026 with its
    /// formula, "extremely accurate across every forced movement order"): the client registers the native as a bare return, so the rule is read
    /// from the shipped call sites, where a cap (the reading before this batch) left the numbers dead. Broken Wings asks for at most 240 with 275
    /// and 375 (a cap never bound, and a strike at a close foe, 10 to 30 units, was a blink at 825), Fling's landing is 420 behind Singed with 420
    /// (a cap dropped the target 420 from where it stood, short of that point), Cataclysm leaps up to its 650 range with 700, the knock-ups that
    /// draw their bounce from a ring (Dragon Strike 50 to 100, Unstoppable Force 75 to 125, both with 100) fly for one fixed time, and Safeguard
    /// passes the gap between the bodies with the target's centre as its point, so the cap stopped Lee Sin a body short of the ward, inside
    /// the wall a ward behind one stands beyond (batch 659 report: "W on target close to wall fails"). A call that passes the move's own
    /// length (Tumble, Pounce's partners, Bandage Toss, the knock-ups whose ring equals it) keeps its speed. A sized move (an
    /// <c>IdealDistance</c> to a point) keeps the landing rule it had: the furthest walkable point, not a body-fitted placement.
    /// </para>
    /// </summary>
    private void Move(BbCall call)
    {
        var unit = Unit(call, "UnitVar") ?? throw new BbRuntimeException("BBMove has no unit");
        var targetValue = TargetOf(call, "TargetVar");
        var target = PositionOf(targetValue, "BBMove target");
        var origin = unit.Position;
        var dx = target.X - origin.X;
        var dz = target.Z - origin.Z;
        var distance = Math.Sqrt(dx * dx + dz * dz);
        var travel = Math.Max(0.0, distance - Math.Max(0.0, Sum(call, "MoveBackBy")));
        var ideal = Sum(call, "IdealDistance");
        var requested = distance <= 1e-9 ? origin : new Position2(origin.X + dx / distance * travel, origin.Z + dz / distance * travel);
        var (type, postpone, face) = MoveOptions(call);
        // NOT RETAIL parameter, for the scripts written for 1.0.0.150 (Lunge): a point MoveBackBy short of the target that is a wall or a building
        // is given up for the target's own point, instead of the last floor on the dasher's side. The speed keeps the time of the short travel.
        if (call.Value("Riot150TargetWhenBlocked") is true && type == BbQueryMode.FURTHEST_WITHIN_RANGE && travel > 0.0 && travel < distance &&
            !_host.Spells.Movement.IsLandingFloor(requested, unit))
            requested = target;
        var gravity = Sum(call, "Gravity");
        // A summoned unit of the caster's own side (a Dark Sphere under Scatter the Weak) keeps its ray: the body-fitted placement is for a body
        // pulled onto a point, and it sent the sphere up to 11 degrees off its path when that point had no room. Riot's 13 pushed spheres
        // (1.0.0.1501, CN replay ac137bec) all end on the ray, within 0.2 degree, at its furthest walkable point, 10 to 36 units from the wall.
        var ownPush = unit.UnitType is UnitType.Minion or UnitType.Monster && _host.HasFrame && _host.Frame.Caster is { } caster &&
                      !ReferenceEquals(caster, unit) && caster.Team == unit.Team;
        _host.Moves.Start(unit, requested, IdealSpeed(Sum(call, "Speed"), travel, ideal, gravity), gravity, type, postpone, face,
            fitBody: !(ideal > 0.0 && targetValue is not Entity) && !ownPush, sizedTravel: ideal > 0.0 && travel > 0.0 ? travel : 0.0,
            // NOT RETAIL parameter (Bladesurge): the seconds of travel the dash's packet starts ahead (VisionPackets.Dash, pathLead).
            pathLead: call.Value("Riot150PathLead") is double lead ? lead : 0.0);
    }

    /// <summary>
    /// The speed of a move of <paramref name="travel"/> units whose call gives <paramref name="speed"/> for <paramref name="ideal"/> units, both above 0
    /// (unchanged otherwise). A move with an arc, or one no longer than its ideal distance, is scaled by travel / ideal, so it lasts ideal / speed
    /// (see <see cref="Move"/>). A flat move longer than its ideal distance gets speed x (2 - ideal / travel).
    /// <para>
    /// 1.0.0.150 (20 December 2026), measured on Riot's own 1.0.0.150/151 servers (81 replays, the 0x61 speed against the dasher's mMoveSpeed of the
    /// 0xC1 replication before it): the dashes whose script passes the gap to the target as <c>IdealDistance</c> (<c>BBDistanceBetweenObjects</c>,
    /// the target's centre as the point) are sent at speed x (travel + both radii) / travel, which is speed x (2 - gap / travel). With the scripts'
    /// own speeds (1350 + move speed for Resonating Strike and Safeguard, 1400 + for Bladesurge, 1600 + for Shadow Dance and Lunar Rush, 1900 for
    /// Zenith Blade's 225-unit overshoot), travel x (sent / speed - 1) is 128-133 on champions (65 + 65), 107-114 on minions and 145-178 on the large
    /// monsters, flat over 200-900 units, for Lee Sin, Irelia, Akali, Diana and Leona; travel / ideal (our rule before) sent Lee Sin 3 687 for 238
    /// units where Riot sends about 2 600. A gap of 0 is no ideal distance: Riot sends the script's speed (Lee Sin 1 725 at 42 units).
    /// The moves whose ideal is not shorter than the travel keep a fixed time (Piercing Strike, ideal = travel + 25: 1 385 for 1 450 at 500 units;
    /// Valor: 0.15 s from 36 to 188 units), and so do the arcs, longer or not (Fling 0.37 s from 443 to 680 units with 420, Dragon Strike 0.31 s
    /// from 171 to 708 with 500). The result is a float32, as every number the natives read is (<see cref="Sum"/>).
    /// </para>
    /// </summary>
    internal static double IdealSpeed(double speed, double travel, double ideal, double gravity = 0.0)
    {
        if (!(ideal > 0.0) || !(travel > 0.0)) return speed;
        if (gravity == 0.0 && travel > ideal) return (float)(speed * (2.0 - ideal / travel));
        return (float)(speed * travel / ideal);
    }

    /// <summary>
    /// <c>BBMoveAway</c>: the knock-back. <c>Distance</c> is how far from <c>AwayFrom</c>'s centre (a point or a unit) the unit ends, and
    /// <c>IdealDistance</c> above 0 is the length <c>Speed</c> is given for (<see cref="IdealSpeed"/>, as in <see cref="Move"/>): it caps nothing.
    /// <para>
    /// Measured on Riot's 1.0.0.150/151/152 servers (22 December 2026, the 0x61 of the pushed unit against the caster's position in its 0xB2).
    /// The shipped calls add <c>BBDistanceBetweenObjects</c> (the gap between the two bodies) to a literal, so the push is the literal less both
    /// radii, and all of the literal less the centre distance once the bodies overlap. Maokai's Arcane Smash (225 + gap, IdealDistance 100 at 200; radius 80):
    /// a champion of 65 is pushed 80, one of 80 is pushed 65, a minion of 48 is pushed 97, and any unit closer than 145 ends 224-226 from his
    /// centre, 200 to 224 units for one on top of him; every one of 584 pushes lasts 0.5 s, whatever its length. Headbutt (700): 570 for a champion of 65, 555 for
    /// one of 80, 587 for a minion. Buster Shot (600/800/1000 + 5): 485, 685, 885. Powerball and Arctic Assault (225, 100): 95. Before this the
    /// call subtracted the gap from the travel and capped it at IdealDistance: 700, 605/805/1005 and 100.
    /// </para>
    /// <para>
    /// The travel is not cut off when the buff that started it ends (W25b checked this for Monsoon: <c>Distance</c> 1000 at speed 1200 is up to
    /// 0.83 s against the 0.75 s of the <c>MoveAway</c> stun). Neither the shipped scripts nor the client say it should be: <c>MoveAway.luaobj</c>
    /// and <c>Move.luaobj</c> have no time or duration parameter, the client's parser of the native is a data stub,
    /// and the one cap the scripts do use for a push shorter than its stun is <c>IdealDistance</c> (the 100 above).
    /// Monsoon passes <c>IdealDistance</c> 1000, equal to its distance, so it caps nothing; a push from point-blank outlasts its stun by about 0.08 s.
    /// </para>
    /// </summary>
    private void MoveAway(BbCall call)
    {
        var unit = Unit(call, "UnitVar") ?? throw new BbRuntimeException("BBMoveAway has no unit");
        var center = PositionOf(TargetOf(call, "AwayFromVar"), "BBMoveAway center");
        var dx = unit.Position.X - center.X;
        var dz = unit.Position.Z - center.Z;
        var current = Math.Sqrt(dx * dx + dz * dz);
        var travel = Sum(call, "Distance") - current;
        var ideal = Sum(call, "IdealDistance");
        if (travel <= 1e-9) return;
        // Reconstruction: a unit standing on the centre is pushed along its own facing.
        var (ux, uz) = current > 1e-6 ? (dx / current, dz / current) : (unit.Facing.X, unit.Facing.Z);
        var requested = new Position2(unit.Position.X + ux * travel, unit.Position.Z + uz * travel);
        var (type, postpone, face) = MoveOptions(call);
        var gravity = Sum(call, "Gravity");
        _host.Moves.Start(unit, requested, IdealSpeed(Sum(call, "Speed"), travel, ideal, gravity), gravity, type, postpone, face,
            sizedTravel: ideal > 0.0 ? travel : 0.0);
    }

    /// <summary>
    /// <c>BBMoveToUnit</c>: a dash that follows <c>Target</c> (Lee Sin's Resonating Strike): <c>MaxTrackDistance</c> is how far the
    /// target may get, <c>MoveBackBy</c> the distance kept from it, <c>TimeOverride</c> a time cap; <c>IdealDistance</c> sets the speed as in <see cref="IdealSpeed"/>.
    /// </summary>
    private void MoveToUnit(BbCall call)
    {
        var unit = Unit(call, "UnitVar") ?? throw new BbRuntimeException("BBMoveToUnit has no unit");
        if (Unit(call, "TargetVar") is not { } target) return;
        var postpone = call.Value("MovementOrdersType") is double order && (BbOrderMode)(int)order == BbOrderMode.POSTPONE_CURRENT_ORDER;
        // 1.0.0.150: the follow dash's speed takes the ideal distance the same way as BBMove (IdealSpeed), with the centre distance at the call as
        // its travel: Riot's Resonating Strike dashes (BlindMonkQTwoDash, the gap as IdealDistance) are sent at (1350 + move speed) x (travel + both
        // radii) / travel, 124-136 on champions; the follow itself still ends in contact. Paranoia names an IdealDistanceVar (DistanceCheck) its
        // script never sets, so its ideal is 0 and its speed the script's 1800, as Riot sent all 11 of its replayed dashes (119 to 1894 units).
        var gravity = Sum(call, "Gravity");
        var (fx, fz) = (target.Position.X - unit.Position.X, target.Position.Z - unit.Position.Z);
        var travel = Math.Max(0.0, Math.Sqrt(fx * fx + fz * fz) - Math.Max(0.0, Sum(call, "MoveBackBy")));
        _host.Moves.StartFollow(unit, target, IdealSpeed(Sum(call, "Speed"), travel, Sum(call, "IdealDistance"), gravity), gravity,
            Sum(call, "MaxTrackDistance"), Sum(call, "MoveBackBy"), Sum(call, "TimeOverride"), postpone, faceMovement: true);
    }

    // ------------------------------------------------------------------------------------------------------------
    // Teleports
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// <c>BBTeleportToPosition</c> (<c>Owner</c> and <c>CastPositionName</c>, the name of the script variable that
    /// holds the point; the body sets the actor's position through the client's position setter). The server corrects the landing the way every
    /// shipped teleport is corrected (Flash, Arcane Shift, Deceive) and sends the teleport packet.
    /// </summary>
    private void TeleportToPosition(BbCall call)
    {
        var unit = Unit(call, "OwnerVar") ?? throw new BbRuntimeException("BBTeleportToPosition has no unit");
        // Reconstruction: a corpse is not moved. Death retires a buff whose deactivation teleports its holder (DeceiveFade, the Hallucinate applicator),
        // and the hand-written Shaco stopped there for a dead hero ("without installing stealth or teleporting the dead unit").
        if (!unit.Alive) return;
        var name = call.Value("CastPositionName") as string ?? throw new BbRuntimeException("BBTeleportToPosition names no position variable");
        _host.Moves.Teleport(unit, PositionOf(call.Scope.Vars[name], "BBTeleportToPosition position"), correct: true);
    }

    /// <summary>
    /// <c>BBTeleportToKeyLocation</c> (<c>Owner</c>, <c>Team</c> and <c>Location</c>; the body looks the point up in
    /// the client's locations table and teleports the actor). Only <c>SPAWN_LOCATION</c> is used (Recall's landing, the disconnect
    /// buffs): the team's spawn point, <see cref="MapDefinitions.TeamSpawn"/>. Any other location raises.
    /// </summary>
    private void TeleportToKeyLocation(BbCall call)
    {
        var unit = Unit(call, "OwnerVar") ?? throw new BbRuntimeException("BBTeleportToKeyLocation has no unit");
        var location = call.Value("Location") is double number ? (BbSpawnLocation)(int)number : BbSpawnLocation.SPAWN_HQ;
        if (location != BbSpawnLocation.SPAWN_LOCATION) throw BbSpellHost.Unbound($"BBTeleportToKeyLocation {location}", "W22");
        if (call.Value("Team") is not double nativeTeam || !TeamMapping.TryFromNative((int)nativeTeam, out var team) || team == Team.Neutral)
            throw new BbRuntimeException("BBTeleportToKeyLocation names no playing team");
        _host.Moves.Teleport(unit, MapDefinitions.TeamSpawn(team), correct: false);
    }

    // ------------------------------------------------------------------------------------------------------------
    // Points
    // ------------------------------------------------------------------------------------------------------------

    /// <summary><c>BBModifyPosition</c>: the point in <c>Position</c> plus <c>(x, y, z)</c>, each read by the shared number getter.</summary>
    private void ModifyPosition(BbCall call)
    {
        var table = call.Table("PositionVarTable", create: false);
        var name = call.Value("PositionVar");
        if (table[name] is not BbTable point) throw new BbRuntimeException("BBModifyPosition names no position");
        table[name] = BbTable.Point(BbRuntimeNames.Number(point["x"]) + Sum(call, "x"),
            BbRuntimeNames.Number(point["y"]) + Sum(call, "y"), BbRuntimeNames.Number(point["z"]) + Sum(call, "z"));
    }

    /// <summary>
    /// <c>BBGetRandomPointInAreaUnit</c> / <c>BBGetRandomPointInAreaPosition</c>: a point of
    /// the ring between <c>InnerRadius</c> and <c>Radius</c> around the unit or the point, into <c>Result</c>. Both go through the shared
    /// <c>GetRandomAreaPoint</c>: it asserts <c>InnerRadius &lt;= Radius</c>, draws
    /// the radius first, the uniform draw = inner + (radius - inner) * U (uniform in the radius, not by area), then the
    /// angle, a uniform draw over 0 to 360 in degrees, and returns x = cx + r cos a, z = cz + r sin a. The knock-up bounces pass equal radii
    /// (a point on the circle); the Worm's geyser (25 to 100) and Shaco's Hallucinate (50 to 250) draw from a ring. The random stream is
    /// the server's (the match random); the angle is drawn here over the same full turn in radians.
    /// </summary>
    private void RandomPointInArea(BbCall call, bool aroundUnit)
    {
        var center = aroundUnit
            ? (Unit(call, "TargetVar") ?? throw new BbRuntimeException("BBGetRandomPointInAreaUnit has no unit")).Position
            : PositionOf(TargetOf(call, "PosVar"), "BBGetRandomPointInAreaPosition center");
        var outer = Math.Max(0.0, Sum(call, "Radius"));
        var inner = Math.Clamp(Sum(call, "InnerRadius"), 0.0, outer);
        var radius = Spells.Random.Uniform(inner, outer);
        var angle = Spells.Random.Uniform(0.0, 2.0 * Math.PI);
        StoreOut(call, "Result", _host.Point(new Position2(center.X + Math.Cos(angle) * radius, center.Z + Math.Sin(angle) * radius)));
    }

    /// <summary>
    /// <c>BBIsPathable</c> (<c>DestPos</c>, the output <c>Result</c>): the client answers from the navigation cell of
    /// the point, true when bit 1 of the cell flags is clear, which is the floor the per-frame movement gate accepts
    /// (<see cref="NavigationGrid.IsMovementWalkable"/>).
    /// </summary>
    private void IsPathable(BbCall call) =>
        StoreOut(call, "Result", Spells.Movement.Navigation.IsMovementWalkable(PositionOf(TargetOf(call, "DestPosVar"), "BBIsPathable")));

    /// <summary>
    /// <c>BBGetGroundHeight</c> (<c>QueryPos</c>, the output <c>GroundPos</c>): the query point with its height
    /// replaced by the ground height of the navigation grid (a point outside the grid keeps its own).
    /// </summary>
    private void GetGroundHeight(BbCall call) =>
        StoreOut(call, "GroundPos", _host.Point(PositionOf(TargetOf(call, "QueryPosVar"), "BBGetGroundHeight")));

    /// <summary>
    /// <c>BBGetNearestPassablePosition</c> (<c>Position</c>, <c>Owner</c>, the output <c>NewPosition</c>): the AI
    /// manager's search for the passable point nearest to the position for the unit's pathing radius. The server uses the placement
    /// search every shipped teleport already corrects its landing with (<see cref="NavigationGrid.ClosestSummonPlacement"/>).
    /// </summary>
    private void GetNearestPassablePosition(BbCall call)
    {
        var owner = Unit(call, "Owner") ?? throw new BbRuntimeException("BBGetNearestPassablePosition has no unit");
        var point = PositionOf(TargetOf(call, "PositionVar"), "BBGetNearestPassablePosition");
        StoreOut(call, "NewPosition", _host.Point(Spells.Movement.Navigation.ClosestSummonPlacement(point, Spells.Movement.MovementRadius(owner))));
    }
}

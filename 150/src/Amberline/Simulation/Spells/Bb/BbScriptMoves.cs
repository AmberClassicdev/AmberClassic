// NOT RETAIL: the 1.0.0.150 copy of host/src/Amberline/Simulation/Spells/Bb/BbScriptMoves.cs (Compile Remove in Amberline.csproj); the one
// change is PounceReachedTheMove (Nidalee and Riven, 1.0.0.141).
using Amberline.Core;
using Amberline.Scripting.BuildingBlocks.Runtime;
using Amberline.Simulation.Buffs;
using Amberline.Simulation.Movement;

namespace Amberline.Simulation.Spells.Bb;

/// <summary>One displacement a script started (<c>BBMove</c>, <c>BBMoveAway</c>, <c>BBMoveToUnit</c>).</summary>
internal sealed class BbScriptMove
{
    public required Entity Unit { get; init; }
    public required ForcedMoveState Move { get; init; }
    /// <summary>Where the unit stood when the move began: with <see cref="ForcedMoveState.Destination"/>, the heading its contacts are read along.</summary>
    public Position2 Origin { get; init; }
    /// <summary>
    /// The script buff of the moved unit whose hook started the move: its <c>BuffOnMove*</c> hooks run when the move is over. Null when a spell's
    /// own hook started it (<c>BBMove</c> in a <c>SelfExecute</c>): the unit's script buffs that have the hooks are told then.
    /// </summary>
    public BbBuffInstance? Buff { get; init; }
    /// <summary>
    /// The script buffs the unit already held when a spell's own hook (no buff) started the move: the buffs it holds beyond these when the move is over
    /// (the one the same hook added after the <c>BBMove</c>) get the <c>BuffOnMove*</c> hooks. Null when a buff started the move.
    /// </summary>
    public HashSet<BbBuffInstance>? HeldBefore { get; init; }
    /// <summary><c>POSTPONE_CURRENT_ORDER</c>: the hero order to hand back after the move.</summary>
    public VayneTumbleOrderIntent? Postponed { get; init; }
    /// <summary>The units this move has already reported as hit (<c>BuffOnCollision</c> runs once per unit and move).</summary>
    public HashSet<uint> Collided { get; } = new();
}

/// <summary>
/// The scripted displacements of one champion's script engine. The movement system owns the motion (<see cref="ForcedMoveState"/>,
/// <c>MovementSystem.StartForcedMove</c>, the 0x67 dash packet through <c>ISpellEffectSink.SendDash</c>); this class is what the
/// hand-written champions each repeat around it: it picks the landing, starts the move, announces it, notices when it is over
/// (arrived, stopped short, replaced, or the unit died), releases the movement system and runs the hooks of the script buff that
/// started it (<c>BuffOnMoveSuccess</c>, <c>BuffOnMoveFailure</c>, <c>BuffOnCollisionTerrain</c>, <c>BuffOnMoveEnd</c>).
/// <para>
/// Reconstruction: the client registers <c>BBMove</c> and its siblings as bare returns, so what the server
/// does with Speed, Gravity, IdealDistance, MoveBackBy, MovementType and the order flags is read from the 56 shipped call sites and
/// from what the hand-written ports of the same scripts already established in playtests (docs/scripting/building-blocks-engine.md,
/// "Movement natives"). The hook names and their order exist only in the scripts (the client has none of them): success or failure
/// first, then the end hook, because <c>BlindMonkQTwoDash</c> and <c>AkaliShadowDanceKick</c> deal their landing damage in
/// <c>BuffOnMoveSuccess</c> and remove their buff in <c>BuffOnMoveEnd</c>.
/// </para>
/// </summary>
internal sealed class BbScriptMoves
{
    // One 30 Hz step: how far a trip-sized buff and the move it started may round their ends apart at tick quantisation.
    private const double TripStep = 1.0 / 30.0;

    /// <summary>Reconstruction: retail's rule for a postponed hero order is not recovered; this is how long it waits for the hero to be able to walk again before it is dropped.</summary>
    private const double ResumeWindow = 5.0;

    /// <summary>
    /// Reconstruction (batches 222 and 241): a script move has no duration in retail (a dash ends at its destination, the first wall or when the
    /// unit dies; a follow by contact, target loss or track distance). <see cref="ForcedMoveState"/> carries a timer, which the lifecycle
    /// monitor requires to be finite, so a move gets this safety stop past its trip; a dash, whose speed is positive, reaches its end long
    /// before. Retail's rule for a move that can never end is not recovered.
    /// </summary>
    private const double FollowSafetyStop = 60.0;

    private readonly BbSpellHost _host;
    private readonly List<BbScriptMove> _moves = new();
    private readonly HashSet<Entity> _tracking = new(ReferenceEqualityComparer.Instance);
    private readonly List<(Entity Unit, VayneTumbleOrderIntent Order, double Until)> _resumes = new();

    public BbScriptMoves(BbSpellHost host) => _host = host;

    /// <summary>The displacements this engine is following (a check reads it).</summary>
    public IReadOnlyList<BbScriptMove> Active => _moves;

    /// <summary><c>BBStartTrackingCollisions</c> (Target and Value; the body is server-only).</summary>
    public void SetCollisionTracking(Entity unit, bool on)
    {
        if (on) _tracking.Add(unit);
        else _tracking.Remove(unit);
    }

    // ------------------------------------------------------------------------------------------------------------
    // Starting
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// A dash to <paramref name="requested"/>. <c>FURTHEST_WITHIN_RANGE</c> lands on the furthest walkable point of the ray (terrain may be
    /// crossed, <see cref="MovementSystem.FurthestWalkableLanding"/>); <c>FIRST_COLLISION_HIT</c> and <c>FIRST_WALL_HIT</c> stop at the first
    /// wall or static body (<c>ForcedMoveState.FirstCollision</c>). Returns the move, or null when nothing can move (a dead or immovable unit, no speed).
    /// </summary>
    public ForcedMoveState? Start(Entity unit, Position2 requested, double speed, double gravity, BbQueryMode type, bool postpone,
        bool faceMovement, bool fitBody = false, double sizedTravel = 0.0, double pathLead = 0.0)
    {
        var firstCollision = type is BbQueryMode.FIRST_COLLISION_HIT or BbQueryMode.FIRST_WALL_HIT;
        if (!firstCollision && type != BbQueryMode.FURTHEST_WITHIN_RANGE)
            throw BbSpellHost.Unbound($"a move with MovementType {type}", "W22");
        if (!unit.Alive || !(speed > 0.0) || !double.IsFinite(speed)) return null;
        if (IsImmovable(unit)) return null;
        var spells = _host.Spells;
        var movement = spells.Movement;
        // Batch 460: a held unit (Dominion's setup) dashes no farther than the edge of its hold (MovementSystem.HeldInside).
        requested = movement.HeldInside(unit, requested);
        var origin = unit.Position;
        var destination = firstCollision ? requested : movement.FurthestWalkableLanding(origin, requested, unit, dash: true);
        // Owner decision B3 #3 (26 September 2026, "a pulled body never lands in a wall"), kept from the hand-written Rocket Grab: a move to a
        // given point (no IdealDistance cap: a pull onto the puller's centre) whose ray has no body-clear floor, the shared landing falls back
        // to the raw point. Blitzcrank standing in a walkable notch 0.8 units from terrain made that point one the victim's body does not fit
        // (clearance 0.8 against 42.1), so the victim lands on the nearest placement that fits, as the hand-written pull did.
        if (!firstCollision && fitBody)
        {
            var radius = movement.MovementRadius(unit);
            if (movement.Navigation.PointClearance(destination) < radius + 4.0)
                destination = movement.Navigation.ClosestSummonPlacement(requested, radius);
        }
        // 1.0.0.150 (20 December 2026): a sized move (BBMove with IdealDistance, its speed already scaled to the requested travel) that the landing
        // rule cuts short keeps the time of the requested travel: its speed scales by landing / requested. Riot's 150/151 replays, Power Fist's
        // knock-up (PowerFistSlow: Speed 90, IdealDistance 80, a ring of 80): 180 of 231 at 70-80 units and 88-91 speed, the ones a wall cut
        // short at 27-60 units with 32.8-72.7 speed (1.13-1.2 x the length). Ours kept 90 for any landing. A landing within 5 % of the request
        // (the lattice's own rounding) keeps the speed.
        if (!firstCollision && sizedTravel > 0.0)
        {
            var landed = BbSpellHost.Distance(origin, destination);
            if (landed > 1e-9 && landed < sizedTravel * 0.95) speed = (float)(speed * landed / sizedTravel);
        }
        // Batch 916: the client draws no dash along (or too close to) a lattice row or column (MovementSystem.OffClientAxis); its end goes across
        // the axis far enough for the client to draw it. A first-collision move is stepped only when its whole ray is clear: one a wall cuts short
        // keeps its ray (a stepped request would turn the wall stop into an arrival), so its landing can still lie on an axis.
        var stepped = movement.OffClientAxis(origin, destination, speed);
        if (stepped != destination && (!firstCollision || movement.FirstCollisionDashLanding(origin, destination, speed,
                BbSpellHost.Distance(origin, destination) / speed + FollowSafetyStop, unit) == destination))
            destination = stepped;
        var length = BbSpellHost.Distance(origin, destination);
        // The step off the axis lengthens a sized move of a few units by half: it keeps the time of the requested travel too. Riot's close To the
        // Skies!, a move of about 5, lands with the long ones (63 landings, 0.39 to 0.53 s after the cast).
        if (!firstCollision && sizedTravel > 0.0 && length > sizedTravel * 1.05) speed = (float)(speed * length / sizedTravel);
        var (source, effect) = Origin(unit);
        // An update hook that repeats a move sends every repeat, a move to the endpoint the unit already dashes to included. Riot's 151 replays,
        // SkarnerImpale with Skarner standing still: a 0x61 on the victim at each of his 0.26 s passes, each at 2.6 x the distance left (600, 105,
        // 39, 17, 11, 6). The 1.0.0.132 line sends one only (batch 371, owner finding 107): its hooks ran 30 times a second.
        if (length <= 1e-9)
            return Track(unit, InstantMove(destination, speed, source, effect), null, null);

        var trip = length / speed;
        var duration = trip + FollowSafetyStop;
        var announced = firstCollision ? movement.FirstCollisionDashLanding(origin, destination, speed, duration, unit) : destination;
        var postponed = postpone && unit.UnitType == UnitType.Hero ? PostponedHeroOrders.Capture(unit) : null;
        var move = new ForcedMoveState(destination, speed, duration, source, effect, firstCollision);
        if (faceMovement) Geometry.FaceTowards(unit, announced);
        Supersede(unit);
        if (!postpone) DropSwing(unit);
        movement.StartForcedMove(unit.NetId, move, cancelOrder: true);
        if (spells.Effects.IsReferenceReady(unit))
            spells.Effects.SendDash(unit, origin, announced, speed, gravity, spells.World.Clock.SyncId(), keepFacing: !faceMovement,
                pathLead: pathLead * speed);
        return Track(unit, move, RunningBuffOf(unit), postponed, trip);
    }

    /// <summary>
    /// 1.0.0.150: a unit whose script holds <c>SetImmovable</c> (the Crystal Scar guardians, the Baron, Vilemaw) takes no script move. The guardian has
    /// no other protection: it carries no ResistantSkin and is not a turret for the scripts. Riot's 0x61 traffic (129 replays, 1.0.0.144 to 154) moves the
    /// camp monsters 297 times and none of these three (83 Barons, 3 Vilemaws, 5 guardians).
    /// </summary>
    private static bool IsImmovable(Entity unit) => unit.AnyBuffOrStatus(buff => buff.Payload.Immovable);

    /// <summary>
    /// <c>BBMoveToUnit</c>: a dash that follows a moving unit (the 0x67 follow form: target, track distance, arrival distance). The
    /// move ends when the unit is in contact with its target, or when the target dies or leaves the track distance.
    /// </summary>
    public ForcedMoveState? StartFollow(Entity unit, Entity target, double speed, double gravity, double maxTrackDistance, double moveBackBy,
        double timeOverride, bool postpone, bool faceMovement)
    {
        if (!unit.Alive || !target.Alive || !(speed > 0.0) || !double.IsFinite(speed)) return null;
        if (IsImmovable(unit)) return null;
        var spells = _host.Spells;
        var movement = spells.Movement;
        var origin = unit.Position;
        // Reconstruction: BBMoveToUnit exposes no numeric arrival radius (IdealDistance is the distance at the time of the call in the
        // one shipped use that sets it); the move ends in contact, the same body shell the follow solver uses.
        // 1.0.0.150: Riot's follow dashes carry the script's MoveBackBy alone as their back distance (0 for Paranoia, Twisted Advance and
        // Resonating Strike) and end on the followed unit (FollowDashArrival).
        var arrival = movement.Settings.FollowDashEndsInContact
            ? Math.Max(0.0, unit.Radius) + Math.Max(0.0, target.Radius) + movement.Settings.Collision.SkinHighCollider + Math.Max(0.0, moveBackBy)
            : Math.Max(0.0, moveBackBy);
        var dx = target.Position.X - origin.X;
        var dz = target.Position.Z - origin.Z;
        var distance = Math.Sqrt(dx * dx + dz * dz);
        var destination = distance <= arrival + 1e-9
            ? origin
            : movement.ClientAnchor(new Position2(target.Position.X - dx / distance * arrival, target.Position.Z - dz / distance * arrival));
        var track = maxTrackDistance > 0.0 ? maxTrackDistance : double.PositiveInfinity;
        // Batch 222 (item 4): a script move has no duration in retail. A follow ends by contact, target loss or its track distance; the safety stop
        // below only catches a follow that can never end (Reconstruction).
        var remaining = timeOverride > 0.0 ? timeOverride : FollowSafetyStop;
        var (source, effect) = Origin(unit);
        var move = new ForcedMoveState(destination, speed, remaining, source, effect, firstCollision: false, target.NetId, track);
        move.DashFollowBackDistance = arrival;
        var postponed = postpone && unit.UnitType == UnitType.Hero ? PostponedHeroOrders.Capture(unit) : null;
        if (faceMovement) Geometry.FaceTowards(unit, target.Position);
        Supersede(unit);
        if (!postpone) DropSwing(unit);
        movement.StartForcedMove(unit.NetId, move, cancelOrder: true);
        if (spells.Effects.IsReferenceReady(unit))
            spells.Effects.SendDash(unit, origin, move.Destination, speed, gravity, spells.World.Clock.SyncId(), followNetId: target.NetId,
                followDistance: double.IsFinite(track) ? track : 0.0, followBackDistance: arrival, keepFacing: !faceMovement);
        return Track(unit, move, RunningBuffOf(unit), postponed);
    }

    /// <summary>
    /// Batch 899 (owner, 19 November 2026: "Fizz Q sometimes doesn't put him inside of an animation, making him run instead"): a CANCEL_ORDER
    /// move cancels the unit's order, and with it the swing still in its windup, before the dash goes out. Left to run, that swing was dropped
    /// later in the dash (Fizz's Urchin Strike orders AI_ATTACKTO on a champion, and the chase dropped the swing on the minion Fizz was hitting),
    /// and its 0x39 came after the script's clip: the client (132 the client, 126
    /// The client) stops the unit's current animation for a swing whose own animation plays and has not cast, whatever the flags,
    /// so the dash ran on in the run pose. Told before the dash, the stop ends the swing's clip and the script's clip plays after it.
    /// The client still plays a swing under an instacast (<c>ProtocolSpellEffectSink.SendCast</c>), so only a swing it plays is told.
    /// Reconstruction: what the retail server does with a swing under a CANCEL_ORDER move is server code; POSTPONE_CURRENT_ORDER keeps it.
    /// A swing the client plays is left alone, as before, once a clip has reached the client after its 0x0D (the script played its clip before
    /// its move: Headbutt's Spell2, Feint's Spell3, Shadow Dance's Spell4): a stop now would cut that clip instead.
    /// </summary>
    private void DropSwing(Entity unit)
    {
        if (unit.ClientSwingMissileNetId != 0 && unit.AnimationSerial != unit.ClientSwingAnimationSerial) return;
        var spells = _host.Spells;
        spells.Combat.InterruptBasicAttack(unit);
        if (unit.ClientSwingDropped && spells.Effects.IsReferenceReady(unit)) spells.Effects.SendStopAttack(unit);
    }

    private (uint Source, string Effect) Origin(Entity unit)
    {
        var frame = _host.HasFrame ? _host.Frame : null;
        // The caster of the running chain started it (RocketGrab2's pull is Blitzcrank's), else the mover itself; the effect is the
        // running script's name so the replication layer's per-effect rules (the Lee Sin follow dash) apply to a scripted move too.
        return ((frame?.Caster ?? frame?.Owner ?? unit).NetId, string.IsNullOrWhiteSpace(frame?.ScriptName) ? "BBMove" : frame!.ScriptName);
    }

    private BbBuffInstance? RunningBuffOf(Entity unit) =>
        _host.HasFrame && _host.Frame.Buff is { } running && ReferenceEquals(running.Owner, unit) ? running : null;

    private static ForcedMoveState InstantMove(Position2 destination, double speed, uint source, string effect)
    {
        // Already there: nothing to move or announce, the hooks still run (a pull onto the puller's own spot ends at once).
        var move = new ForcedMoveState(destination, speed, 0.0, source, effect) { Completed = true, Succeeded = true };
        return move;
    }

    private ForcedMoveState Track(Entity unit, ForcedMoveState move, BbBuffInstance? buff, VayneTumbleOrderIntent? postponed, double? trip = null)
    {
        buff ??= RunningBuffOf(unit);
        // Reconstruction: the buff that started a dash can be sized to the trip (Malphite's UFSlash: distance over speed), so it ends with the
        // move. The move ticks in steps and ends on the step that reaches its destination, up to one step after the trip time, and a buff that
        // ran out first took its BuffOnMoveSuccess with it (the Unstoppable Force never landed). Which of the two retail ended first on the same
        // server frame is not recovered; a trip-sized buff lives one step past the trip so the move's hooks run. A buff the script made
        // shorter than that keeps its life, as in retail (Power Fist's 0.5 s lock over a 0.9 s knock-up ends at 0.5 s and the unit goes on flying).
        // A buff a BuffOnAllowAdd cut on its way in is not trip-sized any more (batch 296): Fling's 0.447 s stun under Insanity Potion's 0.9
        // lands at 0.403, inside one step of the 0.42 s trip, and was stretched back to 0.453, the length it had without the potion.
        // Batch 349: a move the buff's own update hook issues is not the dash the buff was sized to. SkarnerImpale's BuffOnUpdateActions drags the
        // victim every update at 2.6 x the distance, a trip of 1 / 2.6 s whatever the distance, so the impale's remaining time met the trip window on
        // every update once it fell to 0.385 s and was stretched again: the 1.5 s SuppressionDuration never ran out.
        if (buff is not null && !buff.Shortened && trip is { } time && !move.Completed && buff.State.ExpiresAt < time + TripStep &&
            buff.State.ExpiresAt >= time - TripStep && !(_host.HasFrame && _host.Frame.Hook == "BuffOnUpdateActions"))
            buff.State.ExpiresAt = time + TripStep;
        _moves.Add(new BbScriptMove
        {
            Unit = unit, Move = move, Buff = buff, Postponed = postponed, Origin = unit.Position,
            // The buffs the unit held before the running hook: a buff the same hook added before its BBMove (Riven's Broken Wings adds RivenTriCleaveDamage, then moves)
            // is as fresh as one added after it (LifeTime 0, no update has run), so it is not "held" and hears the move too.
            // Not conditioned on the move having a length: a request the landing search brings back to the origin (Broken Wings
            // aimed into a wall the dash cannot pass) is still a move that ended, and the buffs the hook added are still the ones
            // whose BuffOnMoveSuccess draws the ground effect and whose BuffOnMoveEnd retires the clip. Without this the wall case
            // ran no hook at all, so the detonate was never drawn (owner finding 16, 20 October 2026: "near a wall the ground effect
            // is sometimes dropped").
            HeldBefore = buff is null ? _host.Buffs.OfUnit(unit).Where(item => item.LifeTime > 0.0).ToHashSet() : null,
        });
        return move;
    }

    /// <summary>A new move replaces the unit's current one: the old one is over, and failed.</summary>
    private void Supersede(Entity unit)
    {
        foreach (var old in _moves.Where(item => ReferenceEquals(item.Unit, unit)).ToArray())
        {
            _moves.Remove(old);
            old.Move.Completed = true;
            old.Move.Succeeded = false;
            Finish(old, attached: false);
        }
    }

    // ------------------------------------------------------------------------------------------------------------
    // Teleports
    // ------------------------------------------------------------------------------------------------------------

    /// <summary>
    /// <c>BBTeleportToPosition</c> / <c>BBTeleportToKeyLocation</c>: the unit appears at the point at once (the client body
    /// sets the actor's position; the server sends the teleport packet with the next teleport id). A requested point is corrected the way
    /// every shipped teleport (Flash, Arcane Shift, Shaco's Deceive) already is: <see cref="SpellSystem.CorrectTeleportDestination"/>.
    /// A move inside <c>ClientTeleportDeadband</c> is staged through an intermediate point and takes two teleport ids
    /// (<see cref="SpellSystem.ShortTeleportStaging"/>).
    /// </summary>
    public void Teleport(Entity unit, Position2 requested, bool correct)
    {
        var spells = _host.Spells;
        var launch = unit.Position;
        var landing = correct ? spells.CorrectTeleportDestination(unit, requested) : spells.Movement.ClientAnchor(requested);
        unit.ForcedMove = null;
        unit.Position = landing;
        unit.ForcedMoveGrace = 0.5;
        unit.Waypoints.Clear();
        unit.Target = null;
        unit.AttackTarget = null;
        unit.AnchorPath = [landing];
        unit.LastAnchorTime = spells.CurrentTime;
        spells.Movement.Teleported(unit);
        var staging = spells.ShortTeleportStaging(unit, launch, landing);
        unit.TeleportId = unchecked((byte)(unit.TeleportId + (staging is null ? 1 : 2)));
        if (spells.Effects.IsReferenceReady(unit))
            spells.Effects.SendTeleport(unit, landing, unit.TeleportId, spells.World.Clock.SyncId(), staging);
    }

    // ------------------------------------------------------------------------------------------------------------
    // Stopping and following up
    // ------------------------------------------------------------------------------------------------------------

    /// <summary><c>BBStopMove</c> / <c>BBStopMoveBlock</c>: the unit's displacement ends where it stands (a failed move).</summary>
    public void Stop(Entity unit)
    {
        var tracked = false;
        foreach (var entry in _moves.Where(item => ReferenceEquals(item.Unit, unit)))
        {
            tracked = true;
            entry.Move.Completed = true;
            entry.Move.Succeeded = false;
        }
        if (tracked || unit.ForcedMove is null) return;
        // A displacement another service started: release it and tell the client to stand.
        unit.ForcedMove = null;
        var spells = _host.Spells;
        // The stand is a one-point path, installed on receipt (the client's follow-path routine): seated on its anchor at once.
        if (unit.Alive && spells.Effects.IsReferenceReady(unit))
            spells.Effects.SendWaypoints(unit, spells.Movement.InstallStop(unit), spells.World.Clock.SyncId());
    }

    /// <summary>
    /// Batch 892: a death ends the unit's displacements as failed moves, and their <c>BuffOnMoveFailure</c> hooks run at once, as cleanup,
    /// while the buffs that started them are still on the corpse. The death's buff clear comes after, and <see cref="Tick"/> would only find
    /// buffs that are gone. Fizz's hop holds <c>FizzJumpBuffer</c> in the E slot and only its <c>BuffOnMoveFailure</c> puts <c>FizzJump</c>
    /// back, so a death in the hop left him the buffer spell for the rest of the game.
    /// <para>
    /// NOT RETAIL (owner decision, 18 November 2026): a champion who dies mid-dash deals no landing damage. So <c>BuffOnMoveEnd</c> does not run
    /// (Gragas's Body Slam lands there), and while the failure hook runs (<see cref="BbSpellHost.DeathCleanup"/>) its damage, its spell casts and
    /// its buff adds on other units are dropped (Riven's <c>RivenTriCleaveDamage</c>, Ahri's <c>AhriTumbleKick</c>). Retail's order at a death is
    /// not recovered (the move's stop callback is server code). The hook still writes the corpse's own slots, cooldowns, statuses and buffs.
    /// </para>
    /// </summary>
    public void EndForDeath(Entity unit)
    {
        var entries = _moves.Where(item => ReferenceEquals(item.Unit, unit)).ToArray();
        if (entries.Length == 0) return;
        _host.DeathCleanup = true;
        try
        {
            foreach (var entry in entries)
            {
                if (!_moves.Remove(entry)) continue;
                entry.Move.Completed = true;
                entry.Move.Succeeded = false;
                Finish(entry, attached: false, death: true);
            }
        }
        finally { _host.DeathCleanup = false; }
    }

    /// <summary>
    /// Once per spell step (<c>IChampionSpellModule.TickSharedProjectilePhase</c>, after the movement phase of the step): finishes the
    /// displacements that are over and hands postponed hero orders back.
    /// </summary>
    public void Tick()
    {
        if (_moves.Count > 0)
        {
            foreach (var entry in _moves.ToArray())
                if (entry.Buff is { } buff && entry.Unit.Alive && _tracking.Contains(entry.Unit) &&
                    buff.Script.Event("BuffOnCollision") is not null && ReferenceEquals(entry.Unit.ForcedMove, entry.Move))
                    ReportCollisions(entry, buff);
            foreach (var entry in _moves.ToArray())
            {
                var attached = ReferenceEquals(entry.Unit.ForcedMove, entry.Move);
                if (attached && !entry.Move.Completed && entry.Unit.Alive) continue;
                // A hook of an earlier entry may already have ended this one (a new move superseded it).
                if (_moves.Remove(entry)) Finish(entry, attached);
            }
        }
        if (_resumes.Count > 0) ResumeOrders();
    }

    /// <summary>
    /// <c>BuffOnCollision</c> of a tracking script (<c>BBStartTrackingCollisions</c>): every unit whose body the moving unit touches, once
    /// per move (Renekton's, Shen's, Gragas's and Tryndamere's dashes strike what they pass). Reconstruction: the hook exists only in the
    /// scripts; the contact test is the sum of the two movement radii at the end of the step, as the client's actor collision pairs them.
    /// Reconstruction (batch 728, "Gragas E sometimes does not dash"): a body in contact counts only while the move carries the unit toward it
    /// (the contact closes: the other's centre lies ahead of the line through the unit across its heading). Heroes move at 20 Hz against the 30 Hz
    /// step, so in one step in three after a cast the test met the unit where it started, and a unit touching Gragas's side or back (a minion he
    /// was fighting) stopped Body Slam before it moved; in the other steps the first frame had carried him off it.
    /// Reconstruction (Tryndamere, 19 October 2026): only units of another team are reported. Four of the five shipped scripts with the hook (Renekton's two
    /// dashes, Shen's and Gragas's) open with <c>CO_DIFFERENT_TEAM</c>, and Spinning Slash's does not: with allies reported its dash would damage them and give
    /// Tryndamere rage for each, which no retail description of the spell has.
    /// </summary>
    private void ReportCollisions(BbScriptMove entry, BbBuffInstance buff)
    {
        var unit = entry.Unit;
        var headingX = entry.Move.Destination.X - entry.Origin.X;
        var headingZ = entry.Move.Destination.Z - entry.Origin.Z;
        foreach (var other in _host.Spells.World.Entities.Values.ToArray())
        {
            if (ReferenceEquals(other, unit) || other.Team == unit.Team || !other.Alive || other.IsWard || other.Radius <= 0.0 ||
                other.UnitType is not (UnitType.Hero or UnitType.Minion or UnitType.Monster or UnitType.Turret or UnitType.Structure)) continue;
            if (BbSpellHost.Distance(unit.Position, other.Position) > unit.Radius + other.Radius) continue;
            if ((other.Position.X - unit.Position.X) * headingX + (other.Position.Z - unit.Position.Z) * headingZ <= 0.0) continue;
            if (entry.Collided.Add(other.NetId)) _host.Router.RunCollision(buff, other);
        }
    }

    private void Finish(BbScriptMove entry, bool attached, bool death = false)
    {
        var unit = entry.Unit;
        var move = entry.Move;
        var spells = _host.Spells;
        // Reconstruction (batch 275): a first-collision move stopped short by a static body completed its path, so a unit that does not track
        // collisions hears BuffOnMoveSuccess (the shipped Poppy push tests the distance itself); a tracking unit keeps the terrain event below.
        var success = move.Completed && (move.Succeeded || (move.StoppedShort && !_tracking.Contains(unit)));
        // A move that stopped short of its request by a wall: only a unit whose script tracks collisions (Condemn) is told.
        var terrain = move.Completed && !move.Succeeded && move.FirstCollision && _tracking.Contains(unit);
        if (attached)
        {
            unit.ForcedMove = null;
            // A dash that ends where its packet said is not followed by a stop (20 December 2026, owner: "the jump animations look a bit
            // jerky"). The client seats the unit on the dash's end by itself, and Riot's 1.0.0.150/151 servers send no one-point 0x5E at a
            // landing (about 6 % of 9,800 hero dashes in the replays have one within 0.1 s, against every one of ours). The server runs a
            // move from the step it starts in and the client from the packet's arrival, so this stop could reach the client before its own
            // landing and drop the unit out of the end of its arc (Kha'Zix's Leap: 0.03 s early). The server still stops the unit
            // (InstallStop); a landing off the announced end (a wall, a follow) keeps its stop.
            // A dash crosses terrain and building stamps, so one a script cuts on its way (BBStopMove: Body Slam on contact) can end inside one:
            // a champion cut over a nexus stayed in it. The unit goes to the nearest point it fits, the rule of a follow's terminal and of every
            // teleport. An end on floor is unchanged.
            if (unit.Alive && !move.Succeeded) unit.Position = spells.Movement.FollowingLanding(unit, unit.Position);
            if (unit.Alive && spells.Effects.IsReferenceReady(unit))
            {
                // A lane minion decides again when its displacement's status ends, which can be inside the dash (MinionAiSystem.ControlOwnsMovement),
                // so it may already carry its lane route here. The stop drops the route: it is saved first, as under every other control, and the
                // minion's next step walks it again. Unsaved, the minion took its lane for finished and stood in the middle of it.
                unit.RetainLaneRouteForControl();
                var stop = spells.Movement.InstallStop(unit);
                if (!LandsOnAnnouncedEnd(unit, move)) spells.Effects.SendWaypoints(unit, stop, spells.World.Clock.SyncId());
            }
        }
        if (entry.Buff is { } buff) _host.Router.RunMoveHooks(buff, success, terrain, endHook: !death);
        else if (entry.HeldBefore is { } held)
        {
            // A move a spell's own hook started (Amumu's Bandage Toss moves the caster and adds the buff after it; Tristana's Rocket Jump, Pantheon's
            // leap, Riven's Feint, Ashe's hawk and Alistar's Headbutt do the same): its BuffOnMove* hooks belong to the script buffs the hook left on
            // the unit, which retail's buff manager walks when the move is over. Reconstruction: only the buffs added since the move began, so a
            // long-lived buff of the unit does not hear a move it had nothing to do with.
            foreach (var added in _host.Buffs.OfUnit(unit).Where(item => !held.Contains(item) &&
                         (item.Script.Event("BuffOnMoveSuccess") is not null || item.Script.Event("BuffOnMoveFailure") is not null ||
                          item.Script.Event("BuffOnMoveEnd") is not null)))
                _host.Router.RunMoveHooks(added, success, terrain, endHook: !death);
        }
        // A hero's action word keeps the move and attack bits cleared while a displacement runs (HeroStatsService.Snapshot), and the lock
        // buff of a knock-up ends before the move does (PowerFistSlow: 0.5 s against about 0.9 s). The landing publishes it at once, after
        // the end hooks (the pull's buff leaves in them), instead of leaving the hero stuck until the periodic refresh (playtest #5,
        // 25 September 2026: the hand-written Power Fist did the same). Heroes only: a minion's stat template would reset its health.
        if (attached && unit.Alive && unit.UnitType == UnitType.Hero && spells.Effects.IsReferenceReady(unit)) spells.Effects.SendStats(unit);
        // The hero walks on with the order the move postponed, unless it ended by a wall the script reacts to or the player ordered anew.
        if (attached && unit.Alive && !terrain && entry.Postponed is { } order && !PounceReachedTheMove(entry, order))
            _resumes.Add((unit, order, spells.CurrentTime + ResumeWindow));
    }

    /// <summary>
    /// NOT RETAIL (1.0.0.150 copy of this file; host/ keeps the 1.0.0.132 rule). Patch notes V1.0.0.141 (League of Legends wiki), Nidalee's Pounce:
    /// "If Pounce's movement extends past Nidalee's current movement order location, that order will be cancelled; she will no longer automatically
    /// walk backwards to that point." A move order whose point lies along the leap, between where she started and where she landed, is not handed
    /// back. Read as: the point's distance along the leap's direction is from 0 to the leap's length (this file's reading of "extends past").
    /// The same notes say it of Riven's Broken Wings word for word ("If Broken Wings' movement extends past Riven's current movement order
    /// location, that order will be cancelled"): its three moves are the only ones of Riven's that postpone the order (RivenTriCleave.luaobj,
    /// from the spell's own hook, so no buff; Valor cancels it). Only those two; every other dash keeps its order.
    /// </summary>
    private static bool PounceReachedTheMove(BbScriptMove entry, VayneTumbleOrderIntent order)
    {
        var pounce = string.Equals(entry.Buff?.Name, "Pounce", StringComparison.OrdinalIgnoreCase);
        var brokenWings = entry.Buff is null && string.Equals(entry.Unit.ChampionName, "Riven", StringComparison.OrdinalIgnoreCase);
        if (order.Kind != VayneTumbleOrderKind.Move || !(pounce || brokenWings)) return false;
        var landed = entry.Unit.Position;
        double dx = landed.X - entry.Origin.X, dz = landed.Z - entry.Origin.Z;
        var length = Math.Sqrt(dx * dx + dz * dz);
        if (length < 1e-6) return false;
        var along = ((order.Destination.X - entry.Origin.X) * dx + (order.Destination.Z - entry.Origin.Z) * dz) / length;
        return along >= 0.0 && along <= length;
    }

    /// <summary>The unit stands on the end its dash packet announced (within the client's 2-unit waypoint grid diagonal).</summary>
    private static bool LandsOnAnnouncedEnd(Entity unit, ForcedMoveState move) =>
        move.Completed && move.AnnouncedEnd is { } end && BbSpellHost.Distance(unit.Position, end) <= LandingTolerance;

    private const double LandingTolerance = 2.9;

    private void ResumeOrders()
    {
        var spells = _host.Spells;
        foreach (var item in _resumes.ToArray())
        {
            var (unit, order, until) = item;
            if (!unit.Alive || spells.CurrentTime > until || PostponedHeroOrders.HasNewerOrder(unit) ||
                unit.HeroAutoAcquire != order.AutoAcquire)
            {
                _resumes.Remove(item);
                continue;
            }
            // A control the move left behind (Condemn's 0.25 s stun) holds the order back until it ends.
            if (unit.ForcedMove is not null || !CharacterState.Of(unit).CanMove) continue;
            _resumes.Remove(item);
            PostponedHeroOrders.Resume(spells, unit, order);
        }
    }
}

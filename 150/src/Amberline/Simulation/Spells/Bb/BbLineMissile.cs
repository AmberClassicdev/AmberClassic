using Amberline.Core;
using Amberline.Simulation.Combat;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Scripting.BuildingBlocks;
using Amberline.Simulation.Spells.Champions;

namespace Amberline.Simulation.Spells.Bb;

/// <summary>
/// The line missile (<c>CastType</c> 3) of a spell script's extra-slot child cast (Sivir's Spiral Blade: <c>SpiralBladeMissile</c>), run
/// in the shared projectile queue. It starts when the parent's windup ends, flies straight at the missile speed for the child's cast
/// range and, because the child's <c>LineMissileBounces</c> is set, turns back toward its caster and flies home; every unit the
/// swept line meets takes the child script's <c>TargetExecute</c> once per pass (the hit list is emptied at the turn: the spell
/// text says it damages "each way"). A unit is met as the head passes its centre (<see cref="LineContact"/>), the turn mirrors the missile's update routine:
/// at the end of its range a missile with a non-zero bounce count sets the bounced flag and aims at its caster's current position.
/// Two more data rules of the same function: <c>LineMissileTrackUnits</c> (the line chases the unit its cast named, see <see cref="Track"/>) and
/// <c>LineMissileCollisionFromStartPoint</c> (the swept contact starts at the launch point, see <see cref="Advance"/>).
/// </summary>
internal sealed class BbLineMissile : ISharedSpellProjectile, ILaunchAnnouncer
{
    // The module that keeps the line in its own flight list. A callback and not a BbChampionModule because an item's
    // ward placement (WriggleLantern's ItemPlacementMissile) casts the same line from BbItemModule.
    private readonly Action<BbLineMissile> _forget;
    private readonly BbSpellHost _host;
    private readonly BbScript _script;
    private readonly string _spellName;
    private readonly int _slot;
    private readonly int _rank;
    // The item whose use cast this line (0 for a champion's own child): its hit keeps that item's recap identity.
    private readonly int _itemId;
    private readonly SpellCastInfo _castInfo;
    private readonly uint _missileNetId;
    private readonly Position2 _aim;
    private double _range;
    private readonly bool _endsAtTargetPoint;
    private readonly bool _fromStart;
    private readonly Entity? _tracked;
    private double _speed;
    // SpellData MissileAccel and the speed bounds it runs between (Fly); zero for every shipped line but Orb of Deception's two.
    private readonly double _accel;
    private readonly double _minSpeed;
    private readonly double _maxSpeed;
    private readonly double _width;
    private readonly HashSet<string> _flags;
    // NOT RETAIL (150/scripts): the untargetable units of the caster's own this line meets all the same (MeetsOwnUntargetable).
    private readonly string? _meetsBuff;
    private readonly string? _skipsBuff;
    private readonly HashSet<uint> _hit = new();
    private readonly LineContact _contact = new();
    // The script-visible life of the missile: launch, update and end hooks, BBDestroyMissile.
    private readonly BbMissileFlight _flight;
    // The worldless caster the replication layer builds for a line cast by a unit the clients never saw (Janna's TestCube); null otherwise.
    private readonly MissileCasterProjection? _projection;
    private double _delay;
    private int _bounces;
    private bool _launched;
    private bool _returning;
    // The clients were told where the line turns (ChangeMissileTarget).
    private bool _turnTold;
    // 1.0.0.150 LineMissileUsesAccelerationForBounce (new since 132; only DravenR sets it): the line brakes by MissileAccel before its end
    // point, turns there and speeds up again on its way back.
    private readonly bool _bounceByAccel;
    private double _traveled;
    private int _hits;
    // OverrideCastPosition of the BBSpellCast that made the line: it leaves from this point instead of from its caster.
    private readonly Position2? _launchFrom;
    private readonly bool _completesCast;
    // SpellData*Flags bit 2 (Instacast): the client runs such a cast through the instant-cast routine, which never
    // reaches the cast routine, so the cast answer creates no missile object (see Launch). Batch 930: also a FireWithoutCasting child, which
    // reaches no view as a cast answer (BbChampionModule.CastChild), so its creation 0x41 is the missile on every client.
    private readonly bool _instant;
    // Batch 713: how far above the terrain the line flies (LaunchHeight); every point the clients and the scripts get from it carries it.
    private readonly double _height;
    private Position2 _origin;
    private Position2 _position;
    // The centre of the unit whose hit destroyed the line: where it ends (Strike, batch 909).
    private Position2? _struckEnd;
    private Position2 _direction;

    // What made this missile: its hits and its own casts keep that root in the death recap.
    private readonly RecapContext.Chain? _recapChain = RecapContext.Capture();

    public BbLineMissile(Action<BbLineMissile> forget, BbSpellHost host, BbScript script, string spellName, Entity caster, int slot, int rank,
        SpellCastInfo castInfo, double delay, Position2 aim, SpellData data, HashSet<string> flags, Entity? tracked = null,
        MissileCasterProjection? projection = null, bool completesCast = false, Position2? launchFrom = null, int itemId = 0,
        double launchHeight = 0.0, bool createdByMissilePacket = false)
    {
        _launchFrom = launchFrom;
        _height = LaunchHeight(caster, launchFrom is not null, launchHeight);
        _completesCast = completesCast;
        _projection = projection;
        _forget = forget;
        _host = host;
        _script = script;
        _spellName = spellName;
        Caster = caster;
        _slot = slot;
        _rank = rank;
        _itemId = itemId;
        _castInfo = castInfo;
        _missileNetId = castInfo.MissileNetId;
        _delay = Math.Max(0.0, delay);
        _delay += host.Spells.WindupLead(caster, _delay);
        _aim = aim;
        _range = data.LineRangeAt(rank);
        // NOT RETAIL (150/scripts): a script written for Amberline may ask for the same end when its spell data does not (NautilusAnchorDragMissile, whose
        // data range is 25000 and whose throw found the wall first). The shipped scripts never set this global.
        _endsAtTargetPoint = BbChampionModule.RawCount(data, "SpellData*LineMissileEndsAtTargetPoint") != 0 ||
            script.Global("LineMissileEndsAtTargetPoint150") is Amberline.Scripting.BuildingBlocks.BbValue.Number { Value: not 0.0 };
        _meetsBuff = (script.Global("LineMissileMeetsBuff150") as Amberline.Scripting.BuildingBlocks.BbValue.Text)?.Value;
        _skipsBuff = (script.Global("LineMissileSkipsBuff150") as Amberline.Scripting.BuildingBlocks.BbValue.Text)?.Value;
        _speed = data.MissileSpeed;
        _accel = ChampionSpellSupport.RawNumber(data, "SpellData*MissileAccel");
        _minSpeed = ChampionSpellSupport.RawNumber(data, "SpellData*MissileMinSpeed");
        _maxSpeed = ChampionSpellSupport.RawNumber(data, "SpellData*MissileMaxSpeed");
        _width = ChampionSpellSupport.LineWidth(data, 90.0);
        _flags = flags;
        _instant = data.IsInstant || createdByMissilePacket;
        _bounces = BbChampionModule.RawCount(data, "SpellData*LineMissileBounces");
        _bounceByAccel = _bounces > 0 && _accel != 0.0 && BbChampionModule.RawCount(data, "SpellData*LineMissileUsesAccelerationForBounce") != 0;
        _fromStart = BbChampionModule.RawCount(data, "SpellData*LineMissileCollisionFromStartPoint") != 0;
        _tracked = tracked is not null && Tracks(data) ? tracked : null;
        _position = _origin = launchFrom ?? caster.Position;
        _flight = new BbMissileFlight(host, script, spellName, caster, slot, rank, 0.0, castInfo, data)
        {
            Height = _height,
            EndHeightAugment = ChampionSpellSupport.RawNumber(data, "SpellData*LineMissileTargetHeightAugment"),
        };
    }

    /// <summary>
    /// Batch 713 (owner, 8 November 2026: Talon's W blade "flies towards his feet when going back... goes underground almost instantly"). How far above
    /// the terrain a line flies. The shared the client (AB 2605987-2606008) launches an <c>obj_SpellLineMissile</c> at
    /// the caster's <c>MissileBoneName</c> joint, which <c>GetJointPositionHelper</c> finds only through the unit's animation component (the client's
    /// actor), else 100 above the caster's position; a cast that overrides its position leaves from <c>CasterPos</c>, the 3D point the script gave.
    /// The line then keeps that height over the terrain (the client: the start and end
    /// heights are the ground's plus <c>mStartHeightFromGround</c>, which the 0x41 handler the client takes from the packet's position).
    /// Reconstruction: the server has no animated skeleton, so its line leaves 100 above its caster; the scripts' points carry the height on
    /// (MissileEndPosition, the spawn there, BBGetUnitPosition, OverrideCastPosVar), so Talon's returns leave from markers raised to the blade's height.
    /// </summary>
    internal static double LaunchHeight(Entity caster, bool overridesCastPosition, double castPositionHeight) =>
        overridesCastPosition ? castPositionHeight : caster.Height + LaunchHeightWithoutJoint;

    /// <summary>The launch height above the caster of a line whose caster has no joint pose (DoCast_ClientAndServer's fallback).</summary>
    internal const double LaunchHeightWithoutJoint = 100.0;

    /// <summary>Whether the spell's line chases the unit its cast named (<c>SpellData*LineMissileTrackUnits</c>).</summary>
    public static bool Tracks(SpellData data) => BbChampionModule.RawCount(data, "SpellData*LineMissileTrackUnits") != 0;

    public Entity Caster { get; }
    public bool Cancelled { get; private set; }

    public SharedProjectileSnapshot Snapshot => new(_spellName, Caster.NetId, 0, _missileNetId, _delay, _launched, _position, _speed,
        Rank: _rank, Slot: _slot, CastWindupRemaining: _delay, Origin: _origin, Direction: _direction, CastInfo: _castInfo,
        Width: _width, RangeLeft: _returning ? 0.0 : Math.Max(0.0, _range - _traveled));

    /// <summary>
    /// The caster died in the line's windup: it never leaves. Batch 790: a line with no windup left that completes no client cast frame was
    /// already cast (a <c>FireWithoutCasting</c> call: Janna's 1.0.0.132 wave, which she casts herself from the TestCube's position, an item's
    /// child; a child cast at its parent's cast frame): the line only waits for the queue's next step to leave, so its caster's death does not
    /// stop it. Reconstruction: the retail server's missile is not shipped; the client's cast routine runs such a cast at once, with no
    /// SpellCaster for a death to stop.
    /// </summary>
    public void CancelBeforeLaunch(SpellSystem system)
    {
        if (Cancelled || _launched || (_delay <= 1e-9 && !_completesCast)) return;
        Cancelled = true;
        if (_missileNetId != 0) system.Effects.RetireCastMissile(_missileNetId);
    }

    public bool Tick(SpellSystem system, double dt)
    {
        using var recap = RecapContext.Resume(_recapChain);
        if (Cancelled)
        {
            _forget(this);
            return false;
        }
        var left = dt;
        if (_holdFlight)
        {
            _holdFlight = false;
            left = 0.0;
        }
        if (!_launched)
        {
            var wait = Math.Min(left, _delay);
            _delay -= wait;
            left -= wait;
            if (_delay > 1e-9) return true;
            // Batch 713 (below): a line announced by its own creation packet flies from the next step.
            if (LaunchNow(system)) left = 0.0;
        }
        // BBDestroyMissile flagged the line (the client was told then): it ends at this step.
        if (_flight.Destroyed) return Finish(system);
        // A launched missile survives its caster's death (stock missile updates need the caster object, not a living caster).
        var remainingDistance = _bounceByAccel ? FlyBraking(system, left) : Fly(left);
        if (_tracked is not null) return Track(system, remainingDistance);
        // Reconstruction: a pass can turn and meet the first units of the next in one step; the loop keeps the step's leftover.
        for (var pass = 0; pass < 3 && remainingDistance > 1e-9; pass++)
        {
            if (!_returning && _flight.TurnRequested && !_bounceByAccel)
            {
                // NOT RETAIL: BBTurnLineMissile on a line that does not brake: the turn of the end of the range, here and now. A line that
                // brakes (Draven's Whirling Death) reads the request at its next step (FlyBraking).
                _flight.ClearTurnRequest();
                if (_bounces > 0)
                {
                    _bounces--;
                    _returning = true;
                    _hit.Clear();
                    _contact.Turn();
                    continue;
                }
            }
            if (!_returning)
            {
                var step = Math.Min(remainingDistance, _range - _traveled);
                Advance(system, _position + new Position2(_direction.X * step, _direction.Z * step), step);
                remainingDistance -= step;
                if (_flight.Destroyed) return Finish(system);
                if (_range - _traveled > 1e-9) break;
                if (_bounces <= 0) return Finish(system);
                // The turn: hits are forgotten, the missile heads for where its caster stands now.
                _bounces--;
                _returning = true;
                _hit.Clear();
                _contact.Turn();
            }
            else
            {
                var home = Caster.Position;
                var distance = ChampionSpellSupport.Distance(_position, home);
                var step = Math.Min(remainingDistance, distance);
                if (distance > 1e-9)
                {
                    var toward = ChampionSpellSupport.Direction(_position, home);
                    _direction = new Position2(toward.X, toward.Z);
                }
                Advance(system, distance <= 1e-9 ? _position : _position + new Position2(_direction.X * step, _direction.Z * step), step);
                if (_flight.Destroyed || distance - step <= 1e-9) return Finish(system);
                break;
            }
        }
        var end = _returning ? Caster.Position : _origin + new Position2(_direction.X * _range, _direction.Z * _range);
        ChampionSpellSupport.RefreshMissile(system, Caster, _castInfo, _origin, _position, end, _speed, casterProjection: _projection, lineHeight: _height);
        return true;
    }

    /// <summary>
    /// 1.0.0.150 (20 December 2026): a line with no windup that is queued during or after this step's projectile phase (a child cast by a parent's
    /// SelfExecute at its cast frame, a pending cast, a buff's hook) leaves now, so its creation packet goes out in the flush of the cast that
    /// made it, as Riot's did. Riot 1.0.0.150/151: LuluQMissileTwo (0x3A) in the frame of the FaceDirections (0x4D) of Lulu's cast frame (3 of 3
    /// spectator Q, replays 399c5737 and 66598c1b); in 1 965 frames of the 150 replays with a missile, a 0x4D came before it in 699 and after it in
    /// 72. Ours waited for the next step's projectile phase: the 0x3A left one step (1/30 s) after the 0x4D. The flight itself starts at the next
    /// step, after the flush (batch 713), as for a line launched in the projectile phase; a line queued before the phase (no window) holds its
    /// flight over that phase for the same reason.
    /// </summary>
    public void AnnounceLaunch(SpellSystem spells)
    {
        if (Cancelled || _launched || _delay > 1e-9 || _completesCast) return;
        // Queued before this step's projectile phase (an order's cast, Kha'Zix's E): the phase would fly an announced line before the flush
        // that carries its creation, so it waits one tick (batch 713). Riot 151: KhazixEInvisMissile (0x3A) before the leap's 0x61 (replay
        // 079770ba); the script casts the missile before its BBMove.
        _holdFlight = LaunchNow(spells) && !spells.LineLaunchWindowOpen;
    }

    private bool _holdFlight;

    /// <summary>The launch: the line leaves its caster; true when its own creation packet announced it (it then flies from the next step).</summary>
    private bool LaunchNow(SpellSystem system)
    {
        Launch();
        // Reconstruction (owner playtest 28 September 2026, "Ezreal Q kill leaves the missile"; kept from the hand-written Ezreal and Lee Sin Q):
        // a windup child's cast frame is completed on the client before the missile can be retired. The client runs its own cast frame
        // DesignerCastTime after the cast packet reaches it and creates the missile there (the cast routine creates it when its network id is
        // unknown); a DestroyMissile that arrives first (a unit overlapping the caster is hit on the line's first step) finds nothing to
        // destroy and the missile then flies on. PKT 0x39 with the flags 0x07 (KeepAnimating, ForceSpellCast, ForceStop)
        // executes an outstanding cast frame once and ends the cast controller, so the ordered stream is cast, finish,
        // missile created, missile retired.
        if (_completesCast && Caster.UnitType == UnitType.Hero && system.Effects.IsReferenceReady(Caster)) system.Effects.SendFinishCast(Caster);
        var announced = false;
        if (_projection is { } projected)
        {
            SendProjected(system, projected);
            announced = true;
        }
        else if (_instant) announced = SendInstantCreation(system);
        // Batch 713 (owner, 8 November 2026: Talon's R blades "sometimes" end early). A line announced by its own creation packet (an Instacast
        // line, a worldless caster's) is at its start on the client when that packet arrives: the 0x41 handler puts the
        // object at the packet's position and the line update moves it from there. The packet leaves with this step's flush, so the line
        // flies from the next step (the caller): the rest of this one flown here put the server one step (1850 x 1/30 = 62 units) ahead of every client,
        // and the 0x5D of a returning blade that reached Talon cut the client's blade that far short of him. Reconstruction: when retail's
        // server first moved a missile it created is server-only; the client's start is the packet's.
        // The line leaves its caster: BuffOnLaunchMissile of the caster's script buffs.
        _flight.Launch(_position, null);
        return announced;
    }

    /// <summary>The first packet of a line cast by a worldless caster: the missile at its start, flying along the line at its speed.</summary>
    private void SendProjected(SpellSystem system, MissileCasterProjection projection)
    {
        var ground = ChampionSpellSupport.Ground(system, _origin);
        var start = ChampionSpellSupport.Raised(ground, _height);
        var end = ChampionSpellSupport.Raised(ChampionSpellSupport.Ground(system, _origin + new Position2(_direction.X * _range, _direction.Z * _range)), _height);
        system.Effects.SendProjectedMissile(projection, _castInfo, start, new Position3(_direction.X, 0.0, _direction.Z),
            new Position3(_direction.X * _speed, 0.0, _direction.Z * _speed), start, end, ground, ground);
    }

    /// <summary>
    /// The creation packet of a line whose spell is Instacast (<c>SpellData*Flags</c> bit 2). The cast answer alone does not build the
    /// missile for one: the client's cast routine (the typed client's version; the matching build's
    /// the same routine) hands a cast whose <c>CasterPos</c> z is non-zero to the instant-cast routine
    /// (the instant-cast routine), which plays the sound, applies the costs and runs the cast routine but returns before
    /// the cast routine, the only place an <c>obj_SpellLineMissile</c> is created. Only the missile packet
    /// (<c>Game_ProcessWorldEvent2</c> case 0x41) reaches that function directly, so an instant line must send it: without it the client has
    /// no missile object and never starts the spell's <c>MissileEffectName</c> trail (Orianna's <c>Oriana_Ghost_mis.troy</c> /
    /// <c>Oriana_Ghost_mis_protect.troy</c>: the owner's "ball invisible while travelling via Q or E", 24 October 2026).
    /// <para>
    /// The payload is the live one <see cref="ChampionSpellSupport.RefreshMissile"/> sends, at the launch point, so a later refresh only
    /// moves the same object. <c>unitPosition</c> is the caster's own ground position: the client's 0x41 branch applies the packet's
    /// <c>unitPos</c> to the caster's actor (the cast routine's cases 1, 2 and 3, the packet's
    /// <c>unitPos</c> field), and naming the launch point there would step Orianna to her ball (the 15.4-unit Q backstep of the
    /// 24 September native retest).
    /// </para>
    /// </summary>
    private bool SendInstantCreation(SpellSystem system)
    {
        if (_missileNetId == 0 || !system.Effects.IsReferenceReady(Caster)) return false;
        var start = ChampionSpellSupport.Raised(ChampionSpellSupport.Ground(system, _origin), _height);
        var end = ChampionSpellSupport.Raised(ChampionSpellSupport.Ground(system,
            _tracked is { } tracked ? tracked.Position : _origin + new Position2(_direction.X * _range, _direction.Z * _range)), _height);
        system.Effects.SendMissile(Caster, _castInfo, start, new Position3(_direction.X, 0.0, _direction.Z),
            new Position3(_direction.X * _speed, 0.0, _direction.Z * _speed), start, end,
            ChampionSpellSupport.Ground(system, Caster.Position), needsCastAnnouncement: true);
        return true;
    }

    /// <summary>
    /// <c>LineMissileTrackUnits</c>: the missile's update routine looks the missile's first target up every
    /// update and, when the spell sets the flag (its flag) and the object still exists, makes the unit's current position the
    /// destination (its position plus the spell's missile height) and aims at it again; a missing caster destroys the missile. The
    /// arrival test is the usual one against that destination, so the line has no range of its own: it ends when its step reaches
    /// the unit, however far the unit went (Caitlyn's Ace in the Hole and Talon's second wave list 20000). A dead unit that is still in the
    /// object manager (a hero's corpse) is tracked all the same; one that is gone ends the line. The hits along the way are the ordinary
    /// swept contacts, and the tracked unit is met on the last step. The client has no cap on the flight: the tracking branch has no time or
    /// distance test (its timer is written only once the line is done). A line that cannot arrive stays
    /// until its caster dies or its hit budget ends it, as in the client.
    /// A line that tracks does not bounce (no shipped spell sets both).
    /// </summary>
    private bool Track(SpellSystem system, double remainingDistance)
    {
        if (system.World.Get(_tracked!.NetId) is null || system.World.Get(Caster.NetId) is null)
            return Finish(system);
        var goal = _tracked.Position;
        var distance = ChampionSpellSupport.Distance(_position, goal);
        var step = Math.Min(remainingDistance, distance);
        if (distance > 1e-9)
        {
            var toward = ChampionSpellSupport.Direction(_position, goal);
            _direction = new Position2(toward.X, toward.Z);
        }
        Advance(system, distance <= 1e-9 ? _position : _position + new Position2(_direction.X * step, _direction.Z * step), step);
        // A script that destroyed the line ends it here; reaching the unit ends it with the unit as the end hook's target, as a homing missile's.
        if (_flight.Destroyed) return Finish(system);
        if (distance - step <= 1e-9)
        {
            // Batch 707 (owner, 7 November 2026, Talon: "W VFX disappears when coming back; R VFX disappears too quickly when coming back (should
            // fly into talon)"): the tracked unit is met here, on arrival, and not by the sweep (Advance). The shared update
            // aims a tracking line at its first target's position every update and,
            // when the line reaches that point with no bounce or destroy delay left, hands the target alone to OnMissileCollide and ends. The
            // return blades (TalonRakeMissileTwo, TalonShadowAssaultMisTwo: AffectFriends, no NotAffectSelf) track Talon himself and their
            // TargetExecute destroys them on him; the sweep met him at LineWidth plus his radius (140 and 315 units out), so the 0x5D removed
            // each blade that far from him (obj_SpellMissile's DestroyClientMissile handler flags it at once). Reconstruction: whether retail's
            // server-only sweep also skipped the tracked unit is not in the client; the arrival collide and the scripts' Target == Owner branch are.
            if (_tracked.Alive && !_hit.Contains(_tracked.NetId) && (ReachesItsCaster(system) || Admissible(system, _tracked))) Strike(system, _tracked);
            return Finish(system, _tracked);
        }
        ChampionSpellSupport.RefreshMissile(system, Caster, _castInfo, _origin, _position, goal, _speed, casterProjection: _projection, lineHeight: _height);
        return true;
    }


    /// <summary>
    /// Batch 870: the distance the line flies in <paramref name="dt"/> seconds, leaving <c>_speed</c> at its speed after them. <c>SpellData*MissileAccel</c>
    /// changes the speed by that many units a second every second, held between <c>MissileMinSpeed</c> and <c>MissileMaxSpeed</c> (the client's line
    /// update has the acceleration branch the 0x41's speed field feeds, see <c>ChampionSpellSupport.RefreshMissile</c>). In 1.0.0.132 only Orb of
    /// Deception sets it: <c>AhriOrbMissile</c> leaves at 2500 and slows by 3200 to 400, <c>AhriOrbReturn</c> leaves at 60 and speeds up by 1900 to
    /// 2600. At a constant 60 the server's returning orb crawled (about 15 s back to Ahri) while the client's came back in under a second, so its
    /// true damage never landed (the batch 870 screenshot sweep). Reconstruction: the integration over a step (exact for a constant acceleration,
    /// held at the bound once reached) is the server's; the client's per-frame update is the same law.
    /// </summary>
    private double Fly(double dt)
    {
        if (_accel == 0.0 || dt <= 0.0) return dt * _speed;
        var bound = _accel > 0.0 ? (_maxSpeed > 0.0 ? _maxSpeed : double.PositiveInfinity) : Math.Max(0.0, _minSpeed);
        var reach = (bound - _speed) / _accel;
        if (reach <= 0.0)
        {
            _speed = bound;
            return dt * _speed;
        }
        var changing = Math.Min(dt, reach);
        var distance = _speed * changing + 0.5 * _accel * changing * changing;
        _speed += _accel * changing;
        if (changing < dt)
        {
            _speed = bound;
            distance += bound * (dt - changing);
        }
        return distance;
    }

    /// <summary>
    /// NOT RETAIL, port 150 (Draven's Whirling Death): the flight of a line whose spell sets <c>LineMissileUsesAccelerationForBounce</c>. A turn
    /// request (<c>BBTurnLineMissile</c>) moves the end of the line to <c>Lead</c> units ahead and tells the clients (ChangeMissileTarget); the
    /// line brakes by <c>MissileAccel</c> once the rest of its way is its stopping distance (speed squared over twice the acceleration), stops
    /// at the end, turns, and speeds up by the same figure to <c>MissileMaxSpeed</c> on its way back. Reconstruction: the law is the one the
    /// RiotZed 4.17 server ports from the client's line update (missile_flight.cpp, begin_line); the 150 client's own update was not read, so
    /// the two can differ by a fraction of a second around the turn.
    /// </summary>
    private double FlyBraking(SpellSystem system, double dt)
    {
        var accel = Math.Abs(_accel);
        if (!_returning && _flight.TurnRequested)
        {
            _flight.ClearTurnRequest();
            var stop = _speed * _speed / (2.0 * accel);
            var lead = Math.Max(_flight.TurnLead, stop);
            if (_range - _traveled > lead)
            {
                _range = _traveled + lead;
                var end = ChampionSpellSupport.Raised(ChampionSpellSupport.Ground(system,
                    _origin + new Position2(_direction.X * _range, _direction.Z * _range)), _height);
                system.Effects.SendMissileRetarget(_missileNetId, end);
                _turnTold = true;
            }
        }
        if (dt <= 0.0) return 0.0;
        if (_returning)
        {
            var top = _maxSpeed > 0.0 ? _maxSpeed : double.PositiveInfinity;
            var faster = Math.Min(top, _speed + accel * dt);
            var back = (_speed + faster) / 2.0 * dt;
            _speed = faster;
            return back;
        }
        var remaining = _range - _traveled;
        if (remaining > _speed * _speed / (2.0 * accel) + _speed * dt) return Fly(dt);
        var slower = Math.Max(0.0, _speed - accel * dt);
        var distance = Math.Min(remaining, (_speed + slower) / 2.0 * dt);
        _speed = slower;
        // Stopped: the end is reached, whatever the rounding left of the way.
        return slower <= 1e-6 ? remaining : distance;
    }

    private void Launch()
    {
        _launched = true;
        _origin = _position = _launchFrom ?? Caster.Position;
        var toward = ChampionSpellSupport.Direction(_origin, _aim);
        // A cast at the caster's own feet flies where he faces.
        _direction = ChampionSpellSupport.Distance(_origin, _aim) <= 1e-9
            ? new Position2(Caster.Facing.X, Caster.Facing.Z) : new Position2(toward.X, toward.Z);
        // SpellData*LineMissileEndsAtTargetPoint (the flag the location targeter reads when it places a direction
        // cast's point): the line ends at the point it was aimed at when that is inside the cast range, instead of flying the whole range.
        // Orianna's Izuna, Rumble's carpet bomb, Gragas' barrel, Lux's Lucent Singularity and Olaf's axe set it; a point beyond the range
        // still gets the full range (the client clamps the aim to it). Whether a first hit ends a line is the script's: 28 of the 68 shipped
        // line missiles call BBDestroyMissile from their TargetExecute, and no spell data key says so.
        var aimDistance = ChampionSpellSupport.Distance(_origin, _aim);
        if (_endsAtTargetPoint && aimDistance > 1e-9 && aimDistance < _range) _range = aimDistance;
        // 1.0.0.150: a line keeps its MissileSpeed; MissileFixedTravelTime is for the missiles that fly to a unit or a point (BbSpellProjectile).
        // Riot's servers launched Riven's waves (MissileSpeed 2200, MissileFixedTravelTime 1.0) at 2200 a second, 91 of 91 in the replays, where
        // MaokaiSapling2Boom, ZiggsE3 or KatarinaRTrigger left at the distance over the time. The three lines that name a time are Riven's two
        // and ZiggsRTimer. Before, the waves took the 1.0 s, half their speed.
    }

    private void Advance(SpellSystem system, Position2 next, double step)
    {
        // Reconstruction: LineMissileCollisionFromStartPoint (Nocturne's Duskbringer) is only parsed and copied by the client,
        // which never reads it back (the contact test is the server's), so the rule is read from its name: the swept contact starts at the
        // line's launch point instead of where the head was a tick ago. The whole line behind the head is tested on every step, so a unit that
        // walks into the path after the head has gone by is still struck (once: the hit set), and a unit standing behind the head at the cast is
        // met by the first step. The bounce pass keeps its own sweep.
        var old = _fromStart && !_returning ? _origin : _position;
        _traveled += _returning ? 0.0 : step;
        // The width counts across the line only: the head has to reach the unit's centre (LineContact). Urgot's swap arrows, wider than they are
        // long, fly from one champion to the other by the same rule (batch 582 gave them their own).
        // A tracking line meets the unit it tracks on arrival only (Track, batch 707).
        var hits = _contact.Met(system.World.Entities.Values, old, next, _width,
            unit => !_hit.Contains(unit.NetId) && !ReferenceEquals(unit, _tracked) && Admissible(system, unit));
        // The step's hits and its update hooks run in the order the head reaches them: an update that destroys the line (Jayce's Shock Blast at the
        // Acceleration Gate) does not take the hits of the units the head passed before it. Reconstruction: retail's order is server-only.
        var behind = ChampionSpellSupport.Distance(old, _position);
        var struck = 0;
        void StrikeUpTo(double flown)
        {
            for (; struck < hits.Count && hits[struck].Along - behind <= flown + 1e-6; struck++)
            {
                // A script that destroyed the missile (its update hook, or the hit before: Rocket Grab, Mystic Shot) takes no further unit.
                if (!hits[struck].Unit.Alive || _flight.Destroyed) continue;
                Strike(system, hits[struck].Unit);
            }
        }
        _position = next;
        _flight.Move(next, before: StrikeUpTo);
        StrikeUpTo(double.PositiveInfinity);
    }

    private bool Admissible(SpellSystem system, Entity unit) =>
        BbSpellTargeting.Admits(Caster, unit, _flags) && system.Combat.IsTargetable(unit, null) &&
        ChampionSpellSupport.ScriptCollisionAllows(system, Caster, unit) || MeetsOwnUntargetable(unit) || LeavesItsCaster(system, unit);

    /// <summary>
    /// A line whose flags carry <c>AlwaysSelf</c> strikes the caster it leaves from. Riot's servers named Nocturne in the hit list (0x25) of his
    /// Duskbringer in the frame it left him, 94 casts of 95 in the 1.0.0.151 replays, and the script's Target == Owner branch lays the first piece of the
    /// Dusk Trail under his feet. The other shipped line with the flag, <c>AhriOrbReturn</c>, tracks its caster (<see cref="ReachesItsCaster"/>).
    /// </summary>
    private bool LeavesItsCaster(SpellSystem system, Entity unit) =>
        ReferenceEquals(unit, Caster) && _tracked is null && _flags.Contains("AlwaysSelf") && unit.Alive &&
        BbSpellTargeting.Targetable(Caster, Caster, _flags) && system.Combat.IsTargetable(Caster, null);

    /// <summary>
    /// NOT RETAIL: a script written for Amberline (150/scripts) may name in <c>LineMissileMeetsBuff150</c> a buff of the line's caster whose holders
    /// the line meets though nothing can target them, and in <c>LineMissileSkipsBuff150</c> one that takes them out again. Syndra's Scatter the Weak:
    /// Riot's servers name her Dark Spheres in the hit lists (0x25) of its lines (1.0.0.1501 to 154 replays), and here a sphere is an untargetable
    /// minion. The shipped scripts never set these globals. The caster's team only, and the kinds of the spell's own flags.
    /// </summary>
    private bool MeetsOwnUntargetable(Entity unit) =>
        _meetsBuff is not null && unit.Alive && unit.Team == Caster.Team && _flags.Contains("AffectFriends") &&
        BbSpellTargeting.KindFlag(unit) is { } kind && _flags.Contains(kind) && Holds(unit, _meetsBuff) &&
        (_skipsBuff is null || !Holds(unit, _skipsBuff));

    private bool Holds(Entity unit, string buff) =>
        unit.Buffs.Any(held => held.CasterNetId == Caster.NetId && string.Equals(held.Name, buff, StringComparison.OrdinalIgnoreCase));

    /// <summary>
    /// Batch 891 (player report, 18 November 2026: "Ahri Q never gives passive charges after the first Essence Theft heal"): a tracking line that
    /// reaches its own caster strikes him when its flags carry <c>AlwaysSelf</c> (0x40000), the shared target gate's step 2, which admits the
    /// attacker whatever his team and kind once the targetable step (step 1) has passed; <see cref="BbSpellTargeting"/>'s area gate models the same
    /// step. <c>AhriOrbReturn</c> (0x5C400: enemies, neutral, minions, heroes, AlwaysSelf; no AffectFriends) is cast at Ahri by AhriOrbMissile's end
    /// hook, and its TargetExecute's Target == Attacker branch destroys it and sets <c>CharVars.OrbofDeceptionIsActive</c> back to 0. The team step
    /// refused her, so after the first charged Q the flag stayed 1 and every later orb hit took Essence Theft's heal branch and gave no charge
    /// (AhriOrbDamage, AhriOrbDamageSilence). The only other shipped tracking line with the flag is <c>OrianaReturn</c> (both lines), reached only
    /// through OrianaGhostEnemy, which only OrianaDissonance adds, a spell in no book. Reconstruction: arrival only, the sweep along the path still
    /// refuses the caster (253 shipped spells carry AlwaysSelf); retail's server gate for the arrival collide is not in the client, and a caster
    /// the targetable step refuses (Zhonya's Hourglass) is still not struck.
    /// </summary>
    private bool ReachesItsCaster(SpellSystem system) =>
        ReferenceEquals(_tracked, Caster) && _flags.Contains("AlwaysSelf") && BbSpellTargeting.Targetable(Caster, Caster, _flags) &&
        system.Combat.IsTargetable(Caster, null);

    private void Strike(SpellSystem system, Entity unit)
    {
        _hit.Add(unit.NetId);
        // A line cast by a placemarker (Janna's wave from the cube) reveals the hero that owns it, not the cube.
        var revealed = _projection is { } owner ? system.World.Get(owner.OwnerNetId) ?? Caster : Caster;
        system.RevealMissileHit(revealed, _spellName, unit);
        // Batch 591 (owner decision, 1 November 2026): LineMissileHitList names the unit before its hit runs, so it reaches the client ahead
        // of the hit's 0x5D (the handler skips a missile that is over; SpellPackets.LineMissileHitList). One packet per unit: a script that destroys
        // the line on this hit (Mystic Shot, Thundering Shuriken) keeps the next unit of the step unhit. Reconstruction: retail's grouping is not in
        // the client, which takes any count.
        system.Effects.SendLineMissileHitList(_missileNetId, [unit.NetId]);
        var centre = unit.Position;
        var at = new Position3(centre.X, system.Movement.Navigation.HeightAt(centre), centre.Z);
        _host.Router.RunTargetExecute(_script, Caster, _slot, _rank, 0.0, at, at, unit, targetsHit: _hits++, missileNetId: _missileNetId,
            itemId: _itemId);
        // Batch 909 (owner decision, 19 November 2026, from Sejuani's champion spotlight: Glacial Prison's explosion "centered on the target"). A
        // line its own hit destroys (the TargetExecute's BBDestroyMissile) ends at the centre of the unit it struck: that is the MissileEndPosition
        // its end hooks get, not the head's point at the step, which can be beside the unit (LineWidth + its radius). Who reads it (the 132 scripts' end hooks on a line destroyed on a hit): SejuaniGlacialPrisonStart's nova, sejuani_ult_tar and
        // its 450 area; GravesChargeShotShot's cone, cast from 150 short of the end; FizzMarinerDoomMissile's fish position, which its
        // TargetExecute already takes from the target. Reconstruction: retail's server-side end of a line at a hit is not in the client.
        if (_flight.Destroyed) _struckEnd ??= centre;
    }

    private bool Finish(SpellSystem system, Entity? reached = null)
    {
        // A destroyed missile's client object went at the call; the natural end tells the client now.
        // Draven's Whirling Death back at its caster: the clients end the axes themselves there. Riot 1.0.0.151 sent no 0x57 for any of the 36
        // DravenR it had turned (0xEB), one for each of the 2 it had not (replays 079770ba, 211df6cf, 707c7a20, 8975ee14). Only a view that got the
        // missile late is told.
        if (_missileNetId != 0 && !_flight.Destroyed)
        {
            if (_turnTold && _returning) system.Effects.RetireCastMissile(_missileNetId);
            else system.Effects.SendDestroyMissile(_missileNetId);
        }
        // Batch 695: only a projection that stands for no unit of the entity paths is retired with its line. A world unit they serve (any but an
        // un-announced placemarker: Janna's TestCube is announced, Entity.Announced) stays on the clients until its own death, which they send;
        // retiring it put an 0xA6 on the wire while it lived, and the next visibility refresh created it a second time.
        if (_projection is { } projected && system.World.Get(projected.NetId) is null or { Placemarker: true, Announced: false })
            system.Effects.RetireProjectedCaster(projected.NetId);
        _flight.End(_struckEnd ?? _position, reached);
        _forget(this);
        return false;
    }
}

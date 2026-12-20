using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Simulation.Neutral;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Simulation.Maps;

/// <summary>
/// The new Twisted Treeline's own rules (1.0.0.150, LEVELS/Map10, <see cref="GameMaps.TwistedTreeline2012"/>): the two Shadow Altars, the
/// speed shrine and the map's champion aura. The 1.0.0.150 client ships the altars' presentation only (the TT_Buffplat_L / TT_Buffplat_R
/// characters, the Encounters files AltarLeft.json, AltarRight.json and SpeedShrine.json that name them without a place, the TreelineLantern*
/// and TreelineMasterBuff* scripts as preloads, the tooltips and the announcer texts); Riot's rules ran in server code no release ships, so
/// this class stands in for it. Sources:
/// <list type="bullet">
/// <item>LoL wiki, page Altar (revision of 12 November 2012, the last before 1.0.0.151): "captured by simply standing on top of it for
/// roughly 8 seconds. When captured, an altar is sealed for 90 seconds"; "The amount captured decays over time (if a capture is
/// interrupted) at the same rate as it increased regardless of how many champions opposed to the capture are present. A capture can be
/// halted by having a champion opposed to the capturing team on the altar, but this only pauses the capture"; "the capturing champion
/// taking damage does not interrupt"; "Altars also give vision of themselves to both teams"; one altar +4 gold on kills, two also +10%
/// attack damage and ability power (the TreelineMasterBuffT1Left/T1Right/T2 scripts).</item>
/// <item>fontconfig_en_US (1.0.0.150): "Captured altars are locked for 90 seconds", "Capture enemy altars by standing on them",
/// OnStartMessage2Map10 "The altars will unlock in sixty seconds!" and OnStartMessage4Map10 "The altars have unlocked!".</item>
/// <item>Patch notes V1.0.0.151: "Altars now unlock at 3:00 minutes instead of 2:00", so 2:00 in 1.0.0.150; the sixty seconds' warning
/// is then the classic schedule's OnStartGameMessage2 at 1:00 (DuelSession).</item>
/// <item>The places: the middles of the stone platforms the altar and shrine models stand on, the structure_shrine_base_02 and
/// structure_speed_shrine meshes of LEVELS/Map10/scene/room.nvr (bounding boxes of the four West meshes 4901-5755 x 6330-7184, of the
/// four East ones 9642-10497 x 6332-7185, of the two shrine floors 7273-8145 x 6409-7016).</item>
/// </list>
/// The altars' sight is Riot's (the three 1.0.0.151 Twisted Treeline spectator replays; the 151 notes change the unlock, the kill gold,
/// the brush beside the altars and the bots, not the sight): see <see cref="AltarVisionRadius"/>. It agrees with the wiki's two readings of
/// 2012 ("vision ... for the team that holds it", corrected on 10 November 2012 to "vision of themselves to both teams").
/// Reconstruction: the capture reach (<see cref="CaptureRadius"/>, the whole platform; the client data has none), that a capture counts
/// champions only, and that the opening lock starts the altars neutral. A captured altar belongs to its team until the other team captures it
/// after its lock.
/// </summary>
public sealed partial class TwistedTreelineScript
{
    /// <summary>Patch notes V1.0.0.151 ("unlock at 3:00 minutes instead of 2:00"): 2:00 in 1.0.0.150.</summary>
    public const double AltarUnlockSeconds = 120.0;

    /// <summary>"Captured altars are locked for 90 seconds" (fontconfig, game_treeline_tip_text_altars3; the capture announcements).</summary>
    public const double AltarLockSeconds = 90.0;

    /// <summary>"Standing on top of it for roughly 8 seconds" (LoL wiki, page Altar, 12 November 2012).</summary>
    public const double CaptureSeconds = 8.0;

    /// <summary>
    /// Reconstruction: a champion is on an altar within this reach of its middle. The structure_shrine_base_02 platform is about 850 units
    /// across with its fences and trenches (half-width about 427). Owner decision, 19 December 2026: the whole platform counts (430); before, the
    /// reach was the platform's inner disc (350), and in the owner's own matches a champion standing 406 to 460 from the middle captured nothing.
    /// The 1.0.0.150 client data gives no capture reach: the TT_Buffplat_L and
    /// TT_Buffplat_R inibins (the altars' lanterns) have SelectionRadius 1, GameplayCollisionRadius 0, PathfindingCollisionRadius 0 and
    /// PerceptionBubbleRadius 0, AcquisitionRange 0; the Encounters files AltarLeft.json and AltarRight.json name the skin only (SquadAI
    /// Guard, BonusValue 12); the TreelineLantern* scripts that ran the capture (TreelineLanternChargeScript, TreelineLanternCap, ...) ship
    /// as particle and spell preloads only; the altar particles are drawn around the lantern, not the capture area (TT_altar_owned_blue
    /// ring at 125 from it, the TT_Lock_* / TT_Unlock_* chains 250 above it, flash 700 and distort 500 particle sizes).
    /// </summary>
    public const double CaptureRadius = 430.0;

    /// <summary>
    /// The sight over an altar, as Riot's server sent it in the three 1.0.0.151 Twisted Treeline replays (AddPerceptionBubble, 25000 s, at the
    /// altar's point): from the start each team has a bubble of this radius over each altar; a capture removes both teams' and gives a new one
    /// to the capturing team alone, so a held altar's area is seen by its holder only. Besides, each team keeps a bubble of
    /// <see cref="AltarSelfVisionRadius"/> over each altar for the whole match ("Altars also give vision of themselves to both teams", wiki,
    /// page Altar, 10 November 2012). Before 20 December 2026 both teams had 350 over both altars all match, renewed for 1 s at every step,
    /// which went to the client once with a 1 s life: the client lost the altars' sight a second after it saw them.
    /// </summary>
    public const double AltarVisionRadius = 300.0;

    /// <summary>The bubble over the altar itself that both teams keep all match (Riot's replays: radius 1, 25000 s).</summary>
    public const double AltarSelfVisionRadius = 1.0;

    /// <summary>
    /// The West altar (TT_Buffplat_L, "LeftAltar"): Riot's point in the 1.0.0.151 replays (SpawnMinion). The middle of its platform meshes in
    /// room.nvr, used before, is (5328, 6757).
    /// </summary>
    public static readonly Position2 WestAltar = new(5328.4, 6757.1);

    /// <summary>The East altar (TT_Buffplat_R, "RightAltar"): Riot's point in the 1.0.0.151 replays (room.nvr's middle: (10069, 6758)).</summary>
    public static readonly Position2 EastAltar = new(10071.5, 6761.89);

    /// <summary>
    /// The speed shrine (TT_SpeedShrine): Riot's point in the 1.0.0.151 Twisted Treeline replays (CreateNeutral and the camp packet 0xE6;
    /// the 1.0.0.151 notes do not touch the shrine). The middle of its two floor meshes in room.nvr, used before, is (7709, 6713).
    /// </summary>
    public static readonly Position2 SpeedShrine = new(7711.15, 6722.67);

    /// <summary>The shrine's client camp in the 1.0.0.151 replays: CreateNeutral's group 102, icon "Shrine", behind a 0xE6.</summary>
    public const int SpeedShrineCamp = 102;

    /// <summary>The champions' aura on this map (TreelineMasterBuff, "TwistedAura"): the passive mana regeneration.</summary>
    public const string ChampionAura = "TreelineMasterBuff";

    private const double Permanent = 25000.0;

    private readonly WorldState _world;
    private readonly BbUnitCharacterModule _unitScripts;
    private readonly ISessionLogSink? _log;
    private bool _started;
    private double _last;

    public TwistedTreelineScript(WorldState world, BbUnitCharacterModule unitScripts, ISessionLogSink? log = null)
    {
        _world = world ?? throw new ArgumentNullException(nameof(world));
        _unitScripts = unitScripts ?? throw new ArgumentNullException(nameof(unitScripts));
        _log = log;
        Altars = [new AltarState("TT_Buffplat_L", "LeftAltar", WestAltar), new AltarState("TT_Buffplat_R", "RightAltar", EastAltar)];
    }

    /// <summary>Sends a packet to every client (the capture announcements); null sends nothing.</summary>
    public Action<Amberline.Network.Protocol.PlaintextPacket>? Send { get; init; }

    /// <summary>The two altars, West then East.</summary>
    public IReadOnlyList<AltarState> Altars { get; }

    /// <summary>The speed shrine's unit, once spawned.</summary>
    public Entity? Shrine { get; private set; }

    /// <summary>The tier buff of a team: TreelineMasterBuffT0, T1Left, T1Right or T2 by the altars it holds.</summary>
    public string TierOf(Team team)
    {
        var west = Altars[0].Owner == team;
        var east = Altars[1].Owner == team;
        return (west, east) switch
        {
            (true, true) => "TreelineMasterBuffT2",
            (true, false) => "TreelineMasterBuffT1Left",
            (false, true) => "TreelineMasterBuffT1Right",
            _ => "TreelineMasterBuffT0",
        };
    }

    private static readonly string[] Tiers =
        ["TreelineMasterBuffT0", "TreelineMasterBuffT1Left", "TreelineMasterBuffT1Right", "TreelineMasterBuffT2"];

    /// <summary>One step of the match clock (<c>ProductionSimulationDriver.MapScript</c>).</summary>
    public void Tick(double now)
    {
        if (!double.IsFinite(now) || !_unitScripts.IsBound) return;
        if (!_started)
        {
            _started = true;
            _last = now;
            foreach (var altar in Altars)
            {
                altar.Unit = Spawn(altar.Character, altar.Position);
                PresentCreated(altar);
                OpenAltarSight(altar);
            }
            Shrine = Spawn("TT_SpeedShrine", SpeedShrine);
            // Riot's server creates the shrine as a neutral camp unit (ProductionServices.BuildCreation's camp icon route), not as a minion.
            if (Shrine is not null)
            {
                Shrine.MinimapIcon = NeutralDefinitions.MinimapIcon("TT_SpeedShrine");
                Shrine.MinimapCamp = SpeedShrineCamp;
                // Riot's replays create it for every client at the start, seen or not: the replication's "known from its spawn" route
                // (ReplicationDelivery's ReplicatedAsMinion units, created then told they left sight). It is a minion on the server already.
                Shrine.ReplicatedAsMinion = true;
            }
            _log?.Write("GAMEPLAY", "INFO", "treeline.start", new Dictionary<string, object?>
            {
                ["altars"] = Altars.Count(altar => altar.Unit is not null), ["shrine"] = Shrine is not null, ["unlock"] = AltarUnlockSeconds,
            });
        }
        var dt = Math.Max(0.0, now - _last);
        _last = now;
        foreach (var altar in Altars) Step(altar, now, dt);
        foreach (var hero in _world.Heroes())
        {
            if (hero.Team is not (Team.Order or Team.Chaos)) continue;
            // The aura persists through death (its stub's PersistsThroughDeath); the tier follows the team's altars, alive or dead.
            // It is hidden on the client: the 1.0.0.150 client has neither its icon (BuffTextureName TwistedAura.dds is in no client file) nor
            // a tooltip for it, and the stubs name it only as a preload of the altars' character scripts (CharScriptTT_Buffplat_L/R), so the
            // client never drew it on a champion. Shown, it is a plain blue square in the buff bar (seen in game, 19 December 2026).
            if (!Has(hero, ChampionAura))
                _unitScripts.Buffs?.Add(new BbBuffRequest(hero, hero, ChampionAura, (int)Amberline.Scripting.BuildingBlocks.Runtime.BbBuffAddType.BUFF_REPLACE_EXISTING, (int)BuffType.Aura, 1,
                    Permanent, 0.0, false, new Amberline.Scripting.BuildingBlocks.Runtime.BbTable(), HiddenOnClient: true));
            var tier = TierOf(hero.Team);
            foreach (var other in Tiers)
                if (other != tier && Has(hero, other)) _unitScripts.Buffs?.Remove(hero, other, null);
            if (!Has(hero, tier)) _unitScripts.AddShippedBuff(hero, tier, BuffType.Aura, Permanent);
        }
    }

    /// <summary>The altar's sight at the start (Riot's order: each team's area bubble, then each team's bubble over the altar itself).</summary>
    private void OpenAltarSight(AltarState altar)
    {
        foreach (var team in new[] { Team.Order, Team.Chaos })
            altar.AreaSight[team] = _world.AddTimedVisionBubble(team, altar.Position, AltarVisionRadius, Permanent, revealStealth: true);
        foreach (var team in new[] { Team.Order, Team.Chaos })
            _world.AddTimedVisionBubble(team, altar.Position, AltarSelfVisionRadius, Permanent, revealStealth: true);
    }

    /// <summary>A capture: the area bubbles go, the capturing team gets a new one (Riot sends both removals, then the add, at the capture).</summary>
    private void CaptureAltarSight(AltarState altar)
    {
        foreach (var bubble in altar.AreaSight.Values) _world.TryRemoveTimedVisionBubble(bubble, out _);
        altar.AreaSight.Clear();
        if (altar.Owner is Team.Order or Team.Chaos)
            altar.AreaSight[altar.Owner] = _world.AddTimedVisionBubble(altar.Owner, altar.Position, AltarVisionRadius, Permanent, revealStealth: true);
    }

    private void Step(AltarState altar, double now, double dt)
    {
        PresentTimers(altar, now);
        if (now < AltarUnlockSeconds || now < altar.LockedUntil)
        {
            altar.Capturing = Team.Neutral;
            altar.Progress = 0.0;
            PresentCapture(altar, []);
            return;
        }
        StepCapture(altar, now, dt);
        // The champions whose stand is building the capture carry its beam.
        var building = altar.Capturing != Team.Neutral && OnAltar(altar, altar.Capturing) > 0 &&
                       OnAltar(altar, altar.Capturing == Team.Order ? Team.Chaos : Team.Order) == 0;
        PresentCapture(altar, building ? Standing(altar, altar.Capturing) : []);
    }

    private void StepCapture(AltarState altar, double now, double dt)
    {
        var order = OnAltar(altar, Team.Order);
        var chaos = OnAltar(altar, Team.Chaos);
        if (altar.Capturing == Team.Neutral)
        {
            // A team takes an altar it does not hold, alone on it.
            if (order > 0 && chaos == 0 && altar.Owner != Team.Order) altar.Capturing = Team.Order;
            else if (chaos > 0 && order == 0 && altar.Owner != Team.Chaos) altar.Capturing = Team.Chaos;
            else return;
        }
        var capturers = altar.Capturing == Team.Order ? order : chaos;
        var opposed = altar.Capturing == Team.Order ? chaos : order;
        if (capturers > 0 && opposed == 0) altar.Progress += dt / CaptureSeconds;
        else if (capturers == 0) altar.Progress -= dt / CaptureSeconds;
        // Both teams on it: the capture pauses.
        if (altar.Progress <= 0.0)
        {
            altar.Progress = 0.0;
            altar.Capturing = Team.Neutral;
            return;
        }
        if (altar.Progress < 1.0) return;
        // OnCaptureAltar to both teams, the capturing champion as its source (TreelineAnnouncements.AltarCaptured).
        var capturer = _world.Heroes().FirstOrDefault(hero => hero.Alive && hero.Team == altar.Capturing &&
            Math.Pow(hero.Position.X - altar.Position.X, 2) + Math.Pow(hero.Position.Z - altar.Position.Z, 2) <= CaptureRadius * CaptureRadius);
        var before = altar.Owner;
        altar.Owner = altar.Capturing;
        altar.LockedUntil = now + AltarLockSeconds;
        altar.Captures++;
        altar.Capturing = Team.Neutral;
        altar.Progress = 0.0;
        _log?.Write("GAMEPLAY", "INFO", "treeline.altar.captured", new Dictionary<string, object?>
        {
            ["altar"] = altar.Name, ["team"] = altar.Owner.ToString(), ["at"] = now, ["locked_until"] = altar.LockedUntil,
        });
        CaptureAltarSight(altar);
        PresentCaptured(altar, before, capturer, now);
        if (Send is { } send && TreelineAnnouncements.AltarCaptured(altar, ReferenceEquals(altar, Altars[0]) ? 0 : 1, capturer) is { } announcement) send(announcement);
    }

    private List<Entity> Standing(AltarState altar, Team team) => _world.Heroes().Where(hero => hero.Alive && hero.Team == team &&
        Math.Sqrt((hero.Position.X - altar.Position.X) * (hero.Position.X - altar.Position.X) +
                  (hero.Position.Z - altar.Position.Z) * (hero.Position.Z - altar.Position.Z)) <= CaptureRadius).ToList();

    private int OnAltar(AltarState altar, Team team) => _world.Heroes().Count(hero => hero.Alive && hero.Team == team &&
        Math.Sqrt((hero.Position.X - altar.Position.X) * (hero.Position.X - altar.Position.X) +
                  (hero.Position.Z - altar.Position.Z) * (hero.Position.Z - altar.Position.Z)) <= CaptureRadius);

    private static bool Has(Entity unit, string buff) => unit.Buffs.Any(state => string.Equals(state.Name, buff, StringComparison.OrdinalIgnoreCase));

    private Entity? Spawn(string character, Position2 at)
    {
        try
        {
            if (_unitScripts.SpawnEncounterUnit(character, at, Team.Neutral) is not { } unit) return null;
            unit.NotTargetableToAlly = true;
            unit.NotTargetableToEnemy = true;
            return unit;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            _log?.Write("GAMEPLAY", "ERROR", "treeline.spawn.failed", new Dictionary<string, object?> { ["character"] = character, ["error"] = ex.Message });
            return null;
        }
    }

    /// <summary>One Shadow Altar: who holds it, until when it is locked, and the capture in progress.</summary>
    public sealed class AltarState(string character, string name, Position2 position)
    {
        public string Character { get; } = character;

        /// <summary>The announcer's name of the altar (OnCaptureAltar's @altar@: LeftAltar is the West altar, RightAltar the East one).</summary>
        public string Name { get; } = name;

        public Position2 Position { get; } = position;
        public Entity? Unit { get; internal set; }
        public Team Owner { get; internal set; } = Team.Neutral;
        public double LockedUntil { get; internal set; }
        public Team Capturing { get; internal set; } = Team.Neutral;

        /// <summary>The capture's share done, 0 to 1.</summary>
        public double Progress { get; internal set; }

        public int Captures { get; internal set; }

        // What the clients are shown (TwistedTreelineScript.Presentation.cs).
        /// <summary>The opening unlock has passed.</summary>
        public bool Unlocked { get; internal set; }

        /// <summary>A capture's 90 s lock is running.</summary>
        public bool Locked { get; internal set; }

        internal double LockEffectDue, OpenDue, SentMana;
        internal uint LockFx, LockFlashFx, UnlockFx, UnlockSoundFx, OwnedFx, CaptureSoundFx, LanternFx;
        internal int Lantern;

        /// <summary>The altar has opened once (UnlockSequence): its lantern shows from then on.</summary>
        internal bool Opened;
        internal readonly Dictionary<uint, uint> Beams = [];

        /// <summary>The live area bubble of each team that sees the altar's platform (<see cref="AltarVisionRadius"/>).</summary>
        internal readonly Dictionary<Team, uint> AreaSight = [];
    }
}

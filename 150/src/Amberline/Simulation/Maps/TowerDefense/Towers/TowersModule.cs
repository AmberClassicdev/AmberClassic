using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Simulation.Buffs;
using Amberline.Simulation.Maps.TowerDefense.Rules;

namespace Amberline.Simulation.Maps.TowerDefense.Towers;

/// <summary>The towers: building, selling, upgrading, and what they do at each step. The player's side is in <see cref="TowerMenus"/>.</summary>
internal sealed class TowersModule : ITowerDefenseModule
{
    /// <summary>The engine's basic attack only marks the hit; the tower's damage follows it, of the tower's own type.</summary>
    private const double MarkerDamage = 1.0;
    private const double LongestPeriod = 0.4;
    private const double AuraBeat = 0.5, FieldBeat = 0.25, TrapReach = 90.0;
    private const int TrapsPerTower = 8;
    /// <summary>What a target beside the first one takes of a hit.</summary>
    private const double ExtraShare = 0.5;
    /// <summary>Two towers fuse when no more than this lies between them.</summary>
    private const double FusionGap = 200.0;
    /// <summary>How much bigger a fused tower stands, and for how long its buff holds: any game is shorter.</summary>
    private const double FusionGrowth = 0.35, FusionTime = 100000.0;
    internal const double FusionScale = 1.0 + FusionGrowth;
    /// <summary>The reach the engine gets for a tower that strikes the whole map.</summary>
    private const double WholeMapRange = 25000.0;
    private const double BlastRadius = 200.0;
    /// <summary>What a blow that takes a share of the maximum health takes from a boss.</summary>
    private const double BossPercent = 0.2;

    private sealed record Trap(Tower Owner, Position2 At, uint Fx, Entity? Unit, double Armed);

    private readonly List<Tower> _towers = [];
    private readonly Dictionary<uint, Tower> _byUnit = [];
    private readonly List<(Tower Tower, TowerDefenseEnemy Enemy)> _landed = [];
    private readonly List<Trap> _traps = [];
    private readonly List<(Tower Tower, Position2 At, double Amount)> _blasts = [];
    private readonly Dictionary<Tower, uint> _auras = [];
    private readonly Random _random = new(20121219);
    private IReadOnlyList<PowerSpot> _spots = [];
    private ITowerDefenseGame _game = null!;
    private Afflictions _afflictions = null!;
    private TowerMenus _menus = null!;
    private TowerTips _tips = null!;
    private TowerShop _shop = null!;
    private TowerTrials? _trials;
    private bool _striking;
    private double _nextAura, _nextField;

    /// <summary>What marks each kind of place on the ground.</summary>
    private static readonly Dictionary<PowerKind, string> SpotMarks = new()
    {
        [PowerKind.Damage] = "NeutralMonster_buf_red_offense", [PowerKind.Speed] = "regen_rune_buf", [PowerKind.Range] = "NeutralMonster_buf_blue_defense",
    };
    private const string ShockEffect = "BrandConflagration_tar";

    public IReadOnlyList<Tower> Towers => _towers;

    public void Start(ITowerDefenseGame game)
    {
        _game = game;
        _afflictions = new Afflictions(game, (tower, enemy, amount) => Strike(tower, enemy, amount), (tower, enemy) =>
        {
            tower.Root.Shocks++;
            Effect(ShockEffect, enemy.Unit.Position, enemy.Unit);
        });
        if (TdFeatures.Has(TdFeatures.Spots)) MarkSpots();
        _shop = new TowerShop(game, this);
        _menus = new TowerMenus(game, this, _shop);
        _tips = new TowerTips(game, this);
        game.EnemyDamaged += OnDamaged;
        game.EnemyKilled += (enemy, killer) =>
        {
            _afflictions.Forget(enemy);
            if (killer is null || TowerOf(killer) is not { } tower) return;
            tower = tower.Root;
            tower.Kills++;
            if (tower.Stats[TowerStat.Bounty] + (tower.Twin?.Stats[TowerStat.Bounty] ?? 0.0) is > 0 and var bounty) _game.Give(tower.Owner, bounty, enemy.Unit);
            // At the next step: the engine is still in the middle of this death.
            if (tower.Stats[TowerStat.KillBlast] is > 0 and var blast) _blasts.Add((tower, enemy.Unit.Position, enemy.Unit.MaxHealth * blast));
        };
        game.EnemyLeaked += _afflictions.Forget;
        game.WaveEnded += _ => { foreach (var tower in _towers) if (tower.Stats[TowerStat.Income] is > 0 and var income) Earn(tower, income); };
        if (TdFeatures.Has(TdFeatures.Ranks)) game.WaveEnded += _ => Season();
        if (Environment.GetEnvironmentVariable("AMBERLINE_TD_TRY") is { Length: > 0 } trials) _trials = new TowerTrials(game, this, trials);
    }

    public void Tick(double now)
    {
        foreach (var (tower, enemy) in _landed.ToArray()) if (enemy.Unit.Alive) Land(tower, enemy);
        _landed.Clear();
        foreach (var (tower, at, amount) in _blasts.ToArray())
        {
            Effect(tower.Kind.Fx.GetValueOrDefault("splash") ?? tower.Twin?.Kind.Fx.GetValueOrDefault("splash"), at);
            foreach (var enemy in Around(at, BlastRadius).Where(enemy => CanStrike(tower, enemy))) Strike(tower, enemy, amount);
            _blasts.Remove((tower, at, amount));
        }
        if (now >= _nextAura) { _nextAura = now + AuraBeat; RefreshAuras(); }
        if (now >= _nextField) { _nextField = now + FieldBeat; foreach (var tower in _towers) Field(tower); }
        for (var index = 0; index < _towers.Count; index++) Act(_towers[index], now);
        TickTraps(now);
        _afflictions.Tick();
        _menus.Tick(now);
        _tips.Tick(now);
        _shop.Tick(now);
        _trials?.Tick(now);
    }

    // ---------------------------------------------------------------- Building

    /// <summary>
    /// A tower's unit is a model only: the champion's own passive is not run on it (it expects a player's champion with its spells). The turret and
    /// the inhibitor keep theirs.
    /// </summary>
    private Entity? Body(string skin, Position2 at) =>
        skin.StartsWith("Order", StringComparison.Ordinal)
            ? _game.Engine.Units.SpawnEncounterUnit(skin, at, Team.Order)
            : _game.Engine.Units.Buffs?.SpawnModelOnly(skin, at, Team.Order);

    public Tower? TowerOf(Entity unit) => _byUnit.GetValueOrDefault(unit.NetId);
    public Tower? TowerOf(uint netId) => _byUnit.GetValueOrDefault(netId);
    public TowerDefensePlayer? OwnerOf(Entity unit) => TowerOf(unit)?.Owner;

    /// <summary>Draws the game's marked places and shows them on the ground. A player alone only has the first lane.</summary>
    private void MarkSpots()
    {
        _spots = PowerSpots.Draw(_game.Map, _game.Players.Count == 1 ? 1 : _game.Map.Lanes.Count, new Random(TdFeatures.Seed));
        foreach (var spot in _spots)
        {
            _game.Engine.Spells.Effects.CreateEffect(SpotMarks[spot.Kind], spot.At, persistent: true);
            _game.Engine.Log?.Write("GAMEPLAY", "INFO", "td.spot", new Dictionary<string, object?>
            {
                ["kind"] = spot.Kind.ToString(), ["lane"] = spot.Lane, ["x"] = Math.Round(spot.At.X), ["z"] = Math.Round(spot.At.Z),
            });
        }
    }

    /// <summary>The marked place a player's tower would stand on. In a duel each one has only those of their own lane.</summary>
    public PowerSpot? SpotAt(TowerDefensePlayer player, Position2 at) => _spots.Under(at, TdFeatures.Duel ? player.Lane : null);

    /// <summary>A wave ended: one more for the towers that took part, and a rank for those that have their count.</summary>
    private void Season()
    {
        foreach (var tower in _towers.Where(tower => tower.Parent is null && tower.Fired).ToArray())
        {
            var before = tower.Rank;
            tower.Waves++;
            if (tower.Rank == before) continue;
            Refresh(tower);
            if (tower.Twin is { } twin) Refresh(twin);
            _nextAura = 0;
            Effect("LevelUp_glb", tower.Unit.Position, tower.Unit);
        }
    }

    /// <summary>Null when a player's tower of this kind may stand there, else the reason for the player.</summary>
    public string? Refusal(TowerDefensePlayer player, TowerKind kind, Position2 at)
    {
        if (!_game.Map.CanBuild(at, kind.Size)) return "Impossible de construire ici";
        if (TdFeatures.Duel && _spots.Blocks(at, kind.Size, player.Lane)) return "Point de puissance de l'adversaire";
        return _towers.Any(tower => tower.Parent is null && Distance(tower.Unit.Position, at) < kind.Size + tower.Size) ? "Trop près d'une autre tour" : null;
    }

    public Tower? Build(TowerDefensePlayer player, TowerKind kind, Position2 at)
    {
        if (Body(kind.Skin, at) is not { } unit) return null;
        var tower = new Tower(player, unit, new TowerBuild(kind));
        Register(tower);
        Effect("LevelUp_glb", at, unit);
        return tower;
    }

    public void Upgrade(Tower tower, int branch)
    {
        tower.Build.Upgrade(branch);
        Refresh(tower);
        Effect("LevelUp_glb", tower.Unit.Position, tower.Unit);
    }

    /// <summary>The towers this one can fuse with now, the nearest first.</summary>
    public IEnumerable<Tower> Partners(Tower tower) => !tower.Build.AtTop || tower.Fusion is not null ? []
        : _towers.Where(other => other != tower && other.Parent is null && other.Fusion is null && other.Build.AtTop && other.Owner == tower.Owner
                && Distance(other.Unit.Position, tower.Unit.Position) <= tower.Size + other.Size + FusionGap)
            .OrderBy(other => Distance(other.Unit.Position, tower.Unit.Position));

    /// <summary>Makes one tower of two, where the first stands; the other's place is free again. Null when the new one cannot appear.</summary>
    public Tower? Fuse(Tower tower, Tower partner)
    {
        if (TowerCatalog.Fusion(tower.Kind, partner.Kind) is not { } fusion) return null;
        // A body wider than the chosen tower's may only fit where the other one stands.
        var at = !_game.Map.CanBuild(tower.Unit.Position, fusion.Size) && _game.Map.CanBuild(partner.Unit.Position, fusion.Size)
            ? partner.Unit.Position : tower.Unit.Position;
        if (Body(fusion.First.Skin, at) is not { } unit) return null;
        var (first, second) = tower.Kind == fusion.First ? (tower, partner) : (partner, tower);
        var fused = new Tower(tower.Owner, unit, first.Build)
        {
            Fusion = fusion, Aim = fusion.Aim, Fired = tower.Fired || partner.Fired, Kills = tower.Kills + partner.Kills, Dealt = tower.Dealt + partner.Dealt,
            Waves = Math.Max(tower.Waves, partner.Waves), Shocks = tower.Shocks + partner.Shocks,
        };
        fused.Twin = new Tower(tower.Owner, unit, second.Build, fused);
        Remove(tower);
        Remove(partner);
        _game.Engine.Spells.Buffs.Add(unit, "TowerFusion", BuffType.Internal, FusionTime, unit.NetId, new BuffPayload { ScaleSkinCoef = FusionGrowth });
        Register(fused);
        _towers.Add(fused.Twin);
        fused.Twin.NextBeat = fused.Twin.NextTrap = fused.NextBeat;
        Refresh(fused.Twin);
        Effect("LevelUp_glb", at, unit);
        return fused;
    }

    public void Sell(Tower tower)
    {
        _game.Give(tower.Owner, tower.SellPrice);
        Remove(tower);
    }

    private void Register(Tower tower)
    {
        tower.Unit.Speed = 0;
        tower.Unit.AttackDamage = MarkerDamage;
        tower.NextBeat = tower.NextTrap = _game.Now + 1.0;
        _towers.Add(tower);
        _byUnit[tower.Unit.NetId] = tower;
        _game.Towers.Add(tower.Unit);
        if (tower.Parent is null) tower.Spot = SpotAt(tower.Owner, tower.Unit.Position);
        Refresh(tower);
        _nextAura = 0;
    }

    private void Remove(Tower tower)
    {
        foreach (var pet in tower.Pets.ToArray()) Remove(pet);
        tower.Parent?.Pets.Remove(tower);
        if (tower.Twin is { } twin)
        {
            foreach (var pet in twin.Pets.ToArray()) Remove(pet);
            _towers.Remove(twin);
            Forget(twin);
        }
        _towers.Remove(tower);
        _byUnit.Remove(tower.Unit.NetId);
        _game.Towers.Remove(tower.Unit);
        Forget(tower);
        _game.Engine.Combat.Kill(tower.Unit);
        _nextAura = 0;
    }

    private void Forget(Tower tower)
    {
        foreach (var trap in _traps.Where(trap => trap.Owner == tower).ToArray()) Clear(trap);
        if (_auras.Remove(tower, out var aura)) _game.Engine.Spells.Effects.KillEffect(aura);
    }

    /// <summary>Gives the engine and the client a tower's numbers after they changed.</summary>
    private void Refresh(Tower tower)
    {
        tower.Stats = tower.IsPet ? PetStats(tower.Parent!) : tower.Build.Stats();
        if (!tower.IsPet && tower.Root.Fusion is { } fusion) tower.Stats.Strengthen(fusion.BonusOf(tower.IsTwin));
        if (!tower.IsPet)
        {
            // A small turret takes them with its parent's numbers.
            TowerRanks.Apply(tower.Stats, tower.Rank);
            tower.Root.Spot?.Apply(tower.Stats);
        }
        if (!tower.IsTwin) tower.Unit.AttackRange = tower.Stats[TowerStat.WholeMap] > 0 ? WholeMapRange : tower.Stats[TowerStat.Range];
        ShowSpeed(tower);
        if (tower.IsPet) return;
        for (var wanted = (int)tower.Stats[TowerStat.Pets]; tower.Pets.Count < wanted;)
            if (!BuildPet(tower)) break;
        foreach (var pet in tower.Pets) Refresh(pet);
    }

    private static TowerStats PetStats(Tower parent) => new(new Dictionary<string, double>
    {
        [TowerStat.Damage] = parent.Stats[TowerStat.Damage] * parent.Stats[TowerStat.PetDamage], [TowerStat.Speed] = 1.25,
        [TowerStat.Range] = parent.Stats[TowerStat.Range], [TowerStat.Detect] = parent.Stats[TowerStat.Detect],
        [TowerStat.WholeMap] = parent.Stats[TowerStat.WholeMap],
    });

    private bool BuildPet(Tower tower)
    {
        for (var turn = 0; turn < 24; turn++)
        {
            var angle = turn * Math.PI / 4 + turn / 8 * Math.PI / 8;
            var away = 130.0 + turn / 8 * 50.0;
            var at = new Position2(tower.Unit.Position.X + away * Math.Cos(angle), tower.Unit.Position.Z + away * Math.Sin(angle));
            if (!_game.Map.CanBuild(at, 40) || _towers.Any(other => Distance(other.Unit.Position, at) < 90)) continue;
            if (_game.Engine.Units.SpawnEncounterUnit(tower.Kind.Fx["pet"], at, Team.Order) is not { } unit) return false;
            var pet = new Tower(tower.Owner, unit, tower.Build, tower);
            tower.Pets.Add(pet);
            Register(pet);
            return true;
        }
        return false;
    }

    private void ShowSpeed(Tower tower)
    {
        var speed = tower.Speed(_game.Now);
        if (tower.IsTwin || tower.Kind.Mode != TowerMode.Attack || speed == tower.ShownSpeed) return;
        tower.ShownSpeed = speed;
        var fastest = 1.0 / LongestPeriod;
        tower.Overspeed = Math.Max(1.0, speed / fastest);
        // The first call sets the unit's timing baseline when the spawn left none.
        BuffLifecycle.IncreaseNpcBaseAttackSpeed(tower.Unit, 0.0);
        if (tower.Unit.AttackTimingBaseline is not { } timing) return;
        BuffLifecycle.IncreaseNpcBaseAttackSpeed(tower.Unit, Math.Min(speed, fastest) * timing.BasePeriod - timing.BaseAttackSpeed);
        _game.Engine.Spells.Effects.SendAttackSpeed(tower.Unit);
    }

    // ---------------------------------------------------------------- Each step

    private void Act(Tower tower, double now)
    {
        if (tower.Stats[TowerStat.TrapEvery] is > 0 and var every && now >= tower.NextTrap)
        {
            tower.NextTrap = now + every / Math.Max(1.0, 1.0 + tower.AuraSpeed);
            LayTrap(tower);
        }
        switch (tower.Kind.Mode)
        {
            case TowerMode.Attack when tower.IsTwin:
                // The unit's own attacks are the first half's: the second strikes beside them.
                if (now < tower.NextBeat || Pick(tower) is not { } aimed) return;
                var pace = tower.Speed(now);
                tower.Overspeed = Math.Max(1.0, pace * LongestPeriod);
                tower.NextBeat = now + Math.Max(LongestPeriod, 1.0 / pace);
                tower.Root.Fired = true;
                Effect(tower.Kind.Fx.GetValueOrDefault("hit"), aimed.Unit.Position, aimed.Unit);
                Land(tower, aimed);
                break;
            case TowerMode.Attack:
                if (tower.HasteUntil > 0 && now >= tower.HasteUntil) { tower.HasteUntil = 0; ShowSpeed(tower); }
                if (tower.Unit.AttackCooldown > 0.0 || Pick(tower) is not { } target) return;
                if (!_game.Engine.Combat.QueueBasicAttack(tower.Unit, target.Unit)) return;
                tower.Swings = Math.Min(tower.Swings + 1, 2);
                tower.Fired = true;
                tower.Root.Fired = true;
                break;
            case TowerMode.Pulse or TowerMode.Global:
                if (now < tower.NextBeat) return;
                var struck = _game.Enemies.Where(enemy => enemy.Unit.Alive && CanStrike(tower, enemy) && (tower.Kind.Mode == TowerMode.Global || InRange(tower, enemy))).ToArray();
                if (struck.Length == 0) return;
                tower.NextBeat = now + 1.0 / tower.Speed(now);
                tower.Root.Fired = true;
                Animate(tower, tower.Kind.Fx.GetValueOrDefault("anim"));
                Effect(tower.Kind.Fx.GetValueOrDefault("nova"), tower.Unit.Position, tower.Unit);
                tower.Hits++;
                foreach (var enemy in struck)
                {
                    Effect(tower.Kind.Fx.GetValueOrDefault("hit"), enemy.Unit.Position, enemy.Unit);
                    Blow(tower, enemy, 1.0);
                }
                break;
        }
    }

    /// <summary>A cloaked enemy in the range of a tower that detects is seen by every tower, as long as it stays there.</summary>
    public bool CanStrike(Tower tower, TowerDefenseEnemy enemy) =>
        TowerSight.Reaches(tower.Kind.GroundOnly, enemy)
        && (!TowerSight.Is(enemy, TdTraits.Cloaked) || tower.Detects || _towers.Any(other => other.Detects && InRange(other, enemy)));

    private TowerDefenseEnemy? Pick(Tower tower)
    {
        var inRange = _game.Enemies.Where(enemy => enemy.Unit.Alive && InRange(tower, enemy) && CanStrike(tower, enemy));
        return tower.Root.Aim switch
        {
            TowerAim.Last => inRange.LastOrDefault(),
            TowerAim.Strongest => inRange.MaxBy(enemy => enemy.Unit.Health),
            TowerAim.Nearest => inRange.MinBy(enemy => Distance(tower.Unit.Position, enemy.Unit.Position)),
            _ => inRange.FirstOrDefault(),
        };
    }

    private void OnDamaged(TowerDefenseEnemy enemy, Entity source, double amount, TowerDefenseSource kind)
    {
        if (TowerOf(source) is not { } tower) return;
        tower.Root.Dealt += amount;
        if (_striking || tower.Swings == 0) return;
        tower.Swings--;
        // Handled at the next step: the engine is still in the middle of this hit.
        _landed.Add((tower, enemy));
    }

    /// <summary>A basic attack reached its target.</summary>
    private void Land(Tower tower, TowerDefenseEnemy enemy)
    {
        var stats = tower.Stats;
        tower.Hits++;
        Blow(tower, enemy, tower.Overspeed);
        if (stats[TowerStat.Splash] is > 0 and var radius)
        {
            Effect(tower.Kind.Fx.GetValueOrDefault("splash"), enemy.Unit.Position);
            foreach (var other in Around(enemy.Unit.Position, radius).Where(other => other != enemy && CanStrike(tower, other)))
                Blow(tower, other, tower.Overspeed * stats.Or(TowerStat.SplashShare, 0.6));
        }
        var more = (int)stats[TowerStat.Targets];
        foreach (var other in _game.Enemies.Where(other => more > 0 && other != enemy && other.Unit.Alive && InRange(tower, other) && CanStrike(tower, other)).Take(more).ToArray())
        {
            Effect(tower.Kind.Fx.GetValueOrDefault("extra"), other.Unit.Position, other.Unit);
            Blow(tower, other, tower.Overspeed * ExtraShare);
        }
    }

    /// <summary>One blow with everything the tower's hits carry.</summary>
    private void Blow(Tower tower, TowerDefenseEnemy enemy, double share)
    {
        var stats = tower.Stats;
        var boss = Afflictions.IsBoss(enemy);
        var amount = tower.Damage * share;
        if (_random.NextDouble() < stats[TowerStat.Critical]) amount *= 2.0 + stats[TowerStat.CriticalDamage];
        if (tower.IsPet && tower.Root is { Twin: { } twin } root && root.Stats[TowerStat.PetCarry] > 0)
            foreach (var half in new[] { root, twin }) Wound(half, tower, enemy, amount);
        else Wound(tower, tower, enemy, amount);
        amount += enemy.Unit.MaxHealth * stats[TowerStat.Percent] * (boss ? BossPercent : 1.0);
        Strike(tower, enemy, amount);
        if (enemy.Unit.Alive && !boss && enemy.Unit.Health <= enemy.Unit.MaxHealth * stats[TowerStat.Execute]) _game.Engine.Combat.Kill(enemy.Unit, tower.Unit.NetId);
    }

    /// <summary>What a blow leaves on an enemy, from the stats of <paramref name="from"/> and at the rhythm of the one that struck.</summary>
    private void Wound(Tower from, Tower striker, TowerDefenseEnemy enemy, double amount)
    {
        var stats = from.Stats;
        _afflictions.Shred(enemy, stats[TowerStat.Shred], Afflictions.WoundTime);
        _afflictions.Weaken(enemy, stats[TowerStat.Weaken], Afflictions.WoundTime);
        _afflictions.Slow(from, enemy, stats[TowerStat.Slow], stats.Or(TowerStat.SlowTime, 1.5));
        if (stats[TowerStat.Burn] is > 0 and var burn) _afflictions.Burn(striker, enemy, amount * burn, stats.Or(TowerStat.BurnTime, 3.0));
        if (Due(striker, stats[TowerStat.StunEvery]) && stats[TowerStat.Stun] > 0) _afflictions.Stun(striker, enemy, stats[TowerStat.Stun]);
        if (!Afflictions.IsBoss(enemy) && Due(striker, stats[TowerStat.PushEvery])) Push(enemy, stats[TowerStat.Push]);
    }

    private static bool Due(Tower tower, double every) => every > 0 && tower.Hits % (int)every == 0;

    private void Strike(Tower tower, TowerDefenseEnemy enemy, double amount)
    {
        if (!enemy.Unit.Alive || amount <= 0.0) return;
        _striking = true;
        try
        {
            _game.Engine.Spells.Combat.ApplyDamage(tower.Unit, enemy.Unit, amount * (1.0 + _afflictions.Weakness(enemy)) * Shatter(tower, enemy),
                tower.Kind.Magic ? DamageType.Magic : DamageType.Physical, DamageSourceKind.Spell);
        }
        finally { _striking = false; }
    }

    private double Shatter(Tower tower, TowerDefenseEnemy enemy) =>
        TdFeatures.Has(TdFeatures.Reactions) ? Reactions.Shatter(_afflictions.StunnedBy(enemy), tower.Root, tower.Kind.Magic) : 1.0;

    private void Push(TowerDefenseEnemy enemy, double distance)
    {
        if (distance <= 0 || !enemy.Unit.Alive) return;
        var lane = _game.Map.Lanes[enemy.Spawn.Lane];
        var unit = enemy.Unit;
        enemy.Progress = Math.Max(0.0, enemy.Progress - distance);
        unit.ForcedMove = null;
        unit.Position = lane.At(enemy.Progress);
        unit.ForcedMoveGrace = 0.5;
        unit.Waypoints.Clear();
        unit.AnchorPath = [unit.Position];
        unit.LastAnchorTime = _game.Engine.Spells.CurrentTime;
        _game.Engine.Movement.Teleported(unit);
        unit.TeleportId = unchecked((byte)(unit.TeleportId + 1));
        _game.Engine.Spells.Effects.SendTeleport(unit, unit.Position, unit.TeleportId, _game.Engine.World.Clock.SyncId(), null);
    }

    private void Field(Tower tower)
    {
        var stats = tower.Stats;
        const double stay = FieldBeat * 2.5;
        var scorch = stats[TowerStat.Scorch];
        if (tower.Kind.Mode != TowerMode.Field && scorch <= 0) return;
        foreach (var enemy in _game.Enemies.Where(enemy => enemy.Unit.Alive && InRange(tower, enemy) && CanStrike(tower, enemy)).ToArray())
        {
            tower.Root.Fired = true;
            if (scorch > 0) _afflictions.Burn(tower, enemy, tower.Damage * scorch, stats.Or(TowerStat.BurnTime, 2.0));
            if (tower.Kind.Mode != TowerMode.Field) continue;
            _afflictions.Slow(tower, enemy, stats[TowerStat.Slow], stay);
            _afflictions.Shred(enemy, stats[TowerStat.Shred], stay);
            _afflictions.Weaken(enemy, stats[TowerStat.Weaken], stay);
            if (stats[TowerStat.Burn] is > 0 and var burn) _afflictions.Burn(tower, enemy, tower.Damage * burn, 1.0);
        }
    }

    private void RefreshAuras()
    {
        foreach (var tower in _towers)
        {
            tower.AuraDamage = tower.AuraSpeed = 0;
            tower.AuraDetect = false;
            foreach (var other in _towers)
            {
                if (other == tower || other.IsPet || Distance(other.Unit.Position, tower.Unit.Position) > other.Stats[TowerStat.AuraRange]) continue;
                tower.AuraDamage = Math.Max(tower.AuraDamage, other.Stats[TowerStat.AuraDamage]);
                tower.AuraSpeed = Math.Max(tower.AuraSpeed, other.Stats[TowerStat.AuraSpeed]);
                tower.AuraDetect |= other.Stats[TowerStat.AuraDetect] > 0;
            }
            ShowSpeed(tower);
            if (tower.Kind.Fx.TryGetValue("aura", out var aura) && !_auras.ContainsKey(tower))
                _auras[tower] = _game.Engine.Spells.Effects.CreateEffect(aura, tower.Unit.Position, bindNetId: tower.Unit.NetId, persistent: true);
        }
    }

    // ---------------------------------------------------------------- Traps

    private void LayTrap(Tower tower)
    {
        if (_traps.Count(trap => trap.Owner == tower) >= TrapsPerTower) return;
        List<Position2> path = [];
        foreach (var lane in _game.Map.Lanes)
            for (var distance = 0.0; distance < lane.Total; distance += 60)
                if (lane.At(distance) is var at && Distance(at, tower.Unit.Position) <= tower.Stats[TowerStat.Range] && _traps.All(trap => Distance(trap.At, at) > 100)) path.Add(at);
        if (path.Count == 0) return;
        tower.Root.Fired = true;
        var point = path[_random.Next(path.Count)];
        var unit = tower.Kind.Fx.TryGetValue("trapSkin", out var skin) ? _game.Engine.Units.SpawnEncounterUnit(skin, point, Team.Order) : null;
        var fx = tower.Kind.Fx.TryGetValue("trap", out var name) ? _game.Engine.Spells.Effects.CreateEffect(name, point, persistent: true) : 0;
        _traps.Add(new Trap(tower, point, fx, unit, _game.Now + 0.5));
    }

    private void TickTraps(double now)
    {
        foreach (var trap in _traps.ToArray())
        {
            if (now < trap.Armed || !Around(trap.At, TrapReach).Any(enemy => TowerSight.Reaches(true, enemy))) continue;
            Clear(trap);
            var (tower, stats) = (trap.Owner, trap.Owner.Stats);
            Effect(tower.Kind.Fx.GetValueOrDefault("trapHit"), trap.At);
            foreach (var enemy in Around(trap.At, Math.Max(TrapReach, stats[TowerStat.TrapSplash])).Where(enemy => TowerSight.Reaches(true, enemy)))
            {
                _afflictions.Slow(tower, enemy, stats[TowerStat.TrapSlow], 3.0);
                if (stats[TowerStat.TrapBurn] is > 0 and var burn) _afflictions.Burn(tower, enemy, tower.Damage * burn, 4.0);
                Strike(tower, enemy, tower.Damage * stats[TowerStat.TrapDamage]);
                if (!enemy.Unit.Alive && stats[TowerStat.TrapBounty] is > 0 and var bounty) _game.Give(tower.Owner, bounty, enemy.Unit);
                if (stats[TowerStat.TrapStun] is > 0 and var stun) _afflictions.Stun(tower, enemy, stun);
            }
        }
    }

    private void Clear(Trap trap)
    {
        _traps.Remove(trap);
        if (trap.Fx != 0) _game.Engine.Spells.Effects.KillEffect(trap.Fx);
        if (trap.Unit is { Alive: true } unit) _game.Engine.Combat.Kill(unit);
    }

    // ---------------------------------------------------------------- Ultimates

    /// <summary>Null when the ultimate went off, else the reason for the player.</summary>
    public string? FireUltimate(Tower tower)
    {
        var ultimate = tower.Kind.Ultimate;
        if (!tower.Build.AtTop) return "Il faut une branche au dernier palier";
        if (_game.Now < tower.UltimateReady) return $"Prêt dans {Math.Ceiling(tower.UltimateReady - _game.Now - 1e-6)} s";
        var seen = _game.Enemies.Where(enemy => enemy.Unit.Alive && CanStrike(tower, enemy)).ToArray();
        TowerDefenseEnemy[] struck = [];
        switch (ultimate.Target)
        {
            case "gold": Earn(tower, ultimate["gold"]); break;
            case "self":
                foreach (var one in tower.Pets.Prepend(tower))
                {
                    (one.Haste, one.HasteUntil) = (ultimate["haste"], _game.Now + ultimate["hasteTime"]);
                    ShowSpeed(one);
                    Effect(ultimate.Fx, one.Unit.Position, one.Unit);
                }
                break;
            case "all": struck = seen; break;
            case "zone": struck = seen.Where(enemy => Distance(enemy.Unit.Position, tower.Unit.Position) <= ultimate["radius"]).ToArray(); break;
            default:
                var target = ultimate.Target == "strongest" ? seen.MaxBy(enemy => enemy.Unit.Health) : seen.FirstOrDefault();
                if (target is null) break;
                Effect(ultimate.Fx, target.Unit.Position);
                struck = seen.Where(enemy => enemy == target || Distance(enemy.Unit.Position, target.Unit.Position) <= ultimate["radius"]).ToArray();
                break;
        }
        if (struck.Length == 0 && ultimate.Target is not ("gold" or "self")) return "Aucun ennemi à toucher";
        tower.UltimateReady = _game.Now + ultimate.Cooldown;
        tower.Root.Fired = true;
        Animate(tower, ultimate.Animation);
        if (ultimate.Target is "zone" or "all" or "gold") Effect(ultimate.Fx, tower.Unit.Position, tower.Unit);
        foreach (var enemy in struck)
        {
            if (ultimate.Target is "all") Effect(ultimate.Fx, enemy.Unit.Position, enemy.Unit);
            _afflictions.Slow(tower, enemy, ultimate["slow"], ultimate["slowTime"]);
            if (ultimate["burn"] > 0) _afflictions.Burn(tower, enemy, tower.Damage * ultimate["burn"], ultimate["burnTime"]);
            Strike(tower, enemy, tower.Damage * ultimate["damage"]);
            if (!enemy.Unit.Alive) continue;
            if (ultimate["push"] > 0 && !Afflictions.IsBoss(enemy)) Push(enemy, ultimate["push"]);
            if (ultimate["stun"] > 0) _afflictions.Stun(tower, enemy, ultimate["stun"]);
        }
        return null;
    }

    // ---------------------------------------------------------------- Helpers

    private void Earn(Tower tower, double gold) => _game.Give(tower.Owner, gold);

    private bool InRange(Tower tower, TowerDefenseEnemy enemy) =>
        tower.Stats[TowerStat.WholeMap] > 0 || Distance(tower.Unit.Position, enemy.Unit.Position) <= tower.Stats[TowerStat.Range];

    private TowerDefenseEnemy[] Around(Position2 point, double radius) =>
        _game.Enemies.Where(enemy => enemy.Unit.Alive && Distance(enemy.Unit.Position, point) <= radius).ToArray();

    private void Animate(Tower tower, string? animation)
    {
        if (!string.IsNullOrEmpty(animation)) _game.Engine.Spells.Effects.PlayAnimation(tower.Unit, animation);
    }

    private void Effect(string? name, Position2 at, Entity? on = null)
    {
        if (!string.IsNullOrEmpty(name)) _game.Engine.Spells.Effects.CreateEffect(name, at, bindNetId: on?.NetId ?? 0);
    }

    private static double Distance(Position2 a, Position2 b)
    {
        var delta = a - b;
        return Math.Sqrt(delta.X * delta.X + delta.Z * delta.Z);
    }
}

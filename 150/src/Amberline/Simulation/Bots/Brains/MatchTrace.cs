using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// The match every five seconds as rows of numbers, for a later learned judge of positions and team decisions: what <see cref="Columns"/> names, in that order.
/// It holds both teams' truth; "seen" tells what the other team saw (of a hero, a structure, a wave), so that a player's view can be made from it.
/// </summary>
public sealed record MatchTraceRows(IReadOnlyList<string> Columns, IReadOnlyList<double[]> Rows)
{
    /// <summary>
    /// What a reader may count on. 1 (the files that name none): the columns up to the waves' count and head. 2 adds, after them, the heroes'
    /// assists and items, what the other team sees of the structures and waves, <see cref="Epics"/> and <see cref="Prices"/>.
    /// </summary>
    public int Format { get; init; } = 2;

    /// <summary>Every Dragon, Baron and Vilemaw slain, in order.</summary>
    public IReadOnlyList<MatchTraceEpic> Epics { get; init; } = [];

    /// <summary>What each item of the rows costs in full, by its id: a reader needs no game data to weigh a hero's items.</summary>
    public IReadOnlyDictionary<int, double> Prices { get; init; } = new Dictionary<int, double>();
}

/// <param name="Team">The credited champion's team; "Neutral" when no champion has the kill.</param>
/// <param name="Hero">That champion; empty for none.</param>
/// <param name="SeenByOrder">Whether the team saw the monster as it fell.</param>
/// <param name="SeenByChaos">Whether the team saw the monster as it fell.</param>
public sealed record MatchTraceEpic(double Time, string Monster, string Team, string Hero, bool SeenByOrder, bool SeenByChaos);

/// <summary>NOT RETAIL (owner, 23 December 2026: the games of the simulation are kept to learn from). Written by the simulation only, beside <see cref="FairPlay"/>.</summary>
public sealed class MatchTrace
{
    private const double Every = 5.0;
    private static readonly string[] Heroic = ["x", "z", "hp", "mana", "level", "gold", "purse", "back", "kills", "deaths", "cs", "seen", "errand", "target"];
    private const int ItemSlots = Amberline.Simulation.Inventory.SlotCount;
    private readonly List<string> _columns = new();
    private readonly List<double[]> _rows = new();
    private List<Entity>? _heroes, _structures;
    private double _next = 90.0, _nextSight;
    private readonly List<MatchTraceEpic> _epics = new();
    private readonly Dictionary<uint, (bool Order, bool Chaos)> _epicSight = new();
    private readonly SortedSet<int> _items = new();

    /// <param name="price">An item's full cost; null leaves the prices out.</param>
    public MatchTraceRows Taken(Func<int, double>? price) => new(_columns, _rows)
    {
        Epics = _epics, Prices = price is null ? new Dictionary<int, double>() : _items.ToDictionary(id => id, price),
    };

    private static bool Epic(Entity unit) => unit.Kind == EntityKind.Neutral && unit.Name is "Dragon" or "blueDragon" or "Worm" or "TT_Spiderboss";

    /// <summary>A death, as the match credits it. It asks nothing of the match: the sight is that of the last look before it.</summary>
    public void Died(double now, Entity unit, Entity? killer)
    {
        if (!Epic(unit)) return;
        var hero = killer is { Kind: EntityKind.Hero } ? killer : null;
        var (order, chaos) = _epicSight.GetValueOrDefault(unit.NetId);
        _epics.Add(new MatchTraceEpic(Math.Round(now, 1), unit.Name, (hero?.Team ?? Team.Neutral).ToString(), hero?.ChampionName ?? "", order, chaos));
    }

    /// <param name="sees">Whether a team sees a unit.</param>
    /// <param name="orders">What a hero's team has told him; nothing for a person.</param>
    /// <param name="bosses">Whether Dragon and Baron stand: 0 when up, -1 when not.</param>
    public void Look(double now, WorldState world, Func<Team, Entity, bool> sees, Func<Entity, TeamMind.Orders> orders, Func<(double Dragon, double Baron)> bosses)
    {
        if (now >= _nextSight)
        {
            _nextSight = now + 0.05;
            foreach (var unit in world.Entities.Values)
                if (unit.Alive && Epic(unit)) _epicSight[unit.NetId] = (sees(Team.Order, unit), sees(Team.Chaos, unit));
        }
        if (now < _next) return;
        _next = now + Every;
        if (_heroes is null)
        {
            _heroes = world.Entities.Values.Where(u => u.Kind == EntityKind.Hero).OrderBy(u => u.Team).ThenBy(u => u.NetId).ToList();
            _structures = world.Entities.Values.Where(u => u.Kind is EntityKind.Turret or EntityKind.Inhibitor or EntityKind.Nexus).OrderBy(u => u.Team).ThenBy(u => u.NetId).ToList();
            _columns.AddRange(["time", "dragon", "baron"]);
            foreach (var hero in _heroes) _columns.AddRange(Heroic.Select(name => $"{hero.Team}:{hero.ChampionName}:{name}"));
            foreach (var s in _structures) _columns.Add($"{s.Team}:{s.Kind}:{Math.Round(s.Position.X)}:{Math.Round(s.Position.Z)}:hp");
            foreach (var team in new[] { Team.Order, Team.Chaos })
                foreach (var lane in new[] { "L", "C", "R" }) _columns.AddRange([$"{team}:wave{lane}:count", $"{team}:wave{lane}:x", $"{team}:wave{lane}:z"]);
            foreach (var hero in _heroes)
            {
                _columns.Add($"{hero.Team}:{hero.ChampionName}:assists");
                for (var slot = 1; slot <= ItemSlots; slot++) _columns.Add($"{hero.Team}:{hero.ChampionName}:item{slot}");
            }
            foreach (var s in _structures) _columns.Add($"{s.Team}:{s.Kind}:{Math.Round(s.Position.X)}:{Math.Round(s.Position.Z)}:seen");
            foreach (var team in new[] { Team.Order, Team.Chaos })
                foreach (var lane in new[] { "L", "C", "R" }) _columns.AddRange([$"{team}:wave{lane}:seencount", $"{team}:wave{lane}:seenx", $"{team}:wave{lane}:seenz"]);
        }
        var row = new List<double>(_columns.Count) { Math.Round(now, 1) };
        var (dragon, baron) = bosses();
        row.AddRange([Math.Round(dragon), Math.Round(baron)]);
        static double Share(double part, double whole) => Math.Round(part / Math.Max(1.0, whole), 2);
        foreach (var hero in _heroes)
        {
            var order = orders(hero);
            row.AddRange([Math.Round(hero.Position.X), Math.Round(hero.Position.Z), hero.Alive ? Share(hero.Health, hero.MaxHealth) : 0.0, Share(hero.Mana, hero.MaxMana), hero.Level,
                Math.Round(hero.MatchStatistics.GoldEarned), Math.Round(hero.Gold), hero.Alive ? 0.0 : Math.Round(Math.Max(0.0, hero.RespawnAt - now)), hero.ChampionKills,
                hero.ChampionDeaths, hero.LaneMinionsKilled + hero.NeutralMinionsKilled, hero.Alive && sees(Other(hero.Team), hero) ? 1.0 : 0.0,
                (int)order.Kind, _structures!.FindIndex(s => s.NetId == order.Target)]);
        }
        foreach (var s in _structures!) row.Add(s.Alive ? Share(s.Health, s.MaxHealth) : 0.0);
        static Team Other(Team team) => team == Team.Order ? Team.Chaos : Team.Order;
        // The waves twice: as they are, then (at the end of the row) as much of them as the other team sees.
        var watched = new List<double>();
        foreach (var team in new[] { Team.Order, Team.Chaos })
        {
            var home = MapDefinitions.TeamSpawn(team);
            void Put(List<double> into, List<Entity> wave)
            {
                var head = wave.MaxBy(u => MinimalBrain.Distance(u.Position, home));
                into.AddRange([wave.Count, head is null ? 0.0 : Math.Round(head.Position.X), head is null ? 0.0 : Math.Round(head.Position.Z)]);
            }
            foreach (var lane in new[] { "L", "C", "R" })
            {
                var wave = world.Entities.Values.Where(u => u.Alive && u.Team == team && u.MinionLane == lane).ToList();
                Put(row, wave);
                Put(watched, wave.Where(u => sees(Other(team), u)).ToList());
            }
        }
        foreach (var hero in _heroes)
        {
            row.Add(hero.ChampionAssists);
            for (var slot = 0; slot < ItemSlots; slot++)
            {
                var item = slot < hero.Inventory.Count ? hero.Inventory[slot]?.ItemId ?? 0 : 0;
                if (item != 0) _items.Add(item);
                row.Add(item);
            }
        }
        foreach (var s in _structures) row.Add(s.Alive && sees(Other(s.Team), s) ? 1.0 : 0.0);
        row.AddRange(watched);
        _rows.Add([.. row]);
    }
}

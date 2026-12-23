using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// The match every five seconds as rows of numbers, for a later learned judge of positions and team decisions: what <see cref="Columns"/> names, in that order.
/// It holds both teams' truth; "seen" tells what the other team saw of a hero, so that a player's view can be made from it.
/// </summary>
public sealed record MatchTraceRows(IReadOnlyList<string> Columns, IReadOnlyList<double[]> Rows);

/// <summary>NOT RETAIL (owner, 23 December 2026: the games of the simulation are kept to learn from). Written by the simulation only, beside <see cref="FairPlay"/>.</summary>
public sealed class MatchTrace
{
    private const double Every = 5.0;
    private static readonly string[] Heroic = ["x", "z", "hp", "mana", "level", "gold", "purse", "back", "kills", "deaths", "cs", "seen", "errand", "target"];
    private readonly List<string> _columns = new();
    private readonly List<double[]> _rows = new();
    private List<Entity>? _heroes, _structures;
    private double _next = 90.0;

    public MatchTraceRows Taken => new(_columns, _rows);

    /// <param name="sees">Whether a team sees a unit.</param>
    /// <param name="orders">What a hero's team has told him; nothing for a person.</param>
    /// <param name="bosses">Whether Dragon and Baron stand: 0 when up, -1 when not.</param>
    public void Look(double now, WorldState world, Func<Team, Entity, bool> sees, Func<Entity, TeamMind.Orders> orders, Func<(double Dragon, double Baron)> bosses)
    {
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
                hero.ChampionDeaths, hero.LaneMinionsKilled + hero.NeutralMinionsKilled, hero.Alive && sees(hero.Team == Team.Order ? Team.Chaos : Team.Order, hero) ? 1.0 : 0.0,
                (int)order.Kind, _structures!.FindIndex(s => s.NetId == order.Target)]);
        }
        foreach (var s in _structures!) row.Add(s.Alive ? Share(s.Health, s.MaxHealth) : 0.0);
        foreach (var team in new[] { Team.Order, Team.Chaos })
        {
            var home = MapDefinitions.TeamSpawn(team);
            foreach (var lane in new[] { "L", "C", "R" })
            {
                var wave = world.Entities.Values.Where(u => u.Alive && u.Team == team && u.MinionLane == lane).ToList();
                var head = wave.MaxBy(u => MinimalBrain.Distance(u.Position, home));
                row.AddRange([wave.Count, head is null ? 0.0 : Math.Round(head.Position.X), head is null ? 0.0 : Math.Round(head.Position.Z)]);
            }
        }
        _rows.Add([.. row]);
    }
}

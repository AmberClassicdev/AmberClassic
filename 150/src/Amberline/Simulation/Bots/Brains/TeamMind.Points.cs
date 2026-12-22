using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

public sealed partial class TeamMind
{
    // ---- The Crystal Scar: five points, no camps, no turret to siege ----

    /// <summary>
    /// The points: three held win the game, so the team takes the third before a fourth, keeps the ones under attack that it can win, and
    /// never sends a bot alone where two enemies stand. Each point asks for enough heroes to win there; the nearest free ones go.
    /// </summary>
    private void ReadPoints(Observation o, List<UnitView> ours)
    {
        var orders = new Dictionary<uint, Orders>();
        var left = ours.Where(u => !u.Dead && !u.Player && !u.Recalling).ToList();
        var held = o.Points.Count(p => p.Team == _team);
        var asks = new List<(UnitView Point, double Worth, bool Own, List<UnitView> Foes)>();
        foreach (var p in o.Points)
        {
            var foes = o.Enemies.Where(e => !e.Dead && MinimalBrain.Distance(e.Position, p.Position) < 1400.0).ToList();
            var near = 1.0 - Walk(o.OwnFountain, p.Position) / 20000.0;
            if (p.Team == _team)
            {
                var struck = o.Enemies.Any(e => !e.Dead && e.Capturing == p.Id);
                if (foes.Count > 0) asks.Add((p, (struck ? 3.0 : 1.8) + near, true, foes));
            }
            else asks.Add((p, (p.Team == Team.Neutral ? 1.6 : 1.3) + (held < 3 ? 1.0 : -0.3) + near - 0.25 * foes.Count, false, foes));
        }
        // Persons already at a point count for it.
        var people = ours.Where(u => !u.Dead && u.Player).ToList();
        foreach (var ask in asks.OrderByDescending(a => a.Worth + 0.4 * ours.Count(u => OrdersOf(u.Id).Target == a.Point.Id)))
        {
            if (left.Count == 0) break;
            var at = ask.Point.Position;
            var here = people.Where(u => MinimalBrain.Distance(u.Position, at) < 1500.0).Select(u => Strength(u)).ToList();
            if (ask.Own) here.Add(Turret(ask.Point));
            var them = ask.Foes.Select(e => Strength(e)).ToList();
            if (!ask.Own && ask.Point.Team != Team.Neutral) them.Add(Turret(ask.Point));
            var sent = new List<UnitView>();
            var most = them.Count(f => !f.Turret) == 0 ? (o.Time < 120.0 || held >= 3 || ask.Point.Team == Team.Neutral ? 1 : 2) : 3;
            foreach (var u in left.OrderBy(u => Walk(u.Position, at) - (OrdersOf(u.Id).Target == ask.Point.Id ? 800.0 : 0.0)))
            {
                if (sent.Count >= most) break;
                if (them.Count > 0 && u.HealthFraction < 0.35) continue;
                sent.Add(u);
                here.Add(Strength(u, Math.Min(4.0, Walk(u.Position, at) / 1500.0)));
                if (them.All(f => f.Turret) ? sent.Count >= most : Judge(here, them) >= 0.3) break;
            }
            if (sent.Count == 0 || (ask.Foes.Count > 0 && Judge(here, them) < 0.0)) continue;
            foreach (var u in sent)
            {
                orders[u.Id] = new Orders(ask.Own ? Errand.Keep : Errand.Take, -1, ask.Point.Id, at, 1.0, ask.Own ? "keep" : "take");
                left.Remove(u);
            }
        }
        // The rest stand between the point the enemy wants most and theirs, in pairs rather than alone.
        foreach (var u in left)
        {
            var post = o.Points.Where(p => p.Team == _team).OrderBy(p => Math.Abs(Walk(o.OwnFountain, p.Position) - Walk(o.EnemyFountain, p.Position)))
                .ThenBy(p => Walk(u.Position, p.Position)).FirstOrDefault();
            if (post is not null) orders[u.Id] = new Orders(Errand.Keep, -1, post.Id, post.Position, 1.0, "post");
        }
        _orders.Clear();
        foreach (var (id, order) in orders) _orders[id] = order;
    }
}

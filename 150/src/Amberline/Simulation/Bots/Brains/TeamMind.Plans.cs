using Amberline.Core;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// One thing a team set out to do together: what, from when to when, how many it sent and how many of them were there at once, the share of the
/// target's health that went meanwhile, and how it ended: "done", "open" (the match ended first), "defend" (called back to its own base), "beaten" (it lost
/// two more than they did), "changed" (for something else) or "left".
/// </summary>
public sealed record BrainPlanRow(string Team, string Kind, string Target, double From, double To, int Sent, int There, double Taken, string End);

public sealed partial class TeamMind
{
    // ---- The record of the team's plans, for the simulation's report ----

    private sealed class Running
    {
        public required Errand Kind;
        public required uint Target;
        public required string Name;
        public double From, Before, Now, Seen;
        public int Sent, There, Lead;
    }

    private Running? _running;
    private readonly List<BrainPlanRow> _plans = new();

    public IEnumerable<BrainPlanRow> PlansSoFar(double now) => _running is null ? _plans : _plans.Append(RowOf(_running, now, "open"));

    private BrainPlanRow RowOf(Running plan, double now, string end) => new(_team.ToString(), plan.Kind.ToString(), plan.Name, Math.Round(plan.From, 1), Math.Round(now, 1),
        plan.Sent, plan.There, Math.Round(Math.Max(0.0, plan.Before - (end == "done" ? 0.0 : plan.Now)), 2), end);

    /// <summary>After the orders of this second: the plan most of the team is at goes on, or it has ended and why.</summary>
    private void RecordPlan(Observation o, List<UnitView> ours)
    {
        var group = _orders.Where(order => order.Value.Kind is Errand.Press or Errand.Boss && order.Value.Target != 0)
            .GroupBy(order => (order.Value.Kind, order.Value.Target)).OrderByDescending(g => g.Count()).FirstOrDefault();
        if (_running is { } plan)
        {
            var (left, done) = Left(o, plan.Kind, plan.Target, plan.Now);
            plan.Now = left;
            var goesOn = group is not null && group.Key == (plan.Kind, plan.Target);
            if (goesOn && !done) { plan.Seen = o.Time; Count(plan); return; }
            // Off it for a moment and back is one plan.
            if (!done && group is null && o.Time - plan.Seen < 3.0) return;
            _plans.Add(RowOf(plan, done ? o.Time : plan.Seen, done ? "done" : Lead - plan.Lead <= -2 ? "beaten" :
                _orders.Values.Count(order => order.Kind == Errand.Defend) >= 2 ? "defend" : group is not null ? "changed" : "left"));
            _running = null;
        }
        if (group is null) return;
        var (health, gone) = Left(o, group.Key.Kind, group.Key.Target, 1.0);
        if (gone) return;
        _running = new Running
        {
            Kind = group.Key.Kind, Target = group.Key.Target, From = o.Time, Seen = o.Time, Before = health, Now = health, Lead = Lead,
            Name = group.Key.Kind == Errand.Boss ? (int)group.Key.Target == o.BaronCamp ? "Baron" : "Dragon"
                : o.Structures.FirstOrDefault(s => s.Id == group.Key.Target) is { } s ? $"{s.Kind}{(s.RoleLane < 0 ? " base" : s.RoleLane switch { 0 => " top", 1 => " mid", _ => " bot" })}" : "?",
        };
        Count(_running);

        void Count(Running running)
        {
            running.Sent = Math.Max(running.Sent, group!.Count());
            running.There = Math.Max(running.There, group!.Count(order => ours.FirstOrDefault(u => u.Id == order.Key) is { Dead: false } u &&
                MinimalBrain.Distance(u.Position, order.Value.At) < 1800.0));
        }
    }

    /// <summary>The share of its health a structure or a boss has left as the team knows it, and whether it is gone.</summary>
    private static (double Left, bool Done) Left(Observation o, Errand kind, uint target, double known)
    {
        if (kind == Errand.Press) return o.Structures.FirstOrDefault(s => s.Id == target) is { } s ? (s.HealthFraction, s.Dead) : (known, true);
        var monster = o.Monsters.Where(m => m.Lane == (int)target && !m.Dead).MaxBy(m => m.MaxHealth);
        if (monster is not null) return (monster.HealthFraction, false);
        return (known, o.Camps.FirstOrDefault(c => c.Index == (int)target) is { DownUntil: var down } && down > o.Time);
    }
}

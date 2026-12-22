using System.Globalization;
using Amberline.Core;
using Amberline.Network.Sessions;

namespace Amberline.Tools.Diagnostics;

/// <summary>
/// DIAGNOSTICS: what became of every lane minion of a headless match (minion-fates.csv): who took it, where, and how many heroes of the
/// other team stood near enough for its experience. It judges the bots' wave play: waves taken, shared for experience only, or lost to a turret.
/// </summary>
internal sealed class MinionFates
{
    private const double ExperienceReach = 1250.0;
    private readonly List<string> _lines = ["time,team,lane,unit,x,z,killer,killer_team,champion,heroes_near"];

    public static MinionFates Watch(MatchRuntime runtime, Func<double> clock)
    {
        var fates = new MinionFates();
        var before = runtime.Combat.UnitDied;
        runtime.Combat.UnitDied = (unit, killer) =>
        {
            before?.Invoke(unit, killer);
            if (unit.Kind != EntityKind.Minion || unit.MinionLane is not ("L" or "C" or "R")) return;
            var near = runtime.Session.Participants.Count(seat => seat.Hero is { Alive: true } hero && hero.Team != unit.Team &&
                Math.Sqrt(Math.Pow(hero.Position.X - unit.Position.X, 2) + Math.Pow(hero.Position.Z - unit.Position.Z, 2)) <= ExperienceReach);
            fates._lines.Add(string.Create(CultureInfo.InvariantCulture,
                $"{clock():0.0},{unit.Team},{unit.MinionLane},{unit.Name},{unit.Position.X:0},{unit.Position.Z:0},{killer?.Kind.ToString() ?? "none"},{killer?.Team.ToString() ?? ""},{(killer?.Kind == EntityKind.Hero ? killer.ChampionName : "")},{near}"));
        };
        var struck = runtime.Combat.DamageDealt;
        runtime.Combat.DamageDealt = (source, target, amount, kind, time) =>
        {
            struck?.Invoke(source, target, amount, kind, time);
            if (target.Kind is not (EntityKind.Turret or EntityKind.Inhibitor or EntityKind.Nexus)) return;
            var key = (target.Team, target.Name, source.Kind);
            fates._struck.TryGetValue(key, out var was);
            fates._struck[key] = (was.Damage + amount, was.Damage > 0.0 ? was.First : clock(), clock());
        };
        return fates;
    }

    /// <summary>What struck each structure: heroes, minions, pets.</summary>
    private readonly Dictionary<(Team Team, string Name, EntityKind By), (double Damage, double First, double Last)> _struck = new();

    public void Write(string directory)
    {
        File.WriteAllLines(Path.Combine(directory, "minion-fates.csv"), _lines);
        File.WriteAllLines(Path.Combine(directory, "structure-damage.csv"), _struck.OrderBy(s => s.Value.First)
            .Select(s => string.Create(CultureInfo.InvariantCulture, $"{s.Key.Team},{s.Key.Name},{s.Key.By},{s.Value.Damage:0},{s.Value.First:0},{s.Value.Last:0}"))
            .Prepend("team,structure,by,damage,first,last"));
    }
}

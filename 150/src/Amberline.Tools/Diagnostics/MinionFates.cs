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
    private readonly List<string> _structures = ["time,team,kind,unit,killer"];

    public static MinionFates Watch(MatchRuntime runtime, Func<double> clock)
    {
        var fates = new MinionFates();
        var before = runtime.Combat.UnitDied;
        runtime.Combat.UnitDied = (unit, killer) =>
        {
            before?.Invoke(unit, killer);
            // Every structure that falls, whoever has the last hit: heroes' own counters leave out those a wave finishes.
            if (unit.Kind is EntityKind.Turret or EntityKind.Inhibitor or EntityKind.Nexus)
                fates._structures.Add(string.Create(CultureInfo.InvariantCulture, $"{clock():0.0},{unit.Team},{unit.Kind},{unit.Name},{killer?.Kind.ToString() ?? "none"}"));
            if (unit.Kind != EntityKind.Minion || unit.MinionLane is not ("L" or "C" or "R")) return;
            var near = runtime.Session.Participants.Count(seat => seat.Hero is { Alive: true } hero && hero.Team != unit.Team &&
                Math.Sqrt(Math.Pow(hero.Position.X - unit.Position.X, 2) + Math.Pow(hero.Position.Z - unit.Position.Z, 2)) <= ExperienceReach);
            fates._lines.Add(string.Create(CultureInfo.InvariantCulture,
                $"{clock():0.0},{unit.Team},{unit.MinionLane},{unit.Name},{unit.Position.X:0},{unit.Position.Z:0},{killer?.Kind.ToString() ?? "none"},{killer?.Team.ToString() ?? ""},{(killer?.Kind == EntityKind.Hero ? killer.ChampionName : "")},{near}"));
        };
        return fates;
    }

    public void Write(string directory)
    {
        File.WriteAllLines(Path.Combine(directory, "minion-fates.csv"), _lines);
        File.WriteAllLines(Path.Combine(directory, "structures.csv"), _structures);
    }
}

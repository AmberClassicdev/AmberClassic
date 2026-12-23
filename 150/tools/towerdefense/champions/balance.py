"""Writes Hero/HeroBalance.Table.cs from the outputs of "match td-champions".

    python3 balance.py <folder of outputs> [HeroBalance.Table.cs]

The outputs are measured with AMBERLINE_TD_BALANCE=0. Without a second argument the figures are only printed.
"""
import pathlib
import re
import statistics
import sys

STRENGTH = 0.85      # 1 makes every champion equal on the bench; a little is left for the pick to matter
LOWEST, HIGHEST = 0.35, 3.0

LINE = re.compile(r"^td-champion (\S+) stage=(\d) level=\d+ dps=([\d.]+)", re.M)


def read(folder):
    champions = {}
    for path in sorted(pathlib.Path(folder).glob("*/out.txt")):
        for name, stage, dps in LINE.findall(path.read_text()):
            champions.setdefault(name, {})[int(stage)] = float(dps)
    return champions


def main():
    champions = read(sys.argv[1])
    unfinished = [name for name, row in champions.items() if len(row) != 3]
    if unfinished:
        sys.exit(f"stages missing: {unfinished}")
    middle = [statistics.median(row[stage] for row in champions.values()) for stage in range(3)]
    rows = {name: [min(HIGHEST, max(LOWEST, (middle[stage] / max(row[stage], 1)) ** STRENGTH)) for stage in range(3)]
            for name, row in champions.items()}
    for stage in range(3):
        values = sorted((row[stage], name) for name, row in champions.items())
        after = sorted(row[stage] * rows[name][stage] for name, row in champions.items())
        print(f"stage {stage}: median {middle[stage]:.0f}, from {values[0][0]:.0f} ({values[0][1]}) to {values[-1][0]:.0f} ({values[-1][1]})"
              f"; evened {after[0]:.0f} to {after[-1]:.0f}")
    if len(sys.argv) < 3:
        return
    lines = [f'        ["{name}"] = ({rows[name][0]:.2f}, {rows[name][1]:.2f}, {rows[name][2]:.2f}),' for name in sorted(rows)]
    text = f"""namespace Amberline.Simulation.Maps.TowerDefense.Hero;

public static partial class HeroBalance
{{
    /// <summary>Damage per second of the middle champion of the {len(rows)}, at levels 6, 11 and 18.</summary>
    private static readonly (double Early, double Middle, double Late) Middle = ({middle[0]:.0f}, {middle[1]:.0f}, {middle[2]:.0f});

    /// <summary>Written by 150/tools/towerdefense/champions/balance.py from the measures of "match td-champions".</summary>
    private static readonly Dictionary<string, (double Early, double Middle, double Late)> Table = new(StringComparer.OrdinalIgnoreCase)
    {{
{chr(10).join(lines)}
    }};
}}
"""
    pathlib.Path(sys.argv[2]).write_text(text)


main()

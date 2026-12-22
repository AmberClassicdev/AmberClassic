using Amberline.Core;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: the spell tooltips that count what kills gave. Riot's replays (0x7D, 7 of 1.0.0.150 and 73 of 1.0.0.151) raise them by: Nasus Q 3
/// (68 of 68 steps); Veigar Q 1 (384 of 411, the rest champions); Ashe E, Gangplank Q @f2@ and Sion E the rank's figure, 1 to 5 gold,
/// 4 to 8 gold, 1 to 3 health.
/// </summary>
public static class KillTooltip150Checks
{
    [Check("scripting.authored150-kill-counting-tooltips-follow-riot")]
    public static void KillCounters()
    {
        var wrong = new List<string>();
        foreach (var (champion, slot, index, gains) in new (string, int, int, double[])[]
                 {
                     ("Nasus", 0, 0, [3, 3, 3, 3, 3]), ("Veigar", 0, 0, [1, 1, 1, 1, 1]), ("Ashe", 2, 0, [1, 2, 3, 4, 5]),
                     ("Sion", 2, 0, [1, 1.5, 2, 2.5, 3]), ("Gangplank", 0, 1, [4, 5, 6, 7, 8]),
                 })
        {
            using var match = new Match(champion);
            for (var rank = 1; rank <= 5; rank++)
            {
                match.Learn(rank);
                match.Module.OnRankUp(match.Runtime.Spells, match.Hero, slot, rank);
                match.Refill();
                // Enrage counts the kills made while it is on.
                if (champion == "Sion" && rank == 1) TestAssert.True(match.Cast(2), "Enrage");
                match.Advance(0.6);
                var before = match.Hero.ScriptSpellTooltips.TryGetValue(slot, out var values) ? values[index] : double.NaN;
                var victim = Enemy(match, "Victim" + rank, new Position2(match.Hero.Position.X + 100, match.Hero.Position.Z));
                victim.Health = 1.0;
                match.Hero.SpellCooldowns[slot] = 0.0;
                if (champion == "Nasus")
                {
                    TestAssert.True(match.Cast(0), "Siphoning Strike");
                    match.Advance(0.3);
                    match.Runtime.Combat.QueueBasicAttack(match.Hero, victim);
                }
                else if (slot == 0) TestAssert.True(match.Cast(0, victim), champion + " Q");
                else match.Runtime.Combat.QueueScriptedHit(match.Hero, victim, 999.0, DamageType.True, DamageSourceKind.Spell, 0.0);
                match.Advance(3.0);
                var after = match.Hero.ScriptSpellTooltips.TryGetValue(slot, out values) ? values[index] : double.NaN;
                if (victim.Alive) wrong.Add($"{champion} rank {rank}: the minion lives");
                else if (!(Math.Abs(after - (double.IsNaN(before) ? 0.0 : before) - gains[rank - 1]) < 0.01))
                    wrong.Add($"{champion} rank {rank}: {before} -> {after}, Riot +{gains[rank - 1]}");
            }
        }
        TestAssert.Equal("", string.Join(" ; ", wrong), "kill counters");
    }
}

using Amberline.Core;
using Amberline.Network.Sessions;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>What <see cref="FairPlay"/> counted in one match. The first four must be zero.</summary>
/// <param name="UnseenKnown">Enemy units handed to a brain while its team did not see them.</param>
/// <param name="UnseenStruck">Acts aimed at an enemy unit its team did not see.</param>
/// <param name="ShotsUnseen">Enemy shots handed to a brain from a place its team did not see.</param>
/// <param name="TooQuick">First acts on a hero that had been in sight for less than <see cref="FairPlay.Quickest"/>.</param>
/// <param name="ReactionMedian">Seconds from an enemy hero's coming into sight to the first act on it, of those within 3 s.</param>
/// <param name="ClicksAMinute">Orders and keys a minute alive, the busiest seat's.</param>
public sealed record BrainFairRow(int Checked, int UnseenKnown, int UnseenStruck, int ShotsUnseen, int TooQuick, int Reactions, double ReactionMin, double ReactionMedian,
    double ClicksAMinute);

/// <summary>
/// NOT RETAIL (owner, 23 December 2026: bots with "only the information a human player would really have"). A referee beside the brains: it asks the
/// match itself, not the brains' own view of it, whether a team saw what its bots were told and what they struck, and how soon after. It decides
/// nothing; its count goes into the match's report, where the simulation reads it.
/// </summary>
public sealed class FairPlay
{
    /// <summary>No person acts on something new sooner (seconds).</summary>
    public const double Quickest = 0.15;

    private readonly Dictionary<(Team Team, uint Foe), (double Since, double Last)> _inSight = new();
    private readonly HashSet<(ulong Seat, uint Foe, double Since)> _answered = new();
    private double _lookAt;

    private sealed class Tally
    {
        public int Checked, Known, Struck, Shots, Quick;
        public readonly List<double> Reactions = new();
        public readonly Dictionary<ulong, (int Clicks, double Alive, double Last)> Hands = new();
    }

    private readonly Dictionary<Team, Tally> _teams = new();

    /// <summary>Twenty times a second: since when each team has had each enemy hero in sight. A blink of less than half a second is no new sight.</summary>
    public void Look(double now, WorldState world, IEnumerable<SessionParticipant> seats, Func<SessionParticipant, Entity, bool> sees)
    {
        if (now < _lookAt) return;
        _lookAt = now + 0.05;
        foreach (var viewer in seats.GroupBy(seat => seat.Team).Select(team => team.First()))
            foreach (var unit in world.Entities.Values)
            {
                if (unit.Kind != EntityKind.Hero || unit.Team == viewer.Team || !unit.Alive || !sees(viewer, unit)) continue;
                var key = (viewer.Team, unit.NetId);
                _inSight[key] = _inSight.TryGetValue(key, out var was) && now - was.Last < 0.5 ? (was.Since, now) : (now, now);
            }
    }

    /// <summary>One decision: what the brain was shown and what it did.</summary>
    public void Decided(double now, SessionParticipant seat, Entity hero, Observation shown, List<BrainAction> acts, Func<SessionParticipant, Entity, bool> sees)
    {
        if (!_teams.TryGetValue(hero.Team, out var tally)) _teams[hero.Team] = tally = new Tally();
        var hand = tally.Hands.GetValueOrDefault(seat.PlayerId, (0, 0.0, now));
        tally.Hands[seat.PlayerId] = (hand.Item1 + acts.Count(act => act.Kind is not (BrainActionKind.Buy or BrainActionKind.Sell or BrainActionKind.Upgrade or BrainActionKind.Evolve)),
            hand.Item2 + (hero.Alive ? now - hand.Item3 : 0.0), now);
        tally.Shots += shown.ShotsUnseen;
        foreach (var foe in shown.Enemies)
        {
            tally.Checked++;
            if (shown.Source(foe.Id) is { } unit && !sees(seat, unit)) tally.Known++;
        }
        foreach (var act in acts)
        {
            if (act.Target == 0 || act.Target == hero.NetId || shown.Source(act.Target) is not { } target || target.Team == hero.Team) continue;
            // A structure is known to stand where it stands, seen or not.
            if (target.Kind is not (EntityKind.Turret or EntityKind.Inhibitor or EntityKind.Nexus) && !sees(seat, target)) tally.Struck++;
            if (target.Kind != EntityKind.Hero || !_inSight.TryGetValue((hero.Team, target.NetId), out var sight) || now - sight.Since > 3.0 ||
                !_answered.Add((seat.PlayerId, target.NetId, sight.Since))) continue;
            tally.Reactions.Add(now - sight.Since);
            // Two looks are a twentieth of a second apart: it may have been in sight that much longer than it was seen to be.
            if (now - sight.Since < Quickest - 0.05) tally.Quick++;
        }
    }

    /// <summary>The count of each team ("Order", "Chaos"): two versions of the bots may play each other.</summary>
    public IReadOnlyDictionary<string, BrainFairRow> Rows() => _teams.ToDictionary(pair => pair.Key.ToString(), pair =>
    {
        var (tally, sorted) = (pair.Value, pair.Value.Reactions.Order().ToList());
        return new BrainFairRow(tally.Checked, tally.Known, tally.Struck, tally.Shots, tally.Quick, sorted.Count, sorted.Count == 0 ? 0.0 : Math.Round(sorted[0], 3),
            sorted.Count == 0 ? 0.0 : Math.Round(sorted[sorted.Count / 2], 3),
            Math.Round(tally.Hands.Values.Select(hand => 60.0 * hand.Clicks / Math.Max(60.0, hand.Alive)).DefaultIfEmpty(0.0).Max(), 1));
    });
}

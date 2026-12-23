using Amberline.Core.Buffs;

namespace Amberline.Simulation.Stats;

/// <summary>Composes the shared Classic movement modifier stages.</summary>
public static class MovementSpeedCalculator
{
    public static double Calculate(
        double baseSpeed,
        double flatBonus,
        double additivePercent,
        double multiplicativePercent,
        IEnumerable<BuffPayload> payloads,
        bool applyHeroSoftCaps)
    {
        ArgumentNullException.ThrowIfNull(payloads);
        if (!double.IsFinite(baseSpeed) || !double.IsFinite(flatBonus) ||
            !double.IsFinite(additivePercent) || !double.IsFinite(multiplicativePercent))
            throw new ArgumentOutOfRangeException(nameof(baseSpeed));

        var additive = additivePercent;
        var positiveMultiplicative = Math.Max(0.0, 1.0 + multiplicativePercent);
        var slows = new List<double>();
        var floor = 0.0;
        foreach (var payload in payloads)
        {
            ArgumentNullException.ThrowIfNull(payload);
            floor = Math.Max(floor, payload.MoveSpeedFloor);
            flatBonus += payload.MoveSpeedFlat;
            // IncPercentMovementSpeedMod is one sum, bonuses and slows alike, and only IncPercentMultiplicativeMovementSpeedMod slows stack at 35 %
            // behind the strongest. The recorded 1.0.0.132 games, replicated speeds: Volibear's Majestic Roar, whose script writes the additive stat
            // alone, leaves a hero 0.703, 0.706 and 0.709 of its speed (1 - 0.3 / 1.01, 1.02, 1.03: the bonus of its runes and masteries), where the
            // multiplicative Slow leaves 0.70 whatever the bonus. Put on a hero another slow already holds, it still takes its full amount (0.70 to
            // 0.706 beside Sejuani's frost, Ashe's arrow, Kog'Maw's ooze, Slow), where a stacked slow would leave more.
            // It is the one slow this concerns. In the shipped 1.0.0.132 scripts every other negative amount on this stat stands in UpdateBuffs, which
            // never runs, beside the same amount on the multiplicative stat, or in OrianaGhostEnemy and SlowAura, which no champion's spell puts.
            // Batch 407: the shipped Slow writes its amount on both stats (UpdateBuffs, never run, holds the additive one); it is one slow.
            var twice = payload.MoveSpeedPercent < 0.0 && payload.MoveSpeedPercent == payload.MoveSpeedMult;
            if (!twice) additive += payload.MoveSpeedPercent;

            if (payload.MoveSpeedMult >= 0.0)
                positiveMultiplicative *= 1.0 + payload.MoveSpeedMult;
            else
                slows.Add(-payload.MoveSpeedMult);
        }

        var speed = (baseSpeed + flatBonus) * Math.Max(0.0, 1.0 + additive) *
                    positiveMultiplicative;
        slows.Sort((left, right) => right.CompareTo(left));
        for (var index = 0; index < slows.Count; index++)
        {
            var strength = index == 0 ? slows[index] : slows[index] * 0.35;
            speed *= Math.Max(0.0, 1.0 - strength);
        }

        // IncMoveSpeedFloorMod (1.0.0.132): the holder moves at least this fast, slowed or not. Reconstruction: the floor's place among the stages
        // (after the slows, before the hero soft caps) is not in the shipped files; its one shipped holder is Viktor's storm, a non-hero.
        speed = Math.Max(floor, Math.Max(0.0, speed));
        return applyHeroSoftCaps ? HeroStatCalculator.ApplyMovementSoftCaps(speed) : speed;
    }
}

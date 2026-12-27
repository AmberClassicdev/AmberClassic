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
            // 1.0.0.150: IncPercentMovementSpeedMod is one sum, bonuses and slows alike, and only IncPercentMultiplicativeMovementSpeedMod slows
            // stack at 35 % behind the strongest. Riot's replays (1.0.0.151, replicated speeds): Majestic Roar (the additive stat) on a hero with
            // +5 % leaves 1 - 0.5 / 1.05 = 0.524 of the speed, on one with +8 % 0.537; with Exhaust 0.7 x 0.6 = 0.42; a feared minion
            // (1 - 0.3 - 0.49) x 0.6. Two multiplicative ones, Exhaust and a 30 % Slow: 0.6 x (1 - 0.35 x 0.3) = 0.537.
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
        // Riot's 1.0.0.151 replays: a champion whose percentages reach -100 % (Hecarim's Flee, far from him) replicates a speed of 0, not the soft
        // floor's 110; just above it the floor applies (119, 116).
        if (speed <= 0.0) return 0.0;
        return applyHeroSoftCaps ? HeroStatCalculator.ApplyMovementSoftCaps(speed) : speed;
    }
}

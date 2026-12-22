// Amber Classic. The jungle of the utility brain for the champions whose way of jungling was read in Riot's own games of 2011 and 2012.
using Amberline.Core;
using static Amberline.Simulation.Bots.Brains.MinimalBrain;

namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// 1.0.0.150 (owner, 22 December 2026: "Elise is a jungle main, Wukong too: correct the way they play the jungle, from replays and guides").
/// What the junglers of Riot's own games did, read from their packets, where the ordinary rules of the brain did otherwise:
/// Elise, three games (two of 1.0.0.150, one of 1.0.0.1501); Wukong, ten (1.0.0.131 and 1.0.0.132, none found later); Nautilus, one (1.0.0.146); Diana,
/// four (1.0.0.150 to 1.0.0.152).
/// </summary>
public sealed partial class UtilityBrain
{
    /// <summary>
    /// A champion's jungle: the order its three basic spells get their first point, the order they are then raised, the spells it does not
    /// spend on monsters, and its first item with its potions (0: the ordinary start of its class).
    /// </summary>
    private sealed record JungleHabit(int[] First, int[] Raised, int[] NotOnCamps, int Starter = 0, int Potions = JunglerPotions);

    private const int BootsOfSpeed = 1001;

    private static readonly Dictionary<string, JungleHabit> JungleHabits = new(StringComparer.OrdinalIgnoreCase)
    {
        // W first in two games of three (and in the guide of 27 October 2012, mobafire 257001), then Q, E third in all; W raised first in two of
        // three. Cocoon: 2 of her 136 casts of both forms on camps (R aside). Boots and three Health Potions in all three and in the guide.
        ["Elise"] = new([1, 0, 2], [1, 0, 2], [2], BootsOfSpeed, 3),
        // E then Q in ten games of ten, E raised first in eight; on camps 182 E, 123 Q and 13 Decoys.
        ["MonkeyKing"] = new([2, 0, 1], [2, 0, 1], [1]),
        // W at level one, E, then Q; E raised first, then W. No Dredge Line on a camp in his first clear (blue, wolves, wraiths, red).
        ["Nautilus"] = new([1, 2, 0], [2, 1, 0], [0]),
        // Four games with Smite (1.0.0.150, two of 1.0.0.151, 1.0.0.152): Q and W the first two in all, W before Q in two of them and in two
        // guides (mobafire 236019 of August 2012 and 253160, updated January 2013); E the last learnt in all; then Q raised first in three of
        // four. On camps 64 Q, 45 W and 1 Moonfall (R aside). Boots and three Health Potions in the three games whose purchases are seen.
        ["Diana"] = new([1, 0, 2], [0, 1, 2], [2], BootsOfSpeed, 3),
    };

    private JungleHabit? Habit(Observation o) =>
        Tuning.JungleHabits && o.Jungler && JungleHabits.TryGetValue(o.Self.Champion, out var habit) ? habit : null;

    /// <summary>A spell its players keep for champions, not spent on a camp's monster.</summary>
    private bool KeptFromCamps(Observation o, SpellView s) =>
        s.Slot != Ultimate && !s.Name.StartsWith("EliseSpider", StringComparison.OrdinalIgnoreCase) && Habit(o)?.NotOnCamps.Contains(s.Slot) == true;

    /// <summary>A jungling Elise clears without mana in Spider Form: short of it, she stays in the jungle.</summary>
    private bool ClearsWithoutMana(Observation o) =>
        Habit(o) is not null && o.Self.Champion.Equals("Elise", StringComparison.OrdinalIgnoreCase);

    // The mana her human Q and W cost when she last stood in Human Form.
    private double _eliseOpening;

    /// <summary>
    /// Elise's forms on a camp, as in the three games: she opens in Human Form with W and Q, turns spider one or two seconds later and
    /// finishes the camp with the spider's Q and W (63 and 41 casts on camps, against 16 human Q and 14 human W); she walks on as a spider and
    /// turns human again at the next camp. Short of mana for the opening, she stays a spider. Null: not hers to decide.
    /// </summary>
    private bool? EliseCamp(Observation o, SpellView s, int slot, UnitView? monster, List<BrainAction> acts)
    {
        if (monster is null || slot != Ultimate || !ClearsWithoutMana(o)) return null;
        var human = s.Name.Equals(EliseToSpider, StringComparison.OrdinalIgnoreCase);
        if (!human && !s.Name.Equals(EliseToHuman, StringComparison.OrdinalIgnoreCase)) return null;
        var me = o.Self.Unit;
        var opening = new[] { o.Self.Spells[0], o.Self.Spells[1] };
        if (human) _eliseOpening = opening.Where(x => x.Rank > 0).Sum(x => x.ManaCost);
        if (!s.Ready || s.Rank == 0 || o.Time - _formSwap150 < 3.0 || o.Time - _slotRefused[slot] < 2.0) return false;
        var gap = Distance(monster.Position, me.Position);
        bool swap;
        if (human)
        {
            // Her opening is spent: on cooldown, not learnt, refused, or beyond her mana (the reserve CastSpells keeps included).
            bool Spent(SpellView x) => !x.Ready || x.Rank == 0 || o.Time - _slotRefused[x.Slot] < 2.0 ||
                me.Mana < x.ManaCost || me.Mana < Tuning.ManaReserve * me.MaxMana;
            // Only a spell of hers that has hit readies a spiderling, and the spiderlings come out as she turns: she waits for the hit
            // (Volatile Spiderling bursts 2.6 s after its cast at the latest, Neurotoxin flies half a second).
            var brood = o.Self.Buffs.Contains("EliseSpiderlingsReady");
            bool Flying(int basic, double longest) => _slotTried[basic] > _formSwap150 && o.Time - _slotTried[basic] < (brood ? 0.6 : longest);
            swap = gap <= EliseBite + monster.Radius && opening.All(Spent) && !Flying(0, 0.6) && !Flying(1, 2.7);
        }
        else
        {
            // A camp not yet started, and the mana of a whole opening above the reserve.
            var fresh = !o.Monsters.Any(m => m.Lane == monster.Lane && !m.Dead && m.Health < 0.98 * m.MaxHealth);
            swap = fresh && gap <= 900.0 && o.Time - _formSwap150 >= EliseOpeningBack &&
                me.Mana - _eliseOpening >= Tuning.ManaReserve * me.MaxMana;
        }
        if (!swap) return false;
        acts.Add(BrainAction.Cast(slot, me.Position, me.Id));
        _formSwap150 = o.Time;
        _slotTried[slot] = o.Time;
        Task = $"cast-{slot}";
        return true;
    }

    /// <summary>Venomous Bite's range (EliseSpiderQCast, 475), and the seconds a spider lets her human spells come back (Q's cooldown is 6).</summary>
    private const double EliseBite = 475.0, EliseOpeningBack = 6.0;
}

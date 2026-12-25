using Amberline.Core;
using Amberline.Simulation.Bots.Brains;

namespace Amberline.Tests.Bots;

/// <summary>Owner, 25 December 2026: "Janna ults for nothing". Her robot cast Monsoon as an attack, with nobody to heal or to save.</summary>
public static partial class BrainChecks
{
    [Check("brain.utility-150-monsoon-only-for-a-champion-in-trouble")]
    public static void MonsoonOnlyForAChampionInTrouble()
    {
        // Janna at 5000; the slot as the brain reads it from ReapTheWhirlwind.inibin (self area, flags 0x1CC00, range 725, radius 600).
        bool Casts(BotTuning tuning, double hp, UnitView[] enemies, params UnitView[] allies)
        {
            var o = Rift(hp: hp, at: 5000);
            var r = o.Self.Spells[3];
            r.Name = "ReapTheWhirlwind"; r.Rank = 1; r.Ready = true; r.Targeting = 4; r.Flags = 0x1CC00; r.Range = 725; r.Radius = 600;
            r.Effect = SpellEffects.Of(r.Name); r.Facts = SpellKnowledge.Of(r.Name);
            o.Enemies.AddRange(enemies);
            o.Allies.AddRange(allies);
            var acts = new List<BrainAction>();
            Call(new UtilityBrain(0, tuning), "CastSpells", o, acts, null);
            return acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3 });
        }
        var before = NoHand with { CastSense = false };
        UnitView[] hurtFoe = [Hero(88, 5400, 200)];
        UnitView[] pair = [Hero(88, 5400, 600), Hero(89, 5500, 600)];
        TestAssert.True(Casts(before, 1.0, hurtFoe), "the old rule: everyone healthy, an enemy at a third of its health: cast");
        TestAssert.True(Casts(before, 1.0, pair), "the old rule: everyone healthy, two enemies together: cast");

        TestAssert.False(Casts(NoHand, 1.0, hurtFoe, Ally(5, 5200, 0)), "everyone healthy, a hurt enemy: kept");
        TestAssert.False(Casts(NoHand, 1.0, pair, Ally(5, 5200, 0)), "everyone healthy, two enemies together: kept");
        TestAssert.False(Casts(NoHand, 0.6, pair, Ally(5, 5200, 0, health: 300)), "Janna at 60%, an ally at half: kept");
        TestAssert.False(Casts(NoHand, 0.3, []), "hurt with no enemy about: kept");
        TestAssert.False(Casts(NoHand, 1.0, hurtFoe, Ally(5, 4200, 0, health: 100)), "the hurt ally is out of its 700: kept");
        TestAssert.False(Casts(NoHand, 1.0, [], Ally(5, 5200, 0, health: 100)), "a hurt ally nobody threatens: kept");

        TestAssert.True(Casts(NoHand, 1.0, pair, Ally(5, 5200, 0, health: 200)), "an ally at a third beside her with enemies on it: cast");
        TestAssert.True(Casts(NoHand, 0.4, hurtFoe), "Janna at 40% with an enemy on her: cast");
    }

    [Check("brain.utility-150-wish-only-for-allies-in-trouble")]
    public static void WishOnlyForAlliesInTrouble()
    {
        // The slot as the brain reads it from Wish.inibin (self area, friends' flags 0x10800, range 25000); the whole decision runs.
        bool Casts(BotTuning tuning, UnitView[] enemies, params UnitView[] allies)
        {
            var o = Rift(hp: 1.0, at: 5000);
            o.Self.Champion = "Soraka";
            var r = o.Self.Spells[3];
            r.Name = "Wish"; r.Rank = 1; r.Ready = true; r.Targeting = 4; r.Flags = 0x10800; r.Range = 25000; r.Radius = 25000;
            r.Effect = SpellEffects.Of(r.Name); r.Facts = SpellKnowledge.Of(r.Name);
            o.Enemies.AddRange(enemies);
            o.Allies.AddRange(allies);
            var acts = new List<BrainAction>();
            var brain = new UtilityBrain(0, tuning);
            if (Call(brain, "GlobalUltimate", o, acts) is not true) Call(brain, "CastSpells", o, acts, null);
            return acts.Any(a => a is { Kind: BrainActionKind.Cast, Slot: 3 });
        }
        UnitView[] hurtFoe = [Hero(88, 5400, 200)];
        UnitView[] pair = [Hero(88, 5400, 600), Hero(89, 5500, 600)];
        TestAssert.True(Casts(NoHand with { CastSense = false }, hurtFoe, Ally(5, 5200, 0)), "the old rule: everyone healthy, a hurt enemy: cast");
        TestAssert.False(Casts(NoHand, hurtFoe, Ally(5, 5200, 0)), "everyone healthy, a hurt enemy: kept");
        TestAssert.False(Casts(NoHand, pair, Ally(5, 5200, 0)), "everyone healthy, two enemies together: kept");
        TestAssert.True(Casts(NoHand, pair, Ally(5, 5200, 0, health: 120)), "an ally at a fifth with an enemy near: cast");
        TestAssert.True(Casts(NoHand, [], Ally(5, 5200, 0, health: 240), Ally(6, 900, 0, health: 240)), "two allies at 40%, wherever they are: cast");
    }
}

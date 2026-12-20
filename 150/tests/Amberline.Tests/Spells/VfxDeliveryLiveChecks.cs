using System;
using System.Linq;
using Amberline.Core;
using Amberline.Scripting.BuildingBlocks;
using Amberline.Simulation.Spells.Bb;

namespace Amberline.Tests;

/// <summary>
/// Batch 410 (VFX triage findings 131, 129 and 85): wire checks on the packets of the caster (seat 0, Order) and of an enemy
/// (seat 1, Chaos) in a fresh match. The Wukong W and Warwick E checks pin what reaches both seats: the triage reading that the
/// clone's creates or the Blood Scent add never reached the wire came from the sweep's audience model and toggle state, and the
/// wire shows them on both seats. The Pantheon R check is the one withheld copy (the Annie torch in his Grand Skyfall inibins).
/// </summary>
public static partial class ChampionLiveRegressionChecks
{
    [Check("spells-wukong-decoy-cas-and-death-creates-reach-both-seats")]
    public static void WukongWDecoyCreatesReachBothSeats()
    {
        // MonkeyKingKillCloneW (cast by the clone when its decoy buff ends) creates the cas effect on activation and the death effect
        // every half second, both bound to the clone; BBIf TeamID picks the team's own version (green for the caster, red for the foe).
        Learn("MonkeyKingDecoy", "MonkeyKingDecoyClone", "MonkeyKingKillCloneW", "monkeyKing_W_cas_team_ID_green",
            "monkeyKing_W_cas_team_ID_red", "MonkeyKing_W_death_team_ID_green", "MonkeyKing_W_death_team_ID_red", "MonkeyKing_Copy");
        using var match = new Match("MonkeyKing", Team.Order);
        var wukong = match.Hero(0);
        match.Clear();
        TestAssert.True(match.TryCast(0, 1, wukong), "Decoy is accepted");
        var (caster, foe) = RecordBoth(match, 3.5);
        var casterCreates = string.Join(", ", caster.Creates.Select(create => create.Name));
        var foeCreates = string.Join(", ", foe.Creates.Select(create => create.Name));
        TestAssert.True(caster.Creates.Any(create => create.Name == "monkeyKing_W_cas_team_ID_green"),
            $"the cas effect reaches the caster (creates: {casterCreates})");
        TestAssert.True(caster.Creates.Any(create => create.Name == "MonkeyKing_W_death_team_ID_green"),
            $"the death effect reaches the caster (creates: {casterCreates})");
        TestAssert.True(foe.Creates.Any(create => create.Name == "monkeyKing_W_cas_team_ID_red"),
            $"the cas effect reaches the foe (creates: {foeCreates})");
        TestAssert.True(foe.Creates.Any(create => create.Name == "MonkeyKing_W_death_team_ID_red"),
            $"the death effect reaches the foe (creates: {foeCreates})");
    }

    [Check("spells-warwick-blood-scent-toggle-add-reaches-both-seats")]
    public static void WarwickEBloodScentToggleAddReachesBothSeats()
    {
        // BloodScent.luaobj's SelfExecute adds BloodScent_internal (25000 s, BUFF_Aura, no IsHiddenOnClient) when the toggle is off.
        Learn("BloodScent", "BloodScent_internal", "BloodScent_target");
        using var match = new Match("Warwick", Team.Order);
        var warwick = match.Hero(0);
        match.Clear();
        TestAssert.True(match.TryCast(0, 2, warwick), "Blood Scent is accepted");
        var (caster, foe) = RecordBoth(match, 1.0);
        TestAssert.True(caster.AddNamesOn(warwick.NetId).Contains("BloodScent_internal"),
            $"the toggle add reaches the caster (adds on him: {string.Join(", ", caster.AddNamesOn(warwick.NetId))})");
        TestAssert.True(foe.AddNamesOn(warwick.NetId).Contains("BloodScent_internal"),
            $"the toggle add reaches the foe (adds on him: {string.Join(", ", foe.AddNamesOn(warwick.NetId))})");
    }

    [Check("spells-pantheon-grand-skyfall-sends-no-annie-torch")]
    public static void PantheonGrandSkyfallSendsNoAnnieTorch()
    {
        // Batch 410 (finding 85): the three Grand Skyfall inibins name InfernalGuardian's infernalguardian_tar.troy as their hit effect,
        // and the stock default hit pass draws it on each unit the spell hits. Pantheon's other hit effects and his own R creates are
        // Pantheon-named, so this one is a copy from Annie's R. Riot's 1.0.0.152 replays (the 150 protocol) never send it (0 of 15 jumps, 0 of 13
        // falls), so the 150 withholds it (BbHookRouter.RecordHitNotSentByRiot; owner, 20 December 2026: a copied effect Riot never sent is removed).
        Learn("infernalguardian_tar", "pantheon_grandskyfall_cas", "pantheon_grandskyfall_tar_green", "pantheon_grandskyfall_up",
            "pantheon_grandskyfall_tar_red", "pantheon_grandskyfall_land");
        using var match = new Match("Pantheon", Team.Order);
        var pantheon = match.Hero(0);
        var enemy = match.Hero(1);
        pantheon.Position = new Position2(7000, 7000);
        enemy.Position = new Position2(7300, 7000);
        match.Clear();
        TestAssert.True(match.TryCast(0, 3, enemy), "Grand Skyfall is accepted");
        var (caster, foe) = RecordBoth(match, 4.0);
        var casterCreates = string.Join(", ", caster.Creates.Select(create => create.Name));
        var foeCreates = string.Join(", ", foe.Creates.Select(create => create.Name));
        TestAssert.True(caster.Creates.Any(create => create.Name == "pantheon_grandskyfall_cas"),
            $"the R's own cast effect reaches the caster (creates: {casterCreates})");
        TestAssert.False(caster.Creates.Any(create => create.Name == "infernalguardian_tar"),
            $"Annie's torch does not reach the caster (creates: {casterCreates})");
        TestAssert.False(foe.Creates.Any(create => create.Name == "infernalguardian_tar"),
            $"Annie's torch does not reach the foe (creates: {foeCreates})");
    }

    [Check("spells-150-vladimir-tides-of-blood-draws-its-impact-only-where-a-nuke-lands")]
    public static void VladimirTidesOfBloodDrawsItsImpactOnlyWhereANukeLands()
    {
        // The VladimirTidesofBlood record names VladTidesofBlood_tar.troy as its hit effect; the default hit pass drew it at the cast on Vladimir and
        // on the heroes around him. Riot's 1.0.0.151 replays (465 casts): one create per VladimirTidesofBloodNuke that lands, none at the cast
        // (BbHookRouter.RecordHitNotSentByRiot).
        Learn("VladimirTidesofBlood", "VladimirTidesofBloodNuke", "VladimirTidesofBloodCost", "VladTidesofBlood_tar", "VladTidesofBlood_BloodKing_tar");
        using var match = new Match("Vladimir", Team.Order);
        var vladimir = match.Hero(0);
        var enemy = match.Hero(1);
        vladimir.Position = new Position2(7000, 7000);
        enemy.Position = new Position2(7300, 7000);
        match.Clear();
        TestAssert.True(match.TryCast(0, 2, vladimir), "Tides of Blood is accepted");
        var (caster, foe) = RecordBoth(match, 1.5);
        var casterCreates = string.Join(", ", caster.Creates.Select(create => create.Name));
        TestAssert.Equal(1, caster.Creates.Count(create => create.Name == "VladTidesofBlood_tar"),
            $"one impact for the one nuke, on the caster's seat (creates: {casterCreates})");
        TestAssert.Equal(1, foe.Creates.Count(create => create.Name == "VladTidesofBlood_tar"),
            $"one impact for the one nuke, on the foe's seat (creates: {string.Join(", ", foe.Creates.Select(create => create.Name))})");
    }

    /// <summary>The seat-0 and seat-1 packets of one run, read with the same 0.1 s step as the shared Record helper.</summary>
    private static (WireLog Caster, WireLog Foe) RecordBoth(Match match, double seconds)
    {
        const double step = 0.1;
        var caster = new WireLog();
        var foe = new WireLog();
        for (var elapsed = 0.0; elapsed < seconds - 1e-9; elapsed += step)
        {
            match.Runtime.Tick(step);
            match.Runtime.Delivery.Flush();
            foreach (var packet in match.Captures[0].Packets) caster.Absorb(packet, elapsed);
            foreach (var packet in match.Captures[1].Packets) foe.Absorb(packet, elapsed);
            match.Clear();
        }
        caster.Summarise();
        foe.Summarise();
        return (caster, foe);
    }
}

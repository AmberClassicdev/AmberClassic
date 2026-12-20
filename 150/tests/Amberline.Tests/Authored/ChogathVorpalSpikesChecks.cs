using Amberline.Core;
using Amberline.Network.Protocol;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Which of the six 1.0.0.150 spike records Vorpal Spikes fires (150/scripts/Patches/CharScriptChogath.lua), by Feast rank and
/// stacks, as read from Riot's 1.0.0.151 spectator replays; and Rupture's warning by team (150/scripts/Patches/Rupture.lua).
/// </summary>
public static class ChogathVorpalSpikesChecks
{
    // Record number per stack count 0..6. Rank 2 with 1 stack and rank 3 with 1 and 2 stacks were not seen in the replays (same rule).
    private static readonly int[][] Records = [[1, 1, 1, 2, 2, 3, 3], [1, 1, 2, 3, 3, 4, 5], [1, 1, 2, 3, 4, 5, 6]];

    [Check("authored150.chogath-vorpal-spikes-widen-with-feast")]
    public static void VorpalSpikesWidenWithFeast()
    {
        for (var rank = 1; rank <= 3; rank++)
        {
            using var match = new Match("Chogath", foeChampion: "Ezreal");
            match.Learn(5);
            match.Hero.SpellRanks[3] = rank;
            match.Refill();
            match.Hero.Position = new Position2(7000, 7000);
            match.Foe.Position = new Position2(9000, 9000);
            var dummy = Enemy(match, "ChogathSpikeDummy", new Position2(7120, 7000));
            dummy.MaxHealth = dummy.Health = 100000.0;
            TestAssert.True(match.Cast(2), "Vorpal Spikes is turned on");
            match.Advance(0.5);
            var capture = Observe(match, Team.Order, match.Hero);
            for (var stacks = 0; stacks <= 6; stacks++)
            {
                if (stacks > 0)
                {
                    match.Refill();
                    var meal = Enemy(match, "ChogathMeal" + stacks, new Position2(7000, 7090));
                    meal.Health = 250.0;
                    TestAssert.True(match.Cast(3, meal), $"Feast {stacks} is accepted");
                    match.Advance(1.5);
                    TestAssert.True(Buff(match.Hero, "Feast") is { } feast && feast.Stacks == stacks, $"{stacks} Feast stacks at rank {rank}");
                }
                capture.Packets.Clear();
                TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, dummy), "attack queued");
                match.Advance(1.5);
                var expected = "VorpalSpikesMissle" + (Records[rank - 1][stacks] == 1 ? "" : Records[rank - 1][stacks].ToString());
                var fired = capture.Packets.Select(entry => MissileOf(entry.Packet)).Where(missile => missile is not null)
                    .Select(missile => missile!.Value.Spell).ToList();
                TestAssert.True(fired.Contains(SpellPackets.BuffNameHash(expected)),
                    $"rank {rank}, {stacks} stacks: the volley is {expected} ({fired.Count} missile or cast packets)");
            }
        }
    }

    [Check("authored150.chogath-rupture-warning-is-green-for-his-team-red-for-the-other")]
    public static void RuptureWarningByTeam()
    {
        using var match = new Match("Chogath", foeChampion: "Ezreal");
        match.Learn(1);
        match.Refill();
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7400, 7000);
        var own = Observe(match, Team.Order, match.Hero);
        var other = Observe(match, Team.Chaos, match.Foe, id: 9002);
        TestAssert.True(match.Cast(0, at: match.Foe.Position), "Rupture is cast");
        match.Advance(1.0);
        TestAssert.True(own.Packets.Any(entry => EffectNamed(entry.Packet, "rupture_cas_01_green_team")), "his team gets the green warning");
        TestAssert.True(!own.Packets.Any(entry => EffectNamed(entry.Packet, "rupture_cas_01_red_team", "rupture_cas_01")), "his team gets no other warning");
        TestAssert.True(other.Packets.Any(entry => EffectNamed(entry.Packet, "rupture_cas_01_red_team")), "the other team gets the red warning");
        TestAssert.True(!other.Packets.Any(entry => EffectNamed(entry.Packet, "rupture_cas_01_green_team", "rupture_cas_01")), "the other team gets no other warning");
    }

    // Battlecast Prime Cho'Gath (skin 5): the sixth Feast stack brings the four lasting effects, losing a stack ends them (150/scripts/Patches/Feast.lua).
    [Check("authored150.chogath-battlecast-glows-at-six-feast-stacks")]
    public static void BattlecastGlowsAtSixStacks()
    {
        using var match = new Match("Chogath", foeChampion: "Ezreal");
        match.Hero.SkinId = 5;
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(9000, 9000);
        var capture = Observe(match, Team.Order, match.Hero);
        string[] lasting = ["Chogath_Battlecast_textureswap", "Chogath_Battlecast_Eye_Glow_L", "Chogath_Battlecast_Eye_Glow_R", "Chogath_Battlecast_Red_Glow"];
        for (var stacks = 1; stacks <= 6; stacks++)
        {
            TestAssert.True(!capture.Packets.Any(entry => EffectNamed(entry.Packet, lasting)), $"no lasting effect before stack {stacks}");
            capture.Packets.Clear();
            match.Refill();
            var meal = Enemy(match, "ChogathMeal" + stacks, new Position2(7000, 7090));
            meal.Health = 250.0;
            TestAssert.True(match.Cast(3, meal), $"Feast {stacks} is accepted");
            match.Advance(1.5);
            var sound = stacks is 1 or 3 or 6;
            TestAssert.Equal(sound, capture.Packets.Any(entry => EffectNamed(entry.Packet, "Chogath_Battlecast_audio_feast" + stacks)), $"the sound of stack {stacks}");
        }
        foreach (var name in lasting)
            TestAssert.Equal(1, capture.Packets.Count(entry => EffectNamed(entry.Packet, name)), name + " with the sixth stack");
    }
}

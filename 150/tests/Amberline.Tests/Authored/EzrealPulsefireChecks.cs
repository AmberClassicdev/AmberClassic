using Amberline.Core;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Pulsefire Ezreal (skin 5) as Riot's 1.0.0.151 replays show him (150/scripts/Patches/CharScriptEzreal.lua): the effects of a
/// rank-up with its model, and of a minion's death. The other skins send none of them.
/// </summary>
public static class EzrealPulsefireChecks
{
    private static int Count(WireCapture capture, string stem) => capture.Packets.Count(entry => EffectNamed(entry.Packet, stem));

    [Check("authored150.ezreal-pulsefire-rank-ups-and-minion-deaths-draw-their-effects")]
    public static void RankUpsAndMinionDeaths()
    {
        foreach (var skin in new[] { 5, 0 })
        {
            using var match = new Match("Ezreal", foeChampion: "Annie");
            match.Hero.SkinId = skin;
            match.Hero.Position = new Position2(7000, 7000);
            match.Foe.Position = new Position2(9500, 9500);
            var capture = Observe(match, Team.Order, match.Hero);
            var expected = skin == 5 ? 1 : 0;
            string[] first = ["Ezreal_Pulsefire_MythicShot_Activate", "Ezreal_Pulsefire_EssenceFlux_Activate", "Ezreal_Pulsefire_ArcaneShift_Activate"];
            for (var slot = 0; slot < 3; slot++)
                for (var rank = 1; rank <= 2; rank++)
                {
                    capture.Packets.Clear();
                    match.Hero.SpellRanks[slot] = rank;
                    match.Module.OnRankUp(match.Runtime.Spells, match.Hero, slot, rank);
                    match.Advance(0.1);
                    TestAssert.Equal(rank == 1 ? expected : 0, Count(capture, first[slot]), $"skin {skin}: {first[slot]} at rank {rank}");
                }
            for (var rank = 1; rank <= 3; rank++)
            {
                capture.Packets.Clear();
                match.Hero.SpellRanks[3] = rank;
                match.Module.OnRankUp(match.Runtime.Spells, match.Hero, 3, rank);
                match.Advance(0.1);
                TestAssert.Equal(expected, Count(capture, "Ezreal_Pulsefire_TrueShot_Activate"), $"skin {skin}: the Trueshot flare at rank {rank}");
                TestAssert.Equal(expected, Count(capture, "Ezreal_Pulsefire_Upgrayedd"), $"skin {skin}: the upgrade effect at rank {rank}");
                TestAssert.Equal(expected, Count(capture, "Ezreal_Pulsefire_Model1_Flare"), $"skin {skin}: the gun flare at rank {rank}");
                TestAssert.Equal(skin == 5 ? "Ezreal_cyber_" + rank : null, match.Hero.ScriptCharacterData?.SkinName, $"skin {skin}: the model at rank {rank}");
                TestAssert.Equal(expected, capture.Packets.Count(entry => entry.Packet.Plaintext.Span[0] == 0xA0), $"skin {skin}: one model change at rank {rank}");
                for (var model = 1; model <= 3; model++)
                {
                    TestAssert.Equal(model == rank ? expected : 0, Count(capture, "Ezreal_cyberezreal_upgrade" + model), $"skin {skin}: voice line {model} at rank {rank}");
                    TestAssert.Equal(model == rank ? expected : 0, Count(capture, "Ezreal_Pulsefire_UpGraeddd_Model" + model), $"skin {skin}: model {model} at rank {rank}");
                    TestAssert.Equal(model == rank ? 2 * expected : 0, Count(capture, "Ezreal_Pulsefire_Shldr_Flare" + model), $"skin {skin}: shoulder flare {model} at rank {rank}");
                }
            }
            capture.Packets.Clear();
            var minion = Enemy(match, "EzrealProbeMinion", new Position2(7300, 7000));
            minion.Health = 5.0;
            TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, minion), "attack queued");
            match.Advance(1.5);
            TestAssert.True(!minion.Alive, "the minion dies by the attack");
            TestAssert.Equal(expected, Count(capture, "Ezreal_Pulsefire_Minion_Death"), $"skin {skin}: the minion's death effect");
        }
    }
}

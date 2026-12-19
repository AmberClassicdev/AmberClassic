using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Sessions;
using Amberline.Simulation;

namespace Amberline.Tests.Core;

/// <summary>Turret character scripts of the 1.0.0.150 line: Map10's own (150/scripts/Characters/CharScriptTT_*Turret*.lua) and the Rift's outer turret.</summary>
public static class Turrets150Checks
{
    private sealed record Seen(string Name, string[] Buffs, double ArmorPenetration, (double Radius, bool Reveal)[] Bubbles);

    private static Dictionary<string, Seen> TurretsOf(int mapId)
    {
        var map = GameDataPaths.Default.ForMap(mapId);
        GameData.ConfigureDefault(map);
        try
        {
            SessionParticipantDefinition[] roster = [new(1, 0, "Order", "Annie", Team.Order), new(2, 1, "Chaos", "Annie", Team.Chaos)];
            using var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(map), GameData.Default, readySettleSeconds: 0.0, roster: roster, mapId: mapId);
            runtime.World.Clock.SetVirtual(0.0);
            runtime.Session.CreateWorld();
            for (var index = 0; index < roster.Length; index++)
            {
                var connection = 100L + index;
                TestAssert.True(runtime.Session.Authenticate(connection, runtime.Session.BuildKeyCheck(roster[index].PlayerId)) is not null, "authenticate");
                runtime.Session.Spawn(connection);
                TestAssert.True(runtime.Session.MarkReady(connection), "ready");
            }
            for (var time = 0.0; time < 5.0; time += 0.25)
            {
                runtime.World.Clock.SetVirtual(time);
                runtime.Session.RunSchedulers();
            }
            return runtime.World.Entities.Values.Where(entity => entity.UnitType == UnitType.Turret).ToDictionary(entity => entity.Name,
                entity => new Seen(entity.Name, entity.Buffs.Select(buff => buff.Name).ToArray(), entity.ArmorPenetrationPercent,
                    runtime.World.TimedVisionBubbles.Where(bubble => bubble.AnchorNetId == entity.NetId)
                        .Select(bubble => (bubble.Radius, bubble.RevealStealth)).ToArray()));
        }
        finally
        {
            GameData.ConfigureDefault(GameDataPaths.Default.ForMap(GameMaps.Normal));
        }
    }

    /// <summary>
    /// The 1.0.0.150 client names, in each Map10 turret character's preload table, the buffs its script adds; the blocks are the 1.0.0.132
    /// Rift turrets' of the same role (Reconstruction). Before, the twelve turrets ran with no script.
    /// </summary>
    [Check("map10.turrets-run-their-character-scripts", Serial = true, TimeoutSeconds = 300)] // Serial: the match reads the process's map.
    public static void TreelineTurretsRunTheirScripts()
    {
        var turrets = TurretsOf(GameMaps.TwistedTreeline2012);
        TestAssert.Equal(12, turrets.Count);
        string[] managed = ["TurretPreBonus", "TurretChampionDelta", "TurretAssistManager", "TurretDamageManager"];
        foreach (var (name, radius) in new[]
                 {
                     ("Turret_T1_L_02", 800.0), ("Turret_T1_R_02", 800.0), ("Turret_T2_L_02", 800.0), ("Turret_T2_R_02", 800.0),
                     ("Turret_T1_C_06", 800.0), ("Turret_T1_C_07", 800.0), ("Turret_T2_L_01", 800.0), ("Turret_T2_R_01", 800.0),
                     ("Turret_T1_C_01", 1000.0), ("Turret_T2_C_01", 1000.0),
                 })
        {
            var turret = turrets[name];
            foreach (var buff in managed)
                TestAssert.True(turret.Buffs.Contains(buff), $"{name} carries {buff} ({string.Join(", ", turret.Buffs)})");
            TestAssert.Near(0.2, turret.ArmorPenetration, 1e-9, $"{name} has 20% armor penetration");
            TestAssert.Equal(new[] { (radius, true) }, turret.Bubbles, $"{name} reveals stealth within {radius}");
        }
        foreach (var name in new[] { "Turret_OrderTurretShrine", "Turret_ChaosTurretShrine" })
        {
            TestAssert.True(turrets[name].Buffs.Contains("TurretBonus"), $"{name} carries TurretBonus");
            TestAssert.Equal(new[] { (1600.0, true) }, turrets[name].Bubbles, $"{name} reveals stealth within 1600");
        }
    }

    /// <summary>Patch notes V1.0.0.143: "On Summoner's Rift outer turret vision range increased to 1095 from 800."</summary>
    [Check("map1.outer-turrets-150-reveal-within-1095", Serial = true, TimeoutSeconds = 300)]
    public static void RiftOuterTurretsRevealWithin1095()
    {
        var turrets = TurretsOf(GameMaps.Normal);
        foreach (var name in new[] { "Turret_T1_L_03", "Turret_T1_C_05", "Turret_T1_R_03", "Turret_T2_L_03", "Turret_T2_C_05", "Turret_T2_R_03" })
            TestAssert.Equal(new[] { (1095.0, true) }, turrets[name].Bubbles, $"{name} (outer) reveals stealth within 1095");
        foreach (var name in new[] { "Turret_T1_L_02", "Turret_T1_C_04", "Turret_T1_C_03", "Turret_T2_R_02", "Turret_T2_C_04", "Turret_T2_L_01" })
            TestAssert.Equal(new[] { (800.0, true) }, turrets[name].Bubbles, $"{name} keeps 800");
        foreach (var name in new[] { "Turret_T1_C_01", "Turret_T1_C_02", "Turret_T2_C_01", "Turret_T2_C_02" })
            TestAssert.Equal(new[] { (1000.0, true) }, turrets[name].Bubbles, $"{name} (nexus) keeps 1000");
        // 1.0.0.150 ships a script for the Order fountain turret too (1.0.0.132: the Chaos one only).
        foreach (var name in new[] { "Turret_OrderTurretShrine", "Turret_ChaosTurretShrine" })
            TestAssert.Equal(new[] { (1600.0, true) }, turrets[name].Bubbles, $"{name} reveals stealth within 1600");
    }
}

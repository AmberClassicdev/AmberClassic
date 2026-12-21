using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Sessions;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>
/// The looping clips Riot's 1.0.0.150/151 server played on some heroes when the game began (replays: Renekton shoulderpads 0x81, Draven
/// Idle_backup 0x01 ...). The heroes are activated before any client is connected, so the map-ready burst carries them.
/// </summary>
public static class StartLoopChecks150
{
    [Check("authored150.start-loops-go-out-with-the-map-ready-burst")]
    public static void StartLoopsGoOut()
    {
        var roster = new List<SessionParticipantDefinition>
        {
            new(1, 0, "Order", "Draven", Team.Order), new(2, 1, "Chaos", "Renekton", Team.Chaos),
        };
        using var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(GameDataPaths.Default), GameData.Default, readySettleSeconds: 0.0, roster: roster);
        runtime.World.Clock.SetVirtual(0.0);
        runtime.Session.CreateWorld();
        for (var id = 1; id <= 2; id++)
        {
            TestAssert.True(runtime.Session.Authenticate(id, runtime.Session.BuildKeyCheck((ulong)id)) is not null, "authenticate");
            runtime.Session.Spawn(id);
            TestAssert.True(runtime.Session.MarkReady(id), "ready");
        }
        var draven = runtime.Session.Participants[0].Hero!;
        var renekton = runtime.Session.Participants[1].Hero!;
        for (var id = 1; id <= 2; id++)
        {
            var burst = runtime.Session.BuildMapReadyPackets(id).ToList();
            var start = burst.FindIndex(packet => packet.Plaintext.Span.SequenceEqual(SpawnPackets.StartGame().Plaintext.Span));
            foreach (var (hero, clip, blend) in new[] { (draven, "Idle_backup", true), (renekton, "shoulderpads", false) })
            {
                var expected = SpellPackets.PlayAnimation(hero.NetId, clip, loop: true, blend: blend).Plaintext;
                var at = burst.FindIndex(packet => packet.Plaintext.Span.SequenceEqual(expected.Span));
                TestAssert.True(start >= 0 && at > start, $"seat {id} gets {clip} of {hero.ChampionName} after StartGame ({at} after {start})");
            }
        }
    }
}

using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Network.Protocol;

namespace Amberline.Tests;

public static partial class ChampionLiveRegressionChecks
{
    /// <summary>
    /// Amber Classic (game dcd6bd3c, 19 December 2026: a champion hit by more than 11 practice dummies stopped the match for its three players):
    /// a list of more than 11 assistants is cut to its first 11 (the client asserts mAssistCount below 12); the packet keeps its 66 bytes.
    /// </summary>
    [Check("protocol.champion-die-caps-assists")]
    public static void ChampionDieCutsALongAssistListToEleven()
    {
        var assists = Enumerable.Range(0, 14).Select(index => 0x4000_0100u + (uint)index).ToArray();
        var bytes = CombatPackets.ChampionDie(0x4000_0001u, 0x4000_0002u, 300.0f, assists).Plaintext.Span;
        TestAssert.Equal(66, bytes.Length, "the 0xAB header, the event byte and the 60-byte ParamsDie");
        TestAssert.Equal(11u, BinaryPrimitives.ReadUInt32LittleEndian(bytes[14..]), "mAssistCount stops at 11");
        for (var slot = 0; slot < 11; slot++)
            TestAssert.Equal(assists[slot], BinaryPrimitives.ReadUInt32LittleEndian(bytes[(18 + slot * 4)..]), "the first 11 assistants are kept");
        TestAssert.Equal(0u, BinaryPrimitives.ReadUInt32LittleEndian(bytes[(18 + 11 * 4)..]), "the twelfth slot stays empty");
    }

    /// <summary>
    /// Amber Classic (game dcd6bd3c, 19 December 2026): a lifecycle packet whose builder throws is skipped and reported once; the step's
    /// other packets still go out and Flush does not throw (it used to reach the server loop, which stopped the match).
    /// </summary>
    [Check("network.lifecycle-packet-fault-keeps-the-match")]
    public static void ALifecyclePacketThatThrowsIsSkipped()
    {
        using var match = new Match("Annie", Team.Order, ally: true);
        var runtime = match.Runtime; var hero = match.Hero(0); var enemy = match.Hero(1);
        match.Clear();
        var failures = new List<(uint Victim, Exception Error)>();
        runtime.Delivery.LifecyclePacketFailed += (victim, error) => failures.Add((victim, error));
        runtime.Delivery.EnqueueLifecycle(enemy.NetId, hero.NetId, _ => throw new ArgumentOutOfRangeException("assists"));
        TestAssert.True(runtime.Combat.Kill(enemy, hero.NetId));
        runtime.Delivery.Flush();
        TestAssert.Equal(1, failures.Count, "the failed packet is reported once, not once per view");
        TestAssert.Equal(enemy.NetId, failures[0].Victim);
        TestAssert.True(failures[0].Error is ArgumentOutOfRangeException, "the builder's own exception is reported");
        foreach (var capture in match.Captures)
            TestAssert.Equal(1, capture.Packets.Count(IsChampionDie), "the real death still reaches every view");
    }
}

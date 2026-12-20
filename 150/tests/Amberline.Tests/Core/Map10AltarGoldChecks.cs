using System.Buffers.Binary;
using System.Text;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
using Amberline.Network.Sessions;
using Amberline.Simulation.Maps;

namespace Amberline.Tests;

public static class Map10AltarGoldChecks
{
    private sealed class Capture : IReplicationTransport
    {
        public List<PlaintextPacket> Packets { get; } = [];
        public void Send(PlaintextPacket packet) => Packets.Add(packet);
    }

    /// <summary>
    /// Owner finding of 20 December 2026 ("or x2" on the Twisted Treeline): a minion killed while the team holds the altars pays its own gold and
    /// the altar's +4 (TreelineMasterBuffT2's BuffOnKill), each with its UnitAddGold, as Riot's server sent them in the three map 10 replays
    /// (1.0.0.151, where the bonus is +3): the kill's gold from the minion first, then the bonus from no unit (source 0). Before, the bonus went
    /// first and from the minion, so the client drew both texts over the minion. A practice /champ in between changes nothing.
    /// </summary>
    [Check("map10.altar-gold-follows-the-kill-from-no-unit", Serial = true, TimeoutSeconds = 300)] // Serial: the match reads the process's map.
    public static void AltarGoldFollowsTheKillFromNoUnit()
    {
        var map10 = GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012);
        GameData.ConfigureDefault(map10);
        try
        {
            SessionParticipantDefinition[] roster = [new(1, 0, "Person", "Annie", Team.Order), new(2, 1, "Foe", "Annie", Team.Chaos)];
            using var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(map10), GameData.Default,
                readySettleSeconds: 0.0, random: new SeededRandomSource(150), roster: roster, mapId: GameMaps.TwistedTreeline2012);
            runtime.World.Clock.SetVirtual(0.0);
            var session = runtime.Session;
            session.CreateWorld();
            var capture = new Capture();
            for (var id = 1; id <= 2; id++)
            {
                TestAssert.True(session.Authenticate(id, session.BuildKeyCheck((ulong)id)) is not null, "authenticate");
                session.Spawn(id);
                session.MarkReady(id);
                var seat = session.Participants[id - 1].Hero!;
                seat.HeroAutoAcquire = false;
                if (id == 1)
                    runtime.Delivery.AddObserver(new((ulong)id, seat.Team, seat.NetId, capture, ready: true, view: session.Participants[0].View));
            }
            session.RunSchedulers();
            TestAssert.True(session.Started, "the map 10 match starts");
            var hero = session.Participants[0].Hero!;
            hero.MaxHealth = hero.Health = 50000;
            session.Participants[1].Hero!.Position = new Position2(13000, 7000);
            var script = (runtime.Dependencies.Simulation as ProductionSimulationDriver)?.MapScript?.Target as TwistedTreelineScript;
            TestAssert.True(script is not null, "map 10 runs TwistedTreelineScript");
            const double step = 1.0 / 30.0;
            void Run(double seconds) { for (var t = 0.0; t < seconds; t += step) runtime.Tick(step); runtime.Delivery.Flush(); }

            while (runtime.Combat.CurrentTime < TwistedTreelineScript.AltarUnlockSeconds + 1.0) runtime.Tick(step);
            foreach (var altar in script!.Altars)
            {
                hero.Waypoints.Clear();
                hero.Position = altar.Position;
                Run(12.0);
                TestAssert.Equal(Team.Order, altar.Owner, "the hero takes the altar");
            }
            hero.Waypoints.Clear();
            hero.Position = new Position2(7700, 6700);

            KillAMinion("with both altars");
            var line = ChatPackets.Envelope(0, false, Encoding.ASCII.GetBytes("/champ Darius"));
            session.Receive(1, ChatPackets.Channel, line.ToWireBytes(runtime.Cipher));
            Run(1.0);
            TestAssert.Equal("Darius", hero.ChampionName, "the practice tool swaps the champion");
            KillAMinion("after /champ Darius");

            void KillAMinion(string when)
            {
                var minion = runtime.World.Entities.Values.FirstOrDefault(unit => unit.Alive && unit.Kind == EntityKind.Minion && unit.Team == Team.Chaos);
                if (minion is null)
                {
                    runtime.Waves!.SpawnWaveNow(runtime.Combat.CurrentTime);
                    Run(15.0);
                    minion = runtime.World.Entities.Values.First(unit => unit.Alive && unit.Kind == EntityKind.Minion && unit.Team == Team.Chaos);
                }
                minion.Position = hero.Position + new Position2(100, 0);
                minion.Waypoints.Clear();
                Run(0.5);
                capture.Packets.Clear();
                var gold = hero.Gold;
                runtime.SpellCombat.ApplyDamage(hero, minion, 50000, DamageType.True, DamageSourceKind.Spell);
                runtime.Delivery.Flush();
                TestAssert.False(minion.Alive, $"{when}: the minion dies");
                TestAssert.Near(minion.GoldReward + 4.0, hero.Gold - gold, 1e-6, $"{when}: the minion's gold and the altar's 4, once each");
                var texts = capture.Packets.Where(packet => packet.Plaintext.Span[0] == 0x25 &&
                        BinaryPrimitives.ReadUInt32LittleEndian(packet.Plaintext.Span[5..]) == hero.NetId)
                    .Select(packet => (From: BinaryPrimitives.ReadUInt32LittleEndian(packet.Plaintext.Span[9..]),
                        Gold: BinaryPrimitives.ReadSingleLittleEndian(packet.Plaintext.Span[13..])))
                    .ToArray();
                TestAssert.True(texts.Length == 2 &&
                                texts[0].From == minion.NetId && Math.Abs(texts[0].Gold - minion.GoldReward) < 1e-4 &&
                                texts[1].From == 0 && Math.Abs(texts[1].Gold - 4.0f) < 1e-6,
                    $"{when}: the minion's UnitAddGold, then the altar's 4 from no unit: " + string.Join(",", texts));
            }
        }
        finally
        {
            GameData.ConfigureDefault(GameDataPaths.Default);
        }
    }
}

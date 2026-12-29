using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
using Amberline.Network.Sessions;
using Amberline.Simulation.Neutral;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: the Baron and Vilemaw (SetImmovable) take no push. Thundering Blow and Stand Aside push their target without a buff, so
/// ResistantSkin, which refuses the control buffs of the other pushes, did not stop them. Riot's replays (129, 1.0.0.144 to 154) never move the
/// Baron, Vilemaw or the Dragon, and hold one Thundering Blow on the Baron and three on the Dragon. The Ancient Lizard is the witness: it is pushed.
/// </summary>
public static class EpicMonsterPushChecks
{
    private const double Step = 1.0 / 30.0;

    [Check("spells-150-epic-monsters-baron-is-not-pushed", Serial = true, TimeoutSeconds = 300)] // Serial: the match reads the process's map.
    public static void Baron() => Stays("Worm", GameMaps.Normal, 12, 900.5, "Jayce", "Draven");

    [Check("spells-150-epic-monsters-vilemaw-is-not-pushed", Serial = true, TimeoutSeconds = 300)]
    public static void Vilemaw() => Stays("TT_Spiderboss", GameMaps.TwistedTreeline2012, 7, 600.5, "Jayce", "Draven");

    [Check("spells-150-epic-monsters-dragon-is-not-pushed-by-thundering-blow", Serial = true, TimeoutSeconds = 300)]
    public static void Dragon() => Stays("Dragon", GameMaps.Normal, 6, 150.5, "Jayce");

    private static void Stays(string monster, int map, int camp, double at, params string[] champions)
    {
        foreach (var champion in champions)
        {
            var (name, pushed, hurt) = Push(map, camp, at, champion);
            TestAssert.Equal(monster, name, "the camp's monster");
            TestAssert.True(hurt, $"{champion}'s E hits {monster}");
            TestAssert.False(pushed, $"{champion}'s E does not push {monster}");
            (name, pushed, hurt) = Push(GameMaps.Normal, 4, 125.0, champion);
            TestAssert.Equal("LizardElder", name, "the witness");
            TestAssert.True(hurt && pushed, $"{champion}'s E pushes the Ancient Lizard");
        }
    }

    private static (string Name, bool Pushed, bool Hurt) Push(int map, int camp, double at, string champion)
    {
        var paths = GameDataPaths.Default.ForMap(map);
        GameData.ConfigureDefault(paths);
        try
        {
            SessionParticipantDefinition[] roster = [new(1, 0, "Order", champion, Team.Order), new(2, 1, "Chaos", "Annie", Team.Chaos)];
            using var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(paths), GameData.Default,
                readySettleSeconds: 0.0, roster: roster, mapId: map);
            runtime.World.Clock.SetVirtual(0.0);
            runtime.Session.CreateWorld();
            for (var index = 0; index < roster.Length; index++)
            {
                var connection = 100L + index;
                TestAssert.True(runtime.Session.Authenticate(connection, runtime.Session.BuildKeyCheck(roster[index].PlayerId)) is not null, "authenticate");
                runtime.Session.Spawn(connection);
                TestAssert.True(runtime.Session.MarkReady(connection), "ready");
            }
            runtime.Session.RunSchedulers();
            var grid = runtime.Navigation;
            var sink = new ProtocolNeutralPacketSink(packet => runtime.Delivery.Enqueue(packet), runtime.SyncIds, runtime.World.Allocate,
                new NavigationBounds(grid.MinX, grid.MaxX, grid.MinZ, grid.MaxZ), (x, z) => grid.HeightAt(new Position2(x, z)));
            var scheduler = new JungleScheduler(runtime.World, runtime.GameData, sink, [camp], grid);
            scheduler.BindUnitCharacter = (unit, character) => runtime.Spells.UnitScripts!.BindUnit(unit, character);
            scheduler.Start(0.0);
            scheduler.Tick(at);
            var monster = scheduler.MembersForCamp(camp)[0].Entity;
            monster.Created = true;

            var seat = runtime.Session.Participants[0];
            var hero = seat.Hero!;
            hero.HeroAutoAcquire = false;
            hero.Level = 9;
            hero.SpellRanks[2] = 5;
            hero.Mana = hero.MaxMana;
            hero.MaxHealth = hero.Health = 50000;
            hero.Position = new Position2(monster.Position.X + monster.Facing.X * 200.0, monster.Position.Z + monster.Facing.Z * 200.0);
            var health = monster.Health;

            var payload = new byte[34];
            payload[0] = 0xA3;
            payload[5] = 2 << 1; // E
            BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(1), hero.NetId);
            foreach (var offset in new[] { 6, 18 })
            {
                BinaryPrimitives.WriteSingleLittleEndian(payload.AsSpan(offset), (float)monster.Position.X);
                BinaryPrimitives.WriteSingleLittleEndian(payload.AsSpan(offset + 8), (float)monster.Position.Z);
            }
            BinaryPrimitives.WriteUInt32LittleEndian(payload.AsSpan(30), monster.NetId);
            TestAssert.True(runtime.Dependencies.Gameplay(new SessionGameplayContext(seat, hero, 1, payload, monster.NetId, monster, hero)),
                $"{champion}'s E is accepted");
            var pushed = false;
            for (var tick = 0; tick < 45; tick++)
            {
                runtime.Tick(Step);
                pushed |= monster.ForcedMove is not null;
            }
            return (monster.Name, pushed, monster.Health < health);
        }
        finally { GameData.ConfigureDefault(GameDataPaths.Default); }
    }
}

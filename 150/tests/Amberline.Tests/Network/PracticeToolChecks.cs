using System.Buffers.Binary;
using System.Text;
using Amberline.Core;
using Amberline.Network.Protocol;
using Amberline.Network.Sessions;

namespace Amberline.Tests;

public static partial class ChampionLiveRegressionChecks
{
    /// <summary>
    /// The practice tool (owner's request of 18 December 2026, PracticeTool): every help line fits the chat, and the commands change the match
    /// the way their answers say: waves held and released, turrets that stop attacking, the team's whole-map vision, a dummy with its options,
    /// a free item, health, the skill reset, a teleport to the last ping and the damage meter.
    /// </summary>
    [Check("server.practice-tool-commands")]
    public static void PracticeCommandsDoWhatTheySay()
    {
        foreach (var line in PracticeTool.Help)
            TestAssert.True(Encoding.ASCII.GetByteCount(line) <= ChatPackets.MaxTextBytes, $"help line fits the chat: {line}");

        using var match = new Match("Annie", Team.Order);
        var runtime = match.Runtime;
        var hero = match.Hero(0);
        var foe = match.Hero(1);
        hero.Facing = new Position2(1, 0);

        TestAssert.Equal(PracticeTool.Help.Length, Chat("/help").Count, "/help answers with every help line");

        TestAssert.Equal("Minion waves off (the minions on the map stay; /clear minions removes them).", Chat("/waves off")[0]);
        TestAssert.True(runtime.Waves!.WavesHeld, "/waves off holds the waves");
        Chat("/waves on");
        TestAssert.False(runtime.Waves.WavesHeld, "/waves on releases them");

        Chat("/turrets off");
        var turret = runtime.World.Entities.Values.First(unit => unit.UnitType == UnitType.Turret && unit.Team == Team.Chaos &&
                                                                 !Amberline.Simulation.Combat.TurretRules.IsShrineTurret(unit));
        TestAssert.False(runtime.Combat.CanAttackIgnoringRange(turret, hero), "a lane turret attacks nothing once turrets are off");
        Chat("/turrets on");
        TestAssert.True(runtime.Combat.CanAttackIgnoringRange(turret, hero), "and again once they are on");

        Chat("/vision on");
        TestAssert.True(runtime.World.PracticeRevealAll.Contains(Team.Order), "/vision on reveals the map to the hero's team");
        Chat("/vision off");
        TestAssert.False(runtime.World.PracticeRevealAll.Contains(Team.Order));

        Chat("/dummy hp 3000");
        Chat("/dummy armor 100");
        var before = runtime.World.Entities.Keys.ToHashSet();
        Chat("/dummy chaos Garen");
        var dummy = runtime.World.Entities.Values.Single(unit => unit.IsTrainingDummy && !before.Contains(unit.NetId));
        TestAssert.Equal("Garen", dummy.ChampionName);
        TestAssert.Near(3000, dummy.MaxHealth, 0.5, "the dummy's health is the one asked for");
        TestAssert.Near(100, dummy.Armor, 0.5, "and its armor");
        Chat("/dummy attack on");
        TestAssert.True(dummy.HeroAutoAcquire, "a dummy that may attack acquires targets");

        var gold = hero.Gold;
        TestAssert.Equal("Item 1001 given.", Chat("/item 1001")[0]);
        TestAssert.True(hero.Inventory.Any(slot => slot?.ItemId == 1001) && hero.Gold == gold, "the item is free");

        Chat("/hp 30");
        TestAssert.Near(hero.MaxHealth * 0.3, hero.Health, 1.0, "/hp sets the health in percent");
        Chat("/all /heal");
        TestAssert.Equal(hero.MaxHealth, hero.Health, "/heal fills it, also behind the /all the panel's All button may add");

        hero.SpellRanks[0] = 1;
        hero.SkillPoints = 0;
        Chat("/skills reset");
        TestAssert.True(hero.SpellRanks.Take(4).All(rank => rank == 0) && hero.SkillPoints == hero.Level, "/skills reset gives back every point");

        var participant = runtime.Session.Participants[0];
        participant.LastPing = hero.Position + new Position2(600, 0);
        TestAssert.Equal("Teleported.", Chat("/tp")[0]);
        TestAssert.True(Math.Abs(hero.Position.X - participant.LastPing.Value.X) < 60, "/tp lands at the last ping");

        runtime.SpellCombat.ApplyDamage(hero, dummy, 100, DamageType.True, DamageSourceKind.Spell);
        var meter = Chat("/damage");
        TestAssert.True(meter.Count == 2 && meter[1].Contains("to dummies 100"), $"the damage meter counts the hit on the dummy: {string.Join(" | ", meter)}");

        Chat("/clear dummies");
        TestAssert.False(dummy.Alive, "/clear dummies removes the dummy");

        hero.SummonerSpells = ["SummonerFlash", "SummonerDot"];
        hero.SummonerCooldowns[1] = 100;
        TestAssert.Equal("Slot 2 is now Teleport.", Chat("/summoner 2 teleport")[0]);
        TestAssert.Equal("SummonerTeleport", hero.SummonerSpells[1], "/summoner puts the spell in the slot");
        TestAssert.Equal(0.0, hero.SummonerCooldowns[1], "ready at once");
        TestAssert.Equal("Teleport is already in slot 2.", Chat("/summoner 1 Teleport")[0]);
        TestAssert.Equal("Unknown summoner spell: fortify", Chat("/summoner 1 fortify")[0]);
        TestAssert.Equal("SummonerFlash", hero.SummonerSpells[0], "a refused spell leaves the slot alone");

        List<string> Chat(string text)
        {
            match.Clear();
            var packet = ChatPackets.Envelope(0, false, Encoding.ASCII.GetBytes(text));
            var output = runtime.Session.Receive(1, ChatPackets.Channel, packet.ToWireBytes(runtime.Cipher));
            runtime.Delivery.Flush();
            return output.Select(item => item.Packet.Plaintext.ToArray())
                .Select(bytes => Encoding.ASCII.GetString(bytes, 12, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(8)))).ToList();
        }
    }

    /// <summary>
    /// "[Practice]" in a chat line shows the client's practice button (HudPracticePanel), so a player's relayed line never carries it
    /// (PracticeTool.Defuse): in any case it becomes "(practice)" with the player's own letters, and other text is left as it is.
    /// </summary>
    [Check("server.practice-marker-is-the-servers")]
    public static void PlayersCannotSendThePracticeMarker()
    {
        TestAssert.Equal("hi (Practice) and (pRaCtIcE)!",
            Encoding.ASCII.GetString(PracticeTool.Defuse(Encoding.ASCII.GetBytes("hi [Practice] and [pRaCtIcE]!"))));
        var plain = Encoding.ASCII.GetBytes("[Practise] [practice");
        TestAssert.True(ReferenceEquals(plain, PracticeTool.Defuse(plain)), "a line without the marker is relayed unchanged");
    }
}

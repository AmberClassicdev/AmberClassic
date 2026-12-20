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
        var fog = 0;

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

        // Owner's report of 19 December 2026: the switch did nothing. A foe far from every unit of the team was never tested, so never sent.
        var foePosition = foe.Position;
        foe.Position = new Position2(1000, 13000);
        runtime.Delivery.Flush();
        var view = runtime.Session.Participants[0].View;
        TestAssert.False(view.Visible.Contains(foe.NetId), "a foe far away is in the fog");
        Chat("/vision on");
        TestAssert.True(runtime.World.PracticeRevealAll.Contains(Team.Order), "/vision on reveals the map to the hero's team");
        TestAssert.Equal(1, fog, "/vision on switches the fog of the hero's client off (one 0x83)");
        runtime.Delivery.Flush();
        TestAssert.True(view.Visible.Contains(foe.NetId), "and the far foe is sent to it");
        Chat("/vision on");
        TestAssert.Equal(0, fog, "a second /vision on does not flip the fog back");
        Chat("/vision off");
        TestAssert.False(runtime.World.PracticeRevealAll.Contains(Team.Order));
        TestAssert.Equal(1, fog, "/vision off switches it on again");
        runtime.Delivery.Flush();
        TestAssert.False(view.Visible.Contains(foe.NetId), "and the far foe leaves the hero's sight");
        foe.Position = foePosition;
        runtime.Delivery.Flush();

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

        // Owner's decision of 19 December 2026 (game dcd6bd3c: twelve dummies' assists threw in the death packet): six dummies a team.
        for (var i = 0; i < PracticeTool.MaxDummiesPerTeam; i++)
            TestAssert.True(Chat("/dummy chaos Garen")[0].Contains("dummy"), $"dummy {i + 1} spawns");
        TestAssert.Equal($"At most {PracticeTool.MaxDummiesPerTeam} dummies per team. /dummy clear removes them.", Chat("/dummy chaos Garen")[0]);
        TestAssert.True(Chat("/dummy order Garen")[0].Contains("spawned"), "the other team has its own six");
        Chat("/dummy clear");
        TestAssert.False(runtime.World.Entities.Values.Any(unit => unit.IsTrainingDummy && unit.Alive), "/dummy clear removes them all");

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
            fog = output.Count(item => item.Packet.Channel != ChatPackets.Channel && item.Packet.Plaintext.Span[0] == 0x83);
            return output.Where(item => item.Packet.Channel == ChatPackets.Channel).Select(item => item.Packet.Plaintext.ToArray())
                .Select(bytes => Encoding.ASCII.GetString(bytes, 12, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(8)))).ToList();
        }
    }

    /// <summary>
    /// Owner's request of 19 December 2026 ("on est bloqué en Udyr"): Udyr's stances push their model and never pop it, and /champ refused a hero
    /// that held a model layer. /form reset drops the stance models (one pop-all), and /champ drops them itself, with the stance buffs.
    /// </summary>
    [Check("server.practice-tool-udyr-form")]
    public static void PracticeToolLeavesUdyrsStances()
    {
        using var match = new Match("Udyr", Team.Order);
        var runtime = match.Runtime;
        var hero = match.Hero(0);
        TestAssert.Equal("No form to leave.", Chat("/form reset")[0]);

        Stance(0);
        Stance(3);
        TestAssert.Equal("UdyrPhoenix", hero.ScriptCharacterData?.SkinName, "the Phoenix stance shows its model");
        TestAssert.Equal(1, hero.BuriedCharacterLayers.Count, "over the Tiger's");
        TestAssert.Equal("Udyr is back to the base form.", Chat("/form reset")[0]);
        TestAssert.True(hero.ScriptCharacterData is null && hero.BuriedCharacterLayers.Count == 0, "/form reset drops every model layer");
        TestAssert.Equal(1, Sent(0x6B), "with one pop-all to the client (0x6B in 132)");

        Stance(1);
        TestAssert.Equal("UdyrTurtle", hero.ScriptCharacterData?.SkinName, "a stance after the reset shows its model again");
        TestAssert.Equal("You now play Annie. Skills reset.", Chat("/champ Annie")[0]);
        TestAssert.Equal("Annie", hero.ChampionName, "/champ is no longer refused in a stance");
        TestAssert.True(hero.ScriptCharacterData is null && hero.BuriedCharacterLayers.Count == 0, "the stance model is gone");
        TestAssert.False(hero.Buffs.Any(buff => buff.Name.StartsWith("Udyr", StringComparison.Ordinal)), "and so are Udyr's buffs: " +
            string.Join(", ", hero.Buffs.Select(buff => buff.Name)));
        TestAssert.True(hero.ScriptAttackOverride is null, $"no Udyr attack is left: {hero.ScriptAttackOverride?.SpellName}");

        void Stance(int slot)
        {
            hero.Mana = hero.MaxMana;
            for (var i = 0; i < hero.SpellCooldowns.Count; i++) hero.SpellCooldowns[i] = 0.0;
            match.Cast(0, slot, hero);
            runtime.Tick(0.3);
        }

        int Sent(byte opcode) => match.Captures[0].Packets.Count(packet => packet.Plaintext.Span[0] == opcode);

        List<string> Chat(string text)
        {
            match.Clear();
            var packet = ChatPackets.Envelope(0, false, Encoding.ASCII.GetBytes(text));
            var output = runtime.Session.Receive(1, ChatPackets.Channel, packet.ToWireBytes(runtime.Cipher));
            runtime.Delivery.Flush();
            return output.Where(item => item.Packet.Channel == ChatPackets.Channel).Select(item => item.Packet.Plaintext.ToArray())
                .Select(bytes => Encoding.ASCII.GetString(bytes, 12, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(8)))).ToList();
        }
    }

    /// <summary>
    /// Owner's report of 19 December 2026: a Nidalee that became Karma through /champ could not cast R. The new champion's four spells, after
    /// the skill reset, are cast with the same result whatever champion the hero played before.
    /// </summary>
    [Check("server.practice-tool-champ-leaves-the-old-champion")]
    public static void PracticeToolSwapKeepsNothingOfTheOldChampion()
    {
        foreach (var from in new[] { "Annie", "Nidalee" })
        {
            using var match = new Match(from, Team.Order);
            var runtime = match.Runtime;
            var hero = match.Hero(0);
            Chat(match, "/level 6");
            TestAssert.Equal("You now play Karma. Skills reset.", Chat(match, "/champ Karma")[0]);
            var karma = (Amberline.Simulation.Spells.Bb.BbChampionModule)runtime.Dependencies.ChampionDispatcher.FindModule("Karma")!;
            TestAssert.Equal(0, karma.ScriptFailures.Count, $"{from} to Karma: Karma's script runs whole: " +
                string.Join("; ", karma.ScriptFailures.Select(failure => failure.Message)));
            TestAssert.Equal("0,0,0,1", string.Join(",", hero.SpellRanks.Take(4)), $"{from} to Karma: R has the rank Karma's script gives, the rest is reset");
            TestAssert.Equal(6, hero.SkillPoints, "one point per level");
            foreach (var buff in new[] { "KarmaChakraCharge", "KarmaTranscendence", "ChampionChampionDelta" })
                TestAssert.True(hero.Buffs.Any(held => held.Name == buff), $"{from} to Karma holds {buff}: {string.Join(",", hero.Buffs.Select(held => held.Name))}");
            runtime.Spells.RankUp(hero, 0);
            hero.Mana = hero.MaxMana;
            TestAssert.True(match.TryCast(0, 3, hero), $"{from} turned Karma casts R");
        }
    }

    private static List<string> Chat(Match match, string text)
    {
        var runtime = match.Runtime;
        match.Clear();
        var packet = ChatPackets.Envelope(0, false, Encoding.ASCII.GetBytes(text));
        var output = runtime.Session.Receive(1, ChatPackets.Channel, packet.ToWireBytes(runtime.Cipher));
        runtime.Delivery.Flush();
        return output.Where(item => item.Packet.Channel == ChatPackets.Channel).Select(item => item.Packet.Plaintext.ToArray())
            .Select(bytes => Encoding.ASCII.GetString(bytes, 12, BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(8)))).ToList();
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

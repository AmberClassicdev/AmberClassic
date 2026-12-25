using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Sessions;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Movement;

namespace Amberline.Tests.Core;

/// <summary>
/// 150 Forêt Torturée: the camps and Vilemaw grow with the game (CharScriptTT_N*.lua, CharScriptTT_Spiderboss.lua through GlobalMonsterBuff). The
/// first spawn carries the record's values, a camp that comes back has grown by the minutes since 101 s, Vilemaw by the minutes since 500 s.
/// </summary>
public static class Map10CampGrowthChecks
{
    [Check("map10.camps-grow-with-the-game", Serial = true, TimeoutSeconds = 300)] // Serial: the match reads the process's map.
    public static void CampsGrowWithTheGame()
    {
        // Health, damage, gold and experience a minute.
        var rates = new Dictionary<string, (double Health, double Damage, double Gold, double Experience)>
        {
            ["TT_NGolem"] = (32, 1.05, 0.38, 1.55), ["TT_NGolem2"] = (22, 1.0, 0.15, 1.08), ["TT_NWolf"] = (32, 0.75, 0.43, 1.5),
            ["TT_NWolf2"] = (18, 0.5, 0.054, 0.2136), ["TT_NWraith"] = (26, 1.0, 0.48, 1.4), ["TT_NWraith2"] = (12, 0.5, 0.05, 0.424),
        };
        var map10 = GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012);
        GameData.ConfigureDefault(map10);
        SessionParticipantDefinition[] roster = [new(1, 0, "Order", "Annie", Team.Order), new(2, 1, "Chaos", "Annie", Team.Chaos)];
        var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(map10), GameData.Default,
            readySettleSeconds: 0.0, roster: roster, mapId: GameMaps.TwistedTreeline2012);
        try
        {
            runtime.World.Clock.SetVirtual(0.0);
            runtime.Session.CreateWorld();
            for (var index = 0; index < roster.Length; index++)
            {
                TestAssert.True(runtime.Session.Authenticate(100L + index, runtime.Session.BuildKeyCheck(roster[index].PlayerId)) is not null, "authenticate");
                runtime.Session.Spawn(100L + index);
                TestAssert.True(runtime.Session.MarkReady(100L + index), "ready");
            }
            runtime.Session.RunSchedulers();
            TestAssert.True(runtime.Session.Started, "the map 10 match starts");
            runtime.Waves!.AutomaticSpawningEnabled = false;
            var hero = runtime.Session.Participants.First().Hero!;
            hero.HeroAutoAcquire = false;
            Entity[] Camps() => Enumerable.Range(1, 6).SelectMany(camp => runtime.Jungle!.MembersForCamp(camp))
                .Select(member => member.Entity).Where(unit => unit.Alive).ToArray();
            void Until(double limit, Func<bool> done)
            {
                while (runtime.World.Clock.Now() < limit && !done()) runtime.Tick(0.25);
            }

            Until(130.0, () => Camps().Length == 16);
            var first = Camps();
            TestAssert.Equal(16, first.Length, "the six camps are up");
            var bases = new Dictionary<string, (double Health, double Damage, double Gold, double Experience)>();
            foreach (var unit in first)
            {
                bases[unit.Name] = (unit.MaxHealth, unit.AttackDamage, unit.GoldReward, unit.ExperienceReward);
                TestAssert.Equal(unit.Name is "TT_NGolem" or "TT_NWolf" or "TT_NWraith", unit.Buffs.Any(buff => buff.Name == "RegenerationRuneAura"),
                    $"{unit.Name}: the big monsters alone carry RegenerationRuneAura");
            }
            // The first spawn holds the 1.0.0.150 records.
            foreach (var (name, health) in new[] { ("TT_NGolem", 950.0), ("TT_NGolem2", 550.0), ("TT_NWolf", 600.0), ("TT_NWolf2", 400.0), ("TT_NWraith", 450.0), ("TT_NWraith2", 300.0) })
                TestAssert.Near(health, bases[name].Health, 1.0, $"{name} first spawns with its record's health");

            Until(400.0, () => false);
            foreach (var unit in Camps())
                TestAssert.True(runtime.Combat.ApplyHit(hero.NetId, unit.NetId, unit.Health + 1.0, DamageType.True, DamageSourceKind.Spell), $"{unit.Name} dies");
            Until(470.0, () => Camps().Length == 16);
            var second = Camps();
            TestAssert.Equal(16, second.Length, "the six camps are back");
            var minutes = (runtime.World.Clock.Now() - 101.0) / 60.0;
            foreach (var unit in second)
            {
                var (from, rate) = (bases[unit.Name], rates[unit.Name]);
                var lived = (unit.MaxHealth - from.Health) / rate.Health;
                Console.WriteLine($"{unit.Name}: health {from.Health:0.#} -> {unit.MaxHealth:0.#}, damage {from.Damage:0.##} -> {unit.AttackDamage:0.##}, " +
                    $"gold {from.Gold:0.##} -> {unit.GoldReward:0.##}, experience {from.Experience:0.##} -> {unit.ExperienceReward:0.##}");
                TestAssert.Near(minutes, lived, 0.05, $"{unit.Name} grew by the minutes since 101 s");
                TestAssert.Near(lived * rate.Damage, unit.AttackDamage - from.Damage, 1e-3, $"{unit.Name} damage");
                TestAssert.Near(lived * rate.Gold, unit.GoldReward - from.Gold, 1e-3, $"{unit.Name} gold");
                TestAssert.Near(lived * rate.Experience, unit.ExperienceReward - from.Experience, 1e-3, $"{unit.Name} experience");
            }

            Until(630.0, () => runtime.Jungle!.MembersForCamp(7).Count == 1);
            var vilemaw = runtime.Jungle!.MembersForCamp(7).Single().Entity;
            var sinceStart = (runtime.World.Clock.Now() - 500.0) / 60.0;
            runtime.Tick(1.0);
            var level = runtime.Session.Participants.Max(participant => participant.Hero!.Level);
            Console.WriteLine($"Vilemaw: health {vilemaw.MaxHealth:0.#}, damage {vilemaw.AttackDamage:0.##}, champion level {level}");
            TestAssert.Near(2800.0 + 150.0 * sinceStart + 280.0 * level, vilemaw.MaxHealth, 5.0, "Vilemaw's health at 10:00");
            TestAssert.Near(130.0 + 8.0 * sinceStart, vilemaw.AttackDamage, 0.5, "Vilemaw's damage at 10:00 (143)");
            var failures = runtime.Spells.UnitScripts!.ScriptFailures;
            TestAssert.Equal(0, failures.Count(), "no script failure: " + string.Join("; ", failures));
        }
        finally
        {
            runtime.World.Clock.UseReal();
            runtime.Dispose();
            GameData.ConfigureDefault(GameDataPaths.Default);
        }
    }
}

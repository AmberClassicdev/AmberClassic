using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Simulation.Ai;
using Amberline.Simulation.Combat;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// Port 150: the AI scripts are the 1.0.0.150 client's own DATA/Scripts (Leashed, Hero, Pet, Aggro, minionLib...), with the natives
/// they name and the 132 scripts did not (LuaAiInstance.Natives150.cs).
/// </summary>
public static class AiScripts150Checks
{
    private static readonly string[] Shared =
    [
        "Aggro", "Hero", "Leashed", "Minion", "Pet", "UncontrollablePet", "YorickPHPet", "Zone", "minionLib", "EndOfGame", "Turret", "Idle",
    ];

    [Check("scripting.ai150-scripts-are-read-from-the-150-data")]
    public static void AiScriptsAreReadFromThe150Data()
    {
        var paths = GameDataPaths.Default;
        foreach (var name in Shared)
        {
            var relative = $"Scripts/{name}.luaobj";
            TestAssert.True(!GameDataPaths.IsStrippedScript(relative), $"{relative} is not read from the 132 scripts");
            var expected = CaseInsensitivePaths.Resolve(Path.Combine(paths.Root, "DATA", "Scripts", name + ".luaobj"));
            TestAssert.Equal(Path.GetFullPath(expected), Path.GetFullPath(paths.Data(relative)), $"{relative} is the 150 file");
        }
        TestAssert.True(AiGlobals.Table.Any(row => row.Name == "AI_FLEEING"), "AI_FLEEING is a state id");
        TestAssert.Equal(1, AiGlobals.Table.Count(row => row.Value == AiGlobals.Table.Single(item => item.Name == "AI_FLEEING").Value &&
            row.Name.StartsWith("AI_", StringComparison.Ordinal)), "AI_FLEEING shares its id with no other state");
        TestAssert.Equal((byte)28, (byte)BuffType.Flee, "BUFF_Flee is 28");
    }

    // Patch notes V1.0.0.149: "Fears will no longer reset jungle minions." Leashed.luaobj's fear handlers are the same in 132 and 150;
    // the monster wanders within FEAR_WANDER_DISTANCE (500) of its leash point, inside LEASH_PROTECTION_RADIUS (750), so the
    // TimerRetreat that OnFearEnd runs never sends it home.
    [Check("neutral.ai150-a-fear-does-not-reset-a-camp-monster")]
    public static void AFearDoesNotResetACampMonster() => Control("Fear", BuffType.Fear);

    // The flee state the 150 scripts add: OnFleeBegin runs the monster to MakeFleePoint() in AI_FLEEING, OnFleeEnd takes it back to
    // AI_ATTACK. Like a fear, it does not send the monster home.
    [Check("neutral.ai150-a-flee-runs-from-its-source-and-does-not-reset-a-camp-monster")]
    public static void AFleeRunsFromItsSourceAndDoesNotResetACampMonster() => Control("Flee", BuffType.Flee);

    private static void Control(string name, BuffType type)
    {
        using var match = new Match("Garen", foeChampion: "Orianna");
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        var monster = CampMonster(match);
        var home = monster.Position;
        match.Advance(0.5);
        TestAssert.True(match.Runtime.Combat.ApplyHit(match.Hero.NetId, monster.NetId, 5.0, DamageType.Physical, DamageSourceKind.Basic),
            "the hero's hit lands");
        match.Advance(1.0);
        TestAssert.Equal("engage", monster.NeutralState, "the monster fights the hero that hit it");
        monster.Health = monster.MaxHealth * 0.5;
        var wounded = monster.Health;
        var start = Distance(monster.Position, match.Hero.Position);
        match.Runtime.Buffs.AddBuff(monster, name, type, 2.0, match.Hero.NetId, new BuffPayload());
        var farthest = start;
        var states = new HashSet<string>();
        var trace = new List<string>();
        void Step()
        {
            match.Advance(0.1);
            states.Add(monster.NeutralState ?? "");
            trace.Add($"{monster.NeutralState}/{Distance(monster.Position, home):F0}/{Distance(monster.Position, match.Hero.Position):F0}/{monster.AttackTarget}");
        }
        // The control lasts 2 s; its last step is left out of the window so the end of the buff is not read as part of it.
        for (var step = 0; step < 18; step++)
        {
            Step();
            farthest = Math.Max(farthest, Distance(monster.Position, match.Hero.Position));
        }
        var during = string.Join(" ", trace);
        TestAssert.True(!states.Contains("retreat"), $"the monster never retreats during the {name} ({during})");
        TestAssert.True(!states.Contains("engage"), $"the monster does not fight during the {name} ({during})");
        if (type == BuffType.Flee)
            TestAssert.True(farthest > start + 100.0, $"the fleeing monster ran from the hero ({start:F0} to {farthest:F0}; {during})");
        TestAssert.True(Distance(monster.Position, home) <= 500.0 + 1.0,
            $"the monster stays within FEAR_WANDER_DISTANCE of its camp ({Distance(monster.Position, home):F0})");
        states.Clear();
        trace.Clear();
        for (var step = 0; step < 32; step++) Step();
        var after = string.Join(" ", trace);
        TestAssert.True(monster.Buffs.All(buff => buff.Type != type), $"the {name} ended");
        TestAssert.True(!states.Contains("retreat"), $"the monster does not go home after the {name} ({after})");
        TestAssert.Equal("engage", monster.NeutralState, $"the monster fights again after the {name} ({after})");
        // Its own regeneration (HealthRegen) still runs; the reset's is 5% of its health every half second (TimerRegen).
        TestAssert.True(monster.Health <= wounded + monster.MaxHealth * 0.1,
            $"the monster did not regenerate as a reset does ({wounded:F0} to {monster.Health:F0} of {monster.MaxHealth:F0})");
    }

    // Leashed.luaobj 150: OnInit keeps the camp facing (SetMyLeashedOrientation) and OnStoppedMoving, when the walk home ends, turns the
    // monster back to it (SetLeashOrientation).
    [Check("neutral.ai150-a-monster-that-walked-home-faces-the-way-it-did-in-its-camp")]
    public static void AMonsterThatWalkedHomeFacesTheWayItDidInItsCamp()
    {
        using var match = new Match("Garen", foeChampion: "Orianna");
        match.Runtime.Waves!.AutomaticSpawningEnabled = false;
        var monster = CampMonster(match);
        var home = monster.Position;
        var facing = monster.Facing;
        var wire = Observe(match, Team.Order, match.Hero);
        match.Advance(0.5);
        TestAssert.True(match.Runtime.Combat.ApplyHit(match.Hero.NetId, monster.NetId, 5.0, DamageType.Physical, DamageSourceKind.Basic),
            "the hero's hit lands");
        // The hero walks off west; the monster follows past its leash and turns home.
        var retreated = false;
        for (var step = 0; step < 400 && !(retreated && monster.NeutralState == "idle"); step++)
        {
            if (!retreated) match.Hero.Position = match.Hero.Position + new Position2(-40.0, 0.0);
            match.Advance(0.1);
            retreated |= monster.NeutralState == "retreat";
        }
        TestAssert.True(retreated, "the monster gave up and walked home");
        TestAssert.Equal("idle", monster.NeutralState, "the monster is home");
        TestAssert.True(Distance(monster.Position, home) < 100.0, $"the monster is at its camp ({Distance(monster.Position, home):F0})");
        TestAssert.Near(facing.X, monster.Facing.X, 1e-6, "camp facing X");
        TestAssert.Near(facing.Z, monster.Facing.Z, 1e-6, "camp facing Z");
        var turn = SpellPackets.FaceDirection(monster.NetId, new Position3(facing.X, 0.0, facing.Z)).Plaintext;
        TestAssert.True(wire.Packets.Any(item => item.Packet.Plaintext.Span.SequenceEqual(turn.Span)),
            "the turn back to the camp facing reached the hero's client");
    }

    private static double Distance(Position2 first, Position2 second) =>
        Math.Sqrt((first.X - second.X) * (first.X - second.X) + (first.Z - second.Z) * (first.Z - second.Z));

    /// <summary>The first camp member of the production map once the camps have spawned, with the hero 200 west of it.</summary>
    private static Entity CampMonster(Match match)
    {
        for (var tick = 0; tick < 800 && !match.Runtime.World.Entities.Values.Any(IsCampMember); tick++) match.Runtime.Tick(0.25);
        var monster = match.Runtime.World.Entities.Values.Where(IsCampMember).OrderBy(unit => unit.CampId).First();
        match.Hero.Position = monster.Position + new Position2(-200, 0);
        match.Hero.Waypoints.Clear();
        return monster;
    }

    private static bool IsCampMember(Entity unit) =>
        unit.Kind == EntityKind.Neutral && unit.Alive && unit.NeutralMember == 1 && unit.CampId is >= 1 and <= 12;
}

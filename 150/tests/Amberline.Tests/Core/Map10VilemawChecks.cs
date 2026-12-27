using System.Buffers.Binary;
using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Data;
using Amberline.Network.Protocol;
using Amberline.Network.Replication;
using Amberline.Network.Sessions;
using Amberline.Simulation.Buffs;
using Amberline.Simulation.Combat;
using Amberline.Simulation.Neutral;
using Amberline.Simulation.Spells;

namespace Amberline.Tests;

/// <summary>
/// 150 Forêt Torturée: Vilemaw (TT_Spiderboss) fights with the spells written for 1.0.0.150 (150/scripts; the 1.0.0.150 client ships its
/// scripts with their preloads only). In a map 10 match, Vilemaw is spawned by the Map10 camp 7 and bound to CharScriptTT_Spiderboss as
/// production binds it; a hit wakes its rotation (TT_ActionTimer / TT_ActionTimer2). The rotation follows Riot's one replayed Vilemaw fight
/// (LoLReplay 1.0.0.151 spectator 0b45a6be): Vilemaw never turns and aims by animation; Webbing (TT_SpiderbossAttack) beyond reach adds four
/// stacks of Corrosion, Vile Sting comes as a pair (TT_SpiderbossAttack2 then 3, 0.52 s apart) that strikes the ground at the champion, then the
/// Smash three times (three slams on a line, the first one striking), and the Vortex (TT_SpiderbossVortex) waits 20 s from the first hit.
/// </summary>
public static class Map10VilemawChecks
{
    private const string Corrosion = "TT_SpiderbossAttackDebuff";

    [Check("map10.vilemaw-webbing-and-vile-sting", Serial = true, TimeoutSeconds = 300)] // Serial: the match reads the process's map.
    public static void WebbingAtRangeAndVileStingWithinReach()
    {
        using var lair = Lair.Open();
        var (vilemaw, hero, other) = (lair.Vilemaw, lair.Order, lair.Chaos);
        // The two specials wait (their cooldown buffs are up), so the rotation only attacks.
        lair.Runtime.SpellBuffs.Add(vilemaw, "TT_SpiderbossVortexCD", BuffType.Internal, 100.0, vilemaw.NetId);
        lair.Runtime.SpellBuffs.Add(vilemaw, "TT_SpiderbossSmashCD", BuffType.Internal, 100.0, vilemaw.NetId);
        lair.Place(other, 0.0, 3000.0); // far out of the lair
        lair.Place(hero, 0.0, 650.0); // beyond the stings' reach, before the lair's wall (it stands 750 from Vilemaw's centre): Webbing
        var health = hero.Health;
        lair.Wake(hero);
        var timeline = lair.RunUntil(4.0, () => Stacks(hero) > 0);
        TestAssert.Equal(4, Stacks(hero), "Webbing adds four stacks of Corrosion; " + timeline);
        TestAssert.True(hero.Health < health, "Webbing hits");
        TestAssert.False(Has(hero, "TT_SpiderbossVortexStun"), "no Vortex while its cooldown buff is up");
        TestAssert.Equal(1, lair.Casts("TT_SpiderbossAttack"), "the stacks come from Vilemaw's Webbing (Data*Spell4), cast at the champion");
        TestAssert.Equal(0, lair.Casts("TT_SpiderbossAttack2") + lair.Casts("TT_SpiderbossAttack3"), "no Vile Sting at range");

        // Within reach (200 between the bodies): the pair of Vile Stings, one stack each.
        lair.Place(hero, 0.0, Gap(vilemaw, hero, 200.0));
        var before = Stacks(hero);
        timeline = lair.RunUntil(4.0, () => Stacks(hero) > before);
        TestAssert.Equal(before + 1, Stacks(hero), "a Vile Sting adds one stack; " + timeline);
        before = Stacks(hero);
        timeline = lair.RunUntil(4.0, () => Stacks(hero) > before);
        TestAssert.Equal(before + 1, Stacks(hero), "the pair's second sting adds one more; " + timeline);
        TestAssert.Equal(1, lair.Casts("TT_SpiderbossAttack2"), "the pair opens with Melee1 (TT_SpiderbossAttack2, Data*Spell3)");
        TestAssert.Equal(1, lair.Casts("TT_SpiderbossAttack3"), "and closes with Melee2 (TT_SpiderbossAttack3, Data*Spell2)");
        TestAssert.True(hero.Buffs.Where(state => state.Name == Corrosion).All(state => state.TimerSpan <= 4.0 + 1e-6),
            "Corrosion lasts 4 s (Riot's BuffAdd2 and BuffUpdateCount)");
        TestAssert.Equal(2, lair.Casts("TT_SpiderbossAttack2") + lair.Casts("TT_SpiderbossAttack3"),
            "the two stacks come from two Vile Stings (TT_SpiderbossAttack2 or 3, Data*Spell3 and Spell2)");
        TestAssert.Equal(1, lair.Casts("TT_SpiderbossAttack"), "no Webbing within reach");
        TestAssert.Equal(0, lair.Failures.Count, "no script failure: " + string.Join("; ", lair.Failures));
    }

    // The 1.0.0.150 stub CharScriptTT_Spiderboss preloads ResistantSkinDragon: Vilemaw wears the Dragon's resistant skin, so Syndra's
    // Force of Will does not seize it (owner, 20 December 2026: "Syndra can grab the epic monsters (Vilemaw / Nashor)").
    [Check("map10.vilemaw-wears-the-dragons-skin-and-is-not-seized", Serial = true, TimeoutSeconds = 300)]
    public static void VilemawWearsTheDragonsSkin()
    {
        using var lair = Lair.Open("Syndra");
        var (vilemaw, syndra) = (lair.Vilemaw, lair.Order);
        TestAssert.True(vilemaw.Buffs.Any(state => string.Equals(state.Name, "ResistantSkinDragon", StringComparison.OrdinalIgnoreCase) &&
            state.CasterNetId == vilemaw.NetId), "Vilemaw carries its own ResistantSkinDragon");
        lair.Place(syndra, 0.0, Gap(vilemaw, syndra, 300.0));
        lair.Place(lair.Chaos, 0.0, 4000.0);
        for (var slot = 0; slot < 4; slot++) syndra.SpellRanks[slot] = 1;
        syndra.Mana = syndra.MaxMana;
        var at = vilemaw.Position;
        var point = new Position3(at.X, 0.0, at.Z);
        var spells = lair.Runtime.Spells;
        spells.HandleCastRequest(syndra, new SpellCastRequest(1, false, point, point, vilemaw.NetId), spells.CurrentTime);
        lair.RunUntil(0.3, () => false);
        TestAssert.False(Has(vilemaw, "SyndraWBuff"), "Vilemaw is not seized");
        TestAssert.False(Has(syndra, "SyndraWTooltip"), "Syndra holds nothing");
        TestAssert.Near(at.X, vilemaw.Position.X, 1.0, "Vilemaw has not moved");
        TestAssert.Equal(0, lair.Failures.Count, "no script failure: " + string.Join("; ", lair.Failures));
    }

    [Check("map10.vilemaw-vortex-waits-then-pulls-the-cone", Serial = true, TimeoutSeconds = 300)]
    public static void VortexWaitsThenPullsTheCone()
    {
        using var lair = Lair.Open();
        var (vilemaw, hero, other) = (lair.Vilemaw, lair.Order, lair.Chaos);
        lair.Place(hero, 0.0, 650.0); // in front, the closest champion, beyond reach: the Vortex's target
        lair.Place(other, 75.0, Gap(vilemaw, other, 900.0)); // to the side, farther, outside the cone
        lair.Wake(hero);
        lair.RunUntil(4.0, () => false);
        TestAssert.False(Has(hero, "TT_SpiderbossVortexStun"), "no Vortex in the first seconds (Riot: none in a 12 s fight)");
        TestAssert.True(lair.Casts("TT_SpiderbossAttack") > 0, "Webbing meanwhile");
        TestAssert.True(Has(vilemaw, "TT_SpiderbossVortexCD"), "the first hit starts the Vortex's wait");
        var timeline = lair.RunUntil(20.0, () => Has(hero, "TT_SpiderbossVortexStun"));
        TestAssert.True(Has(hero, "TT_SpiderbossVortexStun"), "the Vortex reels in its target once ready; " + timeline);
        var reelStart = lair.Runtime.World.Clock.Now();
        var otherStart = other.Position;
        TestAssert.True(hero.Buffs.Any(buff => buff.Name == "TT_SpiderbossVortexStun" && buff.Type == BuffType.Stun), "the reel stuns");
        TestAssert.Equal(1, lair.Casts("TT_SpiderbossVortex"), "the reel comes from Vilemaw's Vortex (Data*Spell1), cast at the champion");
        TestAssert.False(Has(other, "TT_SpiderbossVortexStun"), "a champion to the side is outside the cone");
        lair.RunUntil(2.0, () => !Has(hero, "TT_SpiderbossVortexStun"));
        TestAssert.Near(1.4, lair.Runtime.World.Clock.Now() - reelStart, 0.27, "the reel lasts the record's ChannelDuration (1.4 s), to the carrier's pass (0.267 s)");
        var gap = Distance(hero.Position, vilemaw.Position) - hero.CombatRadius - vilemaw.CombatRadius;
        TestAssert.True(gap < 100.0, $"the reel pulls the target to Vilemaw (gap {gap:0.0} between the bodies)");
        TestAssert.Near(Distance(otherStart, other.Position), 0.0, 1e-6, "the champion outside the cone stays");
        TestAssert.Equal(0, lair.Failures.Count, "no script failure: " + string.Join("; ", lair.Failures));
    }

    // Riot's fight (1.0.0.151 0b45a6be): Galio 347 from Vilemaw's centre, 33 degrees to its left, Ryze 567 away on the same side. Pair, then three
    // Smashes in Smash_2 (the left aim), the slams on a line 410, 491 and 573 from the centre; only the first slam strikes, both champions, 15 stacks.
    [Check("map10.vilemaw-aims-without-turning-stings-in-pairs-then-smashes-three-times", Serial = true, TimeoutSeconds = 300)]
    public static void AimsWithoutTurningStingsInPairsThenSmashesThreeTimes()
    {
        using var lair = Lair.Open();
        var (vilemaw, hero, other) = (lair.Vilemaw, lair.Order, lair.Chaos);
        other.Team = hero.Team; // two champions of one team, as Galio and Ryze
        var facing = vilemaw.Facing;
        lair.Place(hero, 33.0, 347.0);
        lair.Place(other, 34.0, 567.0);
        lair.Wake(hero);
        var timeline = lair.RunUntil(1.0, () => lair.Casts("TT_SpiderbossAttack2") > 0);
        TestAssert.Equal(1, lair.Casts("TT_SpiderbossAttack2"), "the pair opens; " + timeline);
        TestAssert.Equal("Melee1_Left", Override(vilemaw, "melee1"), "Melee1 in the left aim (Riot: melee1 -> Melee1_Left)");
        TestAssert.Equal("Melee2_Left", Override(vilemaw, "melee2"), "Melee2 in the left aim");
        TestAssert.Equal("Aggro_Idle1", Override(vilemaw, "idle1"), "Vilemaw idles in combat (Riot: idle1 -> Aggro_Idle1)");
        var opened = lair.Runtime.World.Clock.Now();
        lair.RunUntil(0.7, () => lair.Casts("TT_SpiderbossAttack3") > 0);
        TestAssert.Near(0.52, lair.Runtime.World.Clock.Now() - opened, 0.07, "Melee2 0.52 s after Melee1");
        lair.RunUntil(0.5, () => false);
        TestAssert.True(Stacks(hero) == 2 && Stacks(other) == 2, $"both stings strike around Galio's point, Ryze 220 behind him ({Stacks(hero)}, {Stacks(other)})");

        var smashes = 0;
        var was = false;
        var end = lair.Runtime.World.Clock.Now() + 6.0;
        while (lair.Runtime.World.Clock.Now() < end)
        {
            lair.RunUntil(1.0 / 30.0, () => false);
            var now = Has(vilemaw, "TT_SpiderbossSmashSequence");
            if (now && !was) smashes++;
            was = now;
        }
        TestAssert.Equal(3, smashes, "three Smashes after the pair, 1.82 s apart");
        TestAssert.Equal(1, lair.Casts("TT_SpiderbossAttack2"), "no sting between the Smashes");
        lair.RunUntil(1.0, () => false); // the third Smash's first slam (the next pair may have begun: + its stings)
        TestAssert.True(Stacks(hero) >= 2 + 45, $"each Smash's first slam strikes Galio: 15 stacks each ({Stacks(hero)})");
        TestAssert.True(Stacks(other) >= 2 + 45, $"and Ryze, 78 from the second point ({Stacks(other)})");
        lair.RunUntil(1.0, () => lair.Casts("TT_SpiderbossAttack2") > 1);
        TestAssert.Equal(2, lair.Casts("TT_SpiderbossAttack2"), "a pair again after the three Smashes");
        TestAssert.Equal(0, lair.Casts("TT_SpiderbossAttack"), "no Webbing within reach");
        TestAssert.Near(facing.X, vilemaw.Facing.X, 1e-9, "Vilemaw never turns");
        TestAssert.Near(facing.Z, vilemaw.Facing.Z, 1e-9, "Vilemaw never turns");
        TestAssert.Equal(0, lair.Failures.Count, "no script failure: " + string.Join("; ", lair.Failures));
    }

    // Riot's other fight (LoLReplay 1.0.0.152 ee246c03, 13:39.5): a Smash_3 at Xin Zhao, 333 from Vilemaw's centre and 82 degrees to its right; when
    // the first slam fell, he and Lee Sin were about 105 from the centre, more than 300 from the slam's point, and each took 15 stacks. A champion
    // off the line is missed.
    [Check("map10.vilemaw-smash-strikes-the-whole-line-from-its-body", Serial = true, TimeoutSeconds = 300)]
    public static void SmashStrikesTheWholeLineFromItsBody()
    {
        using var lair = Lair.Open();
        var (vilemaw, hero, other) = (lair.Vilemaw, lair.Order, lair.Chaos);
        other.Team = hero.Team;
        foreach (var beside in new[] { false, true })
        {
            lair.Place(hero, -82.0, 333.0);
            lair.Place(other, -90.0, 900.0);
            lair.Wake(hero);
            var timeline = lair.RunUntil(20.0, () => Has(vilemaw, "TT_SpiderbossSmashSequence"));
            TestAssert.True(Has(vilemaw, "TT_SpiderbossSmashSequence"), "a Smash begins; " + timeline);
            lair.RunUntil(1.1, () => false);
            var before = Stacks(hero);
            var health = hero.Health;
            if (!beside)
            {
                lair.Place(hero, -16.0, 103.0);
                lair.Place(other, -5.0, 106.0);
            }
            timeline = lair.RunUntil(0.5, () => Stacks(hero) > before);
            if (beside)
            {
                TestAssert.True(Stacks(hero) <= before && hero.Health >= health - 1e-6, "a champion beside the line is missed; " + timeline);
                continue;
            }
            TestAssert.Equal(before + 15, Stacks(hero), "the slam strikes the champion against Vilemaw's body; " + timeline);
            TestAssert.Equal(15, Stacks(other), "and the one next to him; " + timeline);
            TestAssert.True(hero.Health < health, "with damage");
            lair.RunUntil(0.6, () => false);
            TestAssert.Equal(before + 15, Stacks(hero), "the two other slams only show their ground hit");
            // Out of the series: the two Smashes left, then a pair and the cooldown.
            lair.Place(hero, 0.0, 3000.0);
            lair.Place(other, 0.0, 3200.0);
            lair.RunUntil(5.0, () => false);
        }
        TestAssert.Equal(0, lair.Failures.Count, "no script failure: " + string.Join("; ", lair.Failures));
    }

    // Riot's server replicated Vilemaw's action state as 0x0A from its spawn (OnReplication 0xC1, LoLReplay 1.0.0.151 spectators 0b45a6be, 8c52f4f3
    // and 6204835c): it can cast and is immovable, it neither attacks nor moves, as the Baron. Leashed.luaobj 1.0.0.150 then gives up a target out of
    // an immovable monster's attack range (TimerAttack: GetAmImmovable -> Retreat) and Vilemaw leaves the fight until somebody hits it again.
    [Check("map10.vilemaw-gives-up-a-target-that-left-and-ignores-passers-by", Serial = true, TimeoutSeconds = 300)]
    public static void GivesUpATargetThatLeftAndIgnoresPassersBy()
    {
        using var lair = Lair.Open(liveCamp: true);
        var (vilemaw, hero, other) = (lair.Vilemaw, lair.Order, lair.Chaos);
        lair.Place(other, 0.0, 3000.0);
        lair.Place(hero, 0.0, 650.0);
        lair.RunUntil(3.0, () => false);
        TestAssert.Equal(0, lair.AllCasts(), "Vilemaw does not attack before it is hit");
        lair.Wake(hero);
        lair.RunUntil(4.0, () => false);
        TestAssert.True(lair.AllCasts() > 0, "Vilemaw fights the champion that hit it");
        TestAssert.Equal("engage", vilemaw.NeutralState, "Leashed is in the fight");
        TestAssert.Equal(hero.NetId, vilemaw.AttackTarget ?? 0u, "and holds the champion");
        lair.RunUntil(10.0, () => false);
        TestAssert.Equal("engage", vilemaw.NeutralState, "the fight goes on while the champion stays in range");

        vilemaw.Health = vilemaw.MaxHealth * 0.5;
        lair.Place(hero, 0.0, 3000.0);
        lair.RunUntil(3.0, () => false);
        TestAssert.True(vilemaw.AttackTarget is null, "the champion out of attack range is given up");
        TestAssert.True(vilemaw.NeutralState != "engage", $"Vilemaw left the fight ({vilemaw.NeutralState})");
        TestAssert.True(Override(vilemaw, "idle1") is null, "and idles again");
        TestAssert.True(vilemaw.Health >= vilemaw.MaxHealth * 0.55, "Retreat runs TimerRegen once: 5% of its health");

        // Casts() reads the Order client, which does not see Vilemaw while its champion is away: the passer-by's own body tells.
        lair.Place(other, 0.0, 650.0); // a champion that never touched it
        var timeline = lair.RunUntil(10.0, () => Stacks(other) > 0 || Override(vilemaw, "idle1") is not null);
        TestAssert.True(Stacks(other) == 0 && Override(vilemaw, "idle1") is null, "a champion that walks by is left alone; " + timeline);
        var before = lair.AllCasts();
        lair.Place(other, 0.0, 3000.0);
        lair.Place(hero, 0.0, 650.0); // and so is the one that fought it, until the next hit
        lair.RunUntil(5.0, () => false);
        TestAssert.Equal(before, lair.AllCasts(), "the champion that came back is left alone");
        lair.Wake(hero);
        lair.RunUntil(4.0, () => false);
        TestAssert.True(lair.AllCasts() > before, "a new hit starts the fight again");
        TestAssert.Equal(0x0Au, CharacterState.ActionWord(vilemaw), "the action state Riot replicated: can cast, immovable");
        TestAssert.Equal(0, lair.Failures.Count, "no script failure: " + string.Join("; ", lair.Failures));
    }

    // Two champions, allies or enemies, that dance near Vilemaw within five seconds of each other make it dance; Elise's dance alone is enough; any damage
    // stops it (sources in TTSpiderDanceManager.lua). The dance requests go through the match's own packet path.
    [Check("map10.vilemaw-dances-along-with-two-champions", Serial = true, TimeoutSeconds = 300)]
    public static void DancesAlongWithTwoChampions()
    {
        using var lair = Lair.Open(liveCamp: true);
        lair.Place(lair.Order, -20.0, 700.0);
        lair.Place(lair.Chaos, 20.0, 700.0);
        lair.RunUntil(1.0, () => false);
        lair.Emote(lair.Order, ChampionEmote.Laugh);
        lair.Emote(lair.Chaos, ChampionEmote.Laugh);
        lair.RunUntil(1.0, () => false);
        TestAssert.Equal(0, lair.Plays("Dance"), "a laugh does nothing");
        lair.Emote(lair.Order, ChampionEmote.Dance);
        lair.RunUntil(6.0, () => false);
        TestAssert.Equal(0, lair.Plays("Dance"), "one champion's dance is not enough");
        lair.Emote(lair.Chaos, ChampionEmote.Dance);
        lair.RunUntil(2.0, () => false);
        TestAssert.Equal(0, lair.Plays("Dance"), "nor two dances six seconds apart");
        lair.Emote(lair.Order, ChampionEmote.Dance);
        lair.RunUntil(1.0, () => false);
        TestAssert.Equal(1, lair.Plays("Dance"), "two dances two seconds apart: Vilemaw dances");
        TestAssert.True(lair.Loops("Dance"), "in a loop: without the flag the 1.0.0.150 client goes back to idle after one turn");
        TestAssert.Equal(0, lair.Stops("Dance"), "and goes on");
        lair.RunUntil(11.0, () => false);
        TestAssert.Equal(1, lair.Plays("Dance"), "once");
        TestAssert.Equal(1, lair.Stops("Dance"), "until the end of its fifth loop");

        // Again, and a hit stops it: Vilemaw fights, and does not dance while it does.
        lair.Emote(lair.Order, ChampionEmote.Dance);
        lair.Emote(lair.Chaos, ChampionEmote.Dance);
        lair.RunUntil(1.0, () => false);
        TestAssert.Equal(2, lair.Plays("Dance"), "it dances again");
        TestAssert.Equal(0, lair.AllCasts(), "without a fight");
        lair.Wake(lair.Order);
        lair.RunUntil(0.05, () => false); // the packets leave with the step
        TestAssert.Equal(2, lair.Stops("Dance"), "the hit stops the dance at once");
        lair.RunUntil(3.0, () => false);
        TestAssert.True(lair.AllCasts() > 0, "and Vilemaw fights");
        lair.Emote(lair.Order, ChampionEmote.Dance);
        lair.Emote(lair.Chaos, ChampionEmote.Dance);
        lair.RunUntil(1.0, () => false);
        TestAssert.Equal(2, lair.Plays("Dance"), "no dance in a fight");
        TestAssert.Equal(0, lair.Failures.Count, "no script failure: " + string.Join("; ", lair.Failures));
    }

    [Check("map10.vilemaw-dances-along-with-elise-alone-within-reach", Serial = true, TimeoutSeconds = 300)]
    public static void DancesAlongWithEliseAlone()
    {
        using var lair = Lair.Open("Elise", liveCamp: true);
        lair.Place(lair.Chaos, 0.0, 4000.0);
        lair.Place(lair.Order, 0.0, 1600.0);
        lair.RunUntil(1.0, () => false);
        lair.Emote(lair.Order, ChampionEmote.Dance);
        lair.RunUntil(6.0, () => false);
        TestAssert.Equal(0, lair.Plays("Dance"), "too far away");
        lair.Place(lair.Order, 0.0, 700.0);
        lair.RunUntil(1.0, () => false);
        lair.Emote(lair.Order, ChampionEmote.Dance);
        lair.RunUntil(1.0, () => false);
        TestAssert.Equal(1, lair.Plays("Dance"), "Elise dances in front of Vilemaw: it dances");
        TestAssert.Equal(0, lair.Failures.Count, "no script failure: " + string.Join("; ", lair.Failures));
    }

    private static string? Override(Entity unit, string animation) =>
        unit.ScriptAnimationOverrides.TryGetValue(animation, out var value) ? value : null;

    private static double Distance(Position2 a, Position2 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));

    /// <summary>The centre distance at which <paramref name="gap"/> units separate the two bodies.</summary>
    private static double Gap(Entity a, Entity b, double gap) => gap + a.CombatRadius + b.CombatRadius;

    private static bool Has(Entity unit, string buff) => unit.Buffs.Any(state => string.Equals(state.Name, buff, StringComparison.OrdinalIgnoreCase));

    /// <summary>The champion's Corrosion stacks (one buff state, or one per stack).</summary>
    private static int Stacks(Entity unit)
    {
        var states = unit.Buffs.Where(state => state.Name == Corrosion).ToList();
        return states.Count == 0 ? 0 : states.Count == 1 ? states[0].Stacks : states.Count;
    }

    private sealed class Lair : IDisposable
    {
        private const double Step = 1.0 / 30.0;

        private Lair(MatchRuntime runtime, Entity vilemaw, Entity order, Entity chaos)
        {
            Runtime = runtime;
            Vilemaw = vilemaw;
            Order = order;
            Chaos = chaos;
            _front = vilemaw.Facing;
        }

        private readonly Position2 _front;
        private readonly Capture _capture = new();

        public MatchRuntime Runtime { get; }
        public Entity Vilemaw { get; }
        public Entity Order { get; }
        public Entity Chaos { get; }
        public IReadOnlyList<string> Failures => Runtime.Spells.UnitScripts!.ScriptFailures.Select(failure => failure.ToString()!).ToList();

        public int AllCasts() => Casts("TT_SpiderbossAttack") + Casts("TT_SpiderbossAttack2") + Casts("TT_SpiderbossAttack3") + Casts("TT_SpiderbossVortex");

        /// <param name="liveCamp">Take Vilemaw from the match's own jungle, whose monsters the match's Leashed.luaobj host steps.</param>
        public static Lair Open(string orderChampion = "Annie", bool liveCamp = false)
        {
            var map10 = GameDataPaths.Default.ForMap(GameMaps.TwistedTreeline2012);
            GameData.ConfigureDefault(map10);
            SessionParticipantDefinition[] roster =
            [
                new(1, 0, "Order", orderChampion, Team.Order), new(2, 1, "Chaos", "Annie", Team.Chaos),
            ];
            var runtime = MatchRuntime.CreateProduction(NavigationGrid.Load(map10), GameData.Default,
                readySettleSeconds: 0.0, roster: roster, mapId: GameMaps.TwistedTreeline2012);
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
            TestAssert.True(runtime.Session.Started, "the map 10 match starts");

            // Camp 7 (Vilemaw) of the Map10 NeutralMinionSpawn, bound to its character script as production binds every camp member.
            var grid = runtime.Navigation;
            var sink = new ProtocolNeutralPacketSink(packet => runtime.Delivery.Enqueue(packet), runtime.SyncIds, runtime.World.Allocate,
                new NavigationBounds(grid.MinX, grid.MaxX, grid.MinZ, grid.MaxZ), (x, z) => grid.HeightAt(new Position2(x, z)));
            var scheduler = liveCamp ? runtime.Jungle! : new JungleScheduler(runtime.World, runtime.GameData, sink, [7], grid);
            if (!liveCamp)
            {
                scheduler.BindUnitCharacter = (unit, character) => runtime.Spells.UnitScripts!.BindUnit(unit, character);
                scheduler.Start(0.0);
            }
            // The match's own camps come with its clock, in coarse steps; waves stay out of the lair and off the check.
            if (liveCamp)
            {
                runtime.Waves!.AutomaticSpawningEnabled = false;
                for (var tick = 0; tick < 2600 && scheduler.MembersForCamp(7).Count == 0; tick++) runtime.Tick(0.25);
            }
            else scheduler.Tick(600.5);
            var vilemaw = scheduler.MembersForCamp(7).Single().Entity;
            TestAssert.Equal("TT_Spiderboss", vilemaw.Name, "Vilemaw at 10:00");
            vilemaw.Created = true;
            var heroes = runtime.Session.Participants.Select(participant => participant.Hero!).ToList();
            foreach (var hero in heroes)
            {
                hero.HeroAutoAcquire = false;
                runtime.Buffs.AddBuff(hero, "VilemawCheckHealth", BuffType.CombatEnhancer, 600, hero.NetId, new BuffPayload { MaxHp = 20000 });
                hero.Health = hero.MaxHealth;
            }
            var lair = new Lair(runtime, vilemaw, heroes.Single(hero => hero.Team == Team.Order), heroes.Single(hero => hero.Team == Team.Chaos));
            // The Order champion's client: Vilemaw's casts reach it as cast answers (0xBD) naming the spell.
            var observer = new ReplicationObserver(1, Team.Order, lair.Order.NetId, lair._capture, ready: true);
            runtime.Delivery.AddObserver(observer);
            observer.View.Known.Add(vilemaw.NetId);
            observer.View.Visible.Add(vilemaw.NetId);
            return lair;
        }

        /// <summary>Puts <paramref name="hero"/> <paramref name="distance"/> from Vilemaw's centre, <paramref name="degrees"/> off the way Vilemaw
        /// faces from its spawn (its camp's face position: out of the lair).</summary>
        public void Place(Entity hero, double degrees, double distance)
        {
            var angle = Math.Atan2(_front.Z, _front.X) + degrees * Math.PI / 180.0;
            hero.Position = new Position2(Vilemaw.Position.X + Math.Cos(angle) * distance, Vilemaw.Position.Z + Math.Sin(angle) * distance);
        }

        /// <summary>How many cast answers (0xBD) of Vilemaw naming <paramref name="spell"/> the Order client got.</summary>
        public int Casts(string spell)
        {
            var hash = SpellSystem.ProtocolHash(spell);
            return _capture.Packets.Select(packet => packet.Plaintext.ToArray()).Count(bytes => bytes.Length > 60 &&
                bytes[0] == SpellPackets.CastSpellAnswerOpcode && BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(1)) == Vilemaw.NetId &&
                BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(11)) == hash);
        }

        /// <summary>The champion's own client asks for the emote.</summary>
        public void Emote(Entity hero, ChampionEmote emote)
        {
            var request = new byte[EmotePackets.Length];
            request[0] = EmotePackets.ClientOpcode;
            BinaryPrimitives.WriteUInt32LittleEndian(request.AsSpan(1), hero.NetId);
            BinaryPrimitives.WriteUInt32LittleEndian(request.AsSpan(5), (uint)emote);
            var accepted = false;
            Runtime.Session.Receive(ReferenceEquals(hero, Order) ? 100 : 101, 1, Runtime.Cipher.Encrypt(request),
                context => accepted = Runtime.Dependencies.Gameplay(context));
            TestAssert.True(accepted, "the emote request is accepted");
        }

        /// <summary>How many times the Order client was told to play Vilemaw's <paramref name="clip"/>.</summary>
        public int Plays(string clip) => Animations(0xB9, 13, clip);

        /// <summary>Whether every play of the clip asks the client to loop it (bit 0 of the flags).</summary>
        public bool Loops(string clip) => _capture.Packets.Select(packet => packet.Plaintext.ToArray()).Where(bytes =>
            bytes.Length >= 13 + clip.Length && bytes[0] == 0xB9 && BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(1)) == Vilemaw.NetId &&
            System.Text.Encoding.ASCII.GetString(bytes, 13, bytes.Length - 13).TrimEnd('\0') == clip).All(bytes => (bytes[5] & 1) != 0);

        /// <summary>How many times it was told to stop it.</summary>
        public int Stops(string clip) => Animations(0x2B, 6, clip);

        private int Animations(byte opcode, int nameAt, string clip) => _capture.Packets.Select(packet => packet.Plaintext.ToArray()).Count(bytes =>
            bytes.Length >= nameAt + clip.Length && bytes[0] == opcode && BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(1)) == Vilemaw.NetId &&
            System.Text.Encoding.ASCII.GetString(bytes, nameAt, bytes.Length - nameAt).TrimEnd('\0') == clip);

        /// <summary>The champion's hit wakes Vilemaw (CharOnPreDamage starts the rotation).</summary>
        public void Wake(Entity hero) =>
            TestAssert.True(Runtime.Combat.ApplyHit(hero.NetId, Vilemaw.NetId, 1.0, DamageType.Physical, DamageSourceKind.Basic), "the hit lands on Vilemaw");

        /// <summary>Runs the match until <paramref name="done"/> or <paramref name="seconds"/>; returns what happened, for the messages.</summary>
        public string RunUntil(double seconds, Func<bool> done)
        {
            var log = new List<string>();
            var end = Runtime.World.Clock.Now() + seconds;
            var last = "";
            while (Runtime.World.Clock.Now() < end && !done())
            {
                Runtime.Tick(Step);
                var state = string.Join(",", Vilemaw.Buffs.Where(buff => buff.Name.StartsWith("TT_", StringComparison.Ordinal)).Select(buff => buff.Name)) +
                            " | " + Order.Health.ToString("0") + " at " + Distance(Order.Position, Vilemaw.Position).ToString("0") + " | " +
                            string.Join(",", Order.Buffs.Where(buff => buff.Name.StartsWith("TT_", StringComparison.Ordinal) || buff.Type == BuffType.Stun)
                                .Select(buff => buff.Name + "x" + buff.Stacks)) + " | " +
                            string.Join(",", Runtime.Spells.UnitScripts!.LiveMissiles.Select(missile => missile.SpellName)) + " | other " +
                            Distance(Chaos.Position, Vilemaw.Position).ToString("0") + " " + string.Join(",", Chaos.Buffs.Where(buff =>
                                buff.Name.StartsWith("TT_", StringComparison.Ordinal)).Select(buff => buff.Name));
                if (state != last) log.Add($"{Runtime.World.Clock.Now():0.00}: {state}");
                last = state;
            }
            return string.Join(" / ", log.TakeLast(12));
        }

        public void Dispose()
        {
            Runtime.World.Clock.UseReal();
            Runtime.Dispose();
            GameData.ConfigureDefault(GameDataPaths.Default);
        }
    }

    private sealed class Capture : IReplicationTransport
    {
        public List<PlaintextPacket> Packets { get; } = [];
        public void Send(PlaintextPacket packet) => Packets.Add(packet);
    }
}

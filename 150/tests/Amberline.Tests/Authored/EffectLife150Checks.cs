using Amberline.Core;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. How long the effects of champions G to L stay, and how often they come back, as Riot's 1.0.0.150/151 replays show
/// (21 December 2026): an effect sent and killed at once is never seen, one never killed piles up.
/// </summary>
public static class EffectLife150Checks
{
    private static Match Arena(string hero, double foeAt = 200, int skin = 0)
    {
        var match = new Match(hero, foeChampion: "Orianna");
        match.Hero.SkinId = skin;
        match.Learn(6);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7000 + foeAt, 7000);
        match.Ally.Position = new Position2(3000, 3000);
        match.Refill();
        return match;
    }

    private static List<uint> Ids(Match match, string name) =>
        match.Log.EffectCalls.Where(call => string.Equals(call.Name, name, StringComparison.OrdinalIgnoreCase)).Select(call => call.Id).ToList();

    private static void NoFailure(Match match) =>
        TestAssert.Equal(string.Empty, string.Join(" | ", match.Module.ScriptFailures.Select(failure => failure.Message)), "no script failure");

    [Check("authored150.jax-empowered-blow-shows-its-effect-once-and-leaves-it")]
    public static void JaxEmpower()
    {
        using var match = Arena("Jax", 125);
        TestAssert.True(match.Cast(1, match.Hero), "Empower casts");
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "attack queued");
        match.Advance(2.0);
        var hits = Ids(match, "EmpowerTwoHit_tar.troy");
        TestAssert.Equal(1, hits.Count, "one effect for the blow");
        TestAssert.False(match.Log.Killed.Contains(hits[0]), "it plays to its end");
        NoFailure(match);
    }

    [Check("authored150.garen-perseverance-shows-its-heal-while-it-runs")]
    public static void GarenHeal()
    {
        using var match = Arena("Garen", 2000);
        match.Advance(1.5);
        var heals = Ids(match, "garen_heal.troy");
        TestAssert.Equal(1, heals.Count, "one heal effect");
        TestAssert.False(match.Log.Killed.Contains(heals[0]), "it stays while he regenerates");
        NoFailure(match);
    }

    [Check("authored150.gatekeeper-galio-throws-his-own-gust")]
    public static void GalioGust()
    {
        foreach (var skin in new[] { 0, 4 })
        {
            using var match = Arena("Galio", 600, skin);
            TestAssert.True(match.Cast(2, at: match.Foe.Position), "Righteous Gust casts");
            match.Advance(0.6);
            var gatekeeper = match.Module.Router!.Missiles.Live.Any(missile => missile.SpellName == "GalioRGMGatekeeper");
            TestAssert.Equal(skin == 4, gatekeeper, $"skin {skin}: its missile");
            match.Advance(1.4);
            TestAssert.True(Ids(match, skin == 4 ? "galio_gatekeeper_windTunnel_rune.troy" : "galio_windTunnel_rune.troy").Count > 3, $"skin {skin}: the wind runes lie on its way");
            TestAssert.True(HitsOn(match, "Foe").Count(hit => hit.Kind.StartsWith("Spell")) == 1, $"skin {skin}: one hit ({string.Join(", ", HitsOn(match, "Foe"))})");
            NoFailure(match);
        }
    }

    [Check("authored150.leona-swings-in-her-fourth-attack-slot-while-eclipse-is-up")]
    public static void LeonaEclipse()
    {
        using var match = Arena("Leona", 1500);
        TestAssert.True(match.Hero.AttackSlots150 is null, "her record's slots");
        TestAssert.True(match.Cast(1, match.Hero), "Eclipse casts");
        match.Advance(0.5);
        TestAssert.True(match.Hero.AttackSlots150 is { } slots && slots.Normal.SequenceEqual([3]), "the fourth slot");
        match.Advance(4.0);
        TestAssert.True(match.Hero.AttackSlots150 is null, "her record's slots again");
        NoFailure(match);
    }

    [Check("authored150.irelia-takes-the-second-glow-off-with-the-first")]
    public static void IreliaGlow()
    {
        using var match = Arena("Irelia", 1500);
        for (var cast = 1; cast <= 2; cast++)
        {
            match.Refill();
            TestAssert.True(match.Cast(1, match.Hero), $"Hiten Style casts ({cast})");
            match.Advance(8.0); // the charge runs out after 6 s and the glow comes on
            TestAssert.Equal(cast, Ids(match, "irelia_hitenStlye_passive_glow_end.troy").Count, "the glow comes on each time the charge ends");
        }
        TestAssert.Equal(1, Ids(match, "irelia_hitenStlye_passive_glow_end.troy").Count(id => !match.Log.Killed.Contains(id)), "one glow stays");
        NoFailure(match);
    }

    [Check("authored150.lulu-wild-growth-draws-its-slow-twice-a-second-and-leaves-it")]
    public static void LuluGrowth()
    {
        using var match = Arena("Lulu", 200);
        TestAssert.True(match.Cast(3, match.Hero), "Wild Growth casts");
        match.Advance(2.3);
        var drawn = match.Log.EffectCalls.Where(call => string.Equals(call.Name, "lulu_r_slow_trigger_units.troy", StringComparison.OrdinalIgnoreCase)).ToList();
        TestAssert.True(drawn.Count is >= 3 and <= 5, $"about twice a second ({drawn.Count} in 2.3 s)");
        TestAssert.False(drawn.Any(call => match.Log.Killed.Contains(call.Id)), "none is taken off");
        NoFailure(match);
    }

    [Check("authored150.hecarim-onslaught-shows-the-terror-over-the-fleeing-enemy")]
    public static void HecarimTerror()
    {
        using var match = Arena("Hecarim", 800);
        TestAssert.True(match.Cast(3, at: match.Foe.Position), "Onslaught of Shadows casts");
        match.Advance(1.2);
        var terror = match.Log.EffectCalls.Where(call => string.Equals(call.Name, "GlobalTerrify.troy", StringComparison.OrdinalIgnoreCase)).ToList();
        TestAssert.Equal(1, terror.Count, "one terror effect");
        TestAssert.Equal(match.Foe.NetId, terror[0].Bind, "on the fleeing enemy");
        match.Advance(2.0);
        TestAssert.True(match.Log.Killed.Contains(terror[0].Id), "gone with the flee");
        NoFailure(match);
    }

    [Check("authored150.brand-second-attack-runs-its-own-script")]
    public static void BrandAttacks()
    {
        // Riot's servers: BrandBasicAttack marks the chest (245 of 245), BrandBasicAttack2 the spine (85 of 85).
        using var match = Arena("Brand", 400);
        match.Hero.CritChance = 0;
        match.Hero.HeroAutoAcquire = true;
        match.Hero.AttackTarget = match.Foe.NetId;
        match.Advance(25.0);
        var bones = match.Log.EffectCalls.Where(call => string.Equals(call.Name, "BrandBasicAttack_tar.troy", StringComparison.OrdinalIgnoreCase))
            .Select(call => call.Bone).ToHashSet(StringComparer.OrdinalIgnoreCase);
        TestAssert.True(bones.SetEquals(["C_BUFFBONE_GLB_CHEST_LOC", "Spine"]), $"both bones ({string.Join(", ", bones)})");
        NoFailure(match);
    }
}

using Amberline.Core;
using Amberline.Core.Buffs;
using Amberline.Simulation;
using Amberline.Simulation.Combat;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// 1.0.0.150: the clips Riot's server replaced on the champions G to L (packet 0x68) by their speed or during a spell, measured on the 1.0.0.145 to
/// 1.0.0.152 replays; each script's header has the figures. A skin whose files lack the clip keeps its own.
/// </summary>
public static class Authored150RunClipsGtoLChecks
{
    private static Match Arena(string champion, int skin = 0)
    {
        var match = new Match(champion);
        match.Hero.SkinId = skin;
        match.Foe.Position = new Position2(10000, 7000);
        match.Ally.Position = new Position2(3000, 3000);
        match.Learn(5);
        match.Refill();
        match.Advance(0.6);
        return match;
    }

    private static string? Clip(Match match, string name) => match.Hero.ScriptAnimationOverrides.GetValueOrDefault(name);

    /// <summary>Brings the hero to this speed with a buff that is no haste; 0 takes the buff off.</summary>
    private static void SpeedTo(Match match, double speed)
    {
        if (Buff(match.Hero, "ProbeSpeed") is { } old) match.Runtime.Buffs.RemoveBuff(match.Hero, old.Slot);
        match.Advance(0.1);
        if (speed > 0)
        {
            match.Runtime.Buffs.AddBuff(match.Hero, "ProbeSpeed", BuffType.CombatEnhancer, 60.0, match.Hero.NetId, new BuffPayload { MoveSpeedPercent = speed / match.Hero.Speed - 1.0 });
            match.Runtime.HeroStats.Refresh(match.Hero, push: false);
            TestAssert.Near(speed, match.Hero.Speed, 0.1, "the probe's speed");
        }
        match.Advance(0.6);
    }

    [Check("scripting.authored150-g-to-l-fast-run-follows-the-speed")]
    public static void FastRun()
    {
        // The last speed Riot's server left the plain run at, the first it had the fast one at.
        foreach (var (champion, skin, plain, fast, has) in new[]
                 {
                     ("Katarina", 0, 393.75, 395.0, true), ("Katarina", 5, 393.75, 395.0, true), ("Lulu", 0, 362.83, 370.0, true), ("Lulu", 3, 362.83, 370.0, true),
                     ("Galio", 4, 372.0, 380.0, true), ("Galio", 0, 372.0, 395.0, false), ("LeeSin", 4, 375.0, 391.87, true), ("LeeSin", 0, 375.0, 413.0, false),
                 })
        {
            using var match = Arena(champion, skin);
            TestAssert.Equal(null, Clip(match, "run"), $"{champion} {skin}: the plain run at {match.Hero.Speed}");
            SpeedTo(match, plain);
            TestAssert.Equal(null, Clip(match, "run"), $"{champion} {skin}: the plain run at {plain}");
            SpeedTo(match, fast + 0.2);
            TestAssert.Equal(has ? "Run2" : null, Clip(match, "run"), $"{champion} {skin}: the run at {fast}");
            SpeedTo(match, 0);
            TestAssert.Equal(null, Clip(match, "run"), $"{champion} {skin}: the plain run again");
            TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
        }
    }

    [Check("scripting.authored150-lulu-whimsy-on-herself-has-its-own-run")]
    public static void LuluWhimsy()
    {
        using var match = Arena("Lulu");
        match.Ally.Position = new Position2(7150, 7000);
        TestAssert.True(match.Cast(1, match.Ally), "Whimsy on the ally");
        match.Advance(0.6);
        TestAssert.False(match.Hero.ScriptAnimationOverrides.ContainsValue("Run3"), "Whimsy on an ally leaves her own run");
        match.Refill();
        TestAssert.True(match.Cast(1, match.Hero), "Whimsy on herself");
        match.Advance(0.6);
        TestAssert.True(Buff(match.Hero, "LuluWBuff") is not null, "Whimsy is on her");
        TestAssert.Equal("Run3", Clip(match, "run"), "her run during Whimsy");
        match.Advance(6.5);
        TestAssert.Equal(null, Clip(match, "run"), "the plain run after it");
        SpeedTo(match, 380);
        match.Refill();
        TestAssert.True(match.Cast(1, match.Hero), "Whimsy again, fast");
        match.Advance(0.6);
        TestAssert.Equal("Run3", Clip(match, "run"), "her run during Whimsy");
        match.Advance(6.5);
        TestAssert.Equal("Run2", Clip(match, "run"), "the fast run after it");
    }

    [Check("scripting.authored150-jayce-run-follows-his-form-and-speed")]
    public static void Jayce()
    {
        using var match = Arena("Jayce");
        TestAssert.Equal(0, match.Hero.ScriptAnimationOverrides.Count, "the hammer's own clips");
        SpeedTo(match, 385.2);
        TestAssert.Equal(null, Clip(match, "run"), "hammer at 385.2");
        SpeedTo(match, 397.1);
        TestAssert.Equal("Run_fast", Clip(match, "run"), "hammer at 397.1");
        SpeedTo(match, 0);
        TestAssert.Equal(null, Clip(match, "run"), "hammer, slow again");
        TestAssert.True(match.Cast(3), "Transform to the cannon");
        match.Advance(2.0);
        TestAssert.Equal("idle1>ranged_idle1,run>ranged_run,spell1>ranged_spell1",
            string.Join(",", match.Hero.ScriptAnimationOverrides.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key + ">" + p.Value)), "the cannon's clips");
        SpeedTo(match, 397.1);
        TestAssert.Equal("ranged_run_fast", Clip(match, "run"), "cannon at 397.1");
        TestAssert.Equal(null, Clip(match, "ranged_attack1"), "before Hyper Charge");
        match.Refill();
        TestAssert.True(match.Cast(1), "Hyper Charge");
        match.Advance(4.5);
        TestAssert.Equal("ranged_spell2_attack1", Clip(match, "ranged_attack1"), "Hyper Charge's first clip, left in place as Riot's server did");
        TestAssert.Equal("ranged_spell2_attack2", Clip(match, "ranged_attack2"), "Hyper Charge's second clip");
        match.Refill();
        TestAssert.True(match.Cast(3), "Transform to the hammer");
        match.Advance(2.5);
        TestAssert.Equal("Run_fast", Clip(match, "run"), "hammer, still fast");
        TestAssert.Equal(null, Clip(match, "idle1"), "the hammer's idle");
        TestAssert.Equal(null, Clip(match, "spell1"), "the hammer's leap");
        SpeedTo(match, 0);
        TestAssert.Equal(null, Clip(match, "run"), "hammer, slow again");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-hecarim-spells-change-his-idles-and-his-run")]
    public static void Hecarim()
    {
        using var match = Arena("Hecarim");
        void Idles(string? clip, string when)
        {
            for (var i = 1; i <= 4; i++) TestAssert.Equal(clip, Clip(match, "idle" + i), $"idle{i} {when}");
        }
        TestAssert.True(match.Cast(0), "Rampage");
        match.Advance(0.4);
        Idles("Spell1_Fullbody", "0.4 s after Rampage");
        match.Advance(0.5);
        Idles(null, "0.9 s after Rampage");
        match.Refill();
        TestAssert.True(match.Cast(1), "Spirit of Dread");
        match.Advance(0.9);
        Idles("Spell2_Fullbody", "0.9 s after Spirit of Dread");
        match.Advance(0.5);
        Idles(null, "1.4 s after Spirit of Dread");
        match.Refill();
        TestAssert.True(match.Cast(1), "Spirit of Dread");
        match.Advance(0.3);
        TestAssert.True(match.Cast(0), "Rampage during its clip");
        match.Advance(0.1);
        Idles(null, "both given back by the second cast");
        match.Advance(2.0);
        match.Refill();
        TestAssert.True(match.Cast(2), "Devastating Charge");
        match.Advance(1.0);
        TestAssert.Equal("Spell3run", Clip(match, "run"), "the gallop");
        match.Advance(4.0);
        TestAssert.Equal(null, Clip(match, "run"), "the plain run after the charge");
        match.Refill();
        TestAssert.True(match.Cast(3, at: new Position2(7800, 7000)), "Onslaught of Shadows");
        match.Advance(0.2);
        TestAssert.Equal("Spell4", Clip(match, "run"), "the ultimate's run");
        match.Advance(2.5);
        TestAssert.Equal(null, Clip(match, "run"), "the plain run after the landing");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-khazix-run-follows-speed-haste-brush-and-wings")]
    public static void Khazix()
    {
        using var match = Arena("Khazix");
        var grid = match.Runtime.Spells.Movement.Navigation;
        var open = match.Hero.Position;
        TestAssert.True(grid.BrushIdAt(open, match.Hero.SelectionRadius) is null, "the arena is open ground");
        var brush = Enumerable.Range(10, 130).SelectMany(x => Enumerable.Range(10, 130).Select(z => new Position2(x * 100.0, z * 100.0)))
            .First(p => grid.IsMovementWalkable(p) && grid.BrushIdAt(p, match.Hero.SelectionRadius) is not null);
        void Run(string? clip, string when) => TestAssert.Equal(clip, Clip(match, "run"), when);
        void Stealth(string clip, string? before, string when)
        {
            match.Refill();
            Run(before, when + ", before");
            if (Buff(match.Hero, "KhazixR") is { } window) match.Runtime.Buffs.RemoveBuff(match.Hero, window.Slot);
            match.Refill();
            TestAssert.True(match.Cast(3), "Void Assault " + when);
            match.Advance(0.6);
            TestAssert.True(Buff(match.Hero, "KhazixRStealth") is not null, "stealthed");
            Run(clip, when);
            match.Advance(2.0);
            Run(before, when + ", after");
        }
        Run(null, "the plain run");
        Stealth("Run_fast", null, "stealth from the plain run");
        SpeedTo(match, 391.87);
        Run(null, "at 391.87");
        SpeedTo(match, 395.2);
        Run("Run_fast", "at 395");
        Stealth("Run_haste", "Run_fast", "stealth from the fast run");
        match.Hero.Position = brush;
        match.Advance(0.6);
        Run("Run_in_brush", "in the brush");
        Stealth("Run_haste", "Run_in_brush", "stealth in the brush");
        match.Hero.Position = open;
        match.Module.OnRankUp(match.Runtime.Spells, match.Hero, 3, match.Hero.SpellRanks[3]);
        TestAssert.True(match.Runtime.Spells.Evolve(match.Hero, 2), "Leap evolves");
        match.Advance(1.0);
        Run("Run_fast_fly", "winged at 395");
        Stealth("Run_haste", "Run_fast_fly", "stealth with the wings");
        match.Runtime.Buffs.AddBuff(match.Hero, "ProbeHaste", BuffType.Haste, 1.0, match.Hero.NetId, new BuffPayload { MoveSpeedPercent = 0.27 });
        match.Runtime.HeroStats.Refresh(match.Hero, push: false);
        match.Advance(0.6);
        Run("Run_haste_fly", "winged, with a haste on top");
        match.Advance(1.5);
        Run("Run_fast_fly", "winged after the haste");
        SpeedTo(match, 0);
        Run("Run_fly", "winged");
        match.Hero.Position = brush;
        match.Advance(0.6);
        Run("Run_in_brush", "winged in the brush");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failure");
    }

    [Check("scripting.authored150-leona-and-gangplank-clips-during-their-spells")]
    public static void LeonaGangplank()
    {
        using (var match = Arena("Leona"))
        {
            TestAssert.True(match.Cast(1), "Eclipse");
            match.Advance(1.0);
            TestAssert.Equal("idle1>Spell2_idle,idle2>Spell2_idle,idle3>Spell2_idle,idle4>Spell2_idle,run>Spell2_run",
                string.Join(",", match.Hero.ScriptAnimationOverrides.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key + ">" + p.Value)), "Eclipse's clips");
            match.Advance(7.0);
            TestAssert.Equal(0, match.Hero.ScriptAnimationOverrides.Count, "her own clips after it");
        }
        foreach (var (skin, clip) in new[] { (5, "Run2"), (0, (string?)null), (4, null) })
        {
            using var match = Arena("Gangplank", skin);
            TestAssert.Equal(null, Clip(match, "run"), $"skin {skin}: the plain run");
            TestAssert.True(match.Cast(2), "Raise Morale");
            match.Advance(1.0);
            TestAssert.Equal(clip, Clip(match, "run"), $"skin {skin}: the run during Raise Morale");
            match.Advance(7.0);
            TestAssert.Equal(null, Clip(match, "run"), $"skin {skin}: the plain run after it");
        }
    }

    /// <summary>The effects that wait for a hit or for a unit that is no champion, which a duel of champions never shows (all in Riot's replays).</summary>
    [Check("scripting.authored150-g-to-l-effects-of-a-struck-shield-and-of-a-minion")]
    public static void EffectsOnAHit()
    {
        void Seen(Match match, WireCapture wire, string effect) =>
            TestAssert.True(wire.Packets.Any(p => EffectNamed(p.Packet, effect)), $"{match.Champion}: {effect} is sent");
        using (var match = Arena("Galio"))
        {
            var wire = Observe(match, Team.Order, match.Hero);
            TestAssert.True(match.Cast(1, match.Hero), "Bulwark on himself");
            match.Advance(0.5);
            Seen(match, wire, "galio_bullwark_target_shield_01_self");
            match.Runtime.Combat.ApplyHit(match.Foe.NetId, match.Hero.NetId, 100.0, DamageType.Magic, DamageSourceKind.Spell);
            match.Advance(0.3);
            Seen(match, wire, "galio_bullwark_shield_activate_self");
            Seen(match, wire, "galio_bulwark_heal");
        }
        using (var match = Arena("LeeSin"))
        {
            var wire = Observe(match, Team.Order, match.Hero);
            TestAssert.True(match.Cast(1, match.Hero), "Safeguard on himself");
            match.Advance(0.5);
            match.Runtime.Combat.ApplyHit(match.Foe.NetId, match.Hero.NetId, 900.0, DamageType.Magic, DamageSourceKind.Spell);
            match.Advance(0.3);
            Seen(match, wire, "blindMonk_W_shield_block");
        }
        using (var match = Arena("Leona"))
        {
            match.Ally.Position = new Position2(7100, 7100);
            var minion = LaneMinion(match, new Position2(7500, 7000));
            minion.Health = minion.MaxHealth = 5000;
            var wire = Observe(match, Team.Order, match.Hero);
            TestAssert.True(match.Cast(2, at: minion.Position), "Zenith Blade through a minion");
            match.Advance(1.0);
            Seen(match, wire, "Leona_ZenithBlade_sound");
            Seen(match, wire, "Leona_Sunlight");
            match.Runtime.Combat.ApplyHit(match.Ally.NetId, minion.NetId, 10.0, DamageType.Magic, DamageSourceKind.Spell);
            match.Advance(0.3);
            Seen(match, wire, "LeonaPassive_tar");
        }
    }
}

using Amberline.Core;
using Amberline.Simulation;
using Amberline.Simulation.Neutral;
using Amberline.Network.Replication;
using Amberline.Network.Protocol;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL: Devastating Charge (Hecarim's E, 150/scripts) in a headless match, on the targets Riot's 1.0.0.151 traffic shows apart
/// (150/replays/151, 197 casts, 118 hits): a turret, the Dragon, a hit that lands after the buff ran out, a hit that kills. Helpers in ZiggsChecks.cs.
/// </summary>
public static partial class ChampionLiveRegressionChecks
{
    private static IReadOnlyList<Amberline.Simulation.Spells.Bb.BbScriptFailure> HecarimFailures150(Match match) =>
        (match.Runtime.Dependencies.ChampionDispatcher.FindModule("Hecarim") as Amberline.Simulation.Spells.Bb.BbChampionModule)?.ScriptFailures ?? [];

    /// <summary>What one charged attack did: when the buff ended and the hit landed (from the cast), the damage, whether the mark was seen, how far the target went.</summary>
    private sealed record HecarimHit150(double BuffGone, double Hit, double Damage, bool Marked, double Moved, double AttackDamage);

    // Hecarim is put at the gap before the cast (a turret or a monster stays where it is), or the target is (a hero has to be in sight for the
    // attack order); Hecarim does not acquire on his own.
    private static HecarimHit150 HecarimChargeAt150(Match match, Entity hecarim, Entity target, double wait, double gap, bool bringTarget = false, bool keepAlive = false)
    {
        if (bringTarget) target.Position = new Position2(hecarim.Position.X + gap, hecarim.Position.Z);
        else hecarim.Position = new Position2(target.Position.X - gap, target.Position.Z);
        match.Runtime.Tick(0.3);
        hecarim.SpellRanks[2] = 5;
        hecarim.SpellCooldowns[2] = 0.0;
        hecarim.Mana = hecarim.MaxMana;
        TestAssert.True(Cast150(match, hecarim, 2, hecarim.Position), "Devastating Charge casts");
        var t = 0.0;
        for (; t < wait; t += 1.0 / 30.0) match.Runtime.Tick(1.0 / 30.0);
        var before = target.Position;
        var health = target.Health;
        Attack150(match, 0, target);
        double gone = -1, hit = -1, damage = 0, attackDamage = 0;
        var marked = false;
        for (var i = 0; i < 90; i++, t += 1.0 / 30.0)
        {
            if (keepAlive) hecarim.Health = hecarim.MaxHealth;
            if (hit < 0) attackDamage = hecarim.AttackDamage;
            match.Runtime.Tick(1.0 / 30.0);
            if (gone < 0 && !HasBuff150(hecarim, "HecarimRampSpeed")) gone = t;
            marked |= HasBuff150(target, "HecarimRampStunCheck");
            if (hit < 0 && (target.Health < health - 0.5 || !target.Alive)) { hit = t; damage = health - target.Health; }
            if (hit >= 0 && t > hit + 0.6) break;
        }
        return new HecarimHit150(gone, hit, damage, marked, Dist150(before, target.Position), attackDamage);
    }

    // Riot (462aa71d, 317.8 s): the swing starts at 3.9 s, the buff is gone at 4.07 s and the hit lands at 4.12 s with StunCheck and a knockback
    // of 273. The hit belongs to the attack, not to the buff.
    [Check("scripting.authored150-hecarim-charge-hit-after-the-buff-ran-out-still-knocks-back")]
    public static void HecarimLateHit()
    {
        var late = 0;
        foreach (var wait in new[] { 3.6, 3.7, 3.8, 3.9 })
        {
            using var match = new Match("Hecarim", Team.Order, enemyChampion: "Annie");
            var hecarim = match.Hero(0);
            var annie = match.Hero(1);
            annie.Position = new Position2(hecarim.Position.X + 2000.0, hecarim.Position.Z);
            RealHealth150(match, annie);
            var r = HecarimChargeAt150(match, hecarim, annie, wait, 270.0, bringTarget: true);
            TestAssert.True(r.Hit > 0, $"wait {wait}: Hecarim hits Annie");
            if (r.Hit > r.BuffGone + 1e-6) late++;
            TestAssert.True(r.Marked, $"wait {wait}: Annie is marked (StunCheck) (buff gone {r.BuffGone:0.00}, hit {r.Hit:0.00})");
            TestAssert.True(r.Moved > 200.0, $"wait {wait}: Annie is knocked back ({r.Moved:0}; buff gone {r.BuffGone:0.00}, hit {r.Hit:0.00})");
            TestAssert.Equal(0, HecarimFailures150(match).Count, "no script failure: " + string.Join(" | ", HecarimFailures150(match)));
        }
        TestAssert.True(late > 0, "at least one hit landed after the buff ended");
    }

    // Riot (Turret_T1_C_05_A): HecarimRampAttack on a turret too, the charge's run, the E spent; a plain attack's damage, no stun, no knockback.
    [Check("scripting.authored150-hecarim-charge-on-a-turret-is-a-plain-attack-and-spends-the-e")]
    public static void HecarimTurret()
    {
        using var match = new Match("Hecarim", Team.Order, enemyChampion: "Annie");
        var hecarim = match.Hero(0);
        var annie = match.Hero(1);
        var turret = match.Runtime.World.Entities.Values.FirstOrDefault(e => e.Alive && e.Team != hecarim.Team &&
                         e.Kind.ToString().Contains("Turret", StringComparison.OrdinalIgnoreCase))
                     ?? throw new InvalidOperationException("no enemy turret");
        annie.Position = new Position2(turret.Position.X + 3000.0, turret.Position.Z);
        hecarim.Position = new Position2(turret.Position.X - 1500.0, turret.Position.Z);
        match.Runtime.HeroStats.Refresh(hecarim);
        var r = HecarimChargeAt150(match, hecarim, turret, 0.5, 400.0, keepAlive: true);
        TestAssert.True(r.Hit > 0, "Hecarim hits the turret");
        // His attack damage as the swing lands (Warpath turns the charge's speed into attack damage), through the turret's armor.
        TestAssert.Near(r.AttackDamage * 100.0 / (100.0 + turret.Armor), r.Damage, 1.0, $"a plain attack's damage (AD {r.AttackDamage:0.0}, armor {turret.Armor:0})");
        TestAssert.True(r.BuffGone > 0 && r.BuffGone <= r.Hit + 1e-6, $"the E is spent by the hit (gone {r.BuffGone:0.00}, hit {r.Hit:0.00})");
        TestAssert.False(r.Marked, "no stun mark on the turret");
        TestAssert.True(r.Moved < 1.0, "the turret does not move");
        TestAssert.Equal(0, HecarimFailures150(match).Count, "no script failure: " + string.Join(" | ", HecarimFailures150(match)));
    }

    // Riot: the Dragon takes the charge's damage and the 0.01 s Stun, but no StunCheck (ResistantSkinDragon refuses BUFF_Stun) and no knockback.
    [Check("scripting.authored150-hecarim-charge-does-not-push-the-dragon")]
    public static void HecarimDragon()
    {
        using var match = new Match("Hecarim", Team.Order, enemyChampion: "Annie");
        var hecarim = match.Hero(0);
        var annie = match.Hero(1);
        var r0 = match.Runtime; var nav = r0.Navigation;
        var wire = new ProtocolNeutralPacketSink(p => r0.Delivery.Enqueue(p), r0.SyncIds,
            r0.World.Allocate, new(nav.MinX, nav.MaxX, nav.MinZ, nav.MaxZ), (x, z) => nav.HeightAt(new(x, z)));
        var scheduler = new JungleScheduler(r0.World, r0.GameData, wire, navigation: nav);
        scheduler.BindUnitCharacter = (unit, character) => r0.Spells.UnitScripts!.BindUnit(unit, character);
        scheduler.Start(); scheduler.Tick(1000);
        var dragon = scheduler.Members.Values.Select(m => m.Entity).First(e => e.Alive && e.Name == "Dragon");
        annie.Position = new Position2(dragon.Position.X + 3000.0, dragon.Position.Z);
        hecarim.Position = new Position2(dragon.Position.X - 1500.0, dragon.Position.Z);
        var r = HecarimChargeAt150(match, hecarim, dragon, 0.5, 350.0);
        TestAssert.True(r.Hit > 0, "Hecarim hits the Dragon");
        TestAssert.False(r.Marked, "no StunCheck on the Dragon");
        TestAssert.True(r.Moved < 60.0, $"the Dragon is not knocked back ({r.Moved:0})");
        TestAssert.Equal(0, HecarimFailures150(match).Count, "no script failure: " + string.Join(" | ", HecarimFailures150(match)));
    }

    // Riot: a unit the hit kills is not pushed (Corki 839.9, Nunu 1329.8, Anivia 1284.4: death and gold, no StunCheck, no knockback).
    [Check("scripting.authored150-hecarim-charge-does-not-push-a-unit-it-kills")]
    public static void HecarimKill()
    {
        using var match = new Match("Hecarim", Team.Order, enemyChampion: "Annie");
        var hecarim = match.Hero(0);
        var annie = match.Hero(1);
        annie.Position = new Position2(hecarim.Position.X + 2000.0, hecarim.Position.Z);
        RealHealth150(match, annie);
        annie.Health = 5.0;
        var r = HecarimChargeAt150(match, hecarim, annie, 1.0, 270.0, bringTarget: true);
        TestAssert.False(annie.Alive, "Annie dies");
        TestAssert.False(r.Marked, "no StunCheck on the dead");
        TestAssert.True(r.Moved < 1.0, $"the corpse is not pushed ({r.Moved:0})");
        TestAssert.Equal(0, HecarimFailures150(match).Count, "no script failure: " + string.Join(" | ", HecarimFailures150(match)));
    }
}

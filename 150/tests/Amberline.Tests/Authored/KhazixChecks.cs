using Amberline.Core;
using Amberline.Data;
using Amberline.Network.Replication;
using Amberline.Simulation;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. Kha'Zix's 1.0.0.150 kit as written in 150/scripts, evolutions in KhazixEvolutionChecks. Expected numbers are read from the player's spell data,
/// as the scripts read them; the isolation radius (350, before V4.7) and the passive's curve are the scripts' own choices.
/// </summary>
public static class KhazixChecks
{
    private static double Effect(string spell, int effect, int rank) => GameData.Default.Spell(spell, 3).EffectNumber(effect, rank);
    private static double Ratio(string spell, int which = 1) => which == 2 ? GameData.Default.Spell(spell, 5).Coefficient2 : GameData.Default.Spell(spell, 5).Coefficient;

    private static Match Arena(int rank = 1)
    {
        var match = new Match("Khazix", foeChampion: "Orianna");
        match.Learn(rank);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(7150, 7000);
        match.Foe.Armor = 0.0;
        match.Foe.SpellBlock = 0.0;
        return match;
    }

    // No items and no buffs: Kha'Zix has no bonus attack damage in these checks.
    private static double BonusAD(Match match) => 0.0;

    [Check("authored150.khazix-taste-their-fear-hits-harder-when-the-target-is-isolated")]
    public static void TasteTheirFear()
    {
        using var match = Arena();
        TestAssert.True(match.Cast(0, match.Foe), "Q casts on the lone champion");
        match.Advance(1.0);
        var isolated = Effect("KhazixQ", 2, 1) + Ratio("KhazixQ", 2) * BonusAD(match);
        TestAssert.Near(isolated, HitsOn(match, "Foe").Single(hit => hit.Kind.StartsWith("Spell")).Dealt, 0.05, "isolated: Effect2 + Coefficient2 x bonus AD");
        var friend = Enemy(match, "Friend", new Position2(7400, 7000));
        match.Refill();
        TestAssert.True(match.Cast(0, match.Foe), "Q casts again");
        match.Advance(1.0);
        var normal = Effect("KhazixQ", 1, 1) + Ratio("KhazixQ") * BonusAD(match);
        TestAssert.Near(normal, HitsOn(match, "Foe").Where(hit => hit.Kind.StartsWith("Spell")).Last().Dealt, 0.05,
            "with a teammate 250 away: Effect1 + Coefficient x bonus AD");
    }

    // Discord report of 20 December 2026: the Q dealt its isolated damage to a monster standing in its camp. Camp mates are neutral friends,
    // which the isolation scan has to take with AffectNeutral.
    [Check("authored150.khazix-q-monster-with-a-camp-mate-is-not-isolated")]
    public static void TasteTheirFearOnACamp()
    {
        using var match = Arena();
        var monster = Enemy(match, "Wolf", new Position2(7150, 7300), UnitType.Monster, Team.Neutral);
        monster.Armor = 0.0;
        TestAssert.True(match.Cast(0, monster), "Q casts on the lone monster");
        match.Advance(1.0);
        var isolated = Effect("KhazixQ", 2, 1) + Ratio("KhazixQ", 2) * BonusAD(match);
        TestAssert.Near(isolated, HitsOn(match, "Wolf").Single(hit => hit.Kind.StartsWith("Spell")).Dealt, 0.05, "a lone monster is isolated");
        Enemy(match, "Wolfmate", new Position2(7350, 7300), UnitType.Monster, Team.Neutral);
        match.Refill();
        TestAssert.True(match.Cast(0, monster), "Q casts again");
        match.Advance(1.0);
        var normal = Effect("KhazixQ", 1, 1) + Ratio("KhazixQ") * BonusAD(match);
        TestAssert.Near(normal, HitsOn(match, "Wolf").Where(hit => hit.Kind.StartsWith("Spell")).Last().Dealt, 0.05,
            "with a camp mate 200 away the monster is not isolated");
    }

    [Check("authored150.khazix-isolated-enemies-are-marked-for-him-while-alone")]
    public static void IsolationMark()
    {
        using var match = Arena();
        match.Advance(0.5);
        TestAssert.True(Buff(match.Foe, "KhazixQAlone") is { } mark && mark.CasterNetId == match.Hero.NetId, $"the lone champion is marked ({Names(match.Foe)})");
        var marked = match.Module.Buffs!.InstanceOf(Buff(match.Foe, "KhazixQAlone")!)!.InstanceVars["Mark"];
        TestAssert.True(marked is double id && id > 0, "khazix_q_alone_buf.troy is sent");
        Enemy(match, "Friend", new Position2(7400, 7000));
        match.Advance(1.0);
        TestAssert.True(Buff(match.Foe, "KhazixQAlone") is null, $"with a teammate 250 away the mark goes ({Names(match.Foe)})");
    }

    [Check("authored150.khazix-skin-folder-particles-are-known-to-the-server")]
    public static void SkinParticles()
    {
        foreach (var name in new[] { "khazix_q_tar.troy", "khazix_q_alone_buf.troy", "khazix_q_evolved_tar.troy" })
            TestAssert.True(GameData.Default.HasClientParticle(name), $"{name} (Characters/Khazix/Skins/Base/Particles) is sent");
    }

    [Check("authored150.skin-folder-particles-name-their-character")]
    public static void SkinParticleOwners()
    {
        // The 150 FXCreateGroup needs the character whose folder holds the particle (Patch150Wire.FxCreateGroup).
        var owners = GameData.Default.Paths.SkinParticleOwners();
        (string, int)[] Of(string name) =>
            owners.TryGetValue(Amberline.Network.Protocol.SpellPackets.BuffNameHash(GameData.ParticleStem(name)), out var found) ? found : [];
        TestAssert.True(Of("khazix_q_tar.troy").Contains(("Khazix", -1)), "Characters/Khazix/Skins/Base/Particles");
        TestAssert.True(Of("Ahri_Charm_mis.troy").Contains(("Ahri", -1)), "Characters/Ahri/Skins/Base/Particles");
        TestAssert.True(Of("Ahri_Fire_Idle.troy").Contains(("Ahri", 3)), "Characters/Ahri/Skins/Skin03/Particles");
        TestAssert.Equal(0, Of("Global_SS_Flash.troy").Length, "a particle of DATA/Particles has no character");
    }

    [Check("authored150.khazix-void-spike-explodes-on-the-first-enemy-and-heals-him-in-range")]
    public static void VoidSpike()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7250, 7000);
        var near = Enemy(match, "Near", new Position2(7300, 7150));
        near.Armor = 0;
        match.Hero.Health = match.Hero.MaxHealth - 300;
        var before = match.Hero.Health;
        TestAssert.True(match.Cast(1, at: new Position2(8000, 7000)), "W casts");
        match.Advance(1.5);
        var damage = Effect("KhazixW", 1, 1) + Ratio("KhazixW") * BonusAD(match);
        TestAssert.Near(damage, HitsOn(match, "Foe").Single().Dealt, 0.05, "the spike's target takes Effect1 + Coefficient x bonus AD");
        TestAssert.Equal(1, HitsOn(match, "Near").Count, "a unit near the blast is hit too");
        TestAssert.True(match.Hero.Health - before >= Effect("KhazixW", 2, 1) - 1, $"Kha'Zix, within the blast, heals ({before} -> {match.Hero.Health})");
    }

    [Check("authored150.khazix-leap-lands-at-most-600-away-and-damages-around-him")]
    public static void Leap()
    {
        using var match = Arena();
        match.Foe.Position = new Position2(7500, 7000);
        TestAssert.True(match.Cast(2, at: new Position2(8000, 7000)), "E casts toward a point 1000 away");
        match.Advance(2.0);
        TestAssert.Near(7600, match.Hero.Position.X, 30, "he lands 600 away");
        var damage = Effect("KhazixE", 1, 1) + Ratio("KhazixE") * BonusAD(match);
        TestAssert.Near(damage, HitsOn(match, "Foe").Single().Dealt, 0.05, "the champion near the landing takes Effect1 + Coefficient x bonus AD");
    }

    [Check("authored150.khazix-void-assault-stealths-grants-unseen-threat-and-recasts-once")]
    public static void VoidAssault()
    {
        using var match = Arena(1);
        match.Foe.Position = new Position2(9000, 7000);
        TestAssert.True(match.Cast(3), "R casts");
        match.Advance(0.3);
        TestAssert.True(Buff(match.Hero, "KhazixRStealth") is not null && VisibilityRules.IsStealthed(match.Hero), "he is stealthed");
        TestAssert.True(Buff(match.Hero, "KhazixPDamage") is not null, "Unseen Threat is ready");
        TestAssert.True(Buff(match.Hero, "KhazixR") is not null, "the recast window is open");
        match.Advance(3.0);
        TestAssert.True(!VisibilityRules.IsStealthed(match.Hero), "the stealth lasts Effect1 seconds");
        match.Hero.Mana = 0;
        TestAssert.True(match.Cast(3), "the recast is free and allowed");
        match.Advance(0.3);
        TestAssert.True(Buff(match.Hero, "KhazixR") is null, "the window closes on the second cast");
        TestAssert.True(match.Hero.SpellCooldowns[3] > 50, $"the full cooldown starts ({match.Hero.SpellCooldowns[3]})");
    }

    [Check("authored150.khazix-unseen-threat-adds-magic-damage-and-slows-on-his-next-champion-hit")]
    public static void UnseenThreat()
    {
        using var match = Arena();
        match.Advance(1.0);
        TestAssert.True(Buff(match.Hero, "KhazixPDamage") is null, "seen by the champion next to him: no Unseen Threat");
        match.Hero.Position = new Position2(3000, 11000);
        match.Advance(1.0);
        TestAssert.True(Buff(match.Hero, "KhazixPDamage") is not null, $"out of every enemy's sight he gains it ({Names(match.Hero)})");
        match.Hero.Position = new Position2(7000, 7000);
        TestAssert.True(match.Runtime.Combat.QueueBasicAttack(match.Hero, match.Foe), "attack queued");
        match.Advance(1.5);
        var level1 = 15.0;
        TestAssert.Equal(1, HitsOn(match, "Foe").Count(hit => Math.Abs(hit.Dealt - level1) < 0.05), "level 1: 15 bonus magic damage");
        TestAssert.True(Buff(match.Foe, "KhazixPSlow") is not null, "and a slow");
        TestAssert.True(Buff(match.Hero, "KhazixPDamage") is null, "Unseen Threat is spent");
    }
}

// Copyright (c) the Sundial authors. MIT License (see LICENSE-Sundial.txt).
// Ported from RiotZed server-public c16508a8, content/bots/spell-effects.toml (generated there by tools/bot_spell_effects.py from
// observed casts of the 4.17 kits): what each spell was seen to do to an enemy or allied hero. Regenerate this file from a newer
// table rather than editing it.
namespace Amberline.Simulation.Bots.Brains;

/// <summary>
/// Sundial server.bot.utility.spell-effects: hold = seconds an enemy hero could not move or cast (stun, root, silence, a forced
/// movement); slow = the share of its move speed it lost; heal / shield = the share of its maximum health the caster gained (within
/// heal_time seconds) or was shielded for; ally_heal / ally_shield = the same for the allied hero it was cast at. Rank 5, one cast.
/// </summary>
public readonly record struct SpellEffect(double Hold, double Slow, double Heal, double HealTime, double Shield, double AllyHeal, double AllyShield);

public static class SpellEffects
{
    /// <summary>The table by spell name (case ignored). A spell not listed does none of these things.</summary>
    public static readonly IReadOnlyDictionary<string, SpellEffect> Table = new Dictionary<string, SpellEffect>(StringComparer.OrdinalIgnoreCase)
    {
        ["AatroxE"] = new(0, 0.38, 0, 0, 0, 0, 0), // Aatrox
        ["AatroxQ"] = new(2.3, 0, 0, 0, 0, 0, 0), // Aatrox
        ["AbsoluteZero"] = new(0, 0.43, 0, 0, 0, 0, 0), // Nunu
        ["AhriSeduce"] = new(2.2, 0.58, 0, 0, 0, 0, 0), // Ahri
        ["AkaliSmokeBomb"] = new(0, 0.3, 0, 0, 0, 0, 0), // Akali
        ["AlZaharCalloftheVoid"] = new(3.2, 0, 0, 0, 0, 0, 0), // Malzahar
        ["AlZaharNetherGrasp"] = new(2.5, 0, 0, 0, 0, 0, 0), // Malzahar
        ["BandageToss"] = new(1.2, 0, 0, 0, 0, 0, 0), // Amumu
        ["BantamTrap"] = new(0, 0.43, 0, 0, 0, 0, 0), // Teemo
        ["BlackShield"] = new(0, 0, 0, 0, 0.18, 0, 0.16), // Morgana
        ["BlindMonkRKick"] = new(1.8, 0, 0, 0, 0, 0, 0), // LeeSin
        ["BlindMonkWOne"] = new(0, 0, 0, 0, 0.1, 0, 0.09), // LeeSin
        ["Bloodlust"] = new(0, 0, 0.13, 0.4, 0, 0, 0), // Tryndamere
        ["BraumQ"] = new(1.9, 0.53, 0, 0, 0, 0, 0), // Braum
        ["BraumRWrapper"] = new(3.3, 0.48, 0, 0, 0, 0, 0), // Braum
        ["BusterShot"] = new(1.2, 0, 0, 0, 0, 0, 0), // Tristana
        ["CaitlynEntrapment"] = new(0, 0.43, 0, 0, 0, 0, 0), // Caitlyn
        ["CaitlynYordleTrap"] = new(1.6, 0, 0, 0, 0, 0, 0), // Caitlyn
        ["CannonBarrage"] = new(0, 0.31, 0, 0, 0, 0, 0), // Gangplank
        ["CassiopeiaMiasma"] = new(0, 0.41, 0, 0, 0, 0, 0), // Cassiopeia
        ["CrypticGaze"] = new(1.6, 0, 0, 0, 0, 0, 0), // Sion
        ["Crystallize"] = new(0.3, 0, 0, 0, 0, 0, 0), // Anivia
        ["CurseoftheSadMummy"] = new(2.2, 0, 0, 0, 0, 0, 0), // Amumu
        ["DariusNoxianTacticsONH"] = new(0, 0.38, 0, 0, 0, 0, 0), // Darius
        ["DarkBindingMissile"] = new(3.2, 0, 0, 0, 0, 0, 0), // Morgana
        ["Dazzle"] = new(1.9, 0, 0, 0, 0, 0, 0), // Taric
        ["DeathsCaressFull"] = new(0, 0, 0, 0, 0.13, 0, 0), // Sion
        ["Deceive"] = new(0, 0.3, 0, 0, 0, 0, 0), // Shaco
        ["DianaOrbs"] = new(0, 0, 0, 0, 0.1, 0, 0), // Diana
        ["DianaVortex"] = new(0.7, 0.46, 0, 0, 0, 0, 0), // Diana
        ["DravenDoubleShot"] = new(0.7, 0.38, 0, 0, 0, 0, 0), // Draven
        ["EliseHumanE"] = new(2.2, 0, 0, 0, 0, 0, 0), // Elise
        ["EnchantedCrystalArrow"] = new(1.2, 0.43, 0, 0, 0, 0, 0), // Ashe
        ["EvelynnR"] = new(0, 0.53, 0, 0, 0.3, 0, 0), // Evelynn
        ["EyeOfTheStorm"] = new(0, 0, 0, 0, 0.14, 0, 0.11), // Janna
        ["FiddlesticksDarkWind"] = new(2.1, 0, 0, 0, 0, 0, 0), // FiddleSticks
        ["FizzJump"] = new(0, 0.48, 0, 0, 0, 0, 0), // Fizz
        ["FizzMarinerDoom"] = new(1.6, 0.53, 0, 0, 0, 0, 0), // Fizz
        ["FlashFrost"] = new(0, 0.2, 0, 0, 0, 0, 0), // Anivia
        ["Fling"] = new(1.1, 0, 0, 0, 0, 0, 0), // Singed
        ["FrostShot"] = new(0, 0.35, 0, 0, 0, 0, 0), // Ashe
        ["GalioResoluteSmite"] = new(0, 0.38, 0, 0, 0, 0, 0), // Galio
        ["GarenQ"] = new(2.5, 0, 0, 0, 0, 0, 0), // Garen
        ["GlacialStorm"] = new(0, 0.2, 0, 0, 0, 0, 0), // Anivia
        ["GnarBigE"] = new(0, 0.58, 0, 0, 0, 0, 0), // Gnar
        ["GnarBigQ"] = new(0, 0.35, 0, 0, 0, 0, 0), // Gnar
        ["GnarBigW"] = new(1.3, 0, 0, 0, 0, 0, 0), // Gnar
        ["GnarE"] = new(0, 0.58, 0, 0, 0, 0, 0), // Gnar
        ["GnarQ"] = new(0, 0.35, 0, 0, 0, 0, 0), // Gnar
        ["GnarR"] = new(0.9, 0.41, 0, 0, 0, 0, 0), // Gnar
        ["GragasE"] = new(1.4, 0, 0, 0, 0, 0, 0), // Gragas
        ["GragasQ"] = new(0, 0.56, 0, 0, 0, 0, 0), // Gragas
        ["GragasR"] = new(1.2, 0, 0, 0, 0, 0, 0), // Gragas
        ["GravesSmokeGrenade"] = new(0, 0.35, 0, 0, 0, 0, 0), // Graves
        ["HallucinateFull"] = new(0, 0.3, 0, 0, 0, 0, 0), // Shaco
        ["Headbutt"] = new(1.7, 0, 0, 0, 0, 0, 0), // Alistar
        ["HecarimRamp"] = new(0.7, 0, 0, 0, 0, 0, 0), // Hecarim
        ["HecarimUlt"] = new(0, 0.38, 0, 0, 0, 0, 0), // Hecarim
        ["HeimerdingerE"] = new(1.5, 0.35, 0, 0, 0, 0, 0), // Heimerdinger
        ["HowlingGale"] = new(2.5, 0, 0, 0, 0, 0, 0), // Janna
        ["IceBlast"] = new(0, 0.48, 0, 0, 0, 0, 0), // Nunu
        ["Imbue"] = new(0, 0, 0.15, 0.4, 0, 0.09, 0), // Taric
        ["InfectedCleaverMissileCast"] = new(0, 0.38, 0, 0, 0, 0, 0), // DrMundo
        ["InfernalGuardian"] = new(1.8, 0, 0, 0, 0, 0, 0), // Annie
        ["InfiniteDuress"] = new(2, 0, 0, 0, 0, 0, 0), // Warwick
        ["InsanityPotion"] = new(0, 0, 0.07, 12, 0, 0, 0), // Singed
        ["IreliaEquilibriumStrike"] = new(2, 0, 0, 0, 0, 0, 0), // Irelia
        ["JackInTheBox"] = new(0, 0.41, 0, 0, 0, 0, 0), // Shaco
        ["JarvanIVGoldenAegis"] = new(0, 0.35, 0, 0, 0.16, 0, 0), // JarvanIV
        ["JaxCounterStrike"] = new(1, 0, 0, 0, 0, 0, 0), // Jax
        ["JayceThunderingBlow"] = new(0.7, 0, 0, 0, 0, 0, 0), // Jayce
        ["JayceToTheSkies"] = new(0, 0.43, 0, 0, 0, 0, 0), // Jayce
        ["JinxE"] = new(1.6, 0, 0, 0, 0, 0, 0), // Jinx
        ["JinxW"] = new(0, 0.53, 0, 0, 0, 0, 0), // Jinx
        ["JudicatorDivineBlessing"] = new(0, 0, 0.11, 0.4, 0, 0.11, 0), // Kayle
        ["JudicatorReckoning"] = new(0, 0.46, 0, 0, 0, 0, 0), // Kayle
        ["KarmaQ"] = new(0, 0.25, 0, 0, 0, 0, 0), // Karma
        ["KarmaSolKimShield"] = new(0, 0, 0, 0, 0.13, 0, 0.11), // Karma
        ["KarmaSpiritBind"] = new(2.1, 0, 0, 0, 0, 0, 0), // Karma
        ["KarthusWallOfPain"] = new(0, 0.58, 0, 0, 0, 0, 0), // Karthus
        ["KennenShurikenStorm"] = new(1, 0, 0, 0, 0, 0, 0), // Kennen
        ["KhazixQ"] = new(0, 0.25, 0, 0, 0, 0, 0), // Khazix
        ["KhazixR"] = new(0, 0.25, 0, 0, 0, 0, 0), // Khazix
        ["KhazixW"] = new(0, 0.2, 0.08, 0.4, 0, 0, 0), // Khazix
        ["KogMawVoidOoze"] = new(0, 0.44, 0, 0, 0, 0, 0), // KogMaw
        ["LeblancSoulShackle"] = new(1.6, 0.25, 0, 0, 0, 0, 0), // Leblanc
        ["LeblancSoulShackleM"] = new(2.1, 0.25, 0, 0, 0, 0, 0), // Leblanc
        ["LeonaShieldOfDaybreak"] = new(1.2, 0, 0, 0, 0, 0, 0), // Leona
        ["LeonaSolarFlare"] = new(1.6, 0.58, 0, 0, 0, 0, 0), // Leona
        ["LissandraQ"] = new(0, 0.28, 0, 0, 0, 0, 0), // Lissandra
        ["LissandraR"] = new(1.6, 0.56, 0, 0, 0, 0, 0), // Lissandra
        ["LissandraW"] = new(1.7, 0, 0, 0, 0, 0, 0), // Lissandra
        ["LuluE"] = new(0, 0, 0, 0, 0.13, 0, 0.11), // Lulu
        ["LuluQ"] = new(0, 0.57, 0, 0, 0, 0, 0), // Lulu
        ["LuluR"] = new(0.5, 0.48, 0.33, 12, 0, 0.09, 0), // Lulu
        ["LuluW"] = new(2.4, 0.17, 0, 0, 0, 0, 0), // Lulu
        ["LuxLightBinding"] = new(2.2, 0, 0, 0, 0, 0, 0), // Lux
        ["LuxLightStrikeKugel"] = new(0, 0.4, 0, 0, 0, 0, 0), // Lux
        ["LuxLightstrikeKugel"] = new(0, 0.4, 0, 0, 0, 0, 0), // Lux
        ["LuxPrismaticWave"] = new(0, 0, 0, 0, 0.1, 0, 0.08), // Lux
        ["MaokaiSapling2"] = new(0, 0.43, 0, 0, 0, 0, 0), // Maokai
        ["MaokaiTrunkLine"] = new(1.2, 0.42, 0, 0, 0, 0, 0), // Maokai
        ["MaokaiUnstableGrowth"] = new(2.1, 0, 0, 0, 0, 0, 0), // Maokai
        ["Meditate"] = new(0, 0, 0.26, 12, 0, 0, 0), // MasterYi
        ["MegaAdhesive"] = new(0, 0.63, 0, 0, 0, 0, 0), // Singed
        ["MissFortuneScattershot"] = new(0, 0.51, 0, 0, 0, 0, 0), // MissFortune
        ["MockingShout"] = new(0, 0.48, 0, 0, 0, 0, 0), // Tryndamere
        ["MonkeyKingSpinToWin"] = new(2.1, 0, 0, 0, 0, 0, 0), // MonkeyKing
        ["NamiQ"] = new(1.7, 0, 0, 0, 0, 0, 0), // Nami
        ["NamiR"] = new(0.7, 0.53, 0, 0, 0, 0, 0), // Nami
        ["NamiW"] = new(0, 0, 0.11, 0.4, 0, 0.08, 0), // Nami
        ["NasusW"] = new(0, 0.66, 0, 0, 0, 0, 0), // Nasus
        ["NautilusAnchorDrag"] = new(1.9, 0, 0, 0, 0, 0, 0), // Nautilus
        ["NautilusGrandLine"] = new(3.4, 0, 0, 0, 0, 0, 0), // Nautilus
        ["NautilusPiercingGaze"] = new(1.3, 0, 0, 0, 0.15, 0, 0), // Nautilus
        ["NautilusSplashZone"] = new(1.3, 0.42, 0, 0, 0, 0, 0), // Nautilus
        ["NocturneUnspeakableHorror"] = new(0, 0.38, 0, 0, 0, 0, 0), // Nocturne
        ["OlafAxeThrowCast"] = new(0, 0.41, 0, 0, 0, 0, 0), // Olaf
        ["OrianaDetonateCommand"] = new(1.5, 0, 0, 0, 0, 0, 0), // Orianna
        ["OrianaDissonanceCommand"] = new(0, 0.38, 0, 0, 0, 0, 0), // Orianna
        ["OrianaRedactCommand"] = new(0, 0, 0, 0, 0.13, 0, 0.11), // Orianna
        ["PantheonRJump"] = new(0, 0.35, 0, 0, 0, 0, 0), // Pantheon
        ["PantheonW"] = new(1.1, 0, 0, 0, 0, 0, 0), // Pantheon
        // Amber Classic: the 1.0.0.132 names of Pantheon's spells (the table is RiotZed's 4.17 one). Aegis of Zeonia's leap stuns 1 s.
        ["Pantheon_LeapBash"] = new(1.0, 0, 0, 0, 0, 0, 0), // Pantheon (1.0.0.132)
        // Amber Classic (bilan des bots du 17 décembre 2026, from the server's 1.0.0.132 spell data and its English tooltips):
        // Karma's Soul Shield absorbs Effect1 (80/120/160/200/240) for 5 s, the same numbers as Janna's Eye of the Storm: its row.
        ["KarmaSoulShield"] = new(0, 0, 0, 0, 0.14, 0, 0.11), // Karma (1.0.0.132)
        // Soraka's Astral Blessing heals its target (HealthToRestore by level, plus AP) and adds armour; the table had no row, so it was never cast.
        ["AstralBlessing"] = new(0, 0, 0.12, 0, 0, 0.12, 0), // Soraka (1.0.0.132)
        // Shen's Shadow Dash taunts the enemies it meets for Effect1 seconds (1 to 2; rank 5 as the table counts).
        ["ShenShadowDash"] = new(2.0, 0, 0, 0, 0, 0, 0), // Shen (1.0.0.132)
        // Galio's Bulwark "shields an ally champion" (armour and magic resist +30 to +90 for 4 s, Galio healed per hit it takes); not an
        // absorb, so the numbers are not observed: they only mark it a shield for itself or an ally (owner's choice, 17 December 2026).
        ["GalioBulwark"] = new(0, 0, 0, 0, 0.1, 0, 0.1), // Galio (1.0.0.132)
        ["Parley"] = new(0, 0.21, 0, 0, 0, 0, 0), // Gangplank
        ["PoppyHeroicCharge"] = new(0.6, 0, 0, 0, 0, 0, 0), // Poppy
        ["PowerBall"] = new(1.1, 0.38, 0, 0, 0, 0, 0), // Rammus
        ["PowerFist"] = new(1.4, 0, 0, 0, 0, 0, 0), // Blitzcrank
        ["PrimalSurge"] = new(0, 0, 0.1, 0.4, 0, 0.09, 0), // Nidalee
        ["Pulverize"] = new(2.8, 0, 0, 0, 0, 0, 0), // Alistar
        ["QuinnE"] = new(0.4, 0.42, 0, 0, 0, 0, 0), // Quinn
        ["RaiseMorale"] = new(0, 0.21, 0, 0, 0, 0, 0), // Gangplank
        ["ReapTheWhirlwind"] = new(1.6, 0, 0.34, 3, 0, 0.21, 0), // Janna
        ["RemoveScurvy"] = new(0, 0.21, 0.19, 0.4, 0, 0, 0), // Gangplank
        ["RenektonCleave"] = new(0, 0, 0.06, 0.4, 0, 0, 0), // Renekton
        ["RenektonPreExecute"] = new(1.5, 0, 0, 0, 0, 0, 0), // Renekton
        ["RengarE"] = new(2, 0.58, 0, 0, 0, 0, 0), // Rengar
        ["RengarW"] = new(0, 0, 0.11, 0.4, 0, 0, 0), // Rengar
        ["RivenFeint"] = new(0, 0, 0, 0, 0.11, 0, 0), // Riven
        ["RivenMartyr"] = new(0.9, 0, 0, 0, 0, 0, 0), // Riven
        ["RocketGrab"] = new(0.8, 0, 0, 0, 0, 0, 0), // Blitzcrank
        ["RocketJump"] = new(0, 0.48, 0, 0, 0, 0, 0), // Tristana
        ["RumbleCarpetBomb"] = new(0, 0.35, 0, 0, 0, 0, 0), // Rumble
        ["RumbleGrenade"] = new(0, 0.35, 0, 0, 0, 0, 0), // Rumble
        ["RumbleShield"] = new(0, 0, 0, 0, 0.09, 0, 0), // Rumble
        ["RunePrison"] = new(2, 0, 0, 0, 0, 0, 0), // Ryze
        ["Rupture"] = new(2.2, 0.48, 0, 0, 0, 0, 0), // Chogath
        ["Sadism"] = new(0, 0, 0.31, 12, 0, 0, 0), // DrMundo
        ["SeismicShard"] = new(0, 0.26, 0, 0, 0, 0, 0), // Malphite
        ["SejuaniArcticAssault"] = new(0.5, 0, 0, 0, 0, 0, 0), // Sejuani
        ["SejuaniGlacialPrisonStart"] = new(2, 0, 0, 0, 0, 0, 0), // Sejuani
        ["ShenFeint"] = new(0, 0, 0, 0, 0.11, 0, 0), // Shen
        ["ShenStandUnited"] = new(0, 0, 0, 0, 0, 0, 0.39), // Shen
        ["ShyvanaTransformCast"] = new(0.4, 0, 0, 0, 0, 0, 0), // Shyvana
        ["SkarnerExoskeleton"] = new(0, 0, 0, 0, 0.14, 0, 0), // Skarner
        ["SkarnerFracture"] = new(0, 0.51, 0, 0, 0, 0, 0), // Skarner
        ["SkarnerImpale"] = new(3.2, 0, 0, 0, 0, 0, 0), // Skarner
        ["SonaE"] = new(0, 0.38, 0, 0, 0, 0, 0), // Sona
        ["SonaR"] = new(1.8, 0.38, 0, 0, 0, 0, 0), // Sona
        ["SonaW"] = new(0, 0, 0.08, 0.4, 0.09, 0.06, 0.07), // Sona
        ["SorakaE"] = new(2.8, 0, 0, 0, 0, 0, 0), // Soraka
        ["SorakaQ"] = new(0, 0.43, 0, 0, 0, 0, 0), // Soraka
        ["SorakaR"] = new(0, 0, 0.19, 0.4, 0, 0.16, 0), // Soraka
        ["SorakaW"] = new(0, 0, 0, 0, 0, 0.12, 0), // Soraka
        ["SoulShackles"] = new(1.6, 0.2, 0, 0, 0, 0, 0), // Morgana
        ["SowTheWind"] = new(0, 0.38, 0, 0, 0, 0, 0), // Janna
        ["StaticField"] = new(0.7, 0, 0, 0, 0, 0, 0), // Blitzcrank
        ["SwainDecrepify"] = new(0, 0.38, 0, 0, 0, 0, 0), // Swain
        ["SwainMetamorphism"] = new(0, 0, 0.32, 12, 0, 0, 0), // Swain
        ["SwainShadowGrasp"] = new(2.1, 0, 0, 0, 0, 0, 0), // Swain
        ["Terrify"] = new(0, 0.38, 0, 0, 0, 0, 0), // FiddleSticks
        ["ThreshE"] = new(0.7, 0.38, 0, 0, 0, 0, 0), // Thresh
        ["ThreshQ"] = new(1.9, 0, 0, 0, 0, 0, 0), // Thresh
        ["ThreshW"] = new(0, 0, 0, 0, 0.11, 0, 0.1), // Thresh
        ["TimeWarp"] = new(0, 0.46, 0, 0, 0, 0, 0), // Zilean
        ["TriumphantRoar"] = new(0, 0, 0.08, 0.4, 0, 0, 0), // Alistar
        ["TrundleCircle"] = new(0.4, 0.52, 0, 0, 0, 0, 0), // Trundle
        ["TwitchVenomCask"] = new(0, 0.41, 0, 0, 0, 0, 0), // Twitch
        ["TwoShivPoison"] = new(0, 0.3, 0, 0, 0, 0, 0), // Shaco
        ["UdyrBearStance"] = new(1.1, 0, 0, 0, 0, 0, 0), // Udyr
        ["UdyrTurtleStance"] = new(0, 0, 0, 0, 0.1, 0, 0), // Udyr
        ["UFSlash"] = new(2.8, 0, 0, 0, 0, 0, 0), // Malphite
        ["UrgotSwap2"] = new(1.2, 0.38, 0, 0, 0, 0, 0), // Urgot
        ["UrgotTerrorCapacitorActive2"] = new(0, 0.38, 0, 0, 0.14, 0, 0), // Urgot
        ["VarusE"] = new(0, 0.41, 0, 0, 0, 0, 0), // Varus
        ["VarusR"] = new(2.2, 0, 0, 0, 0, 0, 0), // Varus
        ["VayneCondemn"] = new(0.6, 0, 0, 0, 0, 0, 0), // Vayne
        ["VelkozE"] = new(1.8, 0, 0, 0, 0, 0, 0), // Velkoz
        ["VelkozQ"] = new(0, 0.53, 0, 0, 0, 0, 0), // Velkoz
        ["VelkozR"] = new(0, 0.2, 0, 0, 0, 0, 0), // Velkoz
        ["ViktorGravitonField"] = new(1.6, 0.4, 0, 0, 0, 0, 0), // Viktor
        ["ViR"] = new(1.7, 0, 0, 0, 0, 0, 0), // Vi
        ["VladimirHemoplague"] = new(0, 0, 0, 0, 0, 0.05, 0), // Vladimir
        ["VladimirSanguinePool"] = new(0, 0.38, 0, 0, 0, 0, 0), // Vladimir
        ["VolibearE"] = new(0, 0.43, 0, 0, 0, 0, 0), // Volibear
        ["VolibearQ"] = new(1.2, 0, 0, 0, 0, 0, 0), // Volibear
        ["XenZhaoParry"] = new(1.1, 0, 0, 0, 0, 0, 0), // XinZhao
        ["XenZhaoSweep"] = new(0, 0.38, 0, 0, 0, 0, 0), // XinZhao
        ["XerathArcaneBarrage2"] = new(0, 0.57, 0, 0, 0, 0, 0), // Xerath
        ["XerathMageSpear"] = new(0.9, 0, 0, 0, 0, 0, 0), // Xerath
        ["YorickDecayed"] = new(0, 0.38, 0, 0, 0, 0, 0), // Yorick
        ["ZacE"] = new(1.2, 0, 0, 0, 0, 0, 0), // Zac
        ["ZacQ"] = new(0, 0.38, 0, 0, 0, 0, 0), // Zac
        ["ZacR"] = new(2.2, 0.2, 0, 0, 0, 0, 0), // Zac
        ["ZiggsE"] = new(0, 0.38, 0, 0, 0, 0, 0), // Ziggs
        ["ZiggsW"] = new(0.9, 0, 0, 0, 0, 0, 0), // Ziggs
        ["ZyraBrambleZone"] = new(1.7, 0, 0, 0, 0, 0, 0), // Zyra
        ["ZyraGraspingRoots"] = new(2, 0.3, 0, 0, 0, 0, 0), // Zyra
    };

    /// <summary>
    /// Amber Classic (owner, 18 December 2026: "fill the effects table with everything you know: slow, stun, heal..."): the spell's
    /// row, field by field from the 1.0.0.132 scripts (<see cref="SpellKnowledge"/>) where they say something, else Sundial's 4.17 row.
    /// Heals and shields become shares of a 1800-health pool (Sundial's rows are shares of the caster's health, about mid game).
    /// A silence counts as a hold (Sundial's hold: could not move or cast).
    /// </summary>
    public static SpellEffect Of(string spell)
    {
        var sundial = Table.TryGetValue(spell, out var effect) ? effect : default;
        var facts = SpellKnowledge.Of(spell);
        if (!facts.Known) return sundial;
        const double Pool = 1800.0;
        static double Pick(double ours, double theirs) => ours > 0.0 ? ours : theirs;
        var hold = Math.Max(facts.Hold, facts.Silence);
        return new SpellEffect(
            Pick(hold, sundial.Hold),
            Pick(facts.Slow, sundial.Slow),
            Pick(facts.Heal / Pool, sundial.Heal),
            sundial.HealTime > 0.0 ? sundial.HealTime : 0.4,
            Pick(facts.Shield / Pool, sundial.Shield),
            Pick(facts.AllyHeal / Pool, sundial.AllyHeal),
            Pick(facts.AllyShield / Pool, sundial.AllyShield));
    }
}

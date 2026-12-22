using Amberline.Core;

namespace Amberline.Simulation.Combat;

/// <summary>The release line's part of <see cref="CombatRules"/> (batch 932; the 1.0.0.126 line keeps its own copy of this file).</summary>
public static partial class CombatRules
{
    /// <summary>
    /// Reconstruction (batch 932, players 21 November 2026: "the jungle feels way too weak"): a camp monster's basic attack on a champion takes
    /// no class ratio (1.0, not <c>dr_UnitToHero</c>). The server routine that applies the ratio is not shipped, so the rule is the footage's
    /// result. Retail footage of 25 December 2011 (patch 1.0.0.131, whose jungle is 1.0.0.132's: V1.0.0.131 and V1.0.0.132 change no monster
    /// stat; docs/maintenance/2026-11-21-batch-932-jungle-strength.md) shows a level 1-3 Nocturne of armour 57/64 hit by every Summoner's Rift
    /// camp at its target panel's AD (65, 67, 54, 30, 24, 14, 25, 17: the 132 records and scripts) x 1.0 x 100/(100 + armour), less about 2
    /// (Tough Skin): Ancient Golem 39-40 (ratio 0.6 gives 25), Golem 31 (20), Lizard Elder 38-39 (25), Giant Wolf 13-16 and 43 critical.
    /// The shipped 1.0.0.132 <c>LEVELS/Map1/Constants.var</c> lowered <c>dr_UnitToHero</c> to 0.6 (V1.0.0.130: "Damage from lane minions to
    /// champions reduced by about 15%") as the Summoner's Rift character scripts dropped their CharOnHitUnit x1.43; the monsters did not
    /// take that cut. Lane minions, pets and clones keep <c>dr_UnitToHero</c>. The footage shows Summoner's Rift only: the Dragon's swings
    /// and the Twisted Treeline's camps (whose records and x1.43 scripts are 126's) take the same rule unverified.
    /// </summary>
    /// <remarks>
    /// Amber Classic (17 December 2026): the Twisted Treeline's camps take 0.7, not 1.0. A retail Twisted Treeline jungle video
    /// (youtube.com/watch?v=jG0i-vVVrMU, Warwick with 54 armour) shows the wolf camp hitting 12 and 18 (critical 36 and 55): AD 26
    /// (TwistedGiantWolf) and 40 (RabidWolf) x 0.70 x 100/154. This server gave 17.31 and 26.64 (critical 51.94 and 79.91) on 50.2
    /// armour (Blisy's practice game of 17 December, 14:34): x 1.0, 1.43 times the video. Those camps kept their 126 records and
    /// their x1.43 CharScripts in 1.0.0.132 (batch 781), so they keep the 126 result too: AD x 0.7, then armour (1.0.0.125 footage,
    /// batch 758). The Dragon, shared by both maps, keeps 1.0.
    /// Amber Classic (18 December 2026, owner: "the wraiths on TT feel abusive"): the Ghast, the Twisted Treeline's big wraith (90 AD,
    /// range 650, its own x1.43 CharScript like the other Twisted Treeline camps), was left out of the list and hit at x 1.0: 57.8 on
    /// a Vladimir of about 56 armour in game 610 (4:27), 40.5 with the Twisted Treeline's 0.7.
    /// </remarks>
    private static double? CampMonsterToHeroRatio(Entity attacker) =>
        attacker.Name.StartsWith("Twisted", StringComparison.Ordinal) || attacker.Name is "RabidWolf" or "Lizard" or "Ghast" ? 0.7 : 1.0;

    /// <summary>The 0x69 result bytes of an avoided basic attack. Recorded 1.0.0.132 games (48 Summoner's Rift games): a miss is 0x85 (38 of
    /// 46), a dodge 0x82 (48 of 55); the 0x80 bit is on every basic attack's damage.</summary>
    public const byte MissedAttackResult = 0x85;
    public const byte DodgedAttackResult = 0x82;

    /// <summary>
    /// Whether a unit under a script's own invulnerability (Kayle's Intervention, which sets SetInvulnerable and never SetTargetable) can still
    /// be targeted. Recorded 1.0.0.132 games (168 Interventions): champions, lane minions and turrets start 246, 47 and 11 attacks on the holder,
    /// against 296, 61 and 21 in the same time before it, and every hit on it is a 0. A stasis (Zhonya's Hourglass, a revival) also sets
    /// SetTargetable false and stays refused.
    /// </summary>
    public const bool InvulnerableStaysTargetable = true;

    /// <summary>
    /// Whether a cone spell widens a unit by half its <c>Data*SelectionRadius</c> (the client's mOverrideCollisionRadius) instead of half its
    /// mesh's box. Recorded 1.0.0.132 games (238 Summoner's Rift games, 22 December 2026, the cast lists of Feral Scream, Force Pulse, Incinerate,
    /// Heavenly Wave and Syphon of Destruction): the measured half width is 57 for a selection radius of 115, 70 for 140, 50 for 100 and 68 to 72
    /// for 135. Where the two widths disagree on a standing unit, this one is right for 83 of 96 minions, 22 of 23 champions and 7 of 8 monsters.
    /// A unit without the key (the wolves: 81 to 88 measured, mesh 88.6) keeps the mesh, and so does a unit whose model is
    /// scaled by a buff: too few of those stand at a cone's edge in the recordings to tell.
    /// </summary>
    public const bool ConeWidthIsSelectionRadius = true;

    /// <summary>
    /// Seconds a lane minion's or camp monster's attack timer runs past its period. Recorded 1.0.0.132 games (48 Summoner's Rift games,
    /// autoattaques.md A6, 20 December 2026): the median time between two hits of one unit on the recording player was 0.845 s for a melee
    /// minion (period 0.800), 1.502 for a caster (1.493), 1.035 for a cannon (1.000), 1.495 for a super minion (1.440), 1.508 for the wolves
    /// (1.472), 1.68 for the golems (1.632) and 1.608 for the small wraiths (1.568); champions only +0.015. The cause on retail's side is not
    /// known, so each measured unit takes its own measured difference and every other unit none. Measured again on 22 December 2026 (235 games):
    /// the small wolf ("wolf", 1.556 s for a period of 1.520) and four camp monsters left out until then: Ancient Golem 1.677 (1.632), Lizard
    /// Elder 1.630 (1.600), young lizard 1.500 (1.472) and the big wraith 1.605 (1.568). The Twisted Treeline's own camps, the Dragon and the Worm
    /// have too few recorded hits to measure. Its own commit, so it can be taken out:
    /// it lowers these units' damage per second by up to 5 %.
    /// </summary>
    public static double RecordedPeriodDelay(Entity attacker) => attacker switch
    {
        { UnitType: UnitType.Minion, MinionType: MinionType.Melee } => 0.045,
        { UnitType: UnitType.Minion, MinionType: MinionType.Caster } => 0.009,
        { UnitType: UnitType.Minion, MinionType: MinionType.Siege } => 0.035,
        { UnitType: UnitType.Minion, MinionType: MinionType.Super } => 0.055,
        { Kind: EntityKind.Neutral, Name: "wolf" or "GiantWolf" } => 0.036,
        { Kind: EntityKind.Neutral, Name: "Golem" or "SmallGolem" } => 0.048,
        { Kind: EntityKind.Neutral, Name: "LesserWraith" } => 0.040,
        { Kind: EntityKind.Neutral, Name: "Wraith" } => 0.037,
        { Kind: EntityKind.Neutral, Name: "AncientGolem" } => 0.045,
        { Kind: EntityKind.Neutral, Name: "LizardElder" } => 0.030,
        { Kind: EntityKind.Neutral, Name: "YoungLizard" } => 0.028,
        _ => 0.0,
    };
}

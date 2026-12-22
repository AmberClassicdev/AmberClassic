using System.Runtime.CompilerServices;

namespace Amberline.Tests;

/// <summary>
/// The checks whose fixed waits count a hero's windup from the press, as the server did until 22 December 2026. The 1.0.0.150 server counts it
/// from the cast packet, one 1/30 s step later (<c>SpellSystem.WindupLead</c>). These checks test something else (a cost, a rank, a recap row)
/// and wait exactly the cast time, often in one large step, so they keep the old count through its switch, AMBERLINE_CAST_LEAD=0. Every other
/// check runs with the production count, which <c>spells.150-windup-counts-from-its-cast-packet</c> pins.
/// </summary>
internal static class PressCountedWindups
{
    internal static readonly HashSet<string> Names = new(StringComparer.Ordinal)
    {
        "buffs.duration.morgana-q-root-holds-the-target-for-its-duration",
        "buffs.same-flush.lux-r-re-add-takes-the-freed-slot",
        "buffs.same-flush.lux-r-renews-the-charge",
        "death-recap.live-annie-r-origin-multitarget",
        "death-recap.live-ezreal-w-root-origin",
        "death-recap.live-leesin-r-primary-origin",
        "death-recap.live-leesin-r-secondary-origin",
        "death-recap.live-orianna-r-origin-multitarget",
        "items-live-copied-manamune-clone-basic-hit", // one large step of exactly the cast time
        "items-live-onhit-buff-capacity-preserves-damage", // one large step of exactly the cast time
        "items-live-zhonya-destroys-missiles-and-stops-channels",
        "masteries-live-b906-p132-improved-recall-swaps-in-the-seven-second-recall",
        "movement-b6-follow-dash-wall-landing", // one large step of exactly the cast time
        "pets-b6-tibbers-retains-target-beyond-acquisition", // Tibbers is awaited for exactly the cast time
        "pets-b6-tibbers-target-transition-cancels-windup", // Tibbers is awaited for exactly the cast time
        "pets-tibbers-honour-disarm-and-taunt", // Tibbers is awaited for exactly the cast time
        "pets-w18-tibbers-skips-wards-in-acquisition-but-takes-an-ordered-one", // Tibbers is awaited for exactly the cast time
        "pets.n2-stop-attack-by-unit-class", // Tibbers is awaited for exactly the cast time
        "pets.tibbers-native-attack-timing", // Tibbers is awaited for exactly the cast time
        "scripting.authored150-fiora-blade-waltz-strikes-five-times",
        "scripting.authored150-varus-q-partial-charge-and-aim-from-the-update",
        "scripting.bb-brand-pillar-of-flame-bursts-after-the-delay-and-adds-a-quarter-on-a-blazed-unit",
        "scripting.bb-drmundo-infected-cleaver-slows-by-forty-percent-for-two-seconds", // the buff ends on the 0.25 s pass after its time; one step more of windup moves the start past a pass (Riot: 0 to 0.25 s late, the same spread as ours)
        "scripting.bb-fiddlesticks-terrify-fears-the-target-for-the-rank-duration",
        "scripting.bb-garen-decisive-strike-replaces-the-next-attack-and-silences",
        "scripting.bb-irelia-equilibrium-strike-stuns-when-her-health-is-lower-and-slows-otherwise",
        "scripting.bb-nasus-fury-of-the-sands-adds-health-scale-and-a-burn-for-fifteen-seconds", // the buff ends on the 0.25 s pass after its time; one step more of windup moves the start past a pass (Riot: 0 to 0.25 s late, the same spread as ours)
        "scripting.bb-nunu-spells-cost-and-cool-down-as-the-inibins-say",
        "scripting.bb-olaf-undertow-slows-and-hurts-what-the-axe-lands-on",
        "scripting.bb-renekton-ruthless-predator-two-hits-and-a-short-stun", // the buff ends on the 0.25 s pass after its time; one step more of windup moves the start past a pass (Riot: 0 to 0.25 s late, the same spread as ours)
        "scripting.bb-ryze-e-spell-flux-bounces-damages-and-shreds-resistance", // the buff ends on the 0.25 s pass after its time; one step more of windup moves the start past a pass (Riot: 0 to 0.25 s late, the same spread as ours)
        "scripting.bb-singed-mega-adhesive-pool-lasts-five-and-a-half-seconds-and-the-slow-half-a-second-more",
        "scripting.bb-singed-mega-adhesive-slows-by-seventy-five-percent-at-rank-five",
        "scripting.bb-singed-mega-adhesive-slows-the-units-in-its-pool-by-thirty-five-percent",
        "scripting.bb-teemo-blinding-dart-damage-and-blind-follow-the-script", // the buff ends on the 0.25 s pass after its time; one step more of windup moves the start past a pass (Riot: 0 to 0.25 s late, the same spread as ours)
        "scripting.bb-teemo-noxious-trap-charges-reach-the-observer-by-the-recharge", // the first recharge is awaited for exactly its time after the cast
        "scripting.bb-trundle-agony-drains-health-armor-and-magic-resist", // the buff ends on the 0.25 s pass after its time; one step more of windup moves the start past a pass (Riot: 0 to 0.25 s late, the same spread as ours)
        "scripting.p132-graves-smoke-screen-slows-and-cuts-sight-inside-the-cloud-only", // the buff ends on the 0.25 s pass after its time; one step more of windup moves the start past a pass (Riot: 0 to 0.25 s late, the same spread as ours)
        "spells-annie-b11-q-target-loss-refunds-before-launch",
        "spells-annie-tibbers-data-regen-and-exclusions",
        "spells-audit-b4-arcane-five-candidate-cap",
        "spells-audit-b4-ezreal-arcane-stealth-and-vision",
        "spells-audit-hallucinate-cancels-champion-missiles",
        "spells-audit-janna-rank-and-persistent-zephyr",
        "spells-b4-ezreal-we-current-impact-rank",
        "spells-ezreal-e-execution-origin",
        "spells-ezreal-e-faces-bolt-target",
        "spells-janna-b11-w-target-loss-refunds-before-launch",
        "spells-janna-w-death-launch-boundary",
        "spells-leesin-b5-absorbed-mark-assists",
        "spells-leesin-b5-data-cost-and-damage",
        "spells-leesin-b5-q-stealth-collisions",
        "spells-leesin-b5-script-particles",
        "spells-leesin-kick-wall-landing",
        "spells-leesin-recast-preserves-native-ranks-and-skill-points",
        "spells-live-annie-w-windup-keeps-native-cast",
        "spells-live-b4-rocket-grab-replaces-pounce",
        "spells-live-b4-static-field-stun-keeps-windup",
        "spells-live-lee-r-secondary-full-target-hits-once",
        "spells-live-leesin-q-r-q-hidden-moving-target-dash",
        "spells-live-yorick-r-spawns-at-current-target",
        "spells-recall-reveal-shows-only-a-live-recall",
        "spells-shaco-b11-e-target-loss-refunds-before-launch",
        "spells-vayne-b11-e-target-loss-refunds-before-launch",
        "spells-vayne-b6-silver-bolts-unbound-flash",
        "spells-yorick-b5-delay-targeting-and-buff-admission",
        "spells-yorick-b5-lethal-impacts-keep-transient-effects",
    };

    // The runner starts one process per check ("--child", name), and the switch is read once, at the first cast.
    [ModuleInitializer]
    internal static void Apply()
    {
        var args = Environment.GetCommandLineArgs();
        var at = Array.IndexOf(args, "--child");
        if (at >= 0 && at + 1 < args.Length && Names.Contains(args[at + 1])) Environment.SetEnvironmentVariable("AMBERLINE_CAST_LEAD", "0");
    }
}

using Amberline.Core;
namespace Amberline.Tests;

/// <summary>
/// DIAGNOSTICS: the champions A to F with their 1.0.0.132 scripts cast every spell twice (a recast, a second charge) and attack, so
/// trace150.wire can be compared with Riot's 1.0.0.150/151 traffic (150/tools/replay/spellcompare.py).
/// </summary>
public static partial class ChampionLiveRegressionChecks
{
    private static void TraceEveryCast150(string champion, double gap = 450.0, string? ammo = null)
    {
        var (match, hero, annie) = Setup150(champion, gap);
        using var _ = match;
        for (var slot = 0; slot < 4; slot++) hero.SpellRanks[slot] = Math.Max(hero.SpellRanks[slot], slot == 3 ? 1 : 3);
        Attack150(match, 0, annie); Run150(match, 3.0, champion + " attacks");
        for (var slot = 0; slot < 4; slot++)
            for (var round = 0; round < 2; round++)
            {
                // Ammo ultimates (Akali, Corki) start empty.
                // Seeded as ChildCastSlotChecks does (champion-acceptance-matrix.json's ammo row).
                if (slot == 3 && ammo is not null)
                    for (var charge = 0; charge < (champion == "Akali" ? 2 : 3); charge++)
                        ((Amberline.Simulation.Spells.Bb.BbChampionModule)match.Runtime.Dependencies.ChampionDispatcher.FindModule(champion)!).Buffs!.Add(
                            new Amberline.Simulation.Spells.Bb.BbBuffRequest(hero, hero, ammo, (int)Amberline.Scripting.BuildingBlocks.Runtime.BbBuffAddType.BUFF_STACKS_AND_RENEWS,
                                (int)Amberline.Core.Buffs.BuffType.AmmoStack, 4, 25000.0, 0.0, false, new Amberline.Scripting.BuildingBlocks.Runtime.BbTable(), 1, true));
                if (round == 0) hero.SpellCooldowns[slot] = 0;
                hero.Mana = hero.MaxMana;
                annie.Health = annie.MaxHealth;
                // Dashes and knock-backs move both: each cast starts from the same gap.
                annie.Position = new Position2(hero.Position.X + gap, hero.Position.Z);
                // A unit target when the spell takes one, else the point under Annie, else the champion itself.
                var cast = Cast150(match, hero, slot, annie.Position, annie)
                    || Cast150(match, hero, slot, annie.Position)
                    || Cast150(match, hero, slot, hero.Position, hero);
                Run150(match, 2.5, $"{champion} slot {slot} round {round}{(cast ? "" : " (refused: " + match.Runtime.Spells.CanCast(hero, slot, annie.NetId, new Position3(annie.Position.X, 0, annie.Position.Z), match.Runtime.Spells.CurrentTime) + ")")}");
            }
        Attack150(match, 0, annie); Run150(match, 3.0, champion + " attacks after the spells");
    }

    [Check("trace150.ahri")] public static void TraceAhri() => TraceEveryCast150("Ahri");
    [Check("trace150.akali")] public static void TraceAkali() => TraceEveryCast150("Akali", 300.0, ammo: "AkaliShadowDance");
    [Check("trace150.alistar")] public static void TraceAlistar() => TraceEveryCast150("Alistar", 300.0);
    [Check("trace150.amumu")] public static void TraceAmumu() => TraceEveryCast150("Amumu", 300.0);
    [Check("trace150.anivia")] public static void TraceAnivia() => TraceEveryCast150("Anivia");
    [Check("trace150.annie")] public static void TraceAnnie() => TraceEveryCast150("Annie");
    [Check("trace150.ashe")] public static void TraceAshe() => TraceEveryCast150("Ashe");
    [Check("trace150.blitzcrank")] public static void TraceBlitzcrank() => TraceEveryCast150("Blitzcrank");
    [Check("trace150.brand")] public static void TraceBrand() => TraceEveryCast150("Brand");
    [Check("trace150.caitlyn")] public static void TraceCaitlyn() => TraceEveryCast150("Caitlyn");
    [Check("trace150.cassiopeia")] public static void TraceCassiopeia() => TraceEveryCast150("Cassiopeia");
    [Check("trace150.chogath")] public static void TraceChogath() => TraceEveryCast150("Chogath", 300.0);
    [Check("trace150.corki")] public static void TraceCorki() => TraceEveryCast150("Corki", ammo: "MissileBarrage");
    [Check("trace150.drmundo")] public static void TraceDrMundo() => TraceEveryCast150("DrMundo", 300.0);
    [Check("trace150.ezreal")] public static void TraceEzreal() => TraceEveryCast150("Ezreal");
    [Check("trace150.fiddlesticks")] public static void TraceFiddleSticks() => TraceEveryCast150("FiddleSticks", 400.0);
    [Check("trace150.fizz")] public static void TraceFizz() => TraceEveryCast150("Fizz", 300.0);
}

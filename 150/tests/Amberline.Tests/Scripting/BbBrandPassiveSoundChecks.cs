using Amberline.Core;
using Amberline.Core.Buffs;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// Brand's passive sound buff (CharScriptBrand: CharOnActivate adds BrandPassive and BrandPassiveSound, CharOnResurrect adds BrandPassiveSound
/// again). Riot's 1.0.0.151 server added BrandPassiveSound at the start and again at each respawn (replays 5b8a752e, 87004ffe); the check makes
/// sure the respawn path runs the shipped script's add here too.
/// </summary>
public static class BbBrandPassiveSoundChecks
{
    private static BuffState? Find(Entity unit, string name) => unit.Buffs.FirstOrDefault(buff => buff.Name == name);

    [Check("scripting.bb-brand-passive-sound-again-at-respawn")]
    public static void PassiveSoundAgainAtRespawn()
    {
        using var match = new Match("Brand");
        var hero = match.Hero;
        TestAssert.True(Find(hero, "BrandPassive") is not null, "BrandPassive from activation");
        TestAssert.True(Find(hero, "BrandPassiveSound") is not null, "BrandPassiveSound from activation");
        match.Runtime.Combat.Kill(hero, match.Foe.NetId);
        match.Runtime.Combat.ScheduleRespawn(hero);
        match.Advance(1.0);
        TestAssert.True(!hero.Alive, "Brand is dead");
        TestAssert.True(Find(hero, "BrandPassiveSound") is null, "the death takes the sound buff off (it does not persist through death)");
        for (var elapsed = 0.0; !hero.Alive && elapsed < 300.0; elapsed += 0.5) match.Advance(0.5);
        TestAssert.True(hero.Alive, "Brand respawns");
        TestAssert.True(Find(hero, "BrandPassiveSound") is not null, "the respawn adds BrandPassiveSound again (CharOnResurrect)");
    }
}

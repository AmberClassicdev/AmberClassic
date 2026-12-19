using static Amberline.Tests.BbM3;
using static Amberline.Tests.BbP132Pins;

namespace Amberline.Tests;

/// <summary>
/// Batch 842 (17 November 2026): 1.0.0.132 Jax, the active of Grandmaster's Might (change list 132.28; the wiki's V1.0.0.132 page).
/// The third-hit magic is already pinned by the driven check scripting.bb-jax-relentless-assault-hits-the-third-time-for-bonus-magic-damage
/// (its name is stale: the ultimate is shipped as JaxRelentlessAssault). This file pins the active the ultimate adds.
/// </summary>
public static class BbB842JaxChecks
{
    // 1.0.0.150: the 132 shipped tables as the server loads them, with the JtoR rows (BbScriptOverrides.Line150.JtoR.cs: 25/35/45, 8 s;
    // Jax's patch history V1.0.0.133 and V1.0.0.136). The stats become armor and magic resist in 150/scripts/Patches (checked by
    // scripting.bb-jax-relentless-assault-adds-armor-and-magic-resist-while-active).
    [Check("scripting.p150-jax-grandmasters-might-active-loads-25-35-45-for-eight-seconds")]
    public static void ActiveLoadsTheLaterNumbers()
    {
        var speed = Script("JaxRelentlessAssaultSpeed");
        TestAssert.True(LevelsAre(Sets(speed, "BonusADAP").Single(), "SrcValueByLevel", 25, 35, 45),
            "BonusADAP is 25/35/45 by the ultimate's rank (132: 25/45/65)");
        var ultimate = Script("JaxRelentlessAssault");
        TestAssert.True(Sets(ultimate, "Duration").Any(block => LevelsAre(block, "SrcValueByLevel", 8, 8, 8)),
            "the buff lasts eight seconds at every rank (132: six)");
        TestAssert.True(Calls(ultimate, "BBSpellBuffAdd").Any(block => Named(block, "BuffName") == "JaxRelentlessAssaultSpeed"),
            "the ultimate adds the buff");
    }
}

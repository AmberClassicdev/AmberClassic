using Amberline.Core;
using static Amberline.Tests.BbM3;

namespace Amberline.Tests;

/// <summary>
/// NOT RETAIL. LeBlanc on 1.0.0.150 (1.0.0.132 scripts with the patches Patches/LeblancSlide.lua and LeblancSlideM.lua): since 1.0.0.142
/// "Casting Mimic no longer disables LeBlanc's ability to return to Distortion's origin point and vice versa" (LeBlanc's patch history on the
/// League of Legends wiki), so both return windows stay up together.
/// </summary>
public static class LeBlancChecks150
{
    [Check("authored150.leblanc-distortion-and-mimic-keep-both-return-windows")]
    public static void DistortionAndMimicKeepBothReturnWindows()
    {
        using var match = new Match("Leblanc");
        match.Learn(1);
        match.Hero.Position = new Position2(7000, 7000);
        match.Foe.Position = new Position2(9000, 9000);
        match.Refill();
        TestAssert.True(match.Cast(1, at: new Position2(7400, 7000)), "Distortion is cast");
        match.Advance(1.0);
        TestAssert.True(Buff(match.Hero, "LeblancSlide") is not null, "Distortion's return window is up");
        match.Refill();
        TestAssert.True(match.Cast(3, at: new Position2(7400, 7400)), "Mimic (Distortion) is cast");
        match.Advance(1.0);
        TestAssert.True(Buff(match.Hero, "LeblancSlideM") is not null, "Mimic's return window is up");
        TestAssert.True(Buff(match.Hero, "LeblancSlide") is not null, "Distortion's return window is still up (132: Mimic ended it)");
        TestAssert.Equal(0, match.Module.ScriptFailures.Count, "no script failed");
    }
}

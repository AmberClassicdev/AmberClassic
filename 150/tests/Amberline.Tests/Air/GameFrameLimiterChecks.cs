using Amberline.AirCompanion;

namespace Amberline.Tests.Air;

/// <summary>NOT RETAIL: <see cref="GameFrameLimiter"/> corrects the game's frame limiter only where it finds Riot's own instructions.</summary>
public static class GameFrameLimiterChecks
{
    [Check("air.p150-frame-limiter-only-on-riot-bytes")]
    public static void OnlyOnRiotBytes()
    {
        var memory = GameFrameLimiter.Patches.ToDictionary(patch => patch.Address, patch => patch.Expected.ToArray());
        byte[] Read(uint address, int length) => memory[address][..length];
        TestAssert.True(GameFrameLimiter.FirstUnexpected(Read) is null, "Riot's instructions are recognised");
        foreach (var patch in GameFrameLimiter.Patches)
        {
            TestAssert.True(patch.Value != patch.Expected[0], "the patch changes its byte");
            for (var index = 0; index < patch.Expected.Length; index++)
            {
                memory[patch.Address][index] ^= 0xFF;
                TestAssert.True(GameFrameLimiter.FirstUnexpected(Read) == patch, "one other byte is enough to leave the game alone");
                memory[patch.Address][index] ^= 0xFF;
            }
            memory[patch.Address][0] = patch.Value;
            TestAssert.True(GameFrameLimiter.FirstUnexpected(Read) == patch, "a corrected limiter is not corrected twice");
            memory[patch.Address][0] = patch.Expected[0];
        }
    }
}

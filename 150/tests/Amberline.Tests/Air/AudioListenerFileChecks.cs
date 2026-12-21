using Amberline.AirCompanion;

namespace Amberline.Tests;

public static class AudioListenerFileChecks
{
    /// <summary>
    /// The sound listener's own height (AudioListenerFile): the Audio.ini an earlier build wrote is removed, a second run changes nothing, and
    /// a file of the player's own is left alone, including one that differs from ours only by its height.
    /// </summary>
    [Check("air.audio-listener-file")]
    public static void OnlyTheEarlierBuildsAudioFileIsRemoved()
    {
        var folder = Path.Combine(Path.GetTempPath(), "audio-listener-" + Guid.NewGuid().ToString("N"));
        try
        {
            const string absent = "no Audio.ini (the game's own listener height)";
            TestAssert.Equal(absent, AudioListenerFile.Restore(folder), "no DATA\\CFG");
            var cfg = Directory.CreateDirectory(Path.Combine(folder, "DATA", "CFG")).FullName;
            var path = Path.Combine(cfg, "Audio.ini");
            TestAssert.Equal(absent, AudioListenerFile.Restore(folder));
            File.WriteAllText(path, "[Setup]\r\nListenerHeight=600\r\n");
            TestAssert.Equal("Audio.ini of an earlier build removed (the game's own listener height)", AudioListenerFile.Restore(folder));
            TestAssert.Equal(false, File.Exists(path));
            TestAssert.Equal(absent, AudioListenerFile.Restore(folder), "a second run changes nothing");
            File.WriteAllText(path, "[Setup]\r\nListenerHeight=1200\r\n");
            TestAssert.Equal("Audio.ini left as it is (the player's own file)", AudioListenerFile.Restore(folder));
            TestAssert.Equal("[Setup]\r\nListenerHeight=1200\r\n", File.ReadAllText(path), "the player's value is kept");
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true); }
    }
}

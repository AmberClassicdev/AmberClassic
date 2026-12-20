using Amberline.AirCompanion;

namespace Amberline.Tests;

public static class AudioListenerFileChecks
{
    /// <summary>
    /// The softer stereo (AudioListenerFile): a game with no DATA\CFG\Audio.ini gets one that names only the listener height, a second run
    /// changes nothing, a file of the player's own is left alone, and a game without DATA\CFG is reported.
    /// </summary>
    [Check("air.audio-listener-file")]
    public static void AudioListenerFileIsWrittenOnlyWhenAbsent()
    {
        var folder = Path.Combine(Path.GetTempPath(), "audio-listener-" + Guid.NewGuid().ToString("N"));
        try
        {
            TestAssert.Equal("no DATA\\CFG", AudioListenerFile.Apply(folder));
            var cfg = Directory.CreateDirectory(Path.Combine(folder, "DATA", "CFG")).FullName;
            var path = Path.Combine(cfg, "Audio.ini");
            TestAssert.Equal($"Audio.ini written (listener height {AudioListenerFile.ListenerHeight})", AudioListenerFile.Apply(folder));
            TestAssert.Equal($"[Setup]\r\nListenerHeight={AudioListenerFile.ListenerHeight}\r\n", File.ReadAllText(path));
            TestAssert.Equal($"Audio.ini ready (listener height {AudioListenerFile.ListenerHeight})", AudioListenerFile.Apply(folder), "a second run changes nothing");
            File.WriteAllText(path, "[Setup]\r\nListenerHeight=1200\r\n");
            TestAssert.Equal("Audio.ini left as it is (the player's own file)", AudioListenerFile.Apply(folder));
            TestAssert.Equal("[Setup]\r\nListenerHeight=1200\r\n", File.ReadAllText(path), "the player's value is kept");
        }
        finally { if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true); }
    }
}

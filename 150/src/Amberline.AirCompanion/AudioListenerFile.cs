namespace Amberline.AirCompanion;

/// <summary>
/// The game's sound listener is at the client's own height again (owner, 21 December 2026: back to 100). Builds from 20 December 2026 wrote
/// <c>DATA\CFG\Audio.ini</c> with <c>ListenerHeight=600</c> for a softer stereo; this removes that file.
/// <para>
/// The 1.0.0.150 client puts the FMOD listener at (x, ListenerHeight, z) of the camera's point (League of Legends 1.0.0.150.exe 0x828f90,
/// called from the audio update 0x821a76). ListenerHeight is read from <c>DATA\Cfg\Audio.ini</c>, section <c>[Setup]</c>, with the default 100
/// (0x8d8b50-0x8d8bed). The game ships no such file (only <c>DATA\CFG\defaults\Audio.ini</c> and <c>Audio_Fenrir.ini</c>, which do not name the
/// key), so with the file gone the listener is at 100, as in retail. At 600 every sound was farther from it and so quieter: most events fade
/// linearly from 5 to 2000 units (LoL_Audio.fev).
/// </para>
/// <para>Only the exact file those builds wrote is removed. A file of the player's own (any other content) is left as it is.</para>
/// </summary>
internal static class AudioListenerFile
{
    /// <summary>The whole file the earlier builds wrote.</summary>
    internal const string Written = "[Setup]\r\nListenerHeight=600\r\n";

    /// <summary>Removes the earlier builds' <c>DATA\CFG\Audio.ini</c> from <paramref name="gameRelease"/>; returns what it did, for the start's log.</summary>
    internal static string Restore(string gameRelease)
    {
        var path = Path.Combine(gameRelease, "DATA", "CFG", "Audio.ini");
        if (!File.Exists(path)) return "no Audio.ini (the game's own listener height)";
        if (File.ReadAllText(path) != Written) return "Audio.ini left as it is (the player's own file)";
        File.Delete(path);
        return "Audio.ini of an earlier build removed (the game's own listener height)";
    }
}

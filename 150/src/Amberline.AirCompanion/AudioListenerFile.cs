namespace Amberline.AirCompanion;

/// <summary>
/// NOT RETAIL (owner, 20 December 2026: "la stéréo des sons est trop agressive dans le jeu", and the 1.0.0.132 game the same): raises the
/// game's sound listener so that a sound beside the champion is no longer heard in one ear only.
/// <para>
/// The 1.0.0.150 client puts the FMOD listener at (x, ListenerHeight, z) of the point it follows: the height replaces the point's own y, it is
/// not added to it (League of Legends 1.0.0.150.exe 0x828f90, called from the audio update 0x821a76). ListenerHeight and ListenerRotation are
/// read from <c>DATA\Cfg\Audio.ini</c>, section <c>[Setup]</c>, with the defaults 100 and 0 (0x8d8b50-0x8d8bed). The game ships no
/// <c>DATA\Cfg\Audio.ini</c> (only <c>DATA\CFG\defaults\Audio.ini</c> and <c>Audio_Fenrir.ini</c>, which do not name the key), so retail played
/// with the listener 100 units up, about the ground's height: any sound a little to the side panned fully to one side. The 1.0.0.132 client
/// does the same with its own fixed height (0x7fa8dd). A higher listener narrows the angle to each sound, so the stereo is softer; every sound
/// is also a little farther, so a little quieter up close.
/// </para>
/// <para>
/// The file is written when the game has none, and brought to this value when it holds an earlier value written here. A file of the
/// player's own (any other content) is left as it is, so a player can set their own height there. Every other key of the file keeps the
/// game's built-in default, as with no file: the reader takes each key with its default (mediapath Data\Sounds\FMOD\, as today).
/// DATA/CFG stays loose in a packed layout (RadsLayout.PackOptions.Excluded), so the game reads it from the folder either way.
/// </para>
/// </summary>
internal static class AudioListenerFile
{
    /// <summary>Owner's choice of 20 December 2026 (raise the listener); the value itself is not from a source and waits for the owner's test.</summary>
    internal const int ListenerHeight = 600;

    internal static string Content(int height) => $"[Setup]\r\nListenerHeight={height}\r\n";

    /// <summary>Heights an earlier start of this tool wrote; a file holding one of them is ours to update.</summary>
    private static readonly int[] Earlier = [];

    /// <summary>Writes <c>DATA\CFG\Audio.ini</c> of <paramref name="gameRelease"/>; returns what it did, for the start's log.</summary>
    internal static string Apply(string gameRelease)
    {
        var folder = Path.Combine(gameRelease, "DATA", "CFG");
        if (!Directory.Exists(folder)) return "no DATA\\CFG";
        var path = Path.Combine(folder, "Audio.ini");
        var wanted = Content(ListenerHeight);
        if (File.Exists(path))
        {
            var text = File.ReadAllText(path);
            if (text == wanted) return $"Audio.ini ready (listener height {ListenerHeight})";
            if (!Earlier.Any(h => text == Content(h))) return "Audio.ini left as it is (the player's own file)";
        }
        File.WriteAllText(path + ".amberline", wanted);
        File.Move(path + ".amberline", path, overwrite: true);
        return $"Audio.ini written (listener height {ListenerHeight})";
    }
}

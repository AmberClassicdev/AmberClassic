namespace Amberline.Data;

/// <summary>The release line's part of <see cref="GameData"/> (the 1.0.0.132 line keeps its own copy of this file).</summary>
public sealed partial class GameData
{
    /// <summary>A cast time this line sets for a spell over the one its spell data gives: none on this line.</summary>
    private static double? LineCastTime(string spellName) => null;
}

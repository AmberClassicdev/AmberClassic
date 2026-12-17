namespace Amberline.Core;

/// <summary>
/// NOT RETAIL (Amber Classic, owner's request of 17 December 2026): the ARAM rules of a match on the Basic Tutorial's map in CLASSIC
/// (<see cref="GameMaps.IsAram"/>), as players knew them: a champion shops only while dead or before it first leaves its fountain, and
/// the fountain stops healing it once it has left, until it dies. The regeneration pass marks a living hero that is out of its
/// fountain's heal radius and clears the mark while it is dead.
/// </summary>
public static class AramRules
{
    /// <summary>How far from its spawn point a champion is still in its base: the heal radius and the shopkeeper beside the platform.</summary>
    public const double BaseRadius = 1400.0;

    /// <summary>Each champion's gold at the start: ARAM's 1400, enough for a first item, since nobody goes home to shop.</summary>
    public const double StartingGold = 1400.0;

    /// <summary>The match-clock seconds of the first wave (Map3's LevelScript holds its own back for the tutorial).</summary>
    public const double FirstWaveSeconds = 60.0;

    /// <summary>The level every champion starts at (the Howling Abyss of 4.17).</summary>
    public const int StartingLevel = 3;

    /// <summary>The health relics: the Crystal Scar's character (its OdinShieldRelicAura heals the champion that takes it), the first ones this
    /// long after the start, and each one again this long after it was taken.</summary>
    public const string RelicCharacter = "OdinShieldRelic";
    public const double FirstRelicSeconds = 90.0, RelicRespawnSeconds = 40.0;

    private static readonly HashSet<uint> Left = [];
    private static readonly object Gate = new();

    /// <summary>Whether the rules apply to this process's match.</summary>
    public static bool Active => GameMaps.AramMatch;

    /// <summary>Notes where a hero is: alive out of its fountain marks it as gone, dead clears the mark.</summary>
    public static void Note(Entity hero, bool inFountain)
    {
        if (!Active || hero.UnitType != UnitType.Hero) return;
        lock (Gate)
        {
            if (!hero.Alive) Left.Remove(hero.NetId);
            else if (!inFountain) Left.Add(hero.NetId);
        }
    }

    /// <summary>Whether a living hero has left its fountain since it last spawned (no fountain heal, no shop).</summary>
    public static bool HasLeft(Entity hero)
    {
        if (!Active || !hero.Alive) return false;
        lock (Gate) return Left.Contains(hero.NetId);
    }

    /// <summary>DIAGNOSTICS: forgets every mark (the checks run several matches in one process).</summary>
    public static void Reset()
    {
        lock (Gate) Left.Clear();
    }
}

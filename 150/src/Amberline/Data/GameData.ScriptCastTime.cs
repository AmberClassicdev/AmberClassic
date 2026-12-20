namespace Amberline.Data;

public sealed partial class GameData
{
    private readonly Dictionary<string, double?> _scriptCastTimes = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The <c>CastTime</c> global of the spell's shipped script, or null when the script has none. Riot's 1.0.0.150 server cast such a spell in
    /// that time and wrote it as the designer cast time of the cast answer, in place of the record's 0.5 x (1 + DelayCastOffsetPercent). Three
    /// shipped scripts of 2 210 have the global, all Jarvan IV's, and the LoLReplay replays of 1.0.0.150/151 carry the script's value in every
    /// answer: JarvanIVDragonStrike 0.4 (195 of 195; the record gives 0.25), JarvanIVDemacianStandard 0.115 (160 of 160; record 0.25) and
    /// JarvanIVCataclysmAttack 0.4 (15 of 15; record 0.3). The total time stays the record's (1.0, 1.0 and 1.2 in the same answers).
    /// None of the three records has an OverrideCastTime, so which of the two would win is not known; the script's is taken.
    /// </summary>
    public double? SpellScriptCastTime(string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (_scriptCastTimes.TryGetValue(name, out var cached)) return cached;
        double? castTime = null;
        if (File.Exists(Paths.Data($"Spells/{name}.luaobj")))
        {
            var loaded = LuaObjectReader.LoadData(Paths, $"Spells/{name}.luaobj");
            if (loaded.Status == LuaLoadStatus.Success &&
                loaded.Globals.TryGetValue("CastTime", out var value) && value is LuaValue.Number number && number.Value > 0.0)
                castTime = number.Value;
        }
        _scriptCastTimes.Add(name, castTime);
        return castTime;
    }
}

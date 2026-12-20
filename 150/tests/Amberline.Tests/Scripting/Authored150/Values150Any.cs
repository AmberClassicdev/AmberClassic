using Amberline.Core;
using Amberline.Simulation;

namespace Amberline.Tests;

/// <summary>DIAGNOSTICS: what each rank of a champion's four spells costs and deals, to read against the 1.0.0.150 spell data and Riot's replays.</summary>
public static partial class ChampionLiveRegressionChecks
{
    // VALUES150_CHAMPION=<character folder>, VALUES150_GAP=<distance to Annie, default 350>, VALUES150_AP / VALUES150_AD=<above 0: the
    // champion holds ability power or attack damage items, about 100 of it>, VALUES150_SECONDS=<watched after each cast, default 6>, VALUES150_ATTACK=1 to order an
    // attack on Annie right after each cast (spells that arm the next attack). Writes %TEMP%/values150.txt: per slot and rank, the mana spent,
    // the cooldown the slot is left with, and every change of health on Annie, the champion and the ally (time, amount, the resistances of
    // whoever lost it at that instant), so the raw amount can be read back, every change of movement speed, armor,
    // magic resistance, attack damage, ability power and attack speed on the three, and every shield change the champion's client is told (ModifyShield).
    [Check("values150.any")]
    public static void ValuesAny()
    {
        var champion = Environment.GetEnvironmentVariable("VALUES150_CHAMPION");
        if (string.IsNullOrEmpty(champion)) { Console.WriteLine("VALUES150_CHAMPION is not set"); return; }
        static double Env(string name, double fallback) =>
            double.TryParse(Environment.GetEnvironmentVariable(name), System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : fallback;
        var gap = Env("VALUES150_GAP", 350.0); var seconds = Env("VALUES150_SECONDS", 6.0);
        var ap = Env("VALUES150_AP", 0.0); var ad = Env("VALUES150_AD", 0.0);
        var attack = Environment.GetEnvironmentVariable("VALUES150_ATTACK") == "1";
        var lines = new List<string>();
        for (var slot = 0; slot < 4; slot++)
            for (var rank = 1; rank <= (slot == 3 ? 3 : 5); rank++)
            {
                using var match = new Match(champion, Team.Order, ally: true, enemyChampion: "Annie");
                var hero = match.Hero(0); var annie = match.Hero(1); var ally = match.Hero(2);
                hero.Level = 18;
                for (var s = 0; s < 4; s++)
                {
                    hero.SpellRanks[s] = 0;
                    for (var r = 0; r < (s == slot ? rank : 1); r++) { hero.SkillPoints = Math.Max(hero.SkillPoints, 1); match.Runtime.Spells.RankUp(hero, s); }
                    if (hero.SpellRanks[s] < (s == slot ? rank : 1)) hero.SpellRanks[s] = s == slot ? rank : 1;
                }
                // Items, so the figures survive the stat refresh: a Needlessly Large Rod and an Amplifying Tome (ability power), two B.F. Swords and
                // a Long Sword (attack damage); Giant's Belts keep Annie and the ally alive through an ultimate.
                hero.Inventory = ap > 0 ? [new(1058), new(1052), null, null, null, null] : ad > 0 ? [new(1038), new(1038), new(1036), null, null, null] : hero.Inventory;
                annie.Level = 18; ally.Level = 18;
                annie.Inventory = [new(1011), new(1011), new(1011), new(1011), new(1011), null];
                ally.Inventory = [new(1011), new(1011), new(1011), new(1011), new(1011), null];
                foreach (var unit in new[] { hero, annie, ally }) match.Runtime.HeroStats.Refresh(unit);
                match.Runtime.Tick(0.3);
                annie.Position = new Position2(hero.Position.X + gap, hero.Position.Z);
                ally.Position = new Position2(hero.Position.X - 200.0, hero.Position.Z + 100.0);
                annie.Health = annie.MaxHealth * 0.8; ally.Health = ally.MaxHealth * 0.5; hero.Health = hero.MaxHealth * 0.5;
                hero.Mana = hero.MaxMana; hero.SpellCooldowns[slot] = 0;
                match.Runtime.Tick(0.2);
                Entity? target = null;
                foreach (var candidate in new[] { annie, ally, hero })
                {
                    var at = new Position3(candidate.Position.X, 0.0, candidate.Position.Z);
                    if (match.Runtime.Spells.CanCast(hero, slot, candidate.NetId, at, match.Runtime.Spells.CurrentTime, at).Allowed) { target = candidate; break; }
                }
                if (target is null) { lines.Add($"slot {slot} rank {rank}: refused on Annie, the ally and itself"); continue; }
                var manaBefore = hero.Mana;
                var units = new[] { (Name: "Annie", Unit: annie), (Name: champion, Unit: hero), (Name: "ally", Unit: ally) };
                var last = units.Select(u => u.Unit.Health).ToArray();
                static double[] Stats(Entity e) => [e.Speed, e.Armor, e.SpellBlock, e.AttackDamage, e.AbilityPower, e.AttackSpeedMod * 100.0];
                string[] statNames = ["speed", "armor", "mr", "AD", "AP", "attack speed %"];
                var lastStats = units.Select(u => Stats(u.Unit)).ToArray();
                var cast = Cast150(match, hero, slot, target.Position, target);
                var spell = hero.ActiveSpellNames.Count > slot ? hero.ActiveSpellNames[slot] : "?";
                lines.Add(FormattableString.Invariant(
                    $"slot {slot} rank {rank} {spell} on {(target == annie ? "Annie" : target == ally ? "ally" : "self")} accepted={cast} AP={hero.AbilityPower:0.#} AD={hero.AttackDamage:0.#}"));
                if (attack) Attack150(match, 0, annie);
                double? mana = null, cooldown = null; double cooldownAt = 0, castAt0 = 0; var castTime = match.Runtime.Spells.CurrentTime;
                for (var t = 1.0 / 30.0; t <= seconds + 1e-9; t += 1.0 / 30.0)
                {
                    match.Runtime.Tick(1.0 / 30.0);
                    if (mana is null && hero.Mana < manaBefore - 0.5) mana = manaBefore - hero.Mana;
                    if (cooldown is null && hero.SpellCooldowns[slot] > 0.05) { cooldown = hero.SpellCooldowns[slot]; cooldownAt = match.Runtime.Spells.CurrentTime; castAt0 = t; }
                    match.Runtime.Delivery.Flush();
                    foreach (var packet in match.Captures[0].Packets)
                    {
                        var bytes = packet.Plaintext.Span;
                        if (bytes.Length < 10 || bytes[0] != 0x6A) continue;
                        var who = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(bytes[1..]);
                        var name = units.FirstOrDefault(u => u.Unit.NetId == who).Name ?? who.ToString("X");
                        lines.Add(FormattableString.Invariant($"   +{t:0.00} {name} shield {System.Buffers.Binary.BinaryPrimitives.ReadSingleLittleEndian(bytes[6..]):0.0}"));
                    }
                    match.Clear();
                    for (var u = 0; u < units.Length; u++)
                    {
                        var now = units[u].Unit.Health;
                        if (Math.Abs(now - last[u]) >= 0.5)
                            lines.Add(FormattableString.Invariant(
                                $"   +{t:0.00} {units[u].Name} {(now < last[u] ? "loses" : "gains")} {Math.Abs(now - last[u]):0.0} (armor {units[u].Unit.Armor:0.#}, mr {units[u].Unit.SpellBlock:0.#}, max health {units[u].Unit.MaxHealth:0})"));
                        last[u] = now;
                        var stats = Stats(units[u].Unit);
                        for (var k = 0; k < stats.Length; k++)
                            if (Math.Abs(stats[k] - lastStats[u][k]) >= 0.5)
                                lines.Add(FormattableString.Invariant(
                                    $"   +{t:0.00} {units[u].Name} stat {statNames[k]} {lastStats[u][k]:0.#} -> {stats[k]:0.#} ({(lastStats[u][k] != 0 ? (stats[k] / lastStats[u][k] - 1) * 100 : 0):+0.#;-0.#}%)"));
                        lastStats[u] = stats;
                    }
                }
                lines.Add(FormattableString.Invariant($"   mana {mana ?? 0:0.#} cooldown {cooldown ?? 0:0.##} (seen +{castAt0:0.00}, clock {cooldownAt:0.00}, cast at {castTime:0.00})"));
            }
        File.WriteAllLines(Path.Combine(Path.GetTempPath(), "values150.txt"), lines);
    }
}

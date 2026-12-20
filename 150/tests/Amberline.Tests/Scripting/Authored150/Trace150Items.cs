using Amberline.Core;
using Amberline.Simulation;
using Amberline.Simulation.Combat;

namespace Amberline.Tests;

/// <summary>DIAGNOSTICS: a plain run of one item for the comparison with Riot's replays (buffs, effects, UseItemAns, SetCooldown).</summary>
public static partial class ChampionLiveRegressionChecks
{
    // TRACE150_ITEM=<item id>, TRACE150_CHAMPION=<holder, default Ashe>, TRACE150_SEAT as in trace150.any. An allied LeeSin stands beside
    // the holder and an enemy Annie in front. The holder waits (auras and passive windows), attacks, uses the item on Annie, on itself
    // and on the ground, lands a spell hit, casts a spell of its own and attacks, takes a magic hit that leaves it under 30 % Health, then assists and scores a kill.
    [Check("trace150.item")]
    public static void TraceItem()
    {
        if (!int.TryParse(Environment.GetEnvironmentVariable("TRACE150_ITEM"), out var item)) { Console.WriteLine("TRACE150_ITEM is not set"); return; }
        var champion = Environment.GetEnvironmentVariable("TRACE150_CHAMPION") is { Length: > 0 } named ? named : "Ashe";
        using var match = new Match(champion, Team.Order, ally: true, enemyChampion: "Annie");
        var hero = match.Hero(0); var annie = match.Hero(1); var ally = match.Hero(2);
        hero.Level = Math.Max(hero.Level, 6);
        match.Runtime.Tick(0.2); match.Clear();
        File.AppendAllText(Path.Combine(Path.GetTempPath(), "trace150.wire"),
            $"#hero {hero.NetId} {champion} order {hero.SkinId}\n#hero {annie.NetId} Annie chaos\n#hero {ally.NetId} LeeSin order\n");
        void Place(double gap = 350.0)
        {
            annie.Health = annie.MaxHealth; ally.Health = ally.MaxHealth; hero.Health = hero.MaxHealth;
            annie.Position = new Position2(hero.Position.X + gap, hero.Position.Z);
            ally.Position = new Position2(hero.Position.X - 200.0, hero.Position.Z + 100.0);
        }
        Place();
        hero.Inventory = [new InventorySlot(item), null, null, null, null, null];
        Run150(match, 3.0, $"item {item} held");
        Attack150(match, 0, annie); Run150(match, 3.0, $"item {item}: the holder attacks");
        Place();
        foreach (var (target, name) in new[] { (annie, "Annie"), (hero, "itself") })
        {
            hero.ItemCooldowns[0] = 0;
            match.Runtime.Tick(0.1); match.Runtime.Delivery.Flush(); Trace150(match, TraceSeat150);
            var used = match.TryCast(0, 4, target);
            Run150(match, 9.0, $"item {item} used on {name}: {(used ? "accepted" : "refused")}");
        }
        hero.ItemCooldowns[0] = 0;
        var ground = match.TryCastGround(0, 4, new Position2(hero.Position.X + 300.0, hero.Position.Z));
        Run150(match, 11.0, $"item {item} used on the ground: {(ground ? "accepted" : "refused")}");
        Place();
        match.Runtime.Combat.ApplyHit(hero.NetId, annie.NetId, 50, DamageType.Magic, DamageSourceKind.Spell);
        Run150(match, 4.0, $"item {item}: a spell of the holder hits Annie");
        // A cast of the holder's own (Ashe's Volley by default) and the attacks after it: the Sheen family's charge and its delay.
        Place();
        for (var slot = 0; slot < 4; slot++) hero.SpellRanks[slot] = Math.Max(1, hero.SpellRanks[slot]);
        hero.Mana = hero.MaxMana;
        var cast = match.TryCastGround(0, 1, annie.Position);
        Run150(match, 0.5, $"item {item}: the holder casts a spell: {(cast ? "accepted" : "refused")}");
        Attack150(match, 0, annie); Run150(match, 3.0, $"item {item}: the holder attacks after its spell");
        Place();
        hero.Health = hero.MaxHealth * 0.35;
        match.Runtime.Combat.ApplyHit(annie.NetId, hero.NetId, hero.MaxHealth * 0.1, DamageType.Magic, DamageSourceKind.Spell);
        Run150(match, 1.0, $"item {item}: a magic hit leaves the holder under 30 %");
        match.Runtime.Combat.ApplyHit(annie.NetId, hero.NetId, 30, DamageType.Magic, DamageSourceKind.Spell);
        Run150(match, 6.0, $"item {item}: a second magic hit");
        Place();
        hero.Mana = hero.MaxMana * 0.2;
        match.Runtime.Combat.ApplyHit(hero.NetId, annie.NetId, 20, DamageType.Physical, DamageSourceKind.Basic);
        match.Runtime.Combat.ApplyHit(ally.NetId, annie.NetId, 100000, DamageType.True, DamageSourceKind.Spell);
        Run150(match, 7.0, $"item {item}: the ally kills Annie, the holder assists");
        // Annie comes back for the holder's own kill.
        for (var i = 0; i < 400 && annie.Health <= 0; i++) match.Runtime.Tick(0.5);
        match.Runtime.Delivery.Flush(); match.Clear();
        Place();
        hero.Mana = hero.MaxMana * 0.2;
        match.Runtime.Tick(0.2); match.Runtime.Delivery.Flush(); match.Clear();
        match.Runtime.Combat.ApplyHit(hero.NetId, annie.NetId, 100000, DamageType.True, DamageSourceKind.Spell);
        Run150(match, 7.0, $"item {item}: the holder kills Annie");
    }
}

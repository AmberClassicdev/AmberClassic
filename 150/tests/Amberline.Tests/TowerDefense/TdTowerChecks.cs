using System.Text;
using Amberline.Simulation.Maps.TowerDefense.Towers;

namespace Amberline.Tests;

/// <summary>The Tower Defense towers (TowerDefense/Towers): their tables and prices, without the engine.</summary>
public static class TdTowerChecks
{
    private static TowerKind Kind(string id) => TowerCatalog.All.Single(kind => kind.Id == id);

    private static TowerBuild Top(string id, int branch)
    {
        var build = new TowerBuild(Kind(id));
        for (var level = 0; level < TowerCatalog.Levels; level++) build.Upgrade(branch);
        return build;
    }

    [Check("td.towers.one-branch-to-the-top-and-a-second-half-way")]
    public static void BranchesClose()
    {
        foreach (var kind in TowerCatalog.All)
        {
            var build = Top(kind.Id, 0);
            build.Upgrade(1);
            build.Upgrade(1);
            TestAssert.True(build.AtTop, kind.Id + " at top");
            TestAssert.True(!build.IsOpen(0) && !build.IsOpen(1) && !build.IsOpen(2), kind.Id + " closed branches");
            var spent = kind.Cost + kind.Branches[0].Levels.Sum(level => level.Cost) + kind.Branches[1].Levels.Take(2).Sum(level => level.Cost);
            TestAssert.Equal(spent, build.SellPrice(fired: false), kind.Id + " sold unused");
            TestAssert.Equal((int)Math.Floor(spent * 0.75), build.SellPrice(fired: true), kind.Id + " sold used");
        }
    }

    [Check("td.towers.every-pair-has-one-fusion")]
    public static void EveryPairFuses()
    {
        var kinds = TowerCatalog.All;
        TestAssert.Equal(16, kinds.Count, "towers");
        TestAssert.Equal(kinds.Count * (kinds.Count + 1) / 2, TowerCatalog.Fusions.Count, "fusions");
        TestAssert.Equal(TowerCatalog.Fusions.Count, TowerCatalog.Fusions.Select(fusion => fusion.Name).Distinct().Count(), "names");
        TestAssert.Equal(TowerCatalog.Fusions.Count, TowerCatalog.Fusions.Select(fusion => fusion.Id).Distinct().Count(), "ids");
        foreach (var one in kinds)
            foreach (var other in kinds)
            {
                var fusion = TowerCatalog.Fusion(one, other);
                TestAssert.True(fusion is not null && ReferenceEquals(fusion, TowerCatalog.Fusion(other, one)), $"{one.Id} and {other.Id}");
            }
    }

    [Check("td.towers.a-fusion-bonus-reaches-a-half-that-can-use-it")]
    public static void BonusesReachTheirHalf()
    {
        foreach (var fusion in TowerCatalog.Fusions)
        {
            TestAssert.True(fusion.Bonus.Count > 0, fusion.Name + " has a bonus");
            foreach (var second in new[] { false, true })
            {
                var kind = second ? fusion.Second : fusion.First;
                var bonus = fusion.BonusOf(second);
                TestAssert.True(kind.HasTraps || !bonus.Keys.Any(stat => stat.StartsWith("trap", StringComparison.Ordinal)), $"{fusion.Name}: traps on {kind.Id}");
                TestAssert.True(kind.HasPets || !(bonus.ContainsKey(TowerStat.Pets) || bonus.ContainsKey(TowerStat.PetDamage)), $"{fusion.Name}: turrets on {kind.Id}");
                if (bonus.ContainsKey(TowerStat.AuraDamage) || bonus.ContainsKey(TowerStat.AuraSpeed) || bonus.ContainsKey(TowerStat.AuraDetect))
                    TestAssert.True(kind.HasAura || bonus.ContainsKey(TowerStat.AuraRange), $"{fusion.Name}: aura of {kind.Id} has a range");
            }
            foreach (var stat in fusion.Bonus.Keys)
                TestAssert.True(fusion.BonusOf(false).ContainsKey(stat) || fusion.BonusOf(true).ContainsKey(stat), $"{fusion.Name}: {stat} reaches a half");
        }
    }

    [Check("td.towers.a-fusion-never-makes-an-effect-rarer")]
    public static void FusionsNeverWeaken()
    {
        foreach (var fusion in TowerCatalog.Fusions)
            foreach (var second in new[] { false, true })
                for (var branch = 0; branch < TowerCatalog.Branches; branch++)
                {
                    var build = Top((second ? fusion.Second : fusion.First).Id, branch);
                    var (before, after) = (build.Stats(), build.Stats());
                    after.Strengthen(fusion.BonusOf(second));
                    foreach (var stat in TowerStat.All)
                    {
                        var better = TowerStat.Replaces(stat) ? before[stat] == 0 || after[stat] <= before[stat] : after[stat] >= before[stat];
                        TestAssert.True(better, $"{fusion.Name}, {build.Kind.Id} branch {branch}: {stat} {before[stat]} -> {after[stat]}");
                    }
                }
    }

    [Check("td.towers.unknown-stats-are-refused")]
    public static void UnknownStatsAreRefused()
    {
        using var file = new MemoryStream(Encoding.UTF8.GetBytes("{\"fusions\":[[\"Ashe\",\"Annie\",\"X\",{\"nothing\":1}]]}"));
        TestAssert.Throws<InvalidDataException>(() => TowerCatalog.ReadFusions(file, TowerCatalog.All));
    }
}

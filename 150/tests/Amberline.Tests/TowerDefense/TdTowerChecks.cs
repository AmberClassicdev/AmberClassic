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

    /// <summary>The camera and the places of the towers as the real client showed them, 1280 by 800.</summary>
    [Check("td.towers.the-mouse-finds-the-body-under-it")]
    public static void MouseFindsBody()
    {
        var packet = new byte[34];
        packet[0] = 0x30;
        float[] camera = [2710f, 1492.27f, 6103.45f, 0f, -0.829f, 0.5592f];
        for (var index = 0; index < 6; index++) BitConverter.GetBytes(camera[index]).CopyTo(packet, 5 + 4 * index);
        var view = TowerView.Read(packet)!.Value;
        double Miss(double x, double y, double footX, double footZ, double height) =>
            view.Miss(x / 1280.0, y / 800.0, 1.6, new Amberline.Core.Position2(footX, footZ), 50.0, height);
        TestAssert.True(Miss(275, 558, 2050, 6750, 130) < 65 && Miss(255, 530, 2050, 6750, 130) < 65, "Ashe, feet and body");
        TestAssert.True(Miss(362, 200, 2050, 7600, 130) < 65, "Tristana");
        TestAssert.True(Miss(890, 235, 3300, 7600, 260) < 105 && Miss(915, 115, 3300, 7600, 260) < 105, "the turret, foot and top");
        TestAssert.True(Miss(330, 560, 2050, 6750, 130) > 65 && Miss(420, 240, 2050, 7600, 130) > 65 && Miss(800, 200, 3300, 7600, 260) > 105, "the ground beside them");
        TestAssert.True(TowerView.Read(packet.AsSpan(0, 33)) is null, "a short packet");
        BitConverter.GetBytes(0.829f).CopyTo(packet, 21);
        TestAssert.True(TowerView.Read(packet) is null, "a camera that looks up");
    }

    [Check("td.towers.a-click-finds-its-ground")]
    public static void MouseFindsGround()
    {
        var view = new TowerView(2710, 1492.27, 6103.45, 0, -0.829, 0.5592);
        foreach (var (across, down) in new[] { (0.5, 0.5), (0.1, 0.2), (0.9, 0.8) })
        {
            // A ground that is not level.
            var at = view.Ground(across, down, 1.6, point => 50.0 + (point.X - 2710) * 0.02)!.Value;
            var (right, up) = view.Project(at, 50.0 + (at.X - 2710) * 0.02);
            TestAssert.True(Math.Abs(right / 1.6 + 0.5 - across) < 1e-3 && Math.Abs(0.5 - up - down) < 1e-3, $"{across} {down}");
        }
        TestAssert.True(new TowerView(0, 1500, 0, 0, -0.2, 0.98).Ground(0.5, 0.0, 1.6, _ => 0) is null, "the sky");
    }

    [Check("td.towers.the-bar-and-the-movie-understand-each-other")]
    public static void ShopLines()
    {
        for (var index = 0; index < TowerCatalog.All.Count; index++)
        {
            Amberline.Simulation.Maps.TowerDefense.CardPanel.ShopTower(index, "Spells/Icons2D/TDTowerBuild" + TowerCatalog.All[index].Id + ".dds", TowerCatalog.All[index].Cost);
            TestAssert.True(Amberline.Simulation.Maps.TowerDefense.CardPanel.Tip(TowerCatalog.All[index].Title, "900 or", TowerTipText.Offer(TowerCatalog.All[index]))
                .All(line => Encoding.UTF8.GetByteCount(line) <= 128 && line.Count(letter => letter == '|') <= 2), TowerCatalog.All[index].Id);
        }
        TestAssert.True(Amberline.Simulation.Maps.TowerDefense.CardPanel.Shop("!td shop put 15 500 125 1600") == ("put", 15, (0.5, 0.125, 1.6)), "put");
        TestAssert.True(Amberline.Simulation.Maps.TowerDefense.CardPanel.Shop("!td shop put 15 500 1250 1600") == ("put", 15, null), "off the screen");
        TestAssert.True(Amberline.Simulation.Maps.TowerDefense.CardPanel.Shop("!td shop about -1") == ("about", -1, null), "no tower");
        TestAssert.True(Amberline.Simulation.Maps.TowerDefense.CardPanel.Shop("!td at 500 125 1600") is null && Amberline.Simulation.Maps.TowerDefense.CardPanel.Shop("!td shop") is null, "others");
    }

    [Check("td.towers.a-tip-fits-the-chat-lines-that-carry-it")]
    public static void TipFits()
    {
        string[] texts = [.. TowerCatalog.All.SelectMany(kind => kind.Branches.SelectMany(branch => branch.Levels.Select(level => level.Name).Append(branch.Name))
            .Append(kind.Title).Append(kind.Text).Append(kind.Ultimate.Name)), .. TowerCatalog.Fusions.Select(fusion => fusion.Name)];
        TestAssert.True(texts.All(text => text.IndexOfAny(['|', '^']) < 0), "no text holds a separator");
        foreach (var fusion in TowerCatalog.Fusions)
        {
            string[] body = [fusion.First.Text, "", fusion.Second.Text, .. fusion.First.Branches.Select(branch => branch.Name)];
            var lines = Amberline.Simulation.Maps.TowerDefense.CardPanel.Tip(fusion.Name, "Joueur 5", body).ToArray();
            TestAssert.True(lines.All(line => Encoding.UTF8.GetByteCount(line) <= 128), fusion.Name);
            TestAssert.Equal(string.Join('^', body), string.Concat(lines[1..^1].Select(line => line["[TDA]tiptext|".Length..])), fusion.Name);
        }
    }

    [Check("td.towers.the-movie-says-where-the-mouse-is")]
    public static void MouseLines()
    {
        TestAssert.True(Amberline.Simulation.Maps.TowerDefense.CardPanel.Mouse("!td at 500 125 1600") == (0.5, 0.125, 1.6), "on the map");
        foreach (var line in new[] { "!td at", "!td at 500 125", "!td at 1001 125 1600", "!td at -5 125 1600", "!td at a b c", "!td pick 1" })
            TestAssert.True(Amberline.Simulation.Maps.TowerDefense.CardPanel.Mouse(line) is null, line);
    }
}

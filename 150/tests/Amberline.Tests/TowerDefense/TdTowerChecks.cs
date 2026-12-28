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

    [Check("td.towers.the-camera-report-is-read")]
    public static void CameraIsRead()
    {
        var packet = new byte[34];
        packet[0] = 0x30;
        float[] camera = [2710f, 1492.27f, 6103.45f, 0f, -0.829f, 0.5592f];
        for (var index = 0; index < 6; index++) BitConverter.GetBytes(camera[index]).CopyTo(packet, 5 + 4 * index);
        TestAssert.True(TowerView.Read(packet) == new TowerView(2710, 1492, 6103, 0, -8290, 5592), "the real client's camera");
        TestAssert.True(TowerView.Read(packet.AsSpan(0, 33)) is null, "a short packet");
        BitConverter.GetBytes(0.829f).CopyTo(packet, 21);
        TestAssert.True(TowerView.Read(packet) is null, "a camera that looks up");
        BitConverter.GetBytes(float.NaN).CopyTo(packet, 21);
        TestAssert.True(TowerView.Read(packet) is null, "not a number");
    }

    [Check("td.towers.a-click-finds-its-ground")]
    public static void MouseFindsGround()
    {
        var view = new TowerView(2710, 1492, 6103, 0, -8290, 5592);
        foreach (var (across, down) in new[] { (0.5, 0.5), (0.1, 0.2), (0.9, 0.8) })
        {
            // A ground that is not level.
            var at = view.Ground(across, down, 1.6, point => 50.0 + (point.X - 2710) * 0.02)!.Value;
            var (right, up) = view.Project(at, 50.0 + (at.X - 2710) * 0.02);
            TestAssert.True(Math.Abs(right / 1.6 + 0.5 - across) < 1e-3 && Math.Abs(0.5 - up - down) < 1e-3, $"{across} {down}");
        }
        TestAssert.True(new TowerView(0, 1500, 0, 0, -2000, 9800).Ground(0.5, 0.0, 1.6, _ => 0) is null, "the sky");
    }

    [Check("td.towers.the-bar-and-the-movie-understand-each-other")]
    public static void ShopLines()
    {
        for (var index = 0; index < TowerCatalog.All.Count; index++)
        {
            Amberline.Simulation.Maps.TowerDefense.CardPanel.ShopTower(index, "Spells/Icons2D/TDTowerBuild" + TowerCatalog.All[index].Id + ".dds", TowerCatalog.All[index].Cost);
            TestAssert.True(Amberline.Simulation.Maps.TowerDefense.CardPanel.Tip((uint)index + 1, TowerCatalog.All[index].Title, "900 or", TowerTipText.Offer(TowerCatalog.All[index]))
                .All(line => Encoding.UTF8.GetByteCount(line) <= 128 && line.Count(letter => letter == '|') <= 3), TowerCatalog.All[index].Id);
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
            var lines = Amberline.Simulation.Maps.TowerDefense.CardPanel.Tip(uint.MaxValue, fusion.Name, "Joueur 5", body).ToArray();
            TestAssert.True(lines.All(line => Encoding.UTF8.GetByteCount(line) <= 128), fusion.Name);
            TestAssert.Equal(string.Join('^', body), string.Concat(lines[1..^1].Select(line => line["[TDA]tiptext|".Length..])), fusion.Name);
        }
    }

    [Check("td.towers.the-movie-asks-about-one-tower")]
    public static void TipIsAsked()
    {
        TestAssert.True(Amberline.Simulation.Maps.TowerDefense.CardPanel.TipAsked("!td tip 1073741900") == 1073741900u, "a tower");
        foreach (var line in new[] { "!td tip", "!td tip -1", "!td tip x", "!td pick 1", "!wave" })
            TestAssert.True(Amberline.Simulation.Maps.TowerDefense.CardPanel.TipAsked(line) is null, line);
    }

    [Check("td.towers.a-rank-comes-with-the-waves")]
    public static void Ranks()
    {
        TestAssert.True(new[] { 0, 3, 4, 9, 10, 17, 18, 60 }.Select(TowerRanks.Of).SequenceEqual([0, 0, 1, 1, 2, 2, 3, 3]));
        TestAssert.True(TowerRanks.Missing(3) == 1 && TowerRanks.Missing(4) == 6 && TowerRanks.Missing(18) is null);
        foreach (var kind in TowerCatalog.All)
        {
            var (plain, ranked) = (new TowerBuild(kind).Stats(), new TowerBuild(kind).Stats());
            TowerRanks.Apply(ranked, 3);
            foreach (var stat in TowerStat.All)
                TestAssert.Near(plain[stat] * (stat is TowerStat.Damage or TowerStat.Income ? 1.18 : stat is TowerStat.Range or TowerStat.AuraRange ? 1.09 : 1.0),
                    ranked[stat], 1e-9, kind.Id + " " + stat);
        }
    }

    [Check("td.towers.two-different-towers-react")]
    public static void TowersReact()
    {
        var (ice, fire) = (new object(), new object());
        TestAssert.True(Reactions.Shocks(ice, fire, 10, 10), "slowed by one, burning from the other");
        TestAssert.False(Reactions.Shocks(fire, fire, 10, 0), "one tower alone");
        TestAssert.False(Reactions.Shocks(ice, fire, 10, 10.1), "too soon after the last");
        TestAssert.False(Reactions.Shocks(null, fire, 10, 0) || Reactions.Shocks(ice, null, 10, 0), "one effect is missing");
        TestAssert.Near(1.25, Reactions.Shatter(ice, fire, magic: false), 1e-9);
        TestAssert.Near(1.0, Reactions.Shatter(ice, fire, magic: true), 1e-9, "magic");
        TestAssert.Near(1.0, Reactions.Shatter(fire, fire, magic: false), 1e-9, "its own stun");
        TestAssert.Near(1.0, Reactions.Shatter(null, fire, magic: false), 1e-9, "not stunned");
    }

    [Check("td.towers.every-lane-has-the-same-marked-places")]
    public static void PowerSpotsAreFair()
    {
        // Two straight roads side by side in an open field, and a road without any ground beside it.
        string field = Path.GetTempFileName(), narrow = Path.GetTempFileName();
        try
        {
            foreach (var (file, ground) in new[] { (field, 'b'), (narrow, '.') })
                File.WriteAllLines(file, ["path|500,1000;9500,1000", "path|500,4000;9500,4000", "hero|500,1000", "hero|500,4000", "nexus|9500,1000", "nexus|9500,4000",
                    "zones|0,0,100,100,50", .. Enumerable.Range(0, 50).Select(row => new string(row is 9 or 10 or 39 or 40 ? 'p' : ground, 100))]);
            var map = Amberline.Simulation.Maps.TowerDefense.TowerDefenseMap.Load(field);
            for (var seed = 0; seed < 50; seed++)
            {
                var spots = PowerSpots.Draw(map, 2, new Random(seed));
                TestAssert.Equal(6, spots.Count, $"seed {seed}");
                TestAssert.True(spots.All(spot => map.CanBuild(spot.At, 130)), "the widest tower fits");
                foreach (var pair in spots.GroupBy(spot => spot.Kind))
                    TestAssert.Near(pair.First().At.X, pair.Last().At.X, 1e-6, "as far along both roads");
                TestAssert.Equal(3, PowerSpots.Draw(map, 1, new Random(seed)).Count(spot => spot.Lane == 0), "a player alone has one road");
                TestAssert.True(spots.Under(spots[0].At) == spots[0] && spots.Under(new(spots[0].At.X + 91, spots[0].At.Z)) is null);
                foreach (var spot in spots)
                    TestAssert.True(spots.Under(spot.At, spot.Lane) == spot && spots.Under(spot.At, 1 - spot.Lane) is null, "a duel's player has only their own lane's");
                foreach (var spot in spots)
                    TestAssert.True(spots.Blocks(spot.At, 80, 1 - spot.Lane) && !spots.Blocks(spot.At, 130, spot.Lane), "and builds on none of the other's");
            }

            TestAssert.Equal(0, PowerSpots.Draw(Amberline.Simulation.Maps.TowerDefense.TowerDefenseMap.Load(narrow), 2, new Random(1)).Count, "no ground, no place");
        }
        finally
        {
            File.Delete(field);
            File.Delete(narrow);
        }
    }

    [Check("td.towers.mechanics-can-be-turned-off")]
    public static void FeaturesAreRead()
    {
        var off = Amberline.Simulation.Maps.TowerDefense.TdFeatures.Read(" Spots, ranks");
        TestAssert.True(off.Contains("spots") && off.Contains("ranks") && !off.Contains("reactions") && !off.Contains("mutations"));
        TestAssert.Equal(0, Amberline.Simulation.Maps.TowerDefense.TdFeatures.Read(null).Count);
    }
}

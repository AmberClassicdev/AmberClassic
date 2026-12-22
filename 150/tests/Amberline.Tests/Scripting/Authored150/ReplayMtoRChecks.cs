using Amberline.Core;

namespace Amberline.Tests;

/// <summary>The champions M to R against Riot's 1.0.0.150/151 server traffic (150/tools/replay/spellcompare.py).</summary>
public static partial class ChampionLiveRegressionChecks
{
    // Riot never draws a spell record's hit effect on its own caster unless the record affects friends (Landslide 0 of 450 casts with
    // globalhit_orange_tar on Malphite; AspectOfTheCougar draws nidalee_transform on Nidalee twice per cast).
    [Check("authored150.replays-self-casts-draw-the-record-hit-effect-on-the-caster-only-when-it-affects-friends")]
    public static void SelfCastHitEffectOnTheCasterOnlyWithAffectFriends()
    {
        {
            var (match, malphite, annie) = Setup150("Malphite", 1200.0);
            using var _ = match;
            TestAssert.True(Cast150(match, malphite, 2, malphite.Position, malphite), "Landslide cast");
            var lines = new List<string>();
            for (var t = 0.0; t < 1.0; t += 1.0 / 30.0) { match.Runtime.Tick(1.0 / 30.0); match.Runtime.Delivery.Flush(); lines.AddRange(Trace150(match)); }
            TestAssert.True(lines.Any(l => l.Contains("Landslide_nova.troy")), "the nova is drawn: " + string.Join(" | ", lines));
            TestAssert.False(lines.Any(l => l.Contains("globalhit_orange_tar.troy")), "no hit flash on Malphite: " + string.Join(" | ", lines));
        }
        {
            var (match, nidalee, annie) = Setup150("Nidalee", 1200.0);
            using var _ = match;
            TestAssert.True(Cast150(match, nidalee, 3, nidalee.Position, nidalee), "Aspect of the Cougar cast");
            var lines = new List<string>();
            for (var t = 0.0; t < 0.5; t += 1.0 / 30.0) { match.Runtime.Tick(1.0 / 30.0); match.Runtime.Delivery.Flush(); lines.AddRange(Trace150(match)); }
            TestAssert.True(lines.Count(l => l.Contains("nidalee_transform.troy")) >= 2, "the script's and the record's transform: " + string.Join(" | ", lines));
        }
    }

    // Cull the Meek: the record's hit effect is a copy of Akali's akali_shadowSwipe_tar, which Riot never sent (0 in 174 casts); the impact is the
    // script's RenektonSliceDice_tar.
    [Check("authored150.replays-renekton-cull-the-meek-draws-its-own-impact-not-akalis")]
    public static void RenektonCleaveDrawsItsOwnImpact()
    {
        var (match, renekton, annie) = Setup150("Renekton", 200.0);
        using var _ = match;
        TestAssert.True(Cast150(match, renekton, 0, renekton.Position, renekton), "Cull the Meek cast");
        var lines = new List<string>();
        for (var t = 0.0; t < 1.0; t += 1.0 / 30.0) { match.Runtime.Tick(1.0 / 30.0); match.Runtime.Delivery.Flush(); lines.AddRange(Trace150(match)); }
        TestAssert.True(lines.Any(l => l.Contains("RenektonSliceDice_tar.troy")), "the impact on Annie: " + string.Join(" | ", lines));
        TestAssert.False(lines.Any(l => l.Contains("akali_shadowSwipe_tar.troy", StringComparison.OrdinalIgnoreCase)), "no Akali impact: " + string.Join(" | ", lines));
    }

    /// <summary>
    /// The length of the knock-backs whose script adds BBDistanceBetweenObjects to a literal, on a champion of radius 65 that does not touch the caster, and of Riven's
    /// third strike (0x61 of Riot's 1.0.0.150-152 replays): Headbutt 570, Buster Shot 485 at rank 1, Arcane Smash 80,
    /// Broken Wings 175.
    /// </summary>
    [Check("authored150.replays-knock-backs-are-as-long-as-riots")]
    public static void KnockBackLengths()
    {
        foreach (var (champion, slot, casts, apart, expected) in new[]
                 { ("Alistar", 1, 1, 135.0, 570.0), ("Tristana", 3, 1, 200.0, 485.0), ("Maokai", 0, 1, 200.0, 80.0), ("Riven", 0, 3, 250.0, 175.0) })
        {
            using var match = new Match(champion, Team.Order, enemyChampion: "Ezreal");
            var caster = match.Hero(0);
            var ezreal = match.Hero(1);
            // Along the middle lane, on open ground.
            var start = new Position2(6000.0, 6000.0);
            var there = new Position2(6000.0 + apart / Math.Sqrt(2.0), 6000.0 + apart / Math.Sqrt(2.0));
            var longest = 0.0;
            var speed = 0.0;
            for (var cast = 0; cast < casts; cast++)
            {
                // The strikes before Riven's last one carry her past him; each marks him for a second, in which the next one spares him.
                (caster.Position, ezreal.Position) = (start, there);
                RealHealth150(match, ezreal);
                TestAssert.True(Cast150(match, caster, slot, ezreal.Position, ezreal), $"{champion} casts");
                for (var t = 0.0; t < 1.5; t += 1.0 / 30.0)
                {
                    var from = ezreal.Position;
                    match.Runtime.Tick(1.0 / 30.0);
                    if (ezreal.ForcedMove is not { } push) continue;
                    var length = Math.Sqrt(Math.Pow(push.Destination.X - from.X, 2) + Math.Pow(push.Destination.Z - from.Z, 2));
                    if (length > longest) (longest, speed) = (length, push.Speed);
                }
            }
            TestAssert.Near(expected, longest, Math.Max(6.0, expected * 0.02), $"{champion} pushes Ezreal as far as at Riot's");
            if (champion is "Maokai" or "Riven") TestAssert.Near(0.5, longest / speed, 0.03, $"{champion}'s push lasts half a second");
        }
    }

    // Six games of Riot's 1.0.0.150 to 152 replays, skins 0 to 3, no exception: with the base skin the ball's scripts go under OriannaBall and Dissonance
    // under OriannaNoBall, with another skin both go under Orianna, skin 00.
    [Check("authored150.orianna-buffs-name-the-package-riot-named-for-her-skin")]
    public static void OriannaPackages()
    {
        foreach (var skin in new[] { 0, 2 })
        {
            using var match = new Match("Orianna", Team.Order, ally: true, enemyChampion: "Annie");
            var orianna = match.Hero(0);
            var annie = match.Hero(1);
            var ally = match.Hero(2);
            orianna.SkinId = skin;
            orianna.Position = new Position2(7000.0, 7000.0);
            annie.Position = new Position2(7150.0, 7000.0);
            ally.Position = new Position2(7000.0, 7300.0);
            var sink = (Amberline.Simulation.Spells.ProtocolSpellEffectSink)match.Runtime.Spells.Effects;
            uint Key(string character) => Amberline.Network.Protocol.Patch150Wire.CharacterPackageHash(character, 0);
            void Named(Entity unit, string buff, string character)
            {
                var row = unit.Buffs.FirstOrDefault(state => state.Name == buff);
                for (var t = 0; row is null && t < 40; t++)
                {
                    match.Runtime.Tick(0.05);
                    row = unit.Buffs.FirstOrDefault(state => state.Name == buff);
                }
                TestAssert.True(row is not null, $"skin {skin}: {buff} is on {unit.ChampionName}");
                TestAssert.Equal(Key(character), sink.BuffPackageOf(unit.NetId, (byte)row!.Slot), $"skin {skin}: the package of {buff}");
            }

            TestAssert.True(Cast150(match, orianna, 1, orianna.Position), "Dissonance casts");
            Named(annie, "OrianaSlow", skin == 0 ? "OriannaNoBall" : "Orianna");
            for (var t = 0; t < 30; t++) match.Runtime.Tick(0.05);
            TestAssert.True(Cast150(match, orianna, 2, ally.Position, ally), "Protect casts on the ally");
            Named(ally, "OrianaGhost", skin == 0 ? "OriannaBall" : "Orianna");
        }
    }
}

namespace Amberline.Simulation.Maps.TowerDefense.Rules;

/// <summary>What a mutant wave's enemies have over ordinary ones.</summary>
/// <param name="Name">As it is on the card.</param>
/// <param name="Effect">What it does, for the player; no comma, at which the client cuts some lines.</param>
public sealed record TdMutation(string Id, string Name, string Effect)
{
    /// <summary>A text for the lines of the client that take only ASCII.</summary>
    public static string Plain(string text) =>
        string.Concat(text.Normalize(System.Text.NormalizationForm.FormD).Where(letter => letter < 128));

    public double SpeedFactor { get; init; } = 1.0;
    public double Armor { get; init; }
    public double MagicResist { get; init; }
    /// <summary>Fraction of the maximum health that comes back per second.</summary>
    public double Regeneration { get; init; }
    /// <summary>What the towers' slows and stuns keep of their strength.</summary>
    public double ControlTaken { get; init; } = 1.0;
}

/// <summary>
/// The bets of one game. From wave 11, one wave of each three between two bosses can mutate, drawn from the game's seed: its players take the
/// harder wave for more gold, or refuse it (<see cref="TdMatch.AnswerMutation"/>). A round goes through every mutation before one comes back.
/// </summary>
public sealed class TdMutations(int seed)
{
    /// <summary>The first ten waves teach the enemies one by one.</summary>
    public const int FirstWave = 11;
    private const int Block = 3;

    /// <summary>What a mutant enemy's bounty is worth against an ordinary one's.</summary>
    public const double BountyFactor = 1.5;

    public static IReadOnlyList<TdMutation> All { get; } =
    [
        new("swift", "véloces", "Vitesse +20 %") { SpeedFactor = 1.2 },
        new("regenerating", "régénérants", "Récupèrent 1.5 % de vie par seconde") { Regeneration = 0.015 },
        new("plated", "cuirassés", "Armure +60") { Armor = 60 },
        new("enchanted", "enchantés", "Résistance magique +60") { MagicResist = 60 },
        new("stubborn", "tenaces", "Ralentis et étourdis deux fois moins") { ControlTaken = 0.5 },
    ];

    /// <summary>The mutation a wave is offered with; null for none.</summary>
    public TdMutation? Of(int wave)
    {
        if (wave < FirstWave || TdBalance.IsBossWave(wave))
            return null;
        int place = wave % TdBalance.BossEvery - 1;
        int block = (wave / TdBalance.BossEvery - 1) * (TdBalance.BossEvery / Block) + place / Block;
        if (new Random(Mix(block, 1)).Next(Block) != place % Block)
            return null;
        var round = All.ToArray();
        new Random(Mix(block / All.Count, 2)).Shuffle(round);
        return round[block % All.Count];
    }

    private int Mix(int number, int purpose) => unchecked((seed * 31 + number) * 31 + purpose);
}

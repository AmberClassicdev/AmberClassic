namespace Amberline.Tools.Diagnostics;

/// <summary>What a series of pairs says about A against B: the sequential test's word, and what it stands on.</summary>
public enum Verdict { Open, Better, NotBetter }

/// <summary>
/// The numbers behind self-play. The unit is a PAIR: one draw of champions and seed played twice, sides swapped, scored by A's mean result
/// (-1 lost both, +1 won both), so that a strong draft or a favoured side cancels out. No game is counted on its own.
/// </summary>
public static class SelfPlayStatistics
{
    public static double Mean(IReadOnlyList<double> x) => x.Count == 0 ? 0.0 : x.Average();

    public static double Variance(IReadOnlyList<double> x)
    {
        if (x.Count < 2) return 0.0;
        var mean = x.Average();
        return x.Sum(v => (v - mean) * (v - mean)) / (x.Count - 1);
    }

    /// <summary>The spread assumed at least: a few alike pairs at the start must not read as certainty.</summary>
    public const double LeastDeviation = 0.3;

    /// <summary>
    /// The generalised sequential probability ratio test chess engines are tuned with: "A is no better" (mean 0) against "A is better by
    /// <paramref name="edge"/>". The pairs are read in the order they were drawn. It stops as soon as one side is ruled out at
    /// <paramref name="risk"/>, so a clear difference costs few games and a small one costs many.
    /// </summary>
    public static (Verdict Verdict, double Ratio) Judge(IReadOnlyList<double> pairs, double edge, double risk = 0.05, int least = 12, double? miss = null)
    {
        if (pairs.Count == 0) return (Verdict.Open, 0.0);
        var variance = Math.Max(LeastDeviation * LeastDeviation, Variance(pairs));
        var ratio = pairs.Count * edge * (Mean(pairs) - edge / 2.0) / variance;
        // The odds a wrong "better" and a wrong "no better" may have, the same unless told.
        var missed = miss ?? risk;
        var (high, low) = (Math.Log((1.0 - missed) / risk), Math.Log(missed / (1.0 - risk)));
        return (pairs.Count < least ? Verdict.Open : ratio >= high ? Verdict.Better : ratio <= low ? Verdict.NotBetter : Verdict.Open, ratio);
    }

    /// <summary>The 95 % interval of the mean of pairs whose number was fixed beforehand (Student's t).</summary>
    public static (double Low, double High) Interval(IReadOnlyList<double> pairs)
    {
        if (pairs.Count < 2) return (double.NegativeInfinity, double.PositiveInfinity);
        var half = Student95(pairs.Count - 1) * Math.Sqrt(Variance(pairs) / pairs.Count);
        return (Mean(pairs) - half, Mean(pairs) + half);
    }

    /// <summary>The two-sided 95 % point of Student's t (Cornish-Fisher; within 0.01 from 5 degrees of freedom, the table below it).</summary>
    public static double Student95(int freedom)
    {
        double[] small = [12.706, 4.303, 3.182, 2.776];
        if (freedom <= small.Length) return small[Math.Max(1, freedom) - 1];
        const double z = 1.959964;
        double n = freedom, z3 = z * z * z, z5 = z3 * z * z, z7 = z5 * z * z;
        return z + (z3 + z) / (4 * n) + (5 * z5 + 16 * z3 + 3 * z) / (96 * n * n) + (3 * z7 + 19 * z5 + 17 * z3 - 15 * z) / (384 * n * n * n);
    }

    /// <summary>
    /// What each setting is worth, from games between two versions on either side of the current one: least squares of the pair scores on the
    /// settings' differences (each in shares of its range), with a small ridge. <c>Doubt</c> is the standard error.
    /// </summary>
    public static (double[] Worth, double[] Doubt) Slopes(IReadOnlyList<double[]> differences, IReadOnlyList<double> scores)
    {
        var k = differences.Count == 0 ? 0 : differences[0].Length;
        var a = new double[k, k];
        var b = new double[k];
        for (var i = 0; i < differences.Count; i++)
            for (var r = 0; r < k; r++)
            {
                b[r] += differences[i][r] * scores[i];
                for (var c = 0; c < k; c++) a[r, c] += differences[i][r] * differences[i][c];
            }
        for (var r = 0; r < k; r++) a[r, r] += 1e-3 * a[r, r] + 1e-9;
        var inverse = Invert(a);
        var worth = new double[k];
        for (var r = 0; r < k; r++) for (var c = 0; c < k; c++) worth[r] += inverse[r, c] * b[c];
        var left = 0.0;
        for (var i = 0; i < differences.Count; i++)
        {
            var said = 0.0;
            for (var r = 0; r < k; r++) said += worth[r] * differences[i][r];
            left += (scores[i] - said) * (scores[i] - said);
        }
        var noise = Math.Max(LeastDeviation * LeastDeviation, left / Math.Max(1, differences.Count - k));
        return (worth, Enumerable.Range(0, k).Select(r => Math.Sqrt(noise * inverse[r, r])).ToArray());
    }

    private static double[,] Invert(double[,] source)
    {
        var n = source.GetLength(0);
        var a = (double[,])source.Clone();
        var inverse = new double[n, n];
        for (var i = 0; i < n; i++) inverse[i, i] = 1.0;
        for (var column = 0; column < n; column++)
        {
            var pivot = Enumerable.Range(column, n - column).MaxBy(r => Math.Abs(a[r, column]));
            for (var c = 0; c < n; c++)
            {
                (a[column, c], a[pivot, c]) = (a[pivot, c], a[column, c]);
                (inverse[column, c], inverse[pivot, c]) = (inverse[pivot, c], inverse[column, c]);
            }
            var scale = a[column, column];
            for (var c = 0; c < n; c++) { a[column, c] /= scale; inverse[column, c] /= scale; }
            for (var r = 0; r < n; r++)
            {
                if (r == column || a[r, column] is 0.0) continue;
                var share = a[r, column];
                for (var c = 0; c < n; c++) { a[r, c] -= share * a[column, c]; inverse[r, c] -= share * inverse[column, c]; }
            }
        }
        return inverse;
    }
}

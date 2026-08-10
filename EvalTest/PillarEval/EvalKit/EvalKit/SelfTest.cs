namespace EvalKit;

/// <summary>
/// Verification cases for <see cref="Metrics"/>, runnable with <c>evalkit selftest</c>.
/// </summary>
/// <remarks>
/// A test project would be the normal home for these, but keeping them in the executable
/// means the tool can prove its own arithmetic on any machine with no test runner and no
/// packages. Every expected value here was computed by hand first, then checked against the
/// implementation — not read off the implementation and pasted back in, which would only
/// prove the code agrees with itself.
/// </remarks>
public static class SelfTest
{
    private sealed record Case(
        string Name,
        string[] Retrieved,
        string[] Relevant,
        int K,
        double Recall,
        double Precision,
        double Rr,
        double Ndcg);

    private static readonly Case[] Cases =
    [
        // Mixed ordering. DCG = 1/log2(3) + 1/log2(5); IDCG = 1 + 1/log2(3) + 1/log2(4).
        new("worked example", ["D5", "D1", "D9", "D2", "D7"], ["D1", "D2", "D3"], 5,
            Recall: 2.0 / 3, Precision: 0.4, Rr: 0.5, Ndcg: 0.498189257466),

        // Every relevant document found, in the ideal order.
        new("perfect ordering", ["A", "B", "C", "X", "Y"], ["A", "B", "C"], 5,
            Recall: 1.0, Precision: 0.6, Rr: 1.0, Ndcg: 1.0),

        // Nothing relevant retrieved. Everything must be zero, not NaN.
        new("total miss", ["X", "Y"], ["A"], 5,
            Recall: 0.0, Precision: 0.0, Rr: 0.0, Ndcg: 0.0),

        // k cuts below the relevant set: recall must be capped at 2/3, and NDCG must still
        // be 1.0 because the top 2 slots are the best possible use of 2 slots.
        new("k truncates", ["A", "B", "C"], ["A", "B", "C"], 2,
            Recall: 2.0 / 3, Precision: 1.0, Rr: 1.0, Ndcg: 1.0),

        // Retriever returned 1 of 5 requested. Precision must be penalised to 0.2 —
        // dividing by the count actually returned would wrongly score this 1.0.
        new("short result list", ["A"], ["A"], 5,
            Recall: 1.0, Precision: 0.2, Rr: 1.0, Ndcg: 1.0),
    ];

    public static int Run()
    {
        const double Tolerance = 1e-9;
        int failures = 0;

        foreach (var testCase in Cases)
        {
            var relevant = testCase.Relevant.ToHashSet(StringComparer.Ordinal);

            Check(testCase.Name, "recall@k", Metrics.RecallAtK(testCase.Retrieved, relevant, testCase.K), testCase.Recall);
            Check(testCase.Name, "precision@k", Metrics.PrecisionAtK(testCase.Retrieved, relevant, testCase.K), testCase.Precision);
            Check(testCase.Name, "RR@k", Metrics.ReciprocalRankAtK(testCase.Retrieved, relevant, testCase.K), testCase.Rr);
            Check(testCase.Name, "NDCG@k", Metrics.NdcgAtK(testCase.Retrieved, relevant, testCase.K), testCase.Ndcg);
        }

        // RR must respect the cut-off: a hit at rank 4 with k=3 is a miss, not a late find.
        if (Metrics.ReciprocalRankAtK(["X", "Y", "Z", "A"], new HashSet<string> { "A" }, 3) != 0.0)
        {
            Console.WriteLine("  MISMATCH  rr@k should be 0 when the first hit falls outside k");
            failures++;
        }

        // R-precision uses the query's own relevant-set size as the cut-off, so a perfect
        // retriever scores 1.0 regardless of how many relevant documents the query has.
        if (Math.Abs(Metrics.RPrecision(["A", "X", "Y"], new HashSet<string> { "A" }) - 1.0) > Tolerance)
        {
            Console.WriteLine("  MISMATCH  r-precision should be 1.0 for a single relevant document ranked first");
            failures++;
        }

        // Unlabelled queries must return NaN so the aggregator can skip them rather than
        // letting a free 1.0 inflate the mean.
        if (!double.IsNaN(Metrics.RecallAtK(["A"], new HashSet<string>(), 5)))
        {
            Console.WriteLine("  MISMATCH  empty relevant set should yield NaN for recall@k");
            failures++;
        }

        Console.WriteLine();
        Console.WriteLine(failures == 0
            ? $"All {(Cases.Length * 4) + 3} assertions passed."
            : $"{failures} assertion(s) failed.");

        return failures == 0 ? 0 : 1;

        void Check(string caseName, string metric, double actual, double expected)
        {
            bool ok = Math.Abs(actual - expected) < Tolerance;
            if (!ok)
            {
                failures++;
            }

            Console.WriteLine(
                $"  {(ok ? "ok      " : "MISMATCH")}  {caseName,-18} {metric,-12} expected {expected:F9}  got {actual:F9}");
        }
    }
}

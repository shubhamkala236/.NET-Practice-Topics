namespace EvalKit;

/// <summary>
/// Applies every metric to every case and flattens the output into <see cref="ItemResult"/>
/// rows, which is the shape the aggregator and reporter consume.
/// </summary>
public static class RetrievalEvaluator
{
    /// <summary>
    /// Thresholds are per-metric because the metrics are not comparable. A recall of 0.8 is
    /// mediocre; a precision of 0.8 is excellent, because most of what a retriever returns
    /// is expected to be near-misses. One shared threshold across all of them would be
    /// arbitrary for most.
    /// </summary>
    public sealed record Thresholds
    {
        public double Recall { get; init; } = 1.0;
        public double RPrecision { get; init; } = 1.0;
        public double ReciprocalRank { get; init; } = 0.5;
        public double Ndcg { get; init; } = 0.7;
    }

    public static IReadOnlyList<ItemResult> Evaluate(
        IReadOnlyList<RetrievalCase> cases,
        int k,
        Thresholds? thresholds = null)
    {
        thresholds ??= new Thresholds();
        var results = new List<ItemResult>(cases.Count * 5);

        foreach (var item in cases)
        {
            var relevant = item.Relevant.ToHashSet(StringComparer.Ordinal);

            // Unlabelled cases are skipped rather than scored. Emitting nothing keeps them
            // out of the denominator of every mean downstream.
            if (relevant.Count == 0)
            {
                continue;
            }

            int? firstRank = Metrics.FirstRelevantRank(item.Retrieved, relevant);
            var missed = Metrics.MissedDocuments(item.Retrieved, relevant, k);
            int hits = item.Retrieved.Take(k).Count(relevant.Contains);

            results.Add(Row(item, $"recall@{k}",
                Metrics.RecallAtK(item.Retrieved, relevant, k),
                thresholds.Recall,
                missed.Count == 0
                    ? $"{hits}/{relevant.Count} relevant document(s) found."
                    : $"{hits}/{relevant.Count} found. Not in top {k}: {string.Join(", ", missed)}."));

            // Reported but never gated: precision@k has a ceiling of |relevant|/k, so a
            // single-relevant query cannot exceed 0.333 at k=3 even with a perfect
            // retriever. Thresholding it would fail correct behaviour.
            results.Add(Row(item, $"precision@{k}",
                Metrics.PrecisionAtK(item.Retrieved, relevant, k),
                threshold: double.NegativeInfinity,
                $"{hits} of {k} slot(s) relevant. Ceiling for this query is " +
                $"{(double)Math.Min(relevant.Count, k) / k:F3} ({relevant.Count} relevant document(s)). Not gated."));

            // Gated instead of precision@k: the cut-off adapts to how many relevant
            // documents the query actually has, so 1.0 is attainable for every query.
            results.Add(Row(item, "r-precision",
                Metrics.RPrecision(item.Retrieved, relevant),
                thresholds.RPrecision,
                $"Precision at rank {relevant.Count}, the query's own relevant-set size."));

            results.Add(Row(item, $"rr@{k}",
                Metrics.ReciprocalRankAtK(item.Retrieved, relevant, k),
                thresholds.ReciprocalRank,
                firstRank is null
                    ? "No relevant document anywhere in the result list."
                    : firstRank > k
                        ? $"First relevant document at rank {firstRank}, outside the k={k} cut-off."
                        : $"First relevant document at rank {firstRank}."));

            results.Add(Row(item, $"ndcg@{k}",
                Metrics.NdcgAtK(item.Retrieved, relevant, k),
                thresholds.Ndcg,
                $"Ranking quality against the ideal ordering of {Math.Min(relevant.Count, k)} hit(s)."));
        }

        return results;
    }

    private static ItemResult Row(RetrievalCase item, string metric, double score, double threshold, string evidence) =>
        new()
        {
            Id = item.QueryId,
            MetricName = metric,
            Score = score,
            Passed = double.IsNegativeInfinity(threshold) || score >= threshold,
            Evidence = evidence,
        };
}

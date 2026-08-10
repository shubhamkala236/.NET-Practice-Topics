namespace EvalKit;

/// <summary>Per-metric roll-up across all items.</summary>
public sealed record MetricSummary
{
    public required string MetricName { get; init; }
    public required int Count { get; init; }
    public required int Passed { get; init; }
    public required double Mean { get; init; }
    public required double Min { get; init; }
    public required double Median { get; init; }

    public double PassRate => Count == 0 ? 0 : (double)Passed / Count;
}

public static class Aggregator
{
    /// <summary>
    /// Rolls results up per metric.
    /// </summary>
    /// <remarks>
    /// Median and min sit alongside the mean because a mean hides the shape of the
    /// distribution. Twenty queries at 0.95 and five at 0.1 average to 0.78, which reads as
    /// "acceptable" and is actually "five queries are completely broken". The min is the
    /// number that tells you to go and look.
    /// </remarks>
    public static IReadOnlyList<MetricSummary> Summarise(IReadOnlyList<ItemResult> results) =>
        results
            .GroupBy(r => r.MetricName, StringComparer.Ordinal)
            .Select(group =>
            {
                var scores = group.Select(r => r.Score).Where(s => !double.IsNaN(s)).OrderBy(s => s).ToList();
                return new MetricSummary
                {
                    MetricName = group.Key,
                    Count = scores.Count,
                    Passed = group.Count(r => r.Passed),
                    Mean = scores.Count == 0 ? double.NaN : scores.Average(),
                    Min = scores.Count == 0 ? double.NaN : scores[0],
                    Median = scores.Count == 0 ? double.NaN : Median(scores),
                };
            })
            .OrderBy(s => s.MetricName, StringComparer.Ordinal)
            .ToList();

    private static double Median(IReadOnlyList<double> sorted) =>
        sorted.Count % 2 == 1
            ? sorted[sorted.Count / 2]
            : (sorted[(sorted.Count / 2) - 1] + sorted[sorted.Count / 2]) / 2.0;

    /// <summary>
    /// The worst-scoring items for a given metric. This is the actionable output — an
    /// aggregate tells you whether to worry, this tells you where to look.
    /// </summary>
    public static IReadOnlyList<ItemResult> Worst(IReadOnlyList<ItemResult> results, string metricName, int take = 5) =>
        results
            .Where(r => string.Equals(r.MetricName, metricName, StringComparison.Ordinal) && !double.IsNaN(r.Score))
            .OrderBy(r => r.Score)
            .ThenBy(r => r.Id, StringComparer.Ordinal)
            .Take(take)
            .ToList();

    /// <summary>Items that failed at least one metric, worst first.</summary>
    public static IReadOnlyList<IGrouping<string, ItemResult>> FailingItems(IReadOnlyList<ItemResult> results) =>
        results
            .Where(r => !r.Passed)
            .GroupBy(r => r.Id, StringComparer.Ordinal)
            .OrderBy(g => g.Min(r => r.Score))
            .ToList();
}

public static class ConsoleReport
{
    public static void Render(IReadOnlyList<ItemResult> results, int detailLimit = 5)
    {
        var summaries = Aggregator.Summarise(results);

        Console.WriteLine();
        Console.WriteLine($"{"metric",-14} {"mean",>7} {"median",>7} {"min",>7} {"passed",>10}");
        Console.WriteLine(new string('-', 50));

        foreach (var summary in summaries)
        {
            Console.WriteLine(
                $"{summary.MetricName,-14} {summary.Mean,7:F3} {summary.Median,7:F3} {summary.Min,7:F3} " +
                $"{summary.Passed + "/" + summary.Count,>10}");
        }

        var failing = Aggregator.FailingItems(results);
        Console.WriteLine();
        Console.WriteLine($"{failing.Count} quer{(failing.Count == 1 ? "y" : "ies")} failed at least one metric.");

        if (failing.Count == 0)
        {
            return;
        }

        Console.WriteLine();
        foreach (var group in failing.Take(detailLimit))
        {
            Console.WriteLine($"  {group.Key}");
            foreach (var result in group.OrderBy(r => r.Score))
            {
                Console.WriteLine($"    {result.MetricName,-14} {result.Score,6:F3}  {result.Evidence}");
            }

            Console.WriteLine();
        }

        if (failing.Count > detailLimit)
        {
            Console.WriteLine($"  … and {failing.Count - detailLimit} more. Raise --detail to see them.");
        }
    }
}

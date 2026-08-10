using System.Text.Json.Serialization;

namespace EvalKit;

/// <summary>
/// One evaluated query: what the retriever returned, and what it should have returned.
/// </summary>
/// <remarks>
/// Deliberately holds no document text. Retrieval quality is a question about ids and
/// ranks — bringing the content in would tempt the calculator into judging relevance
/// itself, which is the labeller's job, not the metric's.
/// </remarks>
public sealed record RetrievalCase
{
    [JsonPropertyName("queryId")]
    public required string QueryId { get; init; }

    [JsonPropertyName("query")]
    public string Query { get; init; } = string.Empty;

    /// <summary>Document ids in the order the retriever ranked them. Order is load-bearing.</summary>
    [JsonPropertyName("retrieved")]
    public IReadOnlyList<string> Retrieved { get; init; } = [];

    /// <summary>Document ids a human labelled as relevant. Unordered — it is a set.</summary>
    [JsonPropertyName("relevant")]
    public IReadOnlyList<string> Relevant { get; init; } = [];
}

/// <summary>
/// One metric applied to one item. Both halves of the tool emit this shape, which is what
/// lets the aggregator and reporter be written once.
/// </summary>
public sealed record ItemResult
{
    public required string Id { get; init; }

    public required string MetricName { get; init; }

    public required double Score { get; init; }

    public required bool Passed { get; init; }

    /// <summary>Human-readable detail. This is what makes a failing row actionable.</summary>
    public string Evidence { get; init; } = string.Empty;
}

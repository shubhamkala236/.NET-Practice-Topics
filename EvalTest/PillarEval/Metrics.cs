namespace EvalKit;

/// <summary>
/// Ranking metrics for retrieval quality.
/// </summary>
/// <remarks>
/// All four take the same inputs and answer different questions, which is why a single
/// "RAG score" is useless: recall says whether the right document was found at all,
/// precision says how much noise came with it, MRR says whether it was ranked first, and
/// NDCG says whether the whole ordering was sensible. A system can score 1.0 on recall and
/// 0.2 on MRR — that is a reranker problem, not a retriever problem, and only the split
/// tells you which.
/// </remarks>
public static class Metrics
{
    /// <summary>
    /// Of the documents that should have been found, what fraction appeared in the top k.
    /// </summary>
    /// <remarks>
    /// The denominator is the full relevant set, not the number of hits — a query whose
    /// relevant document was never retrieved must score 0, not be quietly excluded.
    /// </remarks>
    public static double RecallAtK(IReadOnlyList<string> retrieved, IReadOnlySet<string> relevant, int k)
    {
        if (relevant.Count == 0)
        {
            // Nothing to find. Scoring this 1.0 would let unlabelled queries inflate the
            // mean, so the caller is expected to skip these; returning NaN makes that loud.
            return double.NaN;
        }

        int hits = TopK(retrieved, k).Count(relevant.Contains);
        return (double)hits / relevant.Count;
    }

    /// <summary>
    /// Of the top k results, what fraction were relevant.
    /// </summary>
    /// <remarks>
    /// Divided by k rather than by the number actually retrieved. If you ask for 5 and the
    /// retriever returns 2, the 3 missing slots are a failure, and dividing by 2 would
    /// reward a retriever for returning almost nothing.
    /// </remarks>
    public static double PrecisionAtK(IReadOnlyList<string> retrieved, IReadOnlySet<string> relevant, int k)
    {
        if (k <= 0)
        {
            return double.NaN;
        }

        int hits = TopK(retrieved, k).Count(relevant.Contains);
        return (double)hits / k;
    }

    /// <summary>
    /// Reciprocal of the rank of the first relevant document within the top k. 0 when none
    /// was retrieved inside the cut-off.
    /// </summary>
    /// <remarks>
    /// Bounded by k on purpose. An unbounded RR contradicts every other metric on the same
    /// row: a relevant document at rank 4 with k=3 gives recall 0, NDCG 0, and RR 0.25,
    /// which reads as "found it, just late" next to three metrics saying "never found it".
    /// The unbounded rank is still reported in the evidence, where it is a diagnostic rather
    /// than a score.
    /// </remarks>
    public static double ReciprocalRankAtK(IReadOnlyList<string> retrieved, IReadOnlySet<string> relevant, int k)
    {
        int limit = Math.Min(k, retrieved.Count);
        for (int i = 0; i < limit; i++)
        {
            if (relevant.Contains(retrieved[i]))
            {
                return 1.0 / (i + 1);
            }
        }

        return 0.0;
    }

    /// <summary>
    /// Precision at rank |relevant| rather than at a fixed k.
    /// </summary>
    /// <remarks>
    /// The metric to gate on when queries have differing numbers of relevant documents.
    /// precision@k has a ceiling of |relevant|/k, so a query with one relevant document can
    /// never score above 0.333 at k=3 no matter how good the retriever is — thresholding
    /// that is meaningless. R-precision sets the cut-off to what the query actually has, so
    /// a perfect retriever scores 1.0 on every query regardless of set size.
    /// </remarks>
    public static double RPrecision(IReadOnlyList<string> retrieved, IReadOnlySet<string> relevant)
    {
        if (relevant.Count == 0)
        {
            return double.NaN;
        }

        int hits = retrieved.Take(relevant.Count).Count(relevant.Contains);
        return (double)hits / relevant.Count;
    }

    /// <summary>
    /// Normalised discounted cumulative gain at k, with binary relevance.
    /// </summary>
    /// <remarks>
    /// DCG sums each hit's gain discounted by log2(rank + 1), so a hit at rank 1 is worth
    /// twice one at rank 3. IDCG is the DCG of the perfect ordering, which is min(|relevant|, k)
    /// hits packed into the top positions — not the number actually retrieved. Normalising
    /// against what you found rather than what existed would score a retriever that missed
    /// half the relevant documents as perfect.
    /// </remarks>
    public static double NdcgAtK(IReadOnlyList<string> retrieved, IReadOnlySet<string> relevant, int k)
    {
        if (relevant.Count == 0 || k <= 0)
        {
            return double.NaN;
        }

        double dcg = 0.0;
        var topK = TopK(retrieved, k).ToList();
        for (int i = 0; i < topK.Count; i++)
        {
            if (relevant.Contains(topK[i]))
            {
                dcg += 1.0 / Math.Log2(i + 2);
            }
        }

        double idcg = 0.0;
        int idealHits = Math.Min(relevant.Count, k);
        for (int i = 0; i < idealHits; i++)
        {
            idcg += 1.0 / Math.Log2(i + 2);
        }

        return idcg == 0.0 ? double.NaN : dcg / idcg;
    }

    /// <summary>
    /// Position of the first relevant hit, 1-based, or null if there was none.
    /// Reported alongside the scores because "rank 7" explains an MRR of 0.14 instantly.
    /// </summary>
    public static int? FirstRelevantRank(IReadOnlyList<string> retrieved, IReadOnlySet<string> relevant)
    {
        for (int i = 0; i < retrieved.Count; i++)
        {
            if (relevant.Contains(retrieved[i]))
            {
                return i + 1;
            }
        }

        return null;
    }

    /// <summary>Relevant documents that never appeared in the top k. The actionable output.</summary>
    public static IReadOnlyList<string> MissedDocuments(
        IReadOnlyList<string> retrieved,
        IReadOnlySet<string> relevant,
        int k)
    {
        var found = TopK(retrieved, k).ToHashSet(StringComparer.Ordinal);
        return relevant.Where(id => !found.Contains(id)).ToList();
    }

    private static IEnumerable<string> TopK(IReadOnlyList<string> retrieved, int k) => retrieved.Take(k);
}

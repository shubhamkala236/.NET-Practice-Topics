using System.Text.Json;

namespace EvalKit;

/// <summary>
/// Loads retrieval cases from JSONL — one JSON object per line.
/// </summary>
/// <remarks>
/// JSONL rather than a JSON array so adding a query is a one-line diff in review, and so a
/// malformed line can be reported by line number instead of failing the whole file with a
/// character offset nobody can locate.
/// </remarks>
public static class Dataset
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    public static IReadOnlyList<RetrievalCase> LoadRetrieval(string path)
    {
        if (!File.Exists(path))
        {
            throw new FileNotFoundException($"Dataset not found: {path}", path);
        }

        var cases = new List<RetrievalCase>();
        int lineNumber = 0;

        foreach (var line in File.ReadLines(path))
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith("//", StringComparison.Ordinal))
            {
                continue;
            }

            try
            {
                cases.Add(JsonSerializer.Deserialize<RetrievalCase>(line, Options)
                    ?? throw new JsonException("Line deserialised to null."));
            }
            catch (JsonException ex)
            {
                throw new InvalidDataException(
                    $"{Path.GetFileName(path)}:{lineNumber} — {ex.Message}", ex);
            }
        }

        return cases;
    }

    /// <summary>
    /// Structural checks that must pass before any metric is computed.
    /// </summary>
    /// <remarks>
    /// Every rule here exists because the failure it catches produces a plausible-looking
    /// wrong number rather than a crash. A duplicate query id silently double-weights one
    /// query in the mean; a relevant document that was never in the corpus makes recall
    /// unreachable and looks like a retriever regression.
    /// </remarks>
    public static Validation Validate(IReadOnlyList<RetrievalCase> cases)
    {
        var errors = new List<string>();
        var warnings = new List<string>();

        foreach (var group in cases.GroupBy(c => c.QueryId, StringComparer.Ordinal).Where(g => g.Count() > 1))
        {
            errors.Add($"Duplicate queryId '{group.Key}' appears {group.Count()} times; it would be counted twice in every mean.");
        }

        foreach (var item in cases)
        {
            if (string.IsNullOrWhiteSpace(item.QueryId))
            {
                errors.Add("A case has an empty queryId.");
            }

            if (item.Relevant.Count == 0)
            {
                warnings.Add($"[{item.QueryId}] has no relevant documents labelled; it will be skipped, not scored 1.0.");
            }

            if (item.Retrieved.Count == 0)
            {
                warnings.Add($"[{item.QueryId}] retrieved nothing. Check the retriever ran before reading this score.");
            }

            var duplicates = item.Retrieved
                .GroupBy(d => d, StringComparer.Ordinal)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (duplicates.Count > 0)
            {
                warnings.Add($"[{item.QueryId}] retrieved the same document more than once: {string.Join(", ", duplicates)}. " +
                             "Duplicates occupy ranks and depress precision.");
            }

            var relevantDuplicates = item.Relevant
                .GroupBy(d => d, StringComparer.Ordinal)
                .Where(g => g.Count() > 1)
                .Select(g => g.Key)
                .ToList();

            if (relevantDuplicates.Count > 0)
            {
                errors.Add($"[{item.QueryId}] lists a relevant document twice: {string.Join(", ", relevantDuplicates)}. " +
                           "The relevant set is a set; a repeat inflates the recall denominator.");
            }
        }

        return new Validation(errors, warnings);
    }
}

public sealed record Validation(IReadOnlyList<string> Errors, IReadOnlyList<string> Warnings)
{
    public bool IsValid => Errors.Count == 0;
}

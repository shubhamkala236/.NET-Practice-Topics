namespace EvalKit;

public static class Program
{
    public static int Main(string[] args)
    {
        var command = args.Length > 0 ? args[0] : "help";
        var options = ParseOptions(args.Skip(1));

        try
        {
            return command switch
            {
                "selftest" => SelfTest.Run(),
                "metrics" => RunMetrics(options),
                _ => Help(),
            };
        }
        catch (Exception ex) when (ex is FileNotFoundException or InvalidDataException)
        {
            Console.Error.WriteLine($"error: {ex.Message}");
            return 3;
        }
    }

    private static int RunMetrics(Dictionary<string, string> options)
    {
        var path = options.GetValueOrDefault("dataset", "data/retrieval.jsonl");
        int k = int.Parse(options.GetValueOrDefault("k", "3"));
        int detail = int.Parse(options.GetValueOrDefault("detail", "5"));

        var cases = Dataset.LoadRetrieval(path);
        var validation = Dataset.Validate(cases);

        foreach (var warning in validation.Warnings)
        {
            Console.WriteLine($"warn   {warning}");
        }

        if (!validation.IsValid)
        {
            foreach (var error in validation.Errors)
            {
                Console.Error.WriteLine($"ERROR  {error}");
            }

            Console.Error.WriteLine("Refusing to compute metrics on an invalid dataset.");
            return 3;
        }

        Console.WriteLine($"{cases.Count} quer{(cases.Count == 1 ? "y" : "ies")} from {path}, k={k}");

        var results = RetrievalEvaluator.Evaluate(cases, k);
        ConsoleReport.Render(results, detail);

        // Exit non-zero when anything failed, so this can gate a pipeline.
        return results.Any(r => !r.Passed) ? 1 : 0;
    }

    private static int Help()
    {
        Console.WriteLine(
            """
            evalkit — retrieval metrics and agent trace assertions.

              evalkit selftest                     Verify the metric arithmetic
              evalkit metrics [options]            Score a retrieval dataset

            Options:
              --dataset <path>   JSONL file          (default data/retrieval.jsonl)
              --k <n>            Cut-off rank        (default 3)
              --detail <n>       Failing queries shown in full (default 5)

            Exit codes: 0 all passed, 1 failures present, 3 bad input.
            """);
        return 0;
    }

    private static Dictionary<string, string> ParseOptions(IEnumerable<string> args)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? pending = null;

        foreach (var arg in args)
        {
            if (arg.StartsWith("--", StringComparison.Ordinal))
            {
                if (pending is not null)
                {
                    result[pending] = "true";
                }

                pending = arg[2..];
            }
            else if (pending is not null)
            {
                result[pending] = arg;
                pending = null;
            }
        }

        if (pending is not null)
        {
            result[pending] = "true";
        }

        return result;
    }
}

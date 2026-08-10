# evalkit

A small .NET tool for evaluating retrieval quality and agent traces. No NuGet packages —
everything is `System.*`, so it builds and runs anywhere the .NET 10 SDK is installed.

```bash
dotnet run -- selftest
dotnet run -- metrics --dataset data/retrieval.jsonl --k 3
```

Exit codes: `0` all passed, `1` failures present, `3` bad input. The non-zero exit on failure
is what lets this gate a CI pipeline.

---

## What it computes

| Metric | Question it answers | Gated |
| --- | --- | --- |
| `recall@k` | Was the right document found at all? | yes |
| `precision@k` | How much noise came back with it? | **no** — see below |
| `r-precision` | Precision at the query's own relevant-set size | yes |
| `rr@k` | Was it ranked near the top? | yes |
| `ndcg@k` | Was the whole ordering sensible? | yes |

Four metrics rather than one score because they fail independently. A system can score 1.0 on
recall and 0.33 on `rr@k` — that is a reranker problem, not a retriever problem, and only the
split tells you which. Collapsing them into one "RAG score" destroys the diagnostic.

---

## Two bugs this found in its own first run

Both were caught by running the tool against a ten-query sample, not by reading the code.

### precision@k was unachievable for most of the dataset

Eight of ten sample queries have exactly one relevant document. At `k=3`, the ceiling on
`precision@k` is `|relevant| / k` = 0.333 — a **perfect** retriever scores 0.333, and a
threshold of 0.4 fails it. The metric was right; gating on it was wrong.

Fix: `precision@k` is still reported (with its per-query ceiling shown in the evidence) but
never gated. **R-precision** is gated instead, because its cut-off adapts to how many relevant
documents each query actually has, so 1.0 is attainable for every query.

### RR ignored the cut-off and contradicted every other metric

Query `q07` has its relevant document at rank 4 with `k=3`. Before the fix: `recall@3 = 0`,
`ndcg@3 = 0`, `rr = 0.25`. Three metrics said "never found"; one said "found, just late". A
dashboard built on the wrong one would have reported the retriever as working.

Fix: `ReciprocalRankAtK` returns 0 when the first hit falls outside k. The unbounded rank is
still surfaced in the evidence string — *"first relevant document at rank 4, outside the k=3
cut-off"* — where it is a diagnostic rather than a score.

Failing queries went from 9/10 to 5/10, and the remaining five are real retrieval failures.

---

## Other decisions worth defending

**`precision@k` divides by k, not by the number retrieved.** If you ask for 5 and get 1, the
four empty slots are a failure. Dividing by 1 would score an almost-empty result as perfect.

**IDCG uses `min(|relevant|, k)`, not the number of hits found.** Normalising against what you
retrieved instead of what exists means a retriever that misses half the relevant documents
still scores 1.0. This is the most common NDCG implementation bug.

**An empty relevant set returns `NaN` and the case is skipped, not scored 1.0.** Unlabelled
queries would otherwise hand out free perfect scores and inflate every mean.

**The summary reports median and min alongside the mean.** On the sample data recall has a mean
of 0.650 and a median of 1.000 — most queries are perfect and three are total misses. The mean
alone reads as "mediocre retriever"; the truth is "fine, except it completely whiffs on three
query types". The min is the number that tells you to go and look.

**Validation refuses to run on a bad dataset.** Every rule exists because the failure it catches
produces a plausible wrong number rather than a crash: a duplicate `queryId` silently
double-weights one query in every mean; a repeated entry in `relevant` inflates the recall
denominator.

---

## Layout

```
EvalKit.csproj
Models.cs               RetrievalCase, ItemResult
Metrics.cs              the five metrics plus diagnostics
RetrievalEvaluator.cs   applies metrics, attaches thresholds and evidence
Dataset.cs              JSONL loader and validation
Report.cs               aggregation and console output
SelfTest.cs             23 assertions, hand-computed expected values
Program.cs              CLI
data/retrieval.jsonl    10-query sample with deliberate failures
```

Every expected value in `SelfTest.cs` was computed by hand first, then checked against the
implementation — not read off the implementation and pasted back, which would only prove the
code agrees with itself.

---

## Not built yet

The `assert` command — the trace assertion engine. Same pipeline, different middle stage: reads
agent traces as JSONL and applies rules for expected tool calls, tool ordering, hallucinated
tool names, duplicate calls, budget, and recovery after a failed call. Both halves emit
`ItemResult`, so the aggregator and reporter are already shared.

# Running and interpreting benchmarks

## Run commands

```bash
# All benchmarks
dotnet run --project src/Benchmarks.Async -c Release

# Single class
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*ClassName*"

# Multiple filters (OR)
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*Foo* *Bar*"

# Quick dev run (~3 s per benchmark)
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*Foo*" --job short

# Export for further analysis
dotnet run --project src/Benchmarks.Async -c Release -- --exporters json html markdown
```

Results land in `BenchmarkDotNet.Artifacts/results/`.

---

## Reading the output table

| Column | Meaning |
|---|---|
| **Mean** | Average time per operation (ns / μs / ms) |
| **Error** | Half the 99.9% confidence interval — lower = more reliable |
| **StdDev** | Standard deviation — high value means noisy environment |
| **Ratio** | Speed relative to baseline (`1.00` = same; `0.50` = 2× faster) |
| **Allocated** | Managed bytes allocated per operation |
| **Gen 0/1/2** | GC collections per 1000 operations |

If `Error > 5% of Mean`, results are noisy — try `[LongRunJob]`, close background apps, or pin to a CPU core with `--affinity`.

---

## Interpreting common patterns

| Pattern | Likely cause | Next step |
|---|---|---|
| `Ratio >> 1.0` | Candidate is slower | Check `Allocated` — excess allocation usually explains it |
| `Allocated = 0` | Allocation-free hot path | Ideal for throughput-sensitive code |
| `Gen0` is high | Frequent short-lived allocations | Look for closures, LINQ, boxing, or `string` concat |
| `StdDev` is large | Background noise or GC | Re-run on quiet machine; use `[LongRunJob]` |
| `Mean ≈ 0 ns` | Dead-code elimination | Benchmark returns `void` or JIT eliminated the body |

---

## Common mistakes quick-reference

| Mistake | Symptom | Fix |
|---|---|---|
| `void` return | Mean ≈ 0 ns | Return `T` or use `Consumer` |
| `new` in `[Benchmark]` | Allocated is inflated | Move to `[GlobalSetup]` |
| No baseline | No Ratio column | Add `Baseline = true` |
| `[DryJob]` committed | Unstable (1 iteration) | Use `[SimpleJob]` |
| `[Params]` with 5+ values | Multi-hour runs | Limit to 2–3 values |
| String literals as inputs | No allocation shown | Use stored `string` fields |
| No JIT warm-up in setup | First iteration inflated | Call method once in `[GlobalSetup]` |

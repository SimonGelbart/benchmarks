# Benchmark Review: BadBenchmarks (with skill — iteration 2)

**4 issues — 2 Critical, 1 High, 1 Medium.**

## Issue 1: `void` return on both methods — CRITICAL

Both `LinqSum()` and `ManualSum()` return `void` and discard results. The JIT can eliminate the entire method body, producing ~0 ns measurements.

**Fix:** Return `int` from both methods.

## Issue 2: Field initializer instead of `[GlobalSetup]` — CRITICAL

```csharp
private List<int> _numbers = Enumerable.Range(0, 1000).ToList();
```

Field initializers run once at class instantiation and do **not** re-run per `[Params]` combination. Setup logic must go in `[GlobalSetup]`.

**Fix:**
```csharp
private List<int> _numbers = null!;

[GlobalSetup]
public void Setup() => _numbers = Enumerable.Range(0, 1000).ToList();
```

## Issue 3: No baseline designated — HIGH

No `Baseline = true` → no `Ratio` column. Can't see relative performance.

**Fix:** `[Benchmark(Baseline = true)]` on `ManualSum`.

## Issue 4: Missing `[MemoryDiagnoser]` — MEDIUM

LINQ allocates an enumerator + closure — without `[MemoryDiagnoser]` this is invisible.

**Fix:** Add `[MemoryDiagnoser]` to the class.

## Corrected class

```csharp
using BenchmarkDotNet.Attributes;

[MemoryDiagnoser]
[SimpleJob]
public class BadBenchmarks
{
    private List<int> _numbers = null!;

    [GlobalSetup]
    public void Setup()
    {
        _numbers = Enumerable.Range(0, 1000).ToList();
        _ = ManualSum();
        _ = LinqSum();
    }

    [Benchmark(Baseline = true)]
    public int ManualSum()
    {
        int sum = 0;
        foreach (var n in _numbers)
            if (n % 2 == 0) sum += n;
        return sum;
    }

    [Benchmark]
    public int LinqSum() => _numbers.Where(x => x % 2 == 0).Sum();
}
```

## Summary

| # | Issue | Severity |
|---|---|---|
| 1 | `void` return — dead-code elimination | Critical |
| 2 | Field initializer instead of `[GlobalSetup]` | Critical |
| 3 | No `Baseline = true` | High |
| 4 | Missing `[MemoryDiagnoser]` | Medium |

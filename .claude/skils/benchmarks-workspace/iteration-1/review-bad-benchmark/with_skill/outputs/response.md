# Benchmark Review: BadBenchmarks (with skill)

**4 issues found — 2 Critical, 1 High, 1 Medium.**

## Issue 1 — Both methods return `void` (dead-code elimination)
**Severity: CRITICAL**

Both `LinqSum` and `ManualSum` discard their result. The JIT may detect the return value is never observed and eliminate the entire method body — producing a measured time of ~0 ns that reflects no real work.

**Fix:** Return the computed value.
```csharp
[Benchmark]
public int LinqSum() => _numbers.Where(x => x % 2 == 0).Sum();

[Benchmark]
public int ManualSum()
{
    int sum = 0;
    foreach (var n in _numbers)
        if (n % 2 == 0) sum += n;
    return sum;
}
```

## Issue 2 — LINQ allocation inside `[Benchmark]` body
**Severity: CRITICAL**

`_numbers.Where(x => x % 2 == 0)` constructs a new `IEnumerable<int>` wrapper and captures the lambda into a closure on every invocation. The `Allocated` column reflects LINQ infrastructure overhead rather than the core logic. If the intent is to compare filtering strategies, move the filtered list to `[GlobalSetup]`.

**Fix:**
```csharp
[GlobalSetup]
public void Setup()
{
    _numbers = Enumerable.Range(0, 1000).ToList();
}
```

Change `LinqSum` to call `.Sum()` on the pre-filtered field, or keep the full pipeline in the body if pipeline cost is what you want to measure — but document it.

## Issue 3 — No baseline declared
**Severity: HIGH**

With two `[Benchmark]` methods and neither having `Baseline = true`, the `Ratio` column is omitted. Ratio is the clearest indicator of relative performance.

**Fix:**
```csharp
[Benchmark(Baseline = true)]
public int ManualSum() { ... }
```

## Issue 4 — Missing `[MemoryDiagnoser]`
**Severity: MEDIUM**

No `[MemoryDiagnoser]` means no `Allocated` column or GC counts — critical information for a LINQ-vs-loop comparison.

**Fix:** Add `[MemoryDiagnoser]` to the class.

---

## Corrected benchmark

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

| # | Issue | Severity | Fix |
|---|---|---|---|
| 1 | `void` returns — dead-code elimination risk | CRITICAL | Return `int` |
| 2 | LINQ pipeline allocated inside `[Benchmark]` | CRITICAL | Move to `[GlobalSetup]` |
| 3 | No `Baseline = true` — no Ratio column | HIGH | Add `Baseline = true` |
| 4 | Missing `[MemoryDiagnoser]` | MEDIUM | Add attribute |

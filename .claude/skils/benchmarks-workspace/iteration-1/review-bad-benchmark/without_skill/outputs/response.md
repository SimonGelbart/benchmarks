# Benchmark Review: BadBenchmarks (baseline — no skill)

**4 issues found.**

## Issue 1 — `void` Return Type Allows Dead-Code Elimination (Critical)

Both methods return `void` and never expose their computed result. The JIT may eliminate the computation entirely, measuring near-zero work.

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

## Issue 2 — Field Initialized Outside `[GlobalSetup]` (Moderate)

`_numbers` is initialized at the field declaration site. Field initializers can run at unexpected times during BenchmarkDotNet's reflection-based instance creation, and they prevent clean use of `[Params]`.

**Fix:**
```csharp
private List<int> _numbers;

[GlobalSetup]
public void Setup()
{
    _numbers = Enumerable.Range(0, 1000).ToList();
}
```

## Issue 3 — Missing `[MemoryDiagnoser]` (Minor)

Without `[MemoryDiagnoser]`, allocation differences between the LINQ and manual paths are invisible.

**Fix:** Add `[MemoryDiagnoser]` to the class.

## Issue 4 — LINQ Allocation Conflates Two Costs (Informational)

`LinqSum` allocates (a `Where` enumerator), while `ManualSum` is allocation-free. This is valid to compare but the allocation overhead will be folded into timing — document this as intentional.

---

## Issue Summary

| # | Issue | Severity |
|---|---|---|
| 1 | `void` return allows JIT dead-code elimination | Critical |
| 2 | `_numbers` initialized in field declaration instead of `[GlobalSetup]` | Moderate |
| 3 | Missing `[MemoryDiagnoser]` | Minor |
| 4 | LINQ allocation conflates allocation cost with compute cost | Informational |

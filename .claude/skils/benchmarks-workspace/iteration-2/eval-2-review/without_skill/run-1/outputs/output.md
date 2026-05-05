## Review

### Issue 1: `_numbers` initialized in a field declaration instead of `[GlobalSetup]`
**Severity: Medium**

Field initializers run once at class construction time, outside BenchmarkDotNet's controlled harness. Per project conventions: setup logic belongs in `[GlobalSetup]` methods, not constructors/field initializers.

**Fix:**
```csharp
private List<int> _numbers = null!;

[GlobalSetup]
public void Setup()
{
    _numbers = Enumerable.Range(0, 1000).ToList();
}
```

### Issue 2: `void` return type — dead-code elimination risk
**Severity: High**

Both methods compute a value and discard it. The JIT may eliminate the entire computation. `LinqSum` in particular: `Where` + `Sum` produces an `int` assigned to a local then discarded.

**Fix:** Return the computed value:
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

### Issue 3: Missing `[MemoryDiagnoser]`
**Severity: Low-to-Medium**

Project convention requires `[MemoryDiagnoser]`. `LinqSum` allocates (Where enumerator + LINQ state machine) — without it this is invisible.

**Fix:** Add `[MemoryDiagnoser]` to the class.

### Issue 4: `Where(...).Sum()` vs `Sum(predicate)`
**Severity: Minor**

`Where(x => x % 2 == 0).Sum()` allocates an intermediate `WhereListIterator<int>`. The single-pass overload avoids it. If intent is to benchmark idiomatic LINQ, this is fine but should be documented.

### Issue 5: Nullable annotation after fix #1
**Severity: Low**

With nullable enabled, after moving to `[GlobalSetup]`, annotate with `= null!`.

### Summary

| # | Issue | Severity |
|---|---|---|
| 1 | Field init instead of `[GlobalSetup]` | Medium |
| 2 | `void` return — dead-code elimination | High |
| 3 | Missing `[MemoryDiagnoser]` | Medium |
| 4 | `Where().Sum()` vs single-pass | Minor |
| 5 | `null!` suppression needed | Low |

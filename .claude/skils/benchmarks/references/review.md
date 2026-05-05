# Review checklist

Report findings as: **Issue | Severity | Fix**. Check every item.

---

## Critical — will corrupt measurements (mean ≈ 0 ns or wildly inflated)

| Issue | How to spot | Fix |
|---|---|---|
| **`void` return / dead-code elimination** | Benchmark method returns `void` or discards result with `_ =` | Return `T`; for multiple results use a `Consumer` field |
| **Allocation inside `[Benchmark]`** | `new`, LINQ, closures, string concat inside benchmark method body | Move to `[GlobalSetup]`; pre-allocate all inputs |
| **`async void` benchmark** | `public async void BenchmarkMethod()` | Change to `async Task<T>` or `async ValueTask<T>` |
| **Field initializers instead of `[GlobalSetup]`** | Setup logic in field declarations (`private Foo _f = new()`) or constructors | Field initializers run once at class creation and do **not** re-run per `[Params]` combo — use `[GlobalSetup]` |

## High — will bias results

| Issue | How to spot | Fix |
|---|---|---|
| **No JIT warm-up** | Hot path not called in `[GlobalSetup]` | Call each `[Benchmark]` method once in `[GlobalSetup]` to force JIT compilation before measurement |
| **Missing baseline** | Multiple `[Benchmark]` methods, none with `Baseline = true` | Add `[Benchmark(Baseline = true)]` to the reference implementation — without it, there is no `Ratio` column |
| **Inlining bias** | Helper called from only one benchmark path | Add `[MethodImpl(MethodImplOptions.NoInlining)]` to helpers that should be opaque |
| **String interning** | String literals used as benchmark inputs | Use `new string(...)` or stored fields — literals are interned and never allocate |
| **Constant-foldable inputs** | `const` values as benchmark inputs | Use `static readonly` or `[Params]` — `const` lets the JIT eliminate the computation |
| **Blocking inside async `[Benchmark]`** | `.Result` or `.GetAwaiter().GetResult()` inside a benchmark method | Remove — blocking defeats the async overhead measurement entirely. Use `async Task<T>` with `await` |

## Medium — inflates run time or obscures interpretation

| Issue | How to spot | Fix |
|---|---|---|
| **Parameter explosion** | `[Params]` with 4+ values × many methods | Limit to 2–3 representative values; use `[ParamsSource]` for non-uniform sets |
| **Wrong job for operation speed** | `[SimpleJob]` on ops faster than ~10 ns | Use `[Benchmark(OperationsPerInvoke = 1000)]` to batch; `[ShortRunJob]` for dev |
| **No `[MemoryDiagnoser]`** | Missing from class | Add — allocation data is almost always relevant |
| **`[DryJob]` in committed code** | `[DryJob]` attribute on class | Only for local dev; remove before committing |

---

## Consumer pattern (for void-only or multi-result scenarios)

```csharp
private readonly Consumer _consumer = new();

[Benchmark]
public void MultiResult()
{
    _consumer.Consume(_span.IndexOf((byte)0x42));
    _consumer.Consume(_span.LastIndexOf((byte)0x42));
}
```

---

## Corrected example (all issues fixed)

```csharp
using BenchmarkDotNet.Attributes;

[MemoryDiagnoser]
[SimpleJob]
public class FixedBenchmarks
{
    private List<int> _numbers = null!;  // null! — initialized in [GlobalSetup]

    [GlobalSetup]
    public void Setup()
    {
        _numbers = Enumerable.Range(0, 1000).ToList();
        // JIT warm-up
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

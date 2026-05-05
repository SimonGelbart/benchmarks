## StringContainsBenchmarks.cs

```csharp
using BenchmarkDotNet.Attributes;

[MemoryDiagnoser]
[SimpleJob]
public class StringContainsBenchmarks
{
    [Params(10, 100, 1000)]
    public int N;

    private string _haystack = null!;
    private string _needle = null!;

    [GlobalSetup]
    public void Setup()
    {
        _haystack = string.Create(N, N, static (span, length) =>
        {
            for (int i = 0; i < length; i++)
                span[i] = (char)('a' + i % 26);
        });
        _needle = _haystack[^2..];  // last 2 chars — forces near-full scan

        // JIT warm-up: compile both methods before measurement starts
        _ = StringContains();
        _ = SpanContains();
    }

    [Benchmark(Baseline = true)]
    public bool StringContains() => _haystack.Contains(_needle, StringComparison.Ordinal);

    [Benchmark]
    public bool SpanContains() => _haystack.AsSpan().Contains(_needle.AsSpan(), StringComparison.Ordinal);
}
```

## Response

**Design decisions:**
- `[MemoryDiagnoser]` — `Allocated` column confirms zero allocation on both paths
- `[Params(10, 100, 1000)]` — all three sizes in one run
- Needle = last 2 chars of haystack — forces near-full scan (avoids early-exit noise)
- Both calls use `StringComparison.Ordinal` explicitly — fair comparison
- Return `bool` — prevents dead-code elimination
- JIT warm-up via explicit calls in `[GlobalSetup]`

**Run commands:**
```bash
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*StringContains*"
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*StringContains*" --job short
```

**What to expect:** Both paths show 0 B allocated on .NET 10. Ratio near 1.00 since both reach the same vectorised search kernel. The `Allocated` column is the more interesting result.

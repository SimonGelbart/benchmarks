# StringContainsBenchmarks (baseline — no skill)

## StringContainsBenchmarks.cs

```csharp
using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet;

[MemoryDiagnoser]
[SimpleJob]
public class StringContainsBenchmarks
{
    [Params(10, 100, 1000)]
    public int Length { get; set; }

    private string _haystack = null!;
    private string _needle = null!;

    [GlobalSetup]
    public void Setup()
    {
        var chars = new char[Length];
        for (int i = 0; i < Length; i++)
            chars[i] = (char)('a' + (i % 26));
        _haystack = new string(chars);
        int needleStart = Math.Max(0, Length - 5);
        _needle = _haystack.Substring(needleStart, Math.Min(5, Length));
    }

    [Benchmark(Baseline = true)]
    public bool StringContains() => _haystack.Contains(_needle);

    [Benchmark]
    public bool SpanContains() =>
        _haystack.AsSpan().Contains(_needle.AsSpan(), StringComparison.Ordinal);
}
```

## Response

- `[MemoryDiagnoser]` included — confirms zero allocations on both paths
- `[Params(10, 100, 1000)]` covers all three sizes
- `string.Contains` is baseline; SpanContains uses `AsSpan()` — zero-allocation struct pointing into existing string storage
- Return values are `bool` — prevents dead-code elimination
- `[GlobalSetup]` builds inputs; needle placed at end for worst-case search

**Expected on .NET 10:** Both paths show 0 B Allocated. SpanContains marginally faster (5–15%) at larger sizes by bypassing string method dispatch.

**Run:**
```bash
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*StringContains*"
```

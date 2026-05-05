using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Span;

// Substring allocates a new string proportional to slice length; AsSpan().Slice is zero-allocation.
// Both benchmarks return the first char of the slice so the JIT cannot eliminate the read.
// The Allocated column is the key output: Substring ~N bytes, AsSpan 0 B at every size.
[MemoryDiagnoser]
[SimpleJob]
public class SubstringVsSpanBenchmarks
{
    [Params(50, 500, 5_000)]
    public int Length { get; set; }

    private string _source = null!;

    [GlobalSetup]
    public void Setup()
    {
        _source = string.Create(20_000, 0, static (span, _) =>
        {
            for (int i = 0; i < span.Length; i++)
                span[i] = (char)('a' + i % 26);
        });
        _ = Substring();
        _ = AsSpanSlice();
    }

    // Allocates a new string of `Length` chars on every call
    [Benchmark(Baseline = true)]
    public char Substring() => _source.Substring(100, Length)[0];

    // Zero-allocation: returns a ReadOnlySpan<char> window into the original string
    [Benchmark]
    public char AsSpanSlice() => _source.AsSpan(100, Length)[0];
}

using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.StringOps;

// string.Split produces one string object per field — allocation scales with field count.
// ReadOnlySpan<char>.Split returns a stack-allocated range enumerator; int.Parse(span) reads
// each field in-place: zero heap allocations for the split+parse pipeline.
[MemoryDiagnoser]
[SimpleJob]
public class SplitAndParseBenchmarks
{
    private string _csvLine = null!;

    [GlobalSetup]
    public void Setup()
    {
        _csvLine = string.Join(",", Enumerable.Range(100_000, 20));
        _ = Split_SumInts();
        _ = SpanSplit_SumInts();
    }

    [Benchmark(Baseline = true)]
    public int Split_SumInts()
    {
        int sum = 0;
        foreach (var part in _csvLine.Split(','))
            sum += int.Parse(part);
        return sum;
    }

    // int.Parse(ReadOnlySpan<char>) — no intermediate string allocation per field
    [Benchmark]
    public int SpanSplit_SumInts()
    {
        var source = _csvLine.AsSpan();
        int sum = 0;
        foreach (var range in source.Split(','))
            sum += int.Parse(source[range]);
        return sum;
    }
}

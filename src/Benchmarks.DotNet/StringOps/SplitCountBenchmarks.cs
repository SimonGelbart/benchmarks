using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.StringOps;

// string.Split allocates a string[] plus one string per field — even when you only need the count.
// ReadOnlySpan<char>.Split enumerates ranges over the original memory: zero heap allocations.
// Counting fields is the minimal workload to isolate split overhead from per-field processing.
[MemoryDiagnoser]
[SimpleJob]
public class SplitCountBenchmarks
{
    private string _csvLine = null!;

    [GlobalSetup]
    public void Setup()
    {
        _csvLine = string.Join(",", Enumerable.Range(0, 20).Select(i => $"Field{i:D5}"));
        _ = Split_CountFields();
        _ = SpanSplit_CountFields();
    }

    [Benchmark(Baseline = true)]
    public int Split_CountFields() => _csvLine.Split(',').Length;

    // No string[] allocated — range enumerator iterates the original span
    [Benchmark]
    public int SpanSplit_CountFields()
    {
        int count = 0;
        foreach (var _ in _csvLine.AsSpan().Split(','))
            count++;
        return count;
    }
}

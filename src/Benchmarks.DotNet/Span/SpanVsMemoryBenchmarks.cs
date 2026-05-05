using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Span;

// Compares accessing a slice via array.AsSpan() vs Memory<T>.Slice().Span.
// Both are zero-allocation; the question is whether the extra indirection through Memory<T> costs anything.
// Tested across three sizes to confirm the overhead (if any) is constant, not proportional to slice length.
[MemoryDiagnoser]
[SimpleJob]
public class SpanVsMemoryBenchmarks
{
    [Params(100, 1_000, 10_000)]
    public int Length { get; set; }

    private int[] _array = null!;
    private Memory<int> _memory;

    [GlobalSetup]
    public void Setup()
    {
        _array = Enumerable.Range(0, 10_000).ToArray();
        _memory = _array.AsMemory();
        _ = Sum_ArrayAsSpan();
        _ = Sum_MemoryDotSpan();
    }

    [Benchmark(Baseline = true)]
    public int Sum_ArrayAsSpan()
    {
        int sum = 0;
        foreach (var x in _array.AsSpan(0, Length))
            sum += x;
        return sum;
    }

    [Benchmark]
    public int Sum_MemoryDotSpan()
    {
        int sum = 0;
        foreach (var x in _memory.Slice(0, Length).Span)
            sum += x;
        return sum;
    }
}

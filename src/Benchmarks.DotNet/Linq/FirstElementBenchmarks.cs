using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Linq;

// First() and ElementAt(0) go through the LINQ pipeline; the indexer is a direct memory read.
[MemoryDiagnoser]
[SimpleJob]
public class FirstElementBenchmarks
{
    private List<int> _list = null!;

    [GlobalSetup]
    public void Setup()
    {
        _list = [.. Enumerable.Range(0, 10_000)];
        _ = LinqFirst();
        _ = LinqElementAtZero();
        _ = IndexerZero();
    }

    [Benchmark(Baseline = true)]
    public int LinqFirst() => _list.First();

    [Benchmark]
    public int LinqElementAtZero() => _list.ElementAt(0);

    [Benchmark]
    public int IndexerZero() => _list[0];
}

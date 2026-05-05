using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Linq;

// Last() scans the entire list; [^1] and [Count-1] are O(1) index operations.
[MemoryDiagnoser]
[SimpleJob]
public class LastElementBenchmarks
{
    private List<int> _list = null!;

    [GlobalSetup]
    public void Setup()
    {
        _list = Enumerable.Range(0, 10_000).ToList();
        _ = LinqLast();
        _ = IndexFromEnd();
        _ = CountMinusOne();
    }

    [Benchmark(Baseline = true)]
    public int LinqLast() => _list.Last();

    [Benchmark]
    public int IndexFromEnd() => _list[^1];

    [Benchmark]
    public int CountMinusOne() => _list[_list.Count - 1];
}

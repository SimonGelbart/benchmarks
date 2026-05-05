using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Linq;

// Where().First() materialises an intermediate IEnumerable state machine before searching.
// First(predicate) combines the filter and the search in a single pass.
[MemoryDiagnoser]
[SimpleJob]
public class PredicateFirstBenchmarks
{
    private List<int> _list = null!;

    [GlobalSetup]
    public void Setup()
    {
        _list = Enumerable.Range(0, 10_000).ToList();
        _ = WhereFirst();
        _ = FirstWithPredicate();
    }

    [Benchmark(Baseline = true)]
    public int WhereFirst() => _list.Where(x => x > 5_000).First();

    [Benchmark]
    public int FirstWithPredicate() => _list.First(x => x > 5_000);
}

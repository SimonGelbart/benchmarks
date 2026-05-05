using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Linq;

// LINQ Count() on List<T> hits the ICollection<T> fast path — it reads .Count directly, no enumeration.
// LINQ Any() does the same via ICollection<T>.Count check.
// Both are O(1) on List<T>; the .Count property is a raw field read with zero overhead.
// On IEnumerable<T> (e.g., a generator or filtered sequence), Count() enumerates fully and Any() short-circuits.
[MemoryDiagnoser]
[SimpleJob]
public class AnyVsCountBenchmarks
{
    private List<int> _list = null!;

    [GlobalSetup]
    public void Setup()
    {
        _list = Enumerable.Range(0, 10_000).ToList();
        _ = CountLinq();
        _ = AnyLinq();
        _ = CountProperty();
    }

    [Benchmark(Baseline = true)]
    public bool CountLinq() => _list.Count() > 0;

    [Benchmark]
    public bool AnyLinq() => _list.Any();

    [Benchmark]
    public bool CountProperty() => _list.Count > 0;
}

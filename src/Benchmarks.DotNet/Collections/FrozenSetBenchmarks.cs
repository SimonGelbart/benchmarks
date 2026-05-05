using System.Collections.Frozen;
using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Collections;

// HashSet<T>: general-purpose mutable set — the everyday baseline for membership tests.
// FrozenSet<T>: built once at startup, read-only, uses a perfect hash — fastest Contains.
// Miss benchmarks show negative-lookup cost — critical for deny-list and filter patterns.
[MemoryDiagnoser]
[SimpleJob]
public class FrozenSetBenchmarks
{
    private HashSet<string> _hashSet = null!;
    private FrozenSet<string> _frozenSet = null!;
    private string _hitKey = null!;
    private string _missKey = null!;

    [GlobalSetup]
    public void Setup()
    {
        var keys = Enumerable.Range(0, 1_000).Select(i => $"route_{i}").ToList();
        _hashSet   = keys.ToHashSet();
        _frozenSet = keys.ToFrozenSet();
        _hitKey    = "route_500";
        _missKey   = "route_9999";
        _ = HashSet_Hit();
        _ = HashSet_Miss();
        _ = FrozenSet_Hit();
        _ = FrozenSet_Miss();
    }

    [Benchmark(Baseline = true)]
    public bool HashSet_Hit() => _hashSet.Contains(_hitKey);

    [Benchmark]
    public bool HashSet_Miss() => _hashSet.Contains(_missKey);

    [Benchmark]
    public bool FrozenSet_Hit() => _frozenSet.Contains(_hitKey);

    [Benchmark]
    public bool FrozenSet_Miss() => _frozenSet.Contains(_missKey);
}

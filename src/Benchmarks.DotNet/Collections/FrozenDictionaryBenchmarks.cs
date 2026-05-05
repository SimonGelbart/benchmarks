using System.Collections.Frozen;
using System.Collections.Immutable;
using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Collections;

// Dictionary<K,V>: general-purpose mutable hash table — the everyday baseline.
// ImmutableDictionary<K,V>: thread-safe, persistent, uses a balanced tree → O(log n) lookup.
// FrozenDictionary<K,V>: built once at startup, read-only, uses a perfect hash — fastest reads.
// Miss benchmarks reveal negative-lookup cost — important for allow-list and cache patterns.
[MemoryDiagnoser]
[SimpleJob]
public class FrozenDictionaryBenchmarks
{
    private Dictionary<string, int> _dict = null!;
    private ImmutableDictionary<string, int> _immutableDict = null!;
    private FrozenDictionary<string, int> _frozenDict = null!;
    private string _hitKey = null!;
    private string _missKey = null!;

    [GlobalSetup]
    public void Setup()
    {
        var entries = Enumerable.Range(0, 1_000)
            .ToDictionary(i => $"route_{i}", i => i);

        _dict          = new Dictionary<string, int>(entries);
        _immutableDict = ImmutableDictionary.CreateRange(entries);
        _frozenDict    = entries.ToFrozenDictionary();
        _hitKey        = "route_500";
        _missKey       = "route_9999";

        _ = Dict_Hit();
        _ = Dict_Miss();
        _ = ImmutableDict_Hit();
        _ = FrozenDict_Hit();
        _ = FrozenDict_Miss();
    }

    [Benchmark(Baseline = true)]
    public bool Dict_Hit() => _dict.TryGetValue(_hitKey, out _);

    [Benchmark]
    public bool Dict_Miss() => _dict.TryGetValue(_missKey, out _);

    // O(log n) tree traversal — expected to be significantly slower
    [Benchmark]
    public bool ImmutableDict_Hit() => _immutableDict.TryGetValue(_hitKey, out _);

    [Benchmark]
    public bool FrozenDict_Hit() => _frozenDict.TryGetValue(_hitKey, out _);

    [Benchmark]
    public bool FrozenDict_Miss() => _frozenDict.TryGetValue(_missKey, out _);
}

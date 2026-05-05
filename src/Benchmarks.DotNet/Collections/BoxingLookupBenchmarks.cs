using System.Collections;
using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Collections;

// Dictionary<int,int>: key and value stored as value types — no boxing on lookup.
// Hashtable: boxes both key and value as object on every set and get.
// Even a single TryGetValue call boxes the key before the hash probe.
[MemoryDiagnoser]
[SimpleJob]
public class BoxingLookupBenchmarks
{
    [Params(1_000, 10_000)]
    public int N { get; set; }

    private Dictionary<int, int> _genericDict = null!;
    private Hashtable _hashtable = null!;
    private int _lookupKey;

    [GlobalSetup]
    public void Setup()
    {
        _genericDict = Enumerable.Range(0, N).ToDictionary(x => x, x => x * 2);
        _hashtable   = new Hashtable(N);
        for (int i = 0; i < N; i++) _hashtable[i] = i * 2;
        _lookupKey = N / 2;
        _ = Dict_Lookup();
        _ = Hashtable_Lookup();
    }

    [Benchmark(Baseline = true)]
    public int Dict_Lookup()
        => _genericDict.TryGetValue(_lookupKey, out var v) ? v : -1;

    // Both key (int) and value (int) are boxed as object inside Hashtable
    [Benchmark]
    public int Hashtable_Lookup()
        => _hashtable.ContainsKey(_lookupKey) ? (int)_hashtable[_lookupKey]! : -1;
}

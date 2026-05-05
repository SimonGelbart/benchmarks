using System.Collections;
using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Collections;

// List<int>: stores int values directly in the backing array — no boxing.
// ArrayList: stores object references — each element is boxed on Add, unboxed on read.
// The Allocated column shows cumulative boxing cost across N iterations.
[MemoryDiagnoser]
[SimpleJob]
public class BoxingIterationBenchmarks
{
    [Params(1_000, 10_000)]
    public int N { get; set; }

    private List<int> _genericList = null!;
    private ArrayList _arrayList = null!;

    [GlobalSetup]
    public void Setup()
    {
        _genericList = Enumerable.Range(0, N).ToList();
        _arrayList   = new ArrayList(_genericList.Cast<object>().ToList());
        _ = List_Iterate();
        _ = ArrayList_Iterate();
    }

    [Benchmark(Baseline = true)]
    public int List_Iterate()
    {
        int sum = 0;
        foreach (int n in _genericList) sum += n;
        return sum;
    }

    // Unboxes each element from object on every iteration
    [Benchmark]
    public int ArrayList_Iterate()
    {
        int sum = 0;
        foreach (object n in _arrayList) sum += (int)n;
        return sum;
    }
}

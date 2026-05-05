using System.Buffers;
using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Pooling;

// new byte[N] always allocates from the GC heap.
// ArrayPool<byte>.Shared.Rent(N) returns a pre-allocated buffer; Return() gives it back.
// At large sizes the GC allocation cost dominates; at small sizes pooling overhead can exceed it.
[MemoryDiagnoser]
[SimpleJob]
public class ArrayPoolBenchmarks
{
    [Params(64, 1_024, 65_536)]
    public int ArraySize { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _ = NewByteArray();
        _ = PooledByteArray();
    }

    [Benchmark(Baseline = true)]
    public int NewByteArray()
    {
        var arr = new byte[ArraySize];
        arr[0] = 1;
        arr[ArraySize / 2] = 2;
        arr[ArraySize - 1] = 3;
        return arr[0] + arr[ArraySize / 2] + arr[ArraySize - 1];
    }

    [Benchmark]
    public int PooledByteArray()
    {
        var arr = ArrayPool<byte>.Shared.Rent(ArraySize);
        arr[0] = 1;
        arr[ArraySize / 2] = 2;
        arr[ArraySize - 1] = 3;
        int result = arr[0] + arr[ArraySize / 2] + arr[ArraySize - 1];
        ArrayPool<byte>.Shared.Return(arr, clearArray: false);
        return result;
    }
}

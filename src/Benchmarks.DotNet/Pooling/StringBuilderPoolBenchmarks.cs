using System.Collections.Concurrent;
using System.Text;
using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Pooling;

// new StringBuilder() allocates on every call; a ConcurrentBag pool reuses instances.
// The pool adds TryTake/Add overhead but avoids GC pressure on long-lived hot paths.
[MemoryDiagnoser]
[SimpleJob]
public class StringBuilderPoolBenchmarks
{
    private static readonly ConcurrentBag<StringBuilder> Pool = new();

    [GlobalSetup]
    public void Setup()
    {
        _ = NewStringBuilder();
        _ = PooledStringBuilder();
    }

    [Benchmark(Baseline = true)]
    public string NewStringBuilder()
    {
        var sb = new StringBuilder();
        for (int i = 0; i < 100; i++)
        {
            sb.Append("Hello, World! ");
        }

        return sb.ToString();
    }

    [Benchmark]
    public string PooledStringBuilder()
    {
        if (!Pool.TryTake(out var sb))
        {
            sb = new StringBuilder();
        }

        sb.Clear();
        for (int i = 0; i < 100; i++)
        {
            sb.Append("Hello, World! ");
        }

        string result = sb.ToString();
        Pool.Add(sb);
        return result;
    }
}

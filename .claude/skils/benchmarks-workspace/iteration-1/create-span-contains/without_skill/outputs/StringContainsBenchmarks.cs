using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet;

[MemoryDiagnoser]
[SimpleJob]
public class StringContainsBenchmarks
{
    private string _haystack = null!;
    private string _needle = null!;

    [Params(10, 100, 1000)]
    public int Length { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _needle = "xyz";
        _haystack = new string('a', Length - _needle.Length) + _needle;
    }

    [Benchmark(Baseline = true)]
    public bool StringContains() => _haystack.Contains(_needle);

    [Benchmark]
    public bool SpanContains() => _haystack.AsSpan().Contains(_needle, StringComparison.Ordinal);
}

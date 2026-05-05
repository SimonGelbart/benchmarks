using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Span;

// Compares int.Parse overloads by source type.
// ParseFromCharArrayViaString allocates an intermediate string; ParseFromSpan does not.
[MemoryDiagnoser]
[SimpleJob]
public class ParseIntBenchmarks
{
    private string _intString = null!;
    private char[] _intChars = null!;

    [GlobalSetup]
    public void Setup()
    {
        _intString = "2147483647";
        _intChars = _intString.ToCharArray();
        _ = ParseFromString();
        _ = ParseFromCharArrayViaString();
        _ = ParseFromSpan();
    }

    [Benchmark(Baseline = true)]
    public int ParseFromString() => int.Parse(_intString);

    // char[] has no direct int.Parse overload; the naive fix is to allocate a string first.
    [Benchmark]
    public int ParseFromCharArrayViaString() => int.Parse(new string(_intChars));

    // Span overload avoids the intermediate string allocation.
    [Benchmark]
    public int ParseFromSpan() => int.Parse(_intChars.AsSpan());
}

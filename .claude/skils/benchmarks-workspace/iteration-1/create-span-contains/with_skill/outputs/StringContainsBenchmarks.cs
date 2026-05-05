using BenchmarkDotNet.Attributes;

[MemoryDiagnoser]
[SimpleJob]
public class StringContainsBenchmarks
{
    [Params(10, 100, 1000)]
    public int Length;

    private string _haystack = null!;
    private string _needle = null!;
    private char[] _haystackBacking = null!;

    [GlobalSetup]
    public void Setup()
    {
        var chars = new char[Length];
        var rng = new Random(42);
        for (int i = 0; i < chars.Length; i++)
            chars[i] = (char)rng.Next('a', 'z' + 1);

        if (Length >= 2)
        {
            chars[Length - 2] = 'z';
            chars[Length - 1] = 'z';
        }

        _haystack = new string(chars);
        _needle = "zz";
        _haystackBacking = chars;

        // JIT warm-up
        _ = StringContains();
        _ = SpanContains();
    }

    [Benchmark(Baseline = true)]
    public bool StringContains() => _haystack.Contains(_needle);

    [Benchmark]
    public bool SpanContains()
    {
        ReadOnlySpan<char> span = _haystackBacking;
        return span.Contains(_needle, StringComparison.Ordinal);
    }
}

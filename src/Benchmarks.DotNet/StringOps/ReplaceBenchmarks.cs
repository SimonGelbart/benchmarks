using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.StringOps;

// string.Replace(char, char) is SIMD-vectorized in .NET 10 — scans and replaces in bulk.
// string.Create + span.Replace must first copy the whole string, then replace in-place: two passes.
// In practice SpanReplace_Char is ~28% SLOWER on .NET 10 — the built-in wins.
[MemoryDiagnoser]
[SimpleJob]
public class ReplaceBenchmarks
{
    private string _textWithDots = null!;

    [GlobalSetup]
    public void Setup()
    {
        _textWithDots = string.Concat(Enumerable.Repeat("Hello.World.Foo.Bar.Baz. ", 500));
        _ = StringReplace_Char();
        _ = SpanReplace_Char();
    }

    [Benchmark(Baseline = true)]
    public string StringReplace_Char() => _textWithDots.Replace('.', '_');

    // string.Create pre-allocates the result; span.Replace fills it in one pass — but still two total passes
    [Benchmark]
    public string SpanReplace_Char() =>
        string.Create(_textWithDots.Length, _textWithDots, static (span, src) =>
        {
            src.AsSpan().CopyTo(span);
            span.Replace('.', '_');
        });
}

using System.Text;
using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.StringOps;

// string.Replace(string, string): single built-in call, one allocation for the result.
// Manual span scan: IndexOf in a loop + StringBuilder accumulation — more control, more code.
// The manual approach is rarely faster and shows the allocation pattern under MemoryDiagnoser.
[MemoryDiagnoser]
[SimpleJob]
public class ReplaceSubstringBenchmarks
{
    private string _text = null!;

    [GlobalSetup]
    public void Setup()
    {
        _text = string.Concat(Enumerable.Repeat("Hello.World.Foo.Bar.Baz. ", 500));
        _ = StringReplace();
        _ = SpanReplace();
    }

    [Benchmark(Baseline = true)]
    public string StringReplace() => _text.Replace("Hello", "Hi");

    [Benchmark]
    public string SpanReplace()
    {
        var old = "Hello".AsSpan();
        var src = _text.AsSpan();
        var sb = new StringBuilder(_text.Length);
        while (src.Length > 0)
        {
            int idx = src.IndexOf(old, StringComparison.Ordinal);
            if (idx < 0) { sb.Append(src); break; }
            sb.Append(src[..idx]);
            sb.Append("Hi");
            src = src[(idx + old.Length)..];
        }
        return sb.ToString();
    }
}

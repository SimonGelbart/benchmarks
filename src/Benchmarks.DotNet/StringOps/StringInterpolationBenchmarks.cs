using System.Text;
using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.StringOps;

// $"..." in C# 10+: lowered to DefaultInterpolatedStringHandler — avoids boxing value types
// via generic AppendFormatted<T> overloads. Still allocates the final string.
// string.Format: boxes int and double into object[] before calling into the formatter.
// "a" + x + "b": compiler folds string concatenation into string.Concat calls; value types call ToString().
// StringBuilder: best for N > ~4 dynamic segments; overhead from object allocation hurts for short strings.
[MemoryDiagnoser]
[SimpleJob]
public class StringInterpolationBenchmarks
{
    private string _name = null!;
    private int _age;
    private double _score;

    [GlobalSetup]
    public void Setup()
    {
        _name  = "Alice";
        _age   = 30;
        _score = 98.5;

        _ = Interpolation();
        _ = StringFormat();
        _ = StringConcat();
        _ = StringBuilderAppend();
    }

    // DefaultInterpolatedStringHandler: AppendFormatted<int> + AppendFormatted<double> — no boxing
    [Benchmark(Baseline = true)]
    public string Interpolation() => $"Name: {_name}, Age: {_age}, Score: {_score:F2}";

    // object[] allocation to hold boxed _age and _score before format call
    [Benchmark]
    public string StringFormat()
        => string.Format("Name: {0}, Age: {1}, Score: {2:F2}", _name, _age, _score);

    // _age.ToString() + _score.ToString("F2") — two temporary strings, then Concat
    [Benchmark]
    public string StringConcat()
        => "Name: " + _name + ", Age: " + _age + ", Score: " + _score.ToString("F2");

    // StringBuilder itself allocates; pays off only for many segments or repeated appends
    [Benchmark]
    public string StringBuilderAppend()
        => new StringBuilder()
            .Append("Name: ").Append(_name)
            .Append(", Age: ").Append(_age)
            .Append(", Score: ").Append(_score.ToString("F2"))
            .ToString();
}

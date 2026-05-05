using System.Text.RegularExpressions;
using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Patterns;

// Interpreted: Regex.IsMatch without Compiled uses an internal LRU cache (15 entries) — still interpreted.
// Compiled instance: JIT-compiled to IL on first use, ~100 ms startup, then ~2–5× faster.
// Source-generated: [GeneratedRegex] emits a DFA as pure C# at compile time — no reflection, no allocation.
// NoMatch variants show early-exit vs full-traversal cost on a non-matching input.
[MemoryDiagnoser]
[SimpleJob]
public class RegexBenchmarks
{
    private const string Pattern = @"^\w+[\w.]*@\w+\.\w{2,4}$";
    private string _match = null!;
    private string _noMatch = null!;
    private Regex _interpreted = null!;
    private Regex _compiled = null!;

    [GlobalSetup]
    public void Setup()
    {
        _match   = "user.name@example.com";
        _noMatch = "not-an-email-address";
        _interpreted = new Regex(Pattern);
        _compiled    = new Regex(Pattern, RegexOptions.Compiled);

        _ = Interpreted_Match();
        _ = Compiled_Match();
        _ = SourceGenerated_Match();
        _ = Interpreted_NoMatch();
        _ = Compiled_NoMatch();
        _ = SourceGenerated_NoMatch();
    }

    [Benchmark(Baseline = true)]
    public bool Interpreted_Match() => _interpreted.IsMatch(_match);

    [Benchmark]
    public bool Compiled_Match() => _compiled.IsMatch(_match);

    // Get() returns a cached singleton generated at compile time
    [Benchmark]
    public bool SourceGenerated_Match() => EmailRegex.Get().IsMatch(_match);

    [Benchmark]
    public bool Interpreted_NoMatch() => _interpreted.IsMatch(_noMatch);

    [Benchmark]
    public bool Compiled_NoMatch() => _compiled.IsMatch(_noMatch);

    [Benchmark]
    public bool SourceGenerated_NoMatch() => EmailRegex.Get().IsMatch(_noMatch);
}

internal static partial class EmailRegex
{
    [GeneratedRegex(@"^\w+[\w.]*@\w+\.\w{2,4}$")]
    public static partial Regex Get();
}

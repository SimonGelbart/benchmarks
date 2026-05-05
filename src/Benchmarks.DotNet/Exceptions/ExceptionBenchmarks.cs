using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Exceptions;

// TryParse: branch on bool, zero allocation — the correct pattern for parsing.
// try/catch with no exception: the block itself adds near-zero overhead on the happy path.
// try/catch with exception thrown: stack trace capture + Exception allocation dominate.
// The delta between TryCatch_NoThrow and TryCatch_Throws reveals the true cost of exceptions.
[MemoryDiagnoser]
[SimpleJob]
public class ExceptionBenchmarks
{
    private string _valid = null!;
    private string _invalid = null!;

    [GlobalSetup]
    public void Setup()
    {
        _valid   = "123456";
        _invalid = "not_a_number";

        _ = TryParse_Valid();
        _ = TryParse_Invalid();
        _ = TryCatch_NoThrow();
        _ = TryCatch_Throws();
    }

    [Benchmark(Baseline = true)]
    public bool TryParse_Valid() => int.TryParse(_valid, out _);

    [Benchmark]
    public bool TryParse_Invalid() => int.TryParse(_invalid, out _);

    // try/catch present but never triggered — compiler still emits the full try region
    [Benchmark]
    public int TryCatch_NoThrow()
    {
        try { return int.Parse(_valid); }
        catch (FormatException) { return -1; }
    }

    // Stack trace is captured on throw — allocates Exception + StackTrace + string[] frames
    [Benchmark]
    public int TryCatch_Throws()
    {
        try { return int.Parse(_invalid); }
        catch (FormatException) { return -1; }
    }
}

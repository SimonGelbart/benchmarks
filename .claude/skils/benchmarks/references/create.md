# Creating a benchmark

Ask the user for (skip any already answered):
1. **Class name** — e.g. `StringConcatBenchmarks`
2. **What is being benchmarked** — one sentence
3. **Sync or async** — determines return type and setup patterns
4. **Setup data** — arrays, strings, sizes? → informs `[Params]` and `[GlobalSetup]`
5. **Multiple methods?** — if yes, which is the baseline

File goes in `src/Benchmarks.Async/<ClassName>.cs`.

---

## Sync template

```csharp
using BenchmarkDotNet.Attributes;

[MemoryDiagnoser]
[SimpleJob]
public class ExampleBenchmarks
{
    [Params(100, 1_000, 10_000)]
    public int N;

    private byte[] _data = null!;

    [GlobalSetup]
    public void Setup()
    {
        _data = new byte[N];
        Random.Shared.NextBytes(_data);
        // Call the hot path once to JIT-compile before measurement starts
        _ = Baseline();
        _ = Candidate();
    }

    [Benchmark(Baseline = true)]
    public int Baseline() => ComputeBaseline(_data);

    [Benchmark]
    public int Candidate() => ComputeCandidate(_data);
}
```

## Async template

```csharp
using BenchmarkDotNet.Attributes;

[MemoryDiagnoser]
[SimpleJob]
public class AsyncExampleBenchmarks
{
    private byte[] _data = null!;

    [GlobalSetup]
    public async Task Setup()
    {
        _data = new byte[1024];
        // Warm up: JIT-compile the hot path and prime any connection pools/caches
        _ = await WithTask();
        _ = await WithValueTask();
    }

    [Benchmark(Baseline = true)]
    public async Task<int> WithTask() => await DoWorkAsync(_data);

    [Benchmark]
    public async ValueTask<int> WithValueTask() => await DoWorkValueTaskAsync(_data);
}
```

---

## Generation rules

- **Return a value** — never `void`, never `Console.WriteLine`
- **Field initializers → `[GlobalSetup]`** — field initializers don't re-run per `[Params]` combination; `[GlobalSetup]` does
- **JIT warm-up** — call each benchmark method once in `[GlobalSetup]` so the first measured iteration isn't inflated by JIT compilation
- **`static readonly` not `const`** for inputs — `const` lets the JIT constant-fold the computation away
- **`null!` for fields** initialized in `[GlobalSetup]` (nullable compliance)
- **2–3 `[Params]` values** max — more causes combinatorial explosion and multi-hour runs
- **Prefer `ValueTask`** for async hot paths that complete synchronously; use `Task` only for operations that always yield (real I/O)

---

## After generating

Show the run command:
```bash
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*<ClassName>*"
```

And the quick dev version:
```bash
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*<ClassName>*" --job short
```

---
name: benchmarks
description: Design, generate, review, and run BenchmarkDotNet benchmarks for C#/.NET. Always invoke this skill when the user wants to: create a new benchmark class, measure .NET performance (throughput, latency, allocations), review a benchmark for correctness or measurement quality, choose BenchmarkDotNet diagnosers or job types, handle async benchmarks (Task vs ValueTask overhead), avoid pitfalls like dead-code elimination or inlining bias, interpret benchmark results (Mean/Ratio/Allocated/StdDev), or when they ask "how fast is X" / "does X allocate" in a .NET context. Also trigger when they're working in src/Benchmarks.Async/ or mention BenchmarkDotNet, microbenchmarks, MemoryDiagnoser, [SimpleJob], or [Params].
---

# BenchmarkDotNet Benchmark Skill

## Pick your mode — then load the right reference file

| Mode | When | Reference |
|---|---|---|
| **Create** | User wants a new benchmark class | Read `references/create.md` |
| **Review** | User wants a quality/correctness audit | Read `references/review.md` |
| **Run** | User wants to execute and read results | Read `references/run.md` |
| **Advise** | "How do I benchmark X?" / advanced patterns | Read `references/patterns.md` |

Load only the file you need. Do not load all four.

---

## Non-negotiable rules (apply in every mode)

These five rules prevent the most common benchmark-corrupting mistakes:

1. **Never return `void`** from a `[Benchmark]` method — the JIT can eliminate the entire body. Return `T` or use a `Consumer` field.
2. **Never allocate inside `[Benchmark]`** — move all `new`, LINQ, closures, and string operations to `[GlobalSetup]`.
3. **Always add `[MemoryDiagnoser]`** — allocation data is almost always relevant.
4. **Always designate a baseline** when comparing multiple methods — `[Benchmark(Baseline = true)]`.
5. **Use `[GlobalSetup]`, not constructors or field initializers** — BenchmarkDotNet may re-instantiate the class per parameter combination; setup code in field initializers runs at the wrong time and prevents `[Params]` from working correctly.

---

## Quick answers (no reference file needed)

**Run a specific benchmark:**
```bash
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*ClassName*"
```

**Quick dev run (~3 s per benchmark):**
```bash
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*ClassName*" --job short
```

**Minimum valid benchmark class:**
```csharp
[MemoryDiagnoser]
[SimpleJob]
public class MyBenchmarks
{
    private byte[] _data = null!;

    [GlobalSetup]
    public void Setup() => _data = new byte[1024];

    [Benchmark]
    public int Run() => _data.Length; // replace with real work
}
```

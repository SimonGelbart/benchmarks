# Benchmarks Project

## Stack
- .NET 10 / C# — nullable enabled, implicit usings enabled
- BenchmarkDotNet for microbenchmarks
- Solution: `Benchmarks.slnx` → project under `src/Benchmarks.Async/`

## Project conventions
- Benchmark classes live in `src/Benchmarks.Async/`
- Each benchmark class is decorated with `[MemoryDiagnoser]` and `[SimpleJob]` by default
- Use `[Benchmark]` on individual methods; use `[Params]` for parameterized runs
- Keep setup logic in `[GlobalSetup]` methods, not constructors

## Build & run
```bash
dotnet build
dotnet run --project src/Benchmarks.Async -c Release   # run all benchmarks
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*ClassName*"  # filter
```

## Code style
- Prefer `ValueTask` over `Task` for hot-path async benchmarks
- Keep benchmark methods allocation-free where the intent is to measure throughput
- No `Console.WriteLine` in benchmark classes — use return values instead

## What I'm benchmarking
<!-- Update this as the project grows -->
- Async patterns and overhead

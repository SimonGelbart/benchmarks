# StringContainsBenchmarks

Generated benchmark class comparing `string.Contains` vs `ReadOnlySpan<char>.Contains`.

**Design decisions guided by skill:**
- `[MemoryDiagnoser]` included — `Allocated` column will show definitively whether either method allocates
- `[Params(10, 100, 1000)]` drives all three lengths in one run
- `string.Contains` is the baseline (`Baseline = true`) → `Ratio` column shows relative speed
- Methods return `bool` — never `void` — preventing dead-code elimination
- `ReadOnlySpan<char>` built from a stored `char[]` backing field — zero allocation inside `SpanContains()`
- Needle placed at end of haystack for realistic worst-case search
- Both methods called once in `[GlobalSetup]` for JIT warm-up

**Run commands:**
```bash
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*StringContains*"
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*StringContains*" --job short
```

**What to look for:** In .NET 10, both paths reach the same vectorised search kernel — `Ratio` may be ~1.00. The key finding is in `Allocated`: both should show `0 B`, confirming the span overload offers no allocation advantage for this operation.

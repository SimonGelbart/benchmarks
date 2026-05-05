# StringContainsBenchmarks (baseline — no skill)

Generated benchmark comparing `string.Contains` vs `ReadOnlySpan<char>.Contains`.

- `[MemoryDiagnoser]` included
- `[Params(10, 100, 1000)]` covers the three lengths
- `string.Contains` is baseline
- Both methods return `bool`
- Setup builds strings in `[GlobalSetup]`

**Note:** The needle is appended as a literal suffix (`new string('a', Length - needle.Length) + _needle`), which allocates a new string in `[GlobalSetup]`. The span version uses `AsSpan()` on the stored string field — no allocation inside the benchmark body.

**Run:**
```bash
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*StringContains*"
```

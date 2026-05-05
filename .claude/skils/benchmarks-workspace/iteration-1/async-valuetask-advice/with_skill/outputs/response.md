# Async Channel Benchmark: Task vs ValueTask (with skill)

## What you're isolating

`ChannelReader<T>.ReadAsync()` returns `ValueTask<int>` natively. When the channel always has data:
- **ValueTask path**: fast path completes synchronously → state machine avoids heap allocation
- **Task path**: wrapping in `Task<int>` forces an object allocation even on the synchronous path
- **TryRead**: no async machinery at all — this is your floor

## Three pitfalls to avoid

| Pitfall | Fix |
|---|---|
| Channel drains mid-iteration | Use `[IterationSetup]` to refill between iterations |
| No JIT warm-up | Call each method once in `[GlobalSetup]` after filling |
| Dead-code elimination | Return `Task<int>` / `ValueTask<int>` — never `async void` |

## Key design decisions

- `SingleReader = true` — activates lock-free fast path in the channel implementation
- `[IterationSetup]` drains and refills 1M items so every read finds data ready
- `ViaTryRead()` included as a synchronous reference baseline
- Both async methods called once in `[GlobalSetup]` to JIT-compile the state machine before measurement

## What to look for in results

| Column | What it tells you |
|---|---|
| `Mean` | Raw throughput — ValueTask should beat Task |
| `Ratio` | Speedup vs Task baseline |
| `Allocated` | Task path: ~96 B/op; ValueTask: 0 B on fast path |
| `Gen 0` | High for Task; 0 for ValueTask and TryRead |

## Run command

```bash
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*ChannelRead*"
```

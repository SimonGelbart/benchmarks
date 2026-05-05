# Async Channel Benchmark: Task vs ValueTask (baseline — no skill)

## What you are measuring

`Channel<T>.Reader.ReadAsync()` already returns `ValueTask<int>`. To get a `Task<int>` path you must call `.AsTask()`, which allocates a `Task` object even on the synchronous hot path.

## Key insights

- Use `[IterationSetup]` to refill, not `[GlobalSetup]` — items are consumed each iteration
- `SingleReader = true` activates the channel's optimized non-locking reader path
- A synchronous `TryRead` loop is included as a baseline floor
- `AllowSynchronousContinuations = false` keeps scheduler behavior stable across runs
- Return values (sum accumulator) prevent dead-code elimination of the loop

## Expected results on .NET 10 (N=1000)

- `TryRead_Synchronous` — fastest, ~0 allocations (your floor)
- `ReadAsync_TryReadFirst` — collapses to TryRead on fully-loaded channel
- `ReadAsync_ValueTask` — slightly slower than TryRead; 0 B/op allocations
- `ReadAsync_Task` — noticeably slower; ~N * 32 B allocations (one `Task<int>` per read)

## Run command

```bash
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*ChannelRead*"
```

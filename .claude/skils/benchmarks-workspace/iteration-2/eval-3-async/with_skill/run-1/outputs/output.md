# Task vs ValueTask Channel Read Overhead (with skill — iteration 2)

## Core pitfalls

1. **Scheduler overhead vs async machinery**: if the channel can be empty, await suspends the state machine. That cost dwarfs Task vs ValueTask difference.
2. **No JIT warmup**: first call compiles the state machine class — call each method once in `[GlobalSetup]`.
3. **Dead-code elimination**: return the value, never `async void`.
4. **Blocking inside benchmark**: never use `.Result` or `.GetAwaiter().GetResult()` — measures thread blocking, not async overhead.

## Setup recipe

- `Channel.CreateBounded` with `SingleReader = true` → locks-free fast path
- Pre-fill in `[GlobalSetup]`; refill in `[IterationSetup]` (items consumed per measurement)
- Use `OperationsPerInvoke = 1_000` to batch and reduce clock-resolution noise
- `Allocated` column is the key signal: ~0 for ValueTask, ~40–48 B per op for Task

## Benchmark class

```csharp
using System.Threading.Channels;
using BenchmarkDotNet.Attributes;

[MemoryDiagnoser]
[SimpleJob]
public class ChannelReadBenchmarks
{
    private Channel<int> _channel = null!;
    private const int ItemsPerIteration = 1_000;

    [GlobalSetup]
    public async Task Setup()
    {
        _channel = Channel.CreateBounded<int>(
            new BoundedChannelOptions(ItemsPerIteration * 2)
            {
                SingleReader = true,
                SingleWriter = true,
                FullMode = BoundedChannelFullMode.Wait,
            });

        for (int i = 0; i < ItemsPerIteration; i++)
            await _channel.Writer.WriteAsync(i);

        // JIT warm-up — compile both state machines before measurement
        _ = await ReadViaTask();
        _ = await ReadViaValueTask();

        for (int i = 0; i < 2; i++)
            _channel.Writer.TryWrite(i);
    }

    [IterationSetup]
    public void RefillChannel()
    {
        while (_channel.Reader.TryRead(out _)) { }
        for (int i = 0; i < ItemsPerIteration; i++)
            _channel.Writer.TryWrite(i);
    }

    [Benchmark(Baseline = true, OperationsPerInvoke = ItemsPerIteration)]
    public async Task<int> ReadViaTask()
    {
        int sum = 0;
        for (int i = 0; i < ItemsPerIteration; i++)
            sum += await Task.FromResult(await _channel.Reader.ReadAsync());
        return sum;
    }

    [Benchmark(OperationsPerInvoke = ItemsPerIteration)]
    public async ValueTask<int> ReadViaValueTask()
    {
        int sum = 0;
        for (int i = 0; i < ItemsPerIteration; i++)
            sum += await _channel.Reader.ReadAsync();
        return sum;
    }
}
```

## Result interpretation

| Column | What it tells you |
|---|---|
| `Mean` | Per-read cost after dividing by `OperationsPerInvoke` |
| `Ratio` | Speedup of ValueTask vs Task baseline |
| `Allocated` | ~0 B for ValueTask, ~40–48 B for Task |
| `Gen0` | Non-zero only for Task path |

```bash
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*ChannelRead*"
```

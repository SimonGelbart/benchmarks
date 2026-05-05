## Explanation

### What you're measuring

When channel always has data, `TryRead` succeeds synchronously and `ReadAsync` returns a completed `ValueTask<T>` without allocating. You're isolating:
- Cost of `ReadAsync` returning `ValueTask<T>` vs `Task<T>`
- Whether awaiting an already-completed `ValueTask<T>` is cheaper than an already-completed `Task<T>`
- Allocation difference (Task boxes/allocates; ValueTask backed by sync result is allocation-free)

### Pitfalls to avoid

1. Don't let the channel drain — refill before each read
2. Don't wrap with `Task.FromResult` naively — it caches small ints; use non-cached values or `[MemoryDiagnoser]`
3. Avoid dead-code elimination — return the read value
4. All setup in `[GlobalSetup]`; refill strategy keeps channel at exactly 1 item
5. Use `AllowSynchronousContinuations = true` to avoid scheduler overhead contaminating results

## ChannelReadBenchmarks.cs

```csharp
using System.Threading.Channels;
using BenchmarkDotNet.Attributes;

namespace Benchmarks.Async;

[MemoryDiagnoser]
[SimpleJob]
public class ChannelReadBenchmarks
{
    private Channel<int> _channel = null!;
    private ChannelWriter<int> _writer = null!;
    private ChannelReader<int> _reader = null!;
    private int _payload;

    [GlobalSetup]
    public void Setup()
    {
        _channel = Channel.CreateUnbounded<int>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = true,
            AllowSynchronousContinuations = true,
        });
        _writer = _channel.Writer;
        _reader = _channel.Reader;
        _payload = 42;
        _writer.TryWrite(_payload);  // prime so first iteration never blocks
    }

    [Benchmark(Baseline = true)]
    public int TryRead()
    {
        _writer.TryWrite(_payload);
        _reader.TryRead(out int value);
        return value;
    }

    [Benchmark]
    public async ValueTask<int> ReadAsync_ValueTask()
    {
        _writer.TryWrite(_payload);
        return await _reader.ReadAsync();
    }

    [Benchmark]
    public async Task<int> ReadAsync_Task()
    {
        _writer.TryWrite(_payload);
        return await _reader.ReadAsync().AsTask();
    }

    [Benchmark]
    public async ValueTask<int> Await_CompletedValueTask()
    {
        return await new ValueTask<int>(_payload);
    }

    [Benchmark]
    public async Task<int> Await_TaskFromResult()
    {
        return await Task.FromResult(_payload);
    }
}
```

```bash
dotnet run --project src/Benchmarks.Async -c Release -- --filter "*ChannelRead*"
```

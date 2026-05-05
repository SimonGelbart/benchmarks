using System.Threading.Channels;
using BenchmarkDotNet.Attributes;

namespace Benchmarks.Async;

[MemoryDiagnoser]
[SimpleJob]
public class ChannelReadBenchmarks
{
    private Channel<int> _channel = null!;

    [Params(1_000)]
    public int N;

    [GlobalSetup]
    public void Setup()
    {
        _channel = Channel.CreateUnbounded<int>(
            new UnboundedChannelOptions
            {
                SingleReader = true,
                SingleWriter = true,
                AllowSynchronousContinuations = false
            });
    }

    [IterationSetup]
    public void FillChannel()
    {
        for (int i = 0; i < N; i++)
            _channel.Writer.TryWrite(i);
    }

    [Benchmark(Baseline = true)]
    public int TryRead_Synchronous()
    {
        int sum = 0;
        var reader = _channel.Reader;
        for (int i = 0; i < N; i++)
        {
            reader.TryRead(out int value);
            sum += value;
        }
        return sum;
    }

    [Benchmark]
    public async ValueTask<int> ReadAsync_ValueTask()
    {
        int sum = 0;
        var reader = _channel.Reader;
        for (int i = 0; i < N; i++)
            sum += await reader.ReadAsync();
        return sum;
    }

    [Benchmark]
    public async Task<int> ReadAsync_Task()
    {
        int sum = 0;
        var reader = _channel.Reader;
        for (int i = 0; i < N; i++)
            sum += await reader.ReadAsync().AsTask();
        return sum;
    }

    [Benchmark]
    public async ValueTask<int> ReadAsync_TryReadFirst()
    {
        int sum = 0;
        var reader = _channel.Reader;
        for (int i = 0; i < N; i++)
        {
            if (!reader.TryRead(out int value))
                value = await reader.ReadAsync();
            sum += value;
        }
        return sum;
    }
}

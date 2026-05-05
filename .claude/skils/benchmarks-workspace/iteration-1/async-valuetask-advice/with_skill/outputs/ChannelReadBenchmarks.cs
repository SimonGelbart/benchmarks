using System.Runtime.CompilerServices;
using System.Threading.Channels;
using BenchmarkDotNet.Attributes;

[MemoryDiagnoser]
[SimpleJob]
public class ChannelReadBenchmarks
{
    private Channel<int> _channel = null!;
    private ChannelReader<int> _reader = null!;

    [GlobalSetup]
    public async Task Setup()
    {
        _channel = Channel.CreateBounded<int>(new BoundedChannelOptions(1_000_000)
        {
            SingleReader = true,
            SingleWriter = true,
            FullMode = BoundedChannelFullMode.Wait
        });
        _reader = _channel.Reader;

        for (int i = 0; i < 1_000_000; i++)
            await _channel.Writer.WriteAsync(i);

        // JIT warm-up — call each benchmark method once before measurement starts
        _ = await ViaTask();
        _ = await ViaValueTask();
    }

    [Benchmark(Baseline = true)]
    public async Task<int> ViaTask()
    {
        return await _reader.ReadAsync();
    }

    [Benchmark]
    public async ValueTask<int> ViaValueTask()
    {
        return await _reader.ReadAsync();
    }

    [Benchmark]
    public int ViaTryRead()
    {
        _reader.TryRead(out int value);
        return value;
    }

    [IterationSetup]
    public void RefillChannel()
    {
        while (_reader.TryRead(out _)) { }
        for (int i = 0; i < 1_000_000; i++)
            _channel.Writer.TryWrite(i);
    }
}

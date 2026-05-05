using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Tasks;

// Measures overhead when the operation genuinely suspends (Task.Yield forces a context switch).
// Task<T> and ValueTask<T> have different state-machine costs on the truly-async path.
// ValueTask_Async_ViaAsTask shows the extra cost of boxing an async ValueTask into a Task.
[MemoryDiagnoser]
[SimpleJob]
public class AsyncCompletionBenchmarks
{
    [GlobalSetup]
    public async Task Setup()
    {
        _ = await Task_Async();
        _ = await ValueTask_Async();
        _ = await ValueTask_Async_ViaAsTask();
    }

    [Benchmark(Baseline = true)]
    public async Task<int> Task_Async()
    {
        await Task.Yield();
        return 42;
    }

    [Benchmark]
    public async ValueTask<int> ValueTask_Async()
    {
        await Task.Yield();
        return 42;
    }

    // Wraps an async ValueTask in AsTask() — adds a TaskCompletionSource-like wrapper.
    [Benchmark]
    public Task<int> ValueTask_Async_ViaAsTask() => GetValueAsync().AsTask();

    private static async ValueTask<int> GetValueAsync()
    {
        await Task.Yield();
        return 42;
    }
}

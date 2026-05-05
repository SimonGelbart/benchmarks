using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Tasks;

// Measures the overhead of different sync-completion patterns.
// Task.FromResult always allocates a new Task object.
// A cached Task reuses the same object — no allocation after first use.
// ValueTask<T> is a struct: zero heap allocation on the sync path.
// ValueTask.AsTask() boxes a completed ValueTask back into a Task, forcing one allocation.
[MemoryDiagnoser]
[SimpleJob]
public class SyncCompletionBenchmarks
{
    private static readonly Task<int> _cachedTask = Task.FromResult(42);
    private static readonly ValueTask<int> _cachedValueTask = new(42);

    [GlobalSetup]
    public async Task Setup()
    {
        _ = await Task_FromResult();
        _ = await Task_Cached();
        _ = await ValueTask_New();
        _ = await ValueTask_Cached();
        _ = await ValueTask_AsTask();
    }

    [Benchmark(Baseline = true)]
    public async Task<int> Task_FromResult() => await Task.FromResult(42);

    [Benchmark]
    public async Task<int> Task_Cached() => await _cachedTask;

    [Benchmark]
    public async ValueTask<int> ValueTask_New() => await new ValueTask<int>(42);

    [Benchmark]
    public async ValueTask<int> ValueTask_Cached() => await _cachedValueTask;

    // Converts a synchronously-complete ValueTask to a Task — allocates a Task object.
    [Benchmark]
    public async Task<int> ValueTask_AsTask() => await new ValueTask<int>(42).AsTask();
}

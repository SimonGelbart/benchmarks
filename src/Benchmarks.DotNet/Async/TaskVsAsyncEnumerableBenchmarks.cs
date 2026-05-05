using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Async;

// Compares returning a fully materialised collection via Task<T[]> against
// streaming items one at a time via IAsyncEnumerable<T>.
// Both use in-memory data, so the measurement is purely the overhead of each abstraction.
[MemoryDiagnoser]
[SimpleJob]
public class TaskVsAsyncEnumerableBenchmarks
{
    private string[] _data = null!;

    [GlobalSetup]
    public async Task Setup()
    {
        _data = Enumerable.Range(0, 1_000).Select(i => $"Item{i:D4}").ToArray();
        _ = await TaskMaterialized_ThenIterate();
        _ = await AsyncEnumerable_Yield();
    }

    [Benchmark(Baseline = true)]
    public async Task<int> TaskMaterialized_ThenIterate()
    {
        var items = await GetMaterializedAsync();
        int count = 0;
        foreach (var _ in items)
        {
            count++;
        }

        return count;
    }

    [Benchmark]
    public async Task<int> AsyncEnumerable_Yield()
    {
        int count = 0;
        await foreach (var _ in YieldDataAsync())
        {
            count++;
        }

        return count;
    }

    private Task<string[]> GetMaterializedAsync() => Task.FromResult(_data);

#pragma warning disable CS1998 // no awaits — each MoveNextAsync() completes synchronously
    private async IAsyncEnumerable<string> YieldDataAsync()
    {
        foreach (var item in _data)
        {
            yield return item;
        }
    }
#pragma warning restore CS1998
}

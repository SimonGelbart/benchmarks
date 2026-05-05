using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Concurrency;

// All benchmarks run single-threaded (no contention) — measuring primitive overhead, not wait time.
// lock(object): compiles to Monitor.Enter/Exit with a ref bool for exception safety.
// System.Threading.Lock (.NET 9+): C# 13 compiles lock(Lock) to Lock.EnterScope(), avoids the bool.
// SemaphoreSlim(1,1): async-compatible mutex — heavier even without contention.
// Interlocked: lock-free CAS — cheapest for scalar counters, no memory fence overhead from Monitor.
[MemoryDiagnoser]
[SimpleJob]
public class LockBenchmarks
{
    private readonly object _monitorObj = new();
    private readonly Lock _lock = new();
    private readonly SemaphoreSlim _semaphore = new(1, 1);
    private int _counter;

    [GlobalSetup]
    public void Setup()
    {
        _ = Lock_Object();
        _ = Lock_Net9();
        _ = SemaphoreSlim_Sync();
        _ = Interlocked_Increment();
    }

    // lock(object) → Monitor.Enter(obj, ref __lockTaken) + try/finally + Monitor.Exit
    [Benchmark(Baseline = true)]
    public int Lock_Object()
    {
        lock (_monitorObj) { return ++_counter; }
    }

    // lock(Lock) → Lock.EnterScope() returning a disposable scope — no bool, no try/finally in JIT output
    [Benchmark]
    public int Lock_Net9()
    {
        lock (_lock) { return ++_counter; }
    }

    // SemaphoreSlim.Wait(): Interlocked.Decrement + kernel fallback if needed — heavier than Monitor
    [Benchmark]
    public int SemaphoreSlim_Sync()
    {
        _semaphore.Wait();
        try { return ++_counter; }
        finally { _semaphore.Release(); }
    }

    // Single LOCK XADD instruction on x86 — no kernel transition, no thread ownership tracking
    [Benchmark]
    public int Interlocked_Increment() => Interlocked.Increment(ref _counter);
}

# Advanced patterns reference

## Diagnosers

```csharp
[MemoryDiagnoser]                                 // always — Gen0/1/2 + Allocated bytes
[ThreadingDiagnoser]                              // concurrent/parallel benchmarks
[DisassemblyDiagnoser(maxDepth: 3)]               // inspect JIT-generated ASM
[EventPipeProfiler(EventPipeProfile.CpuSampling)] // CPU sampling profiler
[HardwareCounters(HardwareCounter.BranchMispredictions, HardwareCounter.CacheMisses)]
```

## Job presets

```csharp
[SimpleJob]     // default — balanced warmup + measurement (~10–15 s per benchmark)
[ShortRunJob]   // fast feedback during development (~3 s)
[MediumRunJob]  // more stable, fewer outliers
[LongRunJob]    // high-precision; use for regressions < 1%
[DryJob]        // single invocation — dev/debugging only, never commit
```

## Custom job via attribute

```csharp
[SimpleJob(launchCount: 1, warmupCount: 3, iterationCount: 15)]
```

## Custom job via ManualConfig

```csharp
public class PrecisionConfig : ManualConfig
{
    public PrecisionConfig()
    {
        AddJob(Job.Default
            .WithLaunchCount(2)
            .WithWarmupCount(5)
            .WithIterationCount(30)
            .WithId("precision"));
        AddDiagnoser(MemoryDiagnoser.Default);
        AddExporter(MarkdownExporter.GitHub);
        AddExporter(JsonExporter.Full);
    }
}

[Config(typeof(PrecisionConfig))]
public class MyBenchmarks { /* ... */ }
```

---

## OperationsPerInvoke — for sub-nanosecond work

Clock resolution (~10 ns) swamps measurements of ops faster than that. Batch them:

```csharp
private const int Ops = 1_000;

[Benchmark(OperationsPerInvoke = Ops)]
public int TightLoop()
{
    int acc = 0;
    for (int i = 0; i < Ops; i++) acc += _data[i];
    return acc;
}
```

BenchmarkDotNet divides the measured time by `Ops`, giving true per-operation time.

---

## Parameters

```csharp
// Simple uniform values
[Params(8, 64, 512, 4096)]
public int Size;

// Typed objects from a property
public static IEnumerable<object[]> PayloadSets() =>
[
    [new Payload(100, Mode.Fast)],
    [new Payload(1000, Mode.Accurate)],
];

[Benchmark]
[ArgumentsSource(nameof(PayloadSets))]
public int Compute(Payload p) => Process(p);

// Inline per-method arguments
[Arguments(10, "hello")]
[Arguments(100, "world")]
[Benchmark]
public int Search(int count, string input) => /* ... */;
```

---

## Preventing dead-code elimination

BenchmarkDotNet wraps return values, but `void` lets the JIT eliminate the entire method body:

```csharp
// GOOD
[Benchmark]
public int Good() => _span.IndexOf((byte)0x42);

// BAD — body may be eliminated entirely
[Benchmark]
public void Bad() { _ = _span.IndexOf((byte)0x42); }
```

For multiple results or side-effect-only work, use `Consumer`:

```csharp
private readonly Consumer _consumer = new();

[Benchmark]
public void MultiResult()
{
    _consumer.Consume(_span.IndexOf((byte)0x42));
    _consumer.Consume(_span.LastIndexOf((byte)0x42));
}
```

---

## Preventing inlining of helpers

```csharp
[MethodImpl(MethodImplOptions.NoInlining)]
private static int ParseInt(ReadOnlySpan<char> s) => int.Parse(s);
```

---

## Iteration-level setup/cleanup

```csharp
[IterationSetup]
public void PerIterSetup()
{
    // Reset mutable state between iterations (e.g., drain and refill a channel)
    // Note: this overhead IS included in the measurement
}

[IterationCleanup]
public void PerIterCleanup() { /* flush/reset after each iteration */ }
```

Use `[IterationSetup]` only when state mutates during the benchmark (e.g., a channel or stream that gets consumed). Its overhead is included in measurement — prefer `[GlobalSetup]` when possible.

---

## Async benchmarks

Rules:
- Return `Task<T>` or `ValueTask<T>` — **never `async void`**
- Warm up in `[GlobalSetup]`: call each method once to JIT-compile the state machine
- Use `ValueTask` when the fast path completes synchronously (avoids heap allocation)
- **Never use `.Result` or `.GetAwaiter().GetResult()` inside `[Benchmark]`** — it changes what you're measuring from async machinery overhead to blocking thread cost
- For channels/queues that drain during a benchmark, refill in `[IterationSetup]`

```csharp
[GlobalSetup]
public async Task Setup()
{
    // Fill the channel so reads always find data (no thread blocking)
    for (int i = 0; i < 1_000_000; i++)
        await _channel.Writer.WriteAsync(i);
    // JIT warm-up for both benchmark paths
    _ = await ViaTask();
    _ = await ViaValueTask();
}

[IterationSetup]
public void RefillChannel()
{
    while (_channel.Reader.TryRead(out _)) { }
    for (int i = 0; i < 1_000_000; i++)
        _channel.Writer.TryWrite(i);
}

[Benchmark(Baseline = true)]
public async Task<int> ViaTask() => await _channel.Reader.ReadAsync();

[Benchmark]
public async ValueTask<int> ViaValueTask() => await _channel.Reader.ReadAsync();
```

---

## Span and memory benchmarks

Prefer `ReadOnlySpan<T>` / `Memory<T>` over arrays for read-only inputs:

```csharp
private byte[] _backing = null!;
private ReadOnlyMemory<byte> _memory;

[GlobalSetup]
public void Setup()
{
    _backing = new byte[N];
    Random.Shared.NextBytes(_backing);
    _memory = _backing.AsMemory();
}

[Benchmark]
public int ViaSpan() => _memory.Span.IndexOf((byte)0x42);
```

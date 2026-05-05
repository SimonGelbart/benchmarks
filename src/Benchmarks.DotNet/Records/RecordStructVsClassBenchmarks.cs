using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Records;

// record class allocates on the GC heap every iteration — Gen0 pressure grows with N.
// record struct lives on the stack; the loop body is just register/stack operations.
// readonly record struct additionally signals immutability: the JIT can skip defensive copies
// when passing by `in`, and the compiler enforces no mutation after construction.
[MemoryDiagnoser]
[SimpleJob]
public class RecordStructVsClassBenchmarks
{
    [Params(100, 1_000)]
    public int N { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _ = RecordClass_Loop();
        _ = RecordStruct_Loop();
        _ = ReadonlyRecordStruct_Loop();
    }

    [Benchmark(Baseline = true)]
    public PointRecord RecordClass_Loop()
    {
        PointRecord last = new(0, 0.0);
        for (int i = 0; i < N; i++)
            last = new PointRecord(i, i * 1.5);
        return last;
    }

    [Benchmark]
    public PointRecordStruct RecordStruct_Loop()
    {
        PointRecordStruct last = new(0, 0.0);
        for (int i = 0; i < N; i++)
            last = new PointRecordStruct(i, i * 1.5);
        return last;
    }

    [Benchmark]
    public ReadonlyPointRecordStruct ReadonlyRecordStruct_Loop()
    {
        ReadonlyPointRecordStruct last = new(0, 0.0);
        for (int i = 0; i < N; i++)
            last = new ReadonlyPointRecordStruct(i, i * 1.5);
        return last;
    }
}

public record PointRecord(int X, double Y);
public record struct PointRecordStruct(int X, double Y);
public readonly record struct ReadonlyPointRecordStruct(int X, double Y);

using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Records;

// The generated Deconstruct(out T1, ...) is inlined by the JIT for small records,
// making positional deconstruct and direct property access produce identical machine code.
// Testing over an array of N records prevents constant-folding and shows realistic loop overhead.
// Pattern matching adds a null-check branch per iteration; switch expression adds exhaustiveness.
[MemoryDiagnoser]
[SimpleJob]
public class RecordDeconstructBenchmarks
{
    [Params(100, 1_000)]
    public int N { get; set; }

    private OrderRecord[] _orders = null!;

    [GlobalSetup]
    public void Setup()
    {
        _orders = Enumerable.Range(0, N)
            .Select(i => new OrderRecord(i, $"Item{i}", i * 0.99, i % 10 + 1))
            .ToArray();
        _ = DirectPropertyAccess();
        _ = PositionalDeconstruct();
        _ = PropertyPattern();
        _ = SwitchExpression();
    }

    [Benchmark(Baseline = true)]
    public double DirectPropertyAccess()
    {
        double total = 0;
        foreach (var o in _orders)
            total += o.Price * o.Quantity;
        return total;
    }

    // Generated Deconstruct() is inlined by JIT — should compile to the same code as DirectPropertyAccess
    [Benchmark]
    public double PositionalDeconstruct()
    {
        double total = 0;
        foreach (var o in _orders)
        {
            var (_, _, price, qty) = o;
            total += price * qty;
        }
        return total;
    }

    // Property pattern adds a null-check on each iteration
    [Benchmark]
    public double PropertyPattern()
    {
        double total = 0;
        foreach (var o in _orders)
            if (o is { Price: var p, Quantity: var q })
                total += p * q;
        return total;
    }

    // Switch expression: realistic multi-case dispatch — same null-check structure as PropertyPattern
    [Benchmark]
    public double SwitchExpression()
    {
        double total = 0;
        foreach (var o in _orders)
            total += o switch { { Price: var p, Quantity: var q } => p * q, _ => 0 };
        return total;
    }
}

public record OrderRecord(int Id, string Name, double Price, int Quantity);

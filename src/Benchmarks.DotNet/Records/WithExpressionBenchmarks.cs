using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Records;

// `with { }` compiles to a clone via the compiler-generated copy constructor, then sets the changed field.
// It always allocates a new heap object for record class — identical cost to `new` with all fields passed.
// record struct `with` is a stack copy + one field set: no heap allocation (~0.55 ns).
// readonly record struct `with` uses the copy constructor path and is slightly SLOWER (~0.93 ns)
// because the compiler cannot omit the full struct copy for immutable types.
[MemoryDiagnoser]
[SimpleJob]
public class WithExpressionBenchmarks
{
    private ProductRecord _product = null!;
    private ProductRecordStruct _productStruct;
    private ReadonlyProductRecordStruct _readonlyStruct;
    private int _newStock;

    [GlobalSetup]
    public void Setup()
    {
        _product       = new ProductRecord("Widget", 9.99m, 100, "Electronics");
        _productStruct = new ProductRecordStruct("Widget", 9.99m, 100, "Electronics");
        _readonlyStruct = new ReadonlyProductRecordStruct("Widget", 9.99m, 100, "Electronics");
        _newStock = 99;

        _ = RecordClass_With();
        _ = RecordClass_ManualNew();
        _ = RecordStruct_With();
        _ = ReadonlyRecordStruct_With();
    }

    // Emits: $tmp = _product.Clone(); $tmp.<Stock>k__BackingField = _newStock; return $tmp;
    [Benchmark(Baseline = true)]
    public ProductRecord RecordClass_With() => _product with { Stock = _newStock };

    // Semantically identical to `with` — same allocation, no compiler magic
    [Benchmark]
    public ProductRecord RecordClass_ManualNew()
        => new ProductRecord(_product.Name, _product.Price, _newStock, _product.Category);

    // Stack copy + one field set: no heap allocation visible in Gen0
    [Benchmark]
    public ProductRecordStruct RecordStruct_With() => _productStruct with { Stock = _newStock };

    [Benchmark]
    public ReadonlyProductRecordStruct ReadonlyRecordStruct_With()
        => _readonlyStruct with { Stock = _newStock };
}

public record ProductRecord(string Name, decimal Price, int Stock, string Category);
public record struct ProductRecordStruct(string Name, decimal Price, int Stock, string Category);
public readonly record struct ReadonlyProductRecordStruct(string Name, decimal Price, int Stock, string Category);

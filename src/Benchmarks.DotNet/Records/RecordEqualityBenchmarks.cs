using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Records;

// Records generate value-based Equals() that walks every field in declaration order.
// A sealed record lets the JIT devirtualize the equality call.
// Class reference equality is O(1); manual IEquatable<T> is equivalent to the record but explicit.
// Record struct equality is value-based but stack-allocated — no GC pressure.
[MemoryDiagnoser]
[SimpleJob]
public class RecordEqualityBenchmarks
{
    private PersonRecord _rA = null!;
    private PersonRecord _rB = null!;
    private PersonRecord _rDiff = null!;
    private SealedPersonRecord _srA = null!;
    private SealedPersonRecord _srB = null!;
    private PersonClass _cA = null!;
    private PersonClass _cB = null!;
    private PersonEquatable _eqA = null!;
    private PersonEquatable _eqB = null!;
    private PersonRecordStruct _sA;
    private PersonRecordStruct _sB;

    [GlobalSetup]
    public void Setup()
    {
        _rA    = new PersonRecord(1, "Alice", 30, "Paris", 100_000L);
        _rB    = new PersonRecord(1, "Alice", 30, "Paris", 100_000L);  // same values, different ref
        _rDiff = new PersonRecord(1, "Alice", 30, "Paris", 200_000L);  // last field differs → full traversal
        _srA   = new SealedPersonRecord(1, "Alice", 30, "Paris", 100_000L);
        _srB   = new SealedPersonRecord(1, "Alice", 30, "Paris", 100_000L);
        _cA    = new PersonClass { Id = 1, Name = "Alice", Age = 30, City = "Paris", Salary = 100_000L };
        _cB    = new PersonClass { Id = 1, Name = "Alice", Age = 30, City = "Paris", Salary = 100_000L };
        _eqA   = new PersonEquatable(1, "Alice", 30, "Paris", 100_000L);
        _eqB   = new PersonEquatable(1, "Alice", 30, "Paris", 100_000L);
        _sA    = new PersonRecordStruct(1, "Alice", 30, "Paris", 100_000L);
        _sB    = new PersonRecordStruct(1, "Alice", 30, "Paris", 100_000L);

        _ = Record_Equal();
        _ = Record_NotEqual();
        _ = SealedRecord_Equal();
        _ = Class_ReferenceEqual();
        _ = Class_ManualEqual();
        _ = RecordStruct_Equal();
    }

    [Benchmark(Baseline = true)]
    public bool Record_Equal() => _rA.Equals(_rB);

    // All fields compared before returning false — worst-case traversal cost
    [Benchmark]
    public bool Record_NotEqual() => _rA.Equals(_rDiff);

    [Benchmark]
    public bool SealedRecord_Equal() => _srA.Equals(_srB);

    // object.ReferenceEquals: single pointer comparison, no field traversal
    [Benchmark]
    public bool Class_ReferenceEqual() => ReferenceEquals(_cA, _cB);

    [Benchmark]
    public bool Class_ManualEqual() => _eqA.Equals(_eqB);

    [Benchmark]
    public bool RecordStruct_Equal() => _sA.Equals(_sB);
}

public record PersonRecord(int Id, string Name, int Age, string City, long Salary);
public sealed record SealedPersonRecord(int Id, string Name, int Age, string City, long Salary);
public record struct PersonRecordStruct(int Id, string Name, int Age, string City, long Salary);

public sealed class PersonClass
{
    public int Id { get; init; }
    public string Name { get; init; } = "";
    public int Age { get; init; }
    public string City { get; init; } = "";
    public long Salary { get; init; }
}

public sealed class PersonEquatable : IEquatable<PersonEquatable>
{
    public int Id { get; }
    public string Name { get; }
    public int Age { get; }
    public string City { get; }
    public long Salary { get; }

    public PersonEquatable(int id, string name, int age, string city, long salary)
    {
        Id = id; Name = name; Age = age; City = city; Salary = salary;
    }

    public bool Equals(PersonEquatable? other)
        => other is not null
            && Id == other.Id
            && Name == other.Name
            && Age == other.Age
            && City == other.City
            && Salary == other.Salary;

    public override bool Equals(object? obj) => Equals(obj as PersonEquatable);
    public override int GetHashCode() => HashCode.Combine(Id, Name, Age, City, Salary);
}

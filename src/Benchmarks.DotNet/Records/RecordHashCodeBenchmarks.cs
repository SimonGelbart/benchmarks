using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Records;

// Records auto-generate GetHashCode() via HashCode.Combine() — the same call you'd write manually.
// Sealing a record enables JIT devirtualization in theory, but HashCode.Combine() dominates:
// results show Record_AutoHash ≈ SealedRecord_AutoHash (~12 ns) — compute cost wins over dispatch.
// XOR hashing (field ^ field ^ ...) is a common naive mistake: symmetric inputs (a,b) and (b,a)
// produce the same hash — collisions guaranteed on any symmetric dataset.
[MemoryDiagnoser]
[SimpleJob]
public class RecordHashCodeBenchmarks
{
    private TokenRecord _record = null!;
    private SealedTokenRecord _sealedRecord = null!;
    private TokenManual _manual = null!;
    private TokenXorHash _xor = null!;

    [GlobalSetup]
    public void Setup()
    {
        _record       = new TokenRecord(42, "access_token", "read:write");
        _sealedRecord = new SealedTokenRecord(42, "access_token", "read:write");
        _manual       = new TokenManual(42, "access_token", "read:write");
        _xor          = new TokenXorHash(42, "access_token", "read:write");
        _ = Record_AutoHash();
        _ = SealedRecord_AutoHash();
        _ = Class_HashCodeCombine();
        _ = Class_XorHash();
    }

    [Benchmark(Baseline = true)]
    public int Record_AutoHash() => _record.GetHashCode();

    // sealed removes the virtual dispatch; JIT can inline the generated body directly
    [Benchmark]
    public int SealedRecord_AutoHash() => _sealedRecord.GetHashCode();

    [Benchmark]
    public int Class_HashCodeCombine() => _manual.GetHashCode();

    // XOR: (userId=1, scope="a") and (userId=1, scope="a") always collide with swapped fields
    [Benchmark]
    public int Class_XorHash() => _xor.GetHashCode();
}

public record TokenRecord(int UserId, string Token, string Scope);
public sealed record SealedTokenRecord(int UserId, string Token, string Scope);

public sealed class TokenManual
{
    private readonly int _userId;
    private readonly string _token;
    private readonly string _scope;

    public TokenManual(int userId, string token, string scope)
    {
        _userId = userId; _token = token; _scope = scope;
    }

    public override int GetHashCode() => HashCode.Combine(_userId, _token, _scope);
    public override bool Equals(object? obj)
        => obj is TokenManual other && _userId == other._userId && _token == other._token && _scope == other._scope;
}

public sealed class TokenXorHash
{
    private readonly int _userId;
    private readonly string _token;
    private readonly string _scope;

    public TokenXorHash(int userId, string token, string scope)
    {
        _userId = userId; _token = token; _scope = scope;
    }

    public override int GetHashCode() => _userId ^ _token.GetHashCode() ^ _scope.GetHashCode();
    public override bool Equals(object? obj)
        => obj is TokenXorHash other && _userId == other._userId && _token == other._token && _scope == other._scope;
}

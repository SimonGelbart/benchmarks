using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Json;

[MemoryDiagnoser]
[SimpleJob]
public class JsonBenchmarks
{
    private string _json = null!;
    private byte[] _jsonUtf8 = null!;

    [GlobalSetup]
    public void Setup()
    {
        var items = Enumerable.Range(0, 100)
            .Select(i => new DataItem(i, $"Name{i}", i * 1.5, i % 2 == 0))
            .ToList();
        _json = JsonSerializer.Serialize(items);
        _jsonUtf8 = Encoding.UTF8.GetBytes(_json);
        // JIT warm-up: compile all paths and trigger source-gen initialisation
        _ = Deserialize_Reflection();
        _ = Deserialize_SourceGenerated();
        _ = Deserialize_Reflection_Utf8();
        _ = Deserialize_SourceGenerated_Utf8();
        _ = Utf8JsonReader_CountObjects();
    }

    // --- Reflection-based vs source-generated deserialization ---

    [Benchmark(Baseline = true)]
    public List<DataItem>? Deserialize_Reflection()
        => JsonSerializer.Deserialize<List<DataItem>>(_json);

    [Benchmark]
    public List<DataItem>? Deserialize_SourceGenerated()
        => JsonSerializer.Deserialize(_json, DataItemContext.Default.ListDataItem);

    // --- String input vs UTF-8 bytes (avoids transcoding overhead) ---

    [Benchmark]
    public List<DataItem>? Deserialize_Reflection_Utf8()
        => JsonSerializer.Deserialize<List<DataItem>>(_jsonUtf8);

    [Benchmark]
    public List<DataItem>? Deserialize_SourceGenerated_Utf8()
        => JsonSerializer.Deserialize(_jsonUtf8, DataItemContext.Default.ListDataItem);

    // --- Utf8JsonReader: manual reading with zero allocation per token ---

    [Benchmark]
    public int Utf8JsonReader_CountObjects()
    {
        var reader = new Utf8JsonReader(_jsonUtf8);
        int count = 0;
        while (reader.Read())
        {
            if (reader.TokenType == JsonTokenType.StartObject)
            {
                count++;
            }
        }
        return count;
    }
}

public record DataItem(int Id, string Name, double Value, bool IsActive);

[JsonSerializable(typeof(DataItem))]
[JsonSerializable(typeof(List<DataItem>))]
internal partial class DataItemContext : JsonSerializerContext { }

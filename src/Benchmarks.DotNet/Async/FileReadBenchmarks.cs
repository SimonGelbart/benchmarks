using BenchmarkDotNet.Attributes;

namespace Benchmarks.DotNet.Async;

// Compares three strategies for reading all lines from a file.
// ReadAllLines loads everything into an array up front; ReadLines and IAsyncEnumerable stream.
// File is OS-cached after the first iteration, so results reflect enumeration overhead, not disk I/O.
[MemoryDiagnoser]
[SimpleJob]
public class FileReadBenchmarks
{
    private string _tempFilePath = null!;

    [GlobalSetup]
    public async Task Setup()
    {
        _tempFilePath = Path.GetTempFileName();
        File.WriteAllLines(_tempFilePath,
            Enumerable.Range(0, 1_000).Select(i => $"Line {i:D4}: {new string('x', 50)}"));
        // warm-up: JIT-compile all paths and prime the OS file cache
        _ = ReadAllLines_Buffered();
        _ = FileReadLines_Streaming();
        _ = await AsyncEnumerable_FileStreaming();
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        if (File.Exists(_tempFilePath))
        {
            File.Delete(_tempFilePath);
        }
    }

    [Benchmark(Baseline = true)]
    public int ReadAllLines_Buffered()
    {
        var lines = File.ReadAllLines(_tempFilePath);
        int count = 0;
        foreach (var _ in lines)
        {
            count++;
        }

        return count;
    }

    [Benchmark]
    public int FileReadLines_Streaming()
    {
        int count = 0;
        foreach (var _ in File.ReadLines(_tempFilePath))
        {
            count++;
        }

        return count;
    }

    [Benchmark]
    public async Task<int> AsyncEnumerable_FileStreaming()
    {
        int count = 0;
        await foreach (var _ in ReadFileAsync(_tempFilePath))
        {
            count++;
        }

        return count;
    }

    private static async IAsyncEnumerable<string> ReadFileAsync(string path)
    {
        using var reader = new StreamReader(path);
        string? line;
        while ((line = await reader.ReadLineAsync()) is not null)
        {
            yield return line;
        }
    }
}

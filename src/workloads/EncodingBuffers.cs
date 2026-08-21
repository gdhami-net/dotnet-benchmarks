using System.Buffers;
using System.Buffers.Text;
using System.Text;
using BenchmarkDotNet.Attributes;

namespace DotnetBenchmarks;

/// <summary>UTF-8 encode 5,000 strings: allocating GetBytes vs encoding into a rented buffer.</summary>
/// <remarks>On hot paths that feed sockets or files, encode into a rented or pooled buffer — the bytes were always going to be copied somewhere anyway; the throwaway array in the middle is pure GC pressure.</remarks>
[MemoryDiagnoser]
public class Utf8Encode
{
    private string[] _lines = null!;

    [GlobalSetup]
    public void Setup()
    {
        var rnd = new Random(42);
        _lines = Enumerable.Range(0, 5_000)
            .Select(i => $"order {i} for customer-{rnd.Next(500):D4} totalling {rnd.Next(100, 999)}.00")
            .ToArray();
    }

    /// <summary>Encoding.UTF8.GetBytes — a fresh byte[] per string.</summary>
    [Benchmark(Baseline = true)]
    public int GetBytes_alloc()
    {
        var total = 0;
        foreach (var s in _lines) total += Encoding.UTF8.GetBytes(s).Length;
        return total;
    }

    /// <summary>Encode into one rented buffer — reuse instead of allocate.</summary>
    [Benchmark]
    public int GetBytes_rented()
    {
        var buf = ArrayPool<byte>.Shared.Rent(1024);
        var total = 0;
        foreach (var s in _lines) total += Encoding.UTF8.GetBytes(s, 0, s.Length, buf, 0);
        ArrayPool<byte>.Shared.Return(buf);
        return total;
    }
}

/// <summary>Base64-encode a 64 KB payload: Convert.ToBase64String vs Base64.EncodeToUtf8 into a reusable buffer.</summary>
/// <remarks>Convert.ToBase64String makes a big UTF-16 string you usually re-encode right back to bytes. When the destination is bytes (HTTP, files), Base64.EncodeToUtf8 skips the string entirely.</remarks>
[MemoryDiagnoser]
public class Base64Encode
{
    private byte[] _payload = null!;
    private byte[] _dest = null!;

    [GlobalSetup]
    public void Setup()
    {
        _payload = new byte[65_536];
        new Random(42).NextBytes(_payload);
        _dest = new byte[Base64.GetMaxEncodedToUtf8Length(_payload.Length)];
    }

    /// <summary>Convert.ToBase64String — one large string allocation.</summary>
    [Benchmark(Baseline = true)]
    public int ToBase64String() => Convert.ToBase64String(_payload).Length;

    /// <summary>Base64.EncodeToUtf8 into a preallocated byte buffer.</summary>
    [Benchmark]
    public int EncodeToUtf8_buffer()
    {
        Base64.EncodeToUtf8(_payload, _dest, out _, out var written);
        return written;
    }
}

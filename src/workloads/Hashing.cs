using System.IO.Hashing;
using System.Security.Cryptography;
using BenchmarkDotNet.Attributes;

namespace DotnetBenchmarks;

/// <summary>Hash the same payload: cryptographic SHA-256 vs the non-cryptographic XxHash family — pick by threat model, know the cost.</summary>
/// <remarks>Pick by threat model, not speed: content addressing and checksums can take XxHash3's 10x win; anything security-relevant stays SHA-256 - which is already hardware-fast.</remarks>
[MemoryDiagnoser]
public class HashPayload
{
    [Params(1_024, 1_048_576)]
    public int Bytes;

    private byte[] _payload = null!;

    [GlobalSetup]
    public void Setup()
    {
        _payload = new byte[Bytes];
        new Random(42).NextBytes(_payload);
    }

    /// <summary>SHA-256 — cryptographic, hardware-accelerated on modern CPUs.</summary>
    [Benchmark(Baseline = true)]
    public byte[] Sha256() => SHA256.HashData(_payload);

    /// <summary>XxHash64 — fast non-cryptographic checksum (System.IO.Hashing).</summary>
    [Benchmark]
    public byte[] XxHash64_hash() => XxHash64.Hash(_payload);

    /// <summary>XxHash3 — the newer, usually faster member of the family.</summary>
    [Benchmark]
    public byte[] XxHash3_hash() => XxHash3.Hash(_payload);
}

/// <summary>Make 1,000 ids: random Guid v4 vs .NET 9's time-ordered v7 — v7 exists so your database index stops fragmenting.</summary>
/// <remarks>Guid.CreateVersion7 costs a whisker more to create and saves you from fragmented clustered indexes forever. For database keys, v7 is the new default.</remarks>
[MemoryDiagnoser]
public class MakeIds
{
    /// <summary>Guid.NewGuid — random v4.</summary>
    [Benchmark(Baseline = true)]
    public Guid Guid_v4()
    {
        var g = Guid.Empty;
        for (var i = 0; i < 1_000; i++) g = Guid.NewGuid();
        return g;
    }

    /// <summary>Guid.CreateVersion7 (.NET 9+) — time-ordered, index-friendly.</summary>
    [Benchmark]
    public Guid Guid_v7()
    {
        var g = Guid.Empty;
        for (var i = 0; i < 1_000; i++) g = Guid.CreateVersion7();
        return g;
    }
}

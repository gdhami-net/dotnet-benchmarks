using System.Collections.Frozen;
using System.Collections.Immutable;
using BenchmarkDotNet.Attributes;

namespace DotnetBenchmarks;

/// <summary>Look up 1,000 keys that EXIST: Dictionary vs FrozenDictionary vs ImmutableDictionary vs binary search over a sorted array.</summary>
/// <remarks>Build-once, read-forever dictionaries should be FrozenDictionary. Never use ImmutableDictionary for read performance - it's a versioning structure, not a fast map.</remarks>
[MemoryDiagnoser]
public class LookupHit
{
    [Params(1_000, 100_000)]
    public int Size;

    private string[] _probes = null!;
    private Dictionary<string, int> _dict = null!;
    private FrozenDictionary<string, int> _frozen = null!;
    private ImmutableDictionary<string, int> _immutable = null!;
    private string[] _sortedKeys = null!;

    [GlobalSetup]
    public void Setup()
    {
        var keys = Enumerable.Range(0, Size).Select(i => $"key-{i:D7}").ToArray();
        _dict = keys.Select((k, i) => (k, i)).ToDictionary(x => x.k, x => x.i);
        _frozen = _dict.ToFrozenDictionary();
        _immutable = _dict.ToImmutableDictionary();
        _sortedKeys = keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
        var rnd = new Random(42);
        _probes = Enumerable.Range(0, 1_000).Select(_ => keys[rnd.Next(keys.Length)]).ToArray();
    }

    /// <summary>Plain Dictionary — the default.</summary>
    [Benchmark(Baseline = true)]
    public int Dictionary_lookup()
    {
        var hits = 0;
        foreach (var p in _probes)
            if (_dict.TryGetValue(p, out _)) hits++;
        return hits;
    }

    /// <summary>FrozenDictionary (.NET 8+): built once, optimized for reads.</summary>
    [Benchmark]
    public int FrozenDictionary_lookup()
    {
        var hits = 0;
        foreach (var p in _probes)
            if (_frozen.TryGetValue(p, out _)) hits++;
        return hits;
    }

    /// <summary>ImmutableDictionary — immutability paid for with a tree, not a table.</summary>
    [Benchmark]
    public int ImmutableDictionary_lookup()
    {
        var hits = 0;
        foreach (var p in _probes)
            if (_immutable.TryGetValue(p, out _)) hits++;
        return hits;
    }

    /// <summary>Array.BinarySearch over sorted keys — O(log n) without a hash table.</summary>
    [Benchmark]
    public int SortedArray_binarysearch()
    {
        var hits = 0;
        foreach (var p in _probes)
            if (Array.BinarySearch(_sortedKeys, p, StringComparer.Ordinal) >= 0) hits++;
        return hits;
    }
}

/// <summary>The "what if" twin: the same four lookups when every key is ABSENT — miss cost is what degrades under attack or bad data.</summary>
/// <remarks>Check the miss cost, not just the hit cost - bad input and attacks are all misses. The ranking holds: frozen fastest, immutable slowest.</remarks>
[MemoryDiagnoser]
public class LookupMiss
{
    [Params(1_000, 100_000)]
    public int Size;

    private string[] _probes = null!;
    private Dictionary<string, int> _dict = null!;
    private FrozenDictionary<string, int> _frozen = null!;
    private ImmutableDictionary<string, int> _immutable = null!;
    private string[] _sortedKeys = null!;

    [GlobalSetup]
    public void Setup()
    {
        var keys = Enumerable.Range(0, Size).Select(i => $"key-{i:D7}").ToArray();
        _dict = keys.Select((k, i) => (k, i)).ToDictionary(x => x.k, x => x.i);
        _frozen = _dict.ToFrozenDictionary();
        _immutable = _dict.ToImmutableDictionary();
        _sortedKeys = keys.OrderBy(k => k, StringComparer.Ordinal).ToArray();
        _probes = Enumerable.Range(0, 1_000).Select(i => $"absent-{i:D7}").ToArray();
    }

    /// <summary>Dictionary, all misses.</summary>
    [Benchmark(Baseline = true)]
    public int Dictionary_miss()
    {
        var hits = 0;
        foreach (var p in _probes)
            if (_dict.TryGetValue(p, out _)) hits++;
        return hits;
    }

    /// <summary>FrozenDictionary, all misses.</summary>
    [Benchmark]
    public int FrozenDictionary_miss()
    {
        var hits = 0;
        foreach (var p in _probes)
            if (_frozen.TryGetValue(p, out _)) hits++;
        return hits;
    }

    /// <summary>ImmutableDictionary, all misses.</summary>
    [Benchmark]
    public int ImmutableDictionary_miss()
    {
        var hits = 0;
        foreach (var p in _probes)
            if (_immutable.TryGetValue(p, out _)) hits++;
        return hits;
    }

    /// <summary>Sorted-array binary search, all misses.</summary>
    [Benchmark]
    public int SortedArray_miss()
    {
        var hits = 0;
        foreach (var p in _probes)
            if (Array.BinarySearch(_sortedKeys, p, StringComparer.Ordinal) >= 0) hits++;
        return hits;
    }
}

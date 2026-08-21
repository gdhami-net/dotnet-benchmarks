using System.Text.RegularExpressions;
using BenchmarkDotNet.Attributes;

namespace DotnetBenchmarks;

/// <summary>The same email pattern over 5,000 mixed lines: interpreted vs Compiled vs source-generated regex.</summary>
/// <remarks>A static [GeneratedRegex] is the right default: compiled-class speed, no startup JIT cost, AOT-compatible. Never new up a Regex per call.</remarks>
[MemoryDiagnoser]
public partial class EmailMatching
{
    private const string Pattern = @"^[\w.+-]+@[\w-]+\.[\w.]+$";
    private static readonly Regex Interpreted = new(Pattern);
    private static readonly Regex Compiled = new(Pattern, RegexOptions.Compiled);

    [GeneratedRegex(Pattern)]
    private static partial Regex SourceGen();

    private string[] _lines = null!;

    [GlobalSetup]
    public void Setup()
    {
        var rnd = new Random(42);
        _lines = Enumerable.Range(0, 5_000)
            .Select(i => rnd.Next(2) == 0 ? $"user{i}@example{i % 40}.com" : $"not an email {i}")
            .ToArray();
    }

    /// <summary>new Regex(pattern) — interpreted at match time.</summary>
    [Benchmark(Baseline = true)]
    public int Interpreted_regex()
    {
        var hits = 0;
        foreach (var l in _lines)
            if (Interpreted.IsMatch(l)) hits++;
        return hits;
    }

    /// <summary>RegexOptions.Compiled — IL emitted at construction.</summary>
    [Benchmark]
    public int Compiled_regex()
    {
        var hits = 0;
        foreach (var l in _lines)
            if (Compiled.IsMatch(l)) hits++;
        return hits;
    }

    /// <summary>[GeneratedRegex] — C# generated at compile time, AOT-friendly.</summary>
    [Benchmark]
    public int SourceGen_regex()
    {
        var hits = 0;
        foreach (var l in _lines)
            if (SourceGen().IsMatch(l)) hits++;
        return hits;
    }
}

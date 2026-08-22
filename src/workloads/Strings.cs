using System.Buffers;
using System.Text;
using BenchmarkDotNet.Attributes;

namespace DotnetBenchmarks;

/// <summary>Build a 1,000-line CSV report four ways — including the naive += loop everyone writes first.</summary>
/// <remarks>Never build strings with += in a loop - it recopies everything each pass. StringBuilder for incremental building; Join/interpolation is fine for one-shot projections.</remarks>
[MemoryDiagnoser]
public class BuildReport
{
    private List<Order> _orders = null!;

    [GlobalSetup]
    public void Setup() => _orders = Data.Orders(1_000);

    /// <summary>StringBuilder with chained Appends — the textbook answer.</summary>
    [Benchmark(Baseline = true)]
    public string StringBuilder_append()
    {
        var sb = new StringBuilder();
        foreach (var o in _orders)
            sb.Append(o.Id).Append(';').Append(o.Customer).Append(';').Append(o.Total).AppendLine();
        return sb.ToString();
    }

    /// <summary>Naive string += in a loop — quadratic: every iteration copies everything so far.</summary>
    [Benchmark]
    public string Naive_plus_equals()
    {
        var s = "";
        foreach (var o in _orders)
            s += o.Id + ";" + o.Customer + ";" + o.Total + "\n";
        return s;
    }

    /// <summary>string.Join over an interpolated LINQ projection.</summary>
    [Benchmark]
    public string Join_interpolation() =>
        string.Join('\n', _orders.Select(o => $"{o.Id};{o.Customer};{o.Total}"));
}

/// <summary>Find delimiter characters in a haystack: classic IndexOfAny vs .NET 8+ SearchValues vs a manual loop.</summary>
/// <remarks>IndexOfAny with a small char set is already vectorized in modern .NET - SearchValues matches it here and pulls ahead as the set grows or matches get rarer. The hand-written loop is the only clear loser; either vectorized API halves it.</remarks>
[MemoryDiagnoser]
public class FindDelimiters
{
    [Params(1_000, 100_000)]
    public int Length;

    private static readonly char[] DelimiterChars = [';', ',', '\t', '|'];
    private static readonly SearchValues<char> DelimiterSearch = SearchValues.Create(";,\t|");
    private string _haystack = null!;

    [GlobalSetup]
    public void Setup()
    {
        var rnd = new Random(42);
        var chars = new char[Length];
        for (var i = 0; i < Length; i++)
            chars[i] = rnd.Next(50) == 0 ? ';' : (char)('a' + rnd.Next(26));
        _haystack = new string(chars);
    }

    /// <summary>string.IndexOfAny with a char array — the pre-.NET 8 idiom.</summary>
    [Benchmark(Baseline = true)]
    public int IndexOfAny_chars()
    {
        var count = 0;
        var span = _haystack.AsSpan();
        int i;
        while ((i = span.IndexOfAny(DelimiterChars)) >= 0)
        {
            count++;
            span = span[(i + 1)..];
        }
        return count;
    }

    /// <summary>SearchValues (.NET 8+): precomputed, vectorized set search.</summary>
    [Benchmark]
    public int SearchValues_chars()
    {
        var count = 0;
        var span = _haystack.AsSpan();
        int i;
        while ((i = span.IndexOfAny(DelimiterSearch)) >= 0)
        {
            count++;
            span = span[(i + 1)..];
        }
        return count;
    }

    /// <summary>A hand-written character loop — what the "I'll just write it myself" instinct produces.</summary>
    [Benchmark]
    public int Manual_loop()
    {
        var count = 0;
        foreach (var c in _haystack)
            if (c is ';' or ',' or '\t' or '|') count++;
        return count;
    }
}

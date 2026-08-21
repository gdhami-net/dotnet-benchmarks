using System.Buffers.Text;
using System.Globalization;
using System.Text;
using BenchmarkDotNet.Attributes;

namespace DotnetBenchmarks;

/// <summary>Parse 10,000 integers: Parse vs TryParse vs Utf8Parser straight off bytes.</summary>
/// <remarks>TryParse costs nothing over Parse - use it everywhere input can be wrong. Parsing straight from UTF-8 bytes skips the string entirely when you own the wire format.</remarks>
[MemoryDiagnoser]
public class ParseIntegers
{
    private string[] _strings = null!;
    private byte[][] _utf8 = null!;

    [GlobalSetup]
    public void Setup()
    {
        var rnd = new Random(42);
        _strings = Enumerable.Range(0, 10_000).Select(_ => rnd.Next(1_000_000).ToString()).ToArray();
        _utf8 = _strings.Select(Encoding.UTF8.GetBytes).ToArray();
    }

    /// <summary>int.Parse — throws on bad input, fine on good input.</summary>
    [Benchmark(Baseline = true)]
    public long Int_parse()
    {
        long sum = 0;
        foreach (var s in _strings) sum += int.Parse(s);
        return sum;
    }

    /// <summary>int.TryParse — the defensive twin.</summary>
    [Benchmark]
    public long Int_tryparse()
    {
        long sum = 0;
        foreach (var s in _strings)
            if (int.TryParse(s, out var v)) sum += v;
        return sum;
    }

    /// <summary>Utf8Parser over raw bytes — no string in sight.</summary>
    [Benchmark]
    public long Utf8Parser_bytes()
    {
        long sum = 0;
        foreach (var b in _utf8)
            if (Utf8Parser.TryParse(b, out int v, out _)) sum += v;
        return sum;
    }
}

/// <summary>Parse 10,000 timestamps: culture-hunting DateTime.Parse vs ParseExact vs TryParseExact.</summary>
/// <remarks>If you know the format, say so: ParseExact skips the format-guessing dance. DateTime.Parse is for genuinely unknown input, not for your own logs.</remarks>
[MemoryDiagnoser]
public class ParseTimestamps
{
    private const string Format = "yyyy-MM-dd HH:mm:ss";
    private string[] _stamps = null!;

    [GlobalSetup]
    public void Setup()
    {
        var rnd = new Random(42);
        var start = new DateTime(2026, 1, 1);
        _stamps = Enumerable.Range(0, 10_000)
            .Select(_ => start.AddSeconds(rnd.Next(10_000_000)).ToString(Format, CultureInfo.InvariantCulture))
            .ToArray();
    }

    /// <summary>DateTime.Parse — flexible, and it pays for the flexibility.</summary>
    [Benchmark(Baseline = true)]
    public long DateTime_parse()
    {
        long ticks = 0;
        foreach (var s in _stamps) ticks += DateTime.Parse(s, CultureInfo.InvariantCulture).Ticks;
        return ticks;
    }

    /// <summary>ParseExact with a known format.</summary>
    [Benchmark]
    public long DateTime_parseexact()
    {
        long ticks = 0;
        foreach (var s in _stamps) ticks += DateTime.ParseExact(s, Format, CultureInfo.InvariantCulture).Ticks;
        return ticks;
    }

    /// <summary>TryParseExact — exact format, no exceptions on the unhappy path.</summary>
    [Benchmark]
    public long DateTime_tryparseexact()
    {
        long ticks = 0;
        foreach (var s in _stamps)
            if (DateTime.TryParseExact(s, Format, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                ticks += d.Ticks;
        return ticks;
    }
}

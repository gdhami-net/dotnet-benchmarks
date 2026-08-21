using BenchmarkDotNet.Attributes;

namespace DotnetBenchmarks;

/// <summary>Sum 10,000 order totals: for vs foreach vs LINQ vs a span loop — the eternal argument, measured.</summary>
/// <remarks>Loops and LINQ are not rivals on cold paths - but in a hot loop, LINQ's delegate per element costs real time. Extract to an array/span when a loop shows up in a profile.</remarks>
[MemoryDiagnoser]
public class SumTotals
{
    private Order[] _orders = null!;
    private decimal[] _totals = null!;

    [GlobalSetup]
    public void Setup()
    {
        _orders = Data.Orders(10_000).ToArray();
        _totals = _orders.Select(o => o.Total).ToArray();
    }

    /// <summary>Classic indexed for loop.</summary>
    [Benchmark(Baseline = true)]
    public decimal For_loop()
    {
        decimal sum = 0;
        for (var i = 0; i < _orders.Length; i++) sum += _orders[i].Total;
        return sum;
    }

    /// <summary>foreach over the array.</summary>
    [Benchmark]
    public decimal Foreach_loop()
    {
        decimal sum = 0;
        foreach (var o in _orders) sum += o.Total;
        return sum;
    }

    /// <summary>LINQ Sum with a selector.</summary>
    [Benchmark]
    public decimal Linq_sum() => _orders.Sum(o => o.Total);

    /// <summary>foreach over a Span of pre-extracted totals.</summary>
    [Benchmark]
    public decimal Span_loop()
    {
        decimal sum = 0;
        foreach (var t in _totals.AsSpan()) sum += t;
        return sum;
    }
}

/// <summary>Count orders per customer: GroupBy vs .NET 9's CountBy vs a manual dictionary.</summary>
/// <remarks>GroupBy materializes every group just to count them. CountBy (or a manual dictionary of counters) does one pass with a fraction of the allocations.</remarks>
[MemoryDiagnoser]
public class CountPerCustomer
{
    private List<Order> _orders = null!;

    [GlobalSetup]
    public void Setup() => _orders = Data.Orders(10_000);

    /// <summary>GroupBy then Count — the idiom everyone reaches for.</summary>
    [Benchmark(Baseline = true)]
    public int GroupBy_count() =>
        _orders.GroupBy(o => o.Customer).Count(g => g.Count() > 10);

    /// <summary>CountBy (.NET 9+): one pass, no groups materialized.</summary>
    [Benchmark]
    public int CountBy_linq() =>
        _orders.CountBy(o => o.Customer).Count(kv => kv.Value > 10);

    /// <summary>A manual dictionary of counters.</summary>
    [Benchmark]
    public int Manual_dictionary()
    {
        var counts = new Dictionary<string, int>();
        foreach (var o in _orders)
        {
            counts.TryGetValue(o.Customer, out var c);
            counts[o.Customer] = c + 1;
        }
        var over = 0;
        foreach (var kv in counts)
            if (kv.Value > 10) over++;
        return over;
    }
}

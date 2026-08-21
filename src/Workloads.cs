using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using BenchmarkDotNet.Attributes;

namespace DotnetBenchmarks;

public record Order(int Id, string Customer, decimal Total, DateTime Placed, List<string> Tags);

file static class Data
{
    public static List<Order> Orders(int n)
    {
        var rnd = new Random(42);   // fixed seed — same data every run, every release
        var tags = new[] { "priority", "gift", "export", "fragile", "bulk" };
        return Enumerable.Range(1, n).Select(i => new Order(
            i,
            $"customer-{rnd.Next(1, 500):D4}",
            Math.Round((decimal)(rnd.NextDouble() * 900 + 100), 2),
            new DateTime(2026, 1, 1).AddMinutes(rnd.Next(0, 300_000)),
            [tags[rnd.Next(tags.Length)], tags[rnd.Next(tags.Length)]]
        )).ToList();
    }
}

[MemoryDiagnoser]
public class Json
{
    private List<Order> _orders = null!;
    private string _json = null!;

    [GlobalSetup]
    public void Setup()
    {
        _orders = Data.Orders(1_000);
        _json = JsonSerializer.Serialize(_orders);
    }

    [Benchmark]
    public string Serialize_1k_orders() => JsonSerializer.Serialize(_orders);

    [Benchmark]
    public List<Order>? Deserialize_1k_orders() => JsonSerializer.Deserialize<List<Order>>(_json);
}

[MemoryDiagnoser]
public class Linq
{
    private List<Order> _orders = null!;

    [GlobalSetup]
    public void Setup() => _orders = Data.Orders(10_000);

    [Benchmark]
    public int Where_select_sum() =>
        _orders.Where(o => o.Total > 500m).Select(o => o.Id).Sum();

    [Benchmark]
    public int GroupBy_customer() =>
        _orders.GroupBy(o => o.Customer).Count(g => g.Count() > 1);
}

[MemoryDiagnoser]
public class Collections
{
    private string[] _keys = null!;
    private Dictionary<string, int> _filled = null!;

    [GlobalSetup]
    public void Setup()
    {
        _keys = Enumerable.Range(0, 10_000).Select(i => $"key-{i:D6}").ToArray();
        _filled = _keys.Select((k, i) => (k, i)).ToDictionary(x => x.k, x => x.i);
    }

    [Benchmark]
    public Dictionary<string, int> Dictionary_fill_10k()
    {
        var d = new Dictionary<string, int>();
        for (var i = 0; i < _keys.Length; i++) d[_keys[i]] = i;
        return d;
    }

    [Benchmark]
    public int Dictionary_lookup_10k()
    {
        var hits = 0;
        for (var i = 0; i < _keys.Length; i++)
            if (_filled.TryGetValue(_keys[i], out _)) hits++;
        return hits;
    }
}

[MemoryDiagnoser]
public class Text
{
    private List<Order> _orders = null!;

    [GlobalSetup]
    public void Setup() => _orders = Data.Orders(1_000);

    [Benchmark]
    public string StringBuilder_report()
    {
        var sb = new StringBuilder();
        foreach (var o in _orders)
            sb.Append(o.Id).Append(';').Append(o.Customer).Append(';').Append(o.Total).AppendLine();
        return sb.ToString();
    }

    [Benchmark]
    public string Interpolation_join() =>
        string.Join('\n', _orders.Select(o => $"{o.Id};{o.Customer};{o.Total}"));
}

[MemoryDiagnoser]
public partial class Regexes
{
    private string[] _lines = null!;

    [GeneratedRegex(@"^[\w.+-]+@[\w-]+\.[\w.]+$")]
    private static partial Regex Email();

    [GlobalSetup]
    public void Setup()
    {
        var rnd = new Random(42);
        _lines = Enumerable.Range(0, 5_000)
            .Select(i => rnd.Next(2) == 0 ? $"user{i}@example{i % 40}.com" : $"not an email {i}")
            .ToArray();
    }

    [Benchmark]
    public int SourceGen_email_match()
    {
        var hits = 0;
        foreach (var l in _lines)
            if (Email().IsMatch(l)) hits++;
        return hits;
    }
}

[MemoryDiagnoser]
public class Sorting
{
    private int[] _template = null!;

    [GlobalSetup]
    public void Setup()
    {
        var rnd = new Random(42);
        _template = Enumerable.Range(0, 100_000).Select(_ => rnd.Next()).ToArray();
    }

    [Benchmark]
    public int[] ArraySort_100k()
    {
        var copy = (int[])_template.Clone();
        Array.Sort(copy);
        return copy;
    }
}

[MemoryDiagnoser]
public class Hashing
{
    private byte[] _payload = null!;

    [GlobalSetup]
    public void Setup()
    {
        _payload = new byte[1024 * 1024];
        new Random(42).NextBytes(_payload);
    }

    [Benchmark]
    public byte[] Sha256_1mb() => SHA256.HashData(_payload);
}

[MemoryDiagnoser]
public class Allocation
{
    [Benchmark]
    public int Small_object_churn()
    {
        var sum = 0;
        for (var i = 0; i < 10_000; i++)
        {
            var o = new Order(i, "c", 1m, default, []);
            sum += o.Id;
        }
        return sum;
    }
}

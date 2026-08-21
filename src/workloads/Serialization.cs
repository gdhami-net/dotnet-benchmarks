using System.Text.Json;
using System.Text.Json.Serialization;
using BenchmarkDotNet.Attributes;

namespace DotnetBenchmarks;

/// <summary>Serialize the same order list three ways: reflection-based System.Text.Json, its source-generated twin, and Newtonsoft.Json.</summary>
/// <remarks>Turn on the source generator: same API, same output, roughly a quarter faster and AOT-safe. Keep Newtonsoft only where its features (converters, LINQ-to-JSON) are actually used.</remarks>
[MemoryDiagnoser]
public class SerializeOrders
{
    [Params(100, 10_000)]
    public int N;

    private List<Order> _orders = null!;

    [GlobalSetup]
    public void Setup() => _orders = Data.Orders(N);

    /// <summary>System.Text.Json with reflection-driven metadata — the default most codebases run.</summary>
    [Benchmark(Baseline = true)]
    public string Stj_reflection() => JsonSerializer.Serialize(_orders);

    /// <summary>System.Text.Json with compile-time source-generated metadata — no runtime reflection.</summary>
    [Benchmark]
    public string Stj_sourcegen() => JsonSerializer.Serialize(_orders, OrderJsonContext.Default.ListOrder);

    /// <summary>Newtonsoft.Json — the library much of .NET migrated from.</summary>
    [Benchmark]
    public string Newtonsoft_json() => Newtonsoft.Json.JsonConvert.SerializeObject(_orders);
}

/// <summary>Read the same JSON back: reflection vs source-generated System.Text.Json vs Newtonsoft.</summary>
/// <remarks>Deserialization is where serializer choice hurts most - it runs on every request you receive. Source-gen System.Text.Json is the default to standardize on.</remarks>
[MemoryDiagnoser]
public class DeserializeOrders
{
    [Params(100, 10_000)]
    public int N;

    private string _json = null!;

    [GlobalSetup]
    public void Setup() => _json = JsonSerializer.Serialize(Data.Orders(N));

    /// <summary>System.Text.Json, reflection-driven metadata.</summary>
    [Benchmark(Baseline = true)]
    public List<Order>? Stj_reflection() => JsonSerializer.Deserialize<List<Order>>(_json);

    /// <summary>System.Text.Json, source-generated metadata.</summary>
    [Benchmark]
    public List<Order>? Stj_sourcegen() => JsonSerializer.Deserialize(_json, OrderJsonContext.Default.ListOrder);

    /// <summary>Newtonsoft.Json.</summary>
    [Benchmark]
    public List<Order>? Newtonsoft_json() => Newtonsoft.Json.JsonConvert.DeserializeObject<List<Order>>(_json);
}

[JsonSerializable(typeof(List<Order>))]
public partial class OrderJsonContext : JsonSerializerContext { }

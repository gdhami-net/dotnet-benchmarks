using System.Linq.Expressions;
using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.DependencyInjection;

namespace DotnetBenchmarks;

public class Widget
{
    public int Value { get; set; } = 42;
}

/// <summary>Create 10,000 instances: direct new vs Activator.CreateInstance vs a compiled expression.</summary>
/// <remarks>If a hot path creates objects from a Type, compile the constructor once (or use a source generator) — Activator per call is the tax you keep paying. And when the type is known at compile time, nothing beats plain new.</remarks>
[MemoryDiagnoser]
public class CreateInstances
{
    private static readonly Func<Widget> CompiledCtor =
        Expression.Lambda<Func<Widget>>(Expression.New(typeof(Widget))).Compile();

    /// <summary>Plain new — the compiler knows everything.</summary>
    [Benchmark(Baseline = true)]
    public int Direct_new()
    {
        var sum = 0;
        for (var i = 0; i < 10_000; i++) sum += new Widget().Value;
        return sum;
    }

    /// <summary>Activator.CreateInstance from a Type — reflection every call.</summary>
    [Benchmark]
    public int Activator_createinstance()
    {
        var sum = 0;
        for (var i = 0; i < 10_000; i++) sum += ((Widget)Activator.CreateInstance(typeof(Widget))!).Value;
        return sum;
    }

    /// <summary>An Expression-compiled constructor delegate — reflection once, then raw speed.</summary>
    [Benchmark]
    public int Compiled_expression()
    {
        var sum = 0;
        for (var i = 0; i < 10_000; i++) sum += CompiledCtor().Value;
        return sum;
    }
}

/// <summary>Resolve 10,000 services from Microsoft.Extensions.DependencyInjection: transient vs scoped-per-resolve vs singleton.</summary>
/// <remarks>Container resolution is cheap but never free — and creating a scope per resolve is the expensive part, not the lookup. Resolve once per scope, not per call, and let singletons be singletons.</remarks>
[MemoryDiagnoser]
public class ResolveServices
{
    private ServiceProvider _provider = null!;

    [GlobalSetup]
    public void Setup()
    {
        _provider = new ServiceCollection()
            .AddTransient<Widget>()
            .AddSingleton<List<Widget>>()
            .BuildServiceProvider();
    }

    [GlobalCleanup]
    public void Cleanup() => _provider.Dispose();

    /// <summary>Transient resolve straight from the root provider.</summary>
    [Benchmark(Baseline = true)]
    public int Transient_resolve()
    {
        var sum = 0;
        for (var i = 0; i < 10_000; i++) sum += _provider.GetRequiredService<Widget>().Value;
        return sum;
    }

    /// <summary>A new scope per resolve — the pattern that sneaks into middleware.</summary>
    [Benchmark]
    public int Scope_per_resolve()
    {
        var sum = 0;
        for (var i = 0; i < 10_000; i++)
        {
            using var scope = _provider.CreateScope();
            sum += scope.ServiceProvider.GetRequiredService<Widget>().Value;
        }
        return sum;
    }

    /// <summary>Singleton resolve — a dictionary lookup after the first call.</summary>
    [Benchmark]
    public int Singleton_resolve()
    {
        var sum = 0;
        for (var i = 0; i < 10_000; i++) sum += _provider.GetRequiredService<List<Widget>>().Count;
        return sum;
    }
}

using System.Numerics;
using System.Numerics.Tensors;
using BenchmarkDotNet.Attributes;

namespace DotnetBenchmarks;

/// <summary>Sum 100,000 floats: scalar loop vs hand-rolled Vector&lt;T&gt; SIMD vs TensorPrimitives.</summary>
/// <remarks>Reach for TensorPrimitives first: it's the SIMD win without writing SIMD, and it keeps improving with each release. Hand-rolled Vector&lt;T&gt; only earns its complexity when you need an operation TensorPrimitives doesn't ship.</remarks>
[MemoryDiagnoser]
public class SumFloats
{
    private float[] _values = null!;

    [GlobalSetup]
    public void Setup()
    {
        var rnd = new Random(42);
        _values = Enumerable.Range(0, 100_000).Select(_ => (float)rnd.NextDouble()).ToArray();
    }

    /// <summary>Plain scalar loop — one float at a time.</summary>
    [Benchmark(Baseline = true)]
    public float Scalar_loop()
    {
        var sum = 0f;
        foreach (var v in _values) sum += v;
        return sum;
    }

    /// <summary>Hand-written Vector&lt;float&gt; SIMD with a scalar tail.</summary>
    [Benchmark]
    public float Vector_simd()
    {
        var acc = Vector<float>.Zero;
        var span = _values.AsSpan();
        var i = 0;
        for (; i <= span.Length - Vector<float>.Count; i += Vector<float>.Count)
            acc += new Vector<float>(span.Slice(i, Vector<float>.Count));
        var sum = Vector.Sum(acc);
        for (; i < span.Length; i++) sum += span[i];
        return sum;
    }

    /// <summary>TensorPrimitives.Sum — the BCL's vectorized kernel.</summary>
    [Benchmark]
    public float TensorPrimitives_sum() => TensorPrimitives.Sum(_values);
}

/// <summary>Dot product of two 100,000-float vectors: scalar vs TensorPrimitives.</summary>
/// <remarks>If you're writing embeddings/similarity code by hand, stop: TensorPrimitives.Dot is the one-liner that's also the fast path.</remarks>
[MemoryDiagnoser]
public class DotProduct
{
    private float[] _a = null!;
    private float[] _b = null!;

    [GlobalSetup]
    public void Setup()
    {
        var rnd = new Random(42);
        _a = Enumerable.Range(0, 100_000).Select(_ => (float)rnd.NextDouble()).ToArray();
        _b = Enumerable.Range(0, 100_000).Select(_ => (float)rnd.NextDouble()).ToArray();
    }

    /// <summary>Scalar multiply-accumulate loop.</summary>
    [Benchmark(Baseline = true)]
    public float Scalar_dot()
    {
        var sum = 0f;
        for (var i = 0; i < _a.Length; i++) sum += _a[i] * _b[i];
        return sum;
    }

    /// <summary>TensorPrimitives.Dot.</summary>
    [Benchmark]
    public float TensorPrimitives_dot() => TensorPrimitives.Dot(_a, _b);
}

using System.Buffers;
using System.Runtime.CompilerServices;
using BenchmarkDotNet.Attributes;

namespace DotnetBenchmarks;

/// <summary>A 4 KB scratch buffer, 1,000 times: new array vs ArrayPool vs stackalloc.</summary>
/// <remarks>Temporary buffers in hot paths: stackalloc for small fixed sizes, ArrayPool for anything bigger or variable. A fresh new byte[] per call is a GC tax with no upside.</remarks>
[MemoryDiagnoser]
public class ScratchBuffers
{
    /// <summary>new byte[4096] every time — simple, and 4 MB of garbage per thousand calls.</summary>
    [Benchmark(Baseline = true)]
    public int New_array()
    {
        var sum = 0;
        for (var i = 0; i < 1_000; i++)
        {
            var buf = new byte[4096];
            buf[0] = (byte)i;
            sum += buf[0];
        }
        return sum;
    }

    /// <summary>ArrayPool rent/return — reuse instead of garbage.</summary>
    [Benchmark]
    public int ArrayPool_rent()
    {
        var pool = ArrayPool<byte>.Shared;
        var sum = 0;
        for (var i = 0; i < 1_000; i++)
        {
            var buf = pool.Rent(4096);
            buf[0] = (byte)i;
            sum += buf[0];
            pool.Return(buf);
        }
        return sum;
    }

    /// <summary>stackalloc inside a helper method — the frame (and the buffer) is reclaimed on every return. Never stackalloc directly in a loop: the stack only unwinds at method exit.</summary>
    [Benchmark]
    public int Stackalloc_span()
    {
        var sum = 0;
        for (var i = 0; i < 1_000; i++) sum += UseScratch(i);
        return sum;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static int UseScratch(int i)
    {
        Span<byte> buf = stackalloc byte[4096];
        buf[0] = (byte)i;
        return buf[0];
    }
}

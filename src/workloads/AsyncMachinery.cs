using System.Threading.Channels;
using BenchmarkDotNet.Attributes;

namespace DotnetBenchmarks;

/// <summary>Await 10,000 already-completed operations: Task vs ValueTask — the overhead argument, measured.</summary>
[MemoryDiagnoser]
public class AwaitOverhead
{
    /// <summary>Awaiting Task.FromResult in a loop — one allocation per call when not cached.</summary>
    [Benchmark(Baseline = true)]
    public async Task<int> Task_completed()
    {
        var sum = 0;
        for (var i = 0; i < 10_000; i++) sum += await GetTask(i);
        return sum;
    }

    /// <summary>Awaiting a completed ValueTask — no allocation on the synchronous path.</summary>
    [Benchmark]
    public async Task<int> ValueTask_completed()
    {
        var sum = 0;
        for (var i = 0; i < 10_000; i++) sum += await GetValueTask(i);
        return sum;
    }

    private static Task<int> GetTask(int i) => Task.FromResult(i);
    private static ValueTask<int> GetValueTask(int i) => new(i);
}

/// <summary>Push 10,000 items through a Channel and read them back: unbounded vs bounded.</summary>
[MemoryDiagnoser]
public class ChannelThroughput
{
    /// <summary>Channel.CreateUnbounded — no backpressure, no capacity checks.</summary>
    [Benchmark(Baseline = true)]
    public async Task<int> Unbounded_channel()
    {
        var ch = Channel.CreateUnbounded<int>();
        for (var i = 0; i < 10_000; i++) await ch.Writer.WriteAsync(i);
        ch.Writer.Complete();
        var sum = 0;
        await foreach (var v in ch.Reader.ReadAllAsync()) sum += v;
        return sum;
    }

    /// <summary>Channel.CreateBounded with room for everything — the capacity bookkeeping alone.</summary>
    [Benchmark]
    public async Task<int> Bounded_channel()
    {
        var ch = Channel.CreateBounded<int>(10_000);
        for (var i = 0; i < 10_000; i++) await ch.Writer.WriteAsync(i);
        ch.Writer.Complete();
        var sum = 0;
        await foreach (var v in ch.Reader.ReadAllAsync()) sum += v;
        return sum;
    }
}

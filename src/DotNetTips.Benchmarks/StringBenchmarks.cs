using BenchmarkDotNet.Attributes;
using DotNetTips.Core.PerformanceOptimization;

namespace DotNetTips.Benchmarks;

[MemoryDiagnoser]
[RankColumn]
public class StringBenchmarks
{
    private readonly List<string> _items = Enumerable.Range(0, 1000).Select(i => $"Item_{i}").ToList();

    [Benchmark(Baseline = true)]
    public string ConcatenateNaive()
    {
        return StringOptimization.ConcatenateNaive(_items);
    }

    [Benchmark]
    public string ConcatenateOptimized()
    {
        return StringOptimization.ConcatenateOptimized(_items, _items.Count * 10);
    }

    [Benchmark]
    public string JoinWithArrayPool()
    {
        return StringOptimization.JoinWithArrayPool(_items.ToArray(), ",");
    }
}

using BenchmarkDotNet.Attributes;
using DotNetTips.Core.Collections;

namespace DotNetTips.Benchmarks;

[MemoryDiagnoser]
[RankColumn]
public class CollectionBenchmarks
{
    private const int ItemCount = 10000;

    [Benchmark(Baseline = true)]
    public List<int> ListWithoutCapacity()
    {
        return CollectionPerformance.CreateListWithoutCapacity(ItemCount);
    }

    [Benchmark]
    public List<int> ListWithCapacity()
    {
        return CollectionPerformance.CreateListWithCapacity(ItemCount);
    }

    [Benchmark]
    public int[] ArrayOptimized()
    {
        return CollectionPerformance.CreateArrayOptimized(ItemCount);
    }

    [Benchmark]
    public int ProcessWithArrayPool()
    {
        return CollectionPerformance.ProcessWithArrayPool(ItemCount);
    }
}

using System.Buffers;
using System.Collections;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace DotNetTips.Core.Collections;

/// <summary>
/// Demonstrates collection performance optimization techniques including
/// choosing the right collection type, capacity optimization, and modern alternatives.
/// </summary>
public static class CollectionPerformance
{
    /// <summary>
    /// Demonstrates the performance impact of not setting initial capacity.
    /// List&lt;T&gt; starts with capacity 4 and doubles when full, causing multiple allocations.
    /// </summary>
    /// <param name="itemCount">Number of items to add</param>
    /// <returns>List without initial capacity</returns>
    public static List<int> CreateListWithoutCapacity(int itemCount)
    {
        var list = new List<int>(); // Default capacity = 0, then 4, 8, 16, 32...
        for (var i = 0; i < itemCount; i++)
        {
            list.Add(i); // May trigger multiple array reallocations
        }
        return list;
    }

    /// <summary>
    /// Optimized list creation with known capacity.
    /// Eliminates array reallocations, improving performance by ~30-50%.
    /// </summary>
    /// <param name="itemCount">Number of items to add</param>
    /// <returns>List with optimized capacity</returns>
    public static List<int> CreateListWithCapacity(int itemCount)
    {
        var list = new List<int>(itemCount); // Pre-allocate exact size
        for (var i = 0; i < itemCount; i++)
        {
            list.Add(i); // No reallocations needed
        }
        return list;
    }

    /// <summary>
    /// Demonstrates array performance for fixed-size collections.
    /// Arrays have better cache locality and lower overhead than List&lt;T&gt;.
    /// Best for: Known size, frequent access, minimal resizing.
    /// </summary>
    /// <param name="itemCount">Number of items</param>
    /// <returns>Initialized array</returns>
    public static int[] CreateArrayOptimized(int itemCount)
    {
        var array = new int[itemCount];
        for (var i = 0; i < itemCount; i++)
        {
            array[i] = i;
        }
        return array;
    }

    /// <summary>
    /// Uses Span&lt;T&gt; for stack-allocated collections when size is small and known.
    /// Zero heap allocations for collections up to ~1KB on the stack.
    /// CRITICAL: Only use for small collections (typically &lt; 1024 bytes).
    /// </summary>
    /// <param name="itemCount">Number of items (should be small, e.g., &lt; 256)</param>
    /// <returns>Sum of items</returns>
    public static int ProcessWithSpan(int itemCount)
    {
        Span<int> numbers = stackalloc int[itemCount]; // Stack allocation - very fast

        // Fill with values
        for (var i = 0; i < numbers.Length; i++)
        {
            numbers[i] = i;
        }

        // Process (e.g., sum)
        var sum = 0;
        foreach (var num in numbers)
        {
            sum += num;
        }

        return sum;
    }

    /// <summary>
    /// Demonstrates HashSet&lt;T&gt; for O(1) lookups vs List&lt;T&gt; O(n).
    /// Use HashSet when: Uniqueness required, frequent Contains() checks.
    /// </summary>
    /// <param name="items">Items to store</param>
    /// <param name="searchItems">Items to search for</param>
    /// <returns>Count of found items</returns>
    public static int UseHashSetForLookups(IEnumerable<int> items, IEnumerable<int> searchItems)
    {
        // HashSet provides O(1) average case lookup
        var set = new HashSet<int>(items);

        var foundCount = 0;
        foreach (var item in searchItems)
        {
            if (set.Contains(item)) // O(1) operation
            {
                foundCount++;
            }
        }

        return foundCount;
    }

    /// <summary>
    /// Demonstrates Dictionary capacity optimization to avoid rehashing.
    /// Dictionary rehashes when load factor exceeds threshold, which is expensive.
    /// </summary>
    /// <param name="keyValuePairs">Key-value pairs to add</param>
    /// <returns>Optimized dictionary</returns>
    public static Dictionary<string, int> CreateDictionaryOptimized(IEnumerable<KeyValuePair<string, int>> keyValuePairs)
    {
        var pairs = keyValuePairs.ToList();
        // Set capacity to avoid rehashing (dictionary resizes at ~75% capacity)
        var dictionary = new Dictionary<string, int>(capacity: pairs.Count);

        foreach (var pair in pairs)
        {
            dictionary[pair.Key] = pair.Value;
        }

        return dictionary;
    }

    /// <summary>
    /// Thread-safe collection using ConcurrentDictionary for parallel scenarios.
    /// Use when: Multiple threads need to read/write concurrently.
    /// Trade-off: Slightly slower than Dictionary in single-threaded scenarios.
    /// </summary>
    /// <param name="items">Items to process</param>
    /// <returns>Concurrent dictionary with processed results</returns>
    public static ConcurrentDictionary<int, string> UseConcurrentDictionary(IEnumerable<int> items)
    {
        var dictionary = new ConcurrentDictionary<int, string>();

        Parallel.ForEach(items, item =>
        {
            // Thread-safe addition using AddOrUpdate
            dictionary.AddOrUpdate(
                key: item,
                addValueFactory: k => $"Value_{k}",
                updateValueFactory: (k, existing) => $"Updated_{k}");
        });

        return dictionary;
    }

    /// <summary>
    /// Demonstrates ConcurrentBag for unordered producer-consumer scenarios.
    /// Best for: Temporary storage in parallel operations, order doesn't matter.
    /// </summary>
    /// <param name="itemCount">Number of items to process</param>
    /// <returns>Concurrent bag with results</returns>
    public static ConcurrentBag<int> UseConcurrentBag(int itemCount)
    {
        var bag = new ConcurrentBag<int>();

        Parallel.For(0, itemCount, i =>
        {
            // Thread-safe addition - very efficient for parallel adds
            bag.Add(i * 2);
        });

        return bag;
    }

    /// <summary>
    /// Uses ArrayPool for efficient array reuse in high-throughput scenarios.
    /// Reduces GC pressure by reusing arrays instead of allocating new ones.
    /// IMPORTANT: Always return arrays to the pool in a finally block.
    /// </summary>
    /// <param name="itemCount">Number of items to process</param>
    /// <returns>Processed result</returns>
    public static int ProcessWithArrayPool(int itemCount)
    {
        // Rent array from shared pool (may be larger than requested)
        var array = ArrayPool<int>.Shared.Rent(itemCount);
        try
        {
            // Initialize data
            for (var i = 0; i < itemCount; i++)
            {
                array[i] = i;
            }

            // Process data
            var sum = 0;
            for (var i = 0; i < itemCount; i++)
            {
                sum += array[i];
            }

            return sum;
        }
        finally
        {
            // CRITICAL: Always return to pool, optionally clear sensitive data
            ArrayPool<int>.Shared.Return(array, clearArray: false);
        }
    }

    /// <summary>
    /// Custom collection using struct enumerator to avoid boxing allocations.
    /// Improves performance in tight loops by eliminating interface dispatch.
    /// </summary>
    public sealed class OptimizedIntCollection : IEnumerable<int>
    {
        private readonly int[] _items;

        public OptimizedIntCollection(int[] items)
        {
            _items = items;
        }

        // Struct enumerator avoids heap allocation
        public Enumerator GetEnumerator() => new(_items);

        IEnumerator<int> IEnumerable<int>.GetEnumerator() => GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public struct Enumerator : IEnumerator<int>
        {
            private readonly int[] _items;
            private int _index;

            internal Enumerator(int[] items)
            {
                _items = items;
                _index = -1;
            }

            public bool MoveNext()
            {
                _index++;
                return _index < _items.Length;
            }

            public int Current => _items[_index];

            object IEnumerator.Current => Current;

            public void Reset() => _index = -1;

            public void Dispose() { }
        }
    }

    /// <summary>
    /// Demonstrates CollectionsMarshal for direct memory access to List internals.
    /// WARNING: Advanced technique - use with caution. Modifying span affects original list.
    /// </summary>
    /// <param name="list">List to access</param>
    /// <returns>Sum of all elements</returns>
    public static int AccessListInternalSpan(List<int> list)
    {
        // Get direct access to List's internal array without copying
        var span = CollectionsMarshal.AsSpan(list);

        var sum = 0;
        foreach (var value in span)
        {
            sum += value;
        }

        return sum;
    }

    /// <summary>
    /// Demonstrates SortedSet for maintaining sorted order with O(log n) operations.
    /// Use when: Need sorted unique elements, frequent range queries.
    /// </summary>
    /// <param name="items">Items to sort</param>
    /// <returns>Sorted set</returns>
    public static SortedSet<int> UseSortedSet(IEnumerable<int> items)
    {
        var sortedSet = new SortedSet<int>(items);

        // Get range efficiently
        var subset = sortedSet.GetViewBetween(10, 50);

        return sortedSet;
    }

    /// <summary>
    /// Demonstrates Queue&lt;T&gt; for FIFO scenarios with optimal performance.
    /// Better than List for queue operations due to circular buffer implementation.
    /// </summary>
    /// <param name="capacity">Initial capacity</param>
    /// <returns>Configured queue</returns>
    public static Queue<string> UseQueueOptimized(int capacity)
    {
        var queue = new Queue<string>(capacity); // Pre-allocate to avoid resizing

        for (var i = 0; i < capacity; i++)
        {
            queue.Enqueue($"Item_{i}");
        }

        return queue;
    }

    /// <summary>
    /// Demonstrates Stack&lt;T&gt; for LIFO scenarios with optimal performance.
    /// </summary>
    /// <param name="capacity">Initial capacity</param>
    /// <returns>Configured stack</returns>
    public static Stack<string> UseStackOptimized(int capacity)
    {
        var stack = new Stack<string>(capacity);

        for (var i = 0; i < capacity; i++)
        {
            stack.Push($"Item_{i}");
        }

        return stack;
    }
}

using Microsoft.Extensions.Caching.Memory;
using System.Collections.Concurrent;

namespace DotNetTips.Core.Algorithms;

/// <summary>
/// Demonstrates common algorithms, data structures, and caching strategies
/// for everyday programming scenarios.
/// </summary>
public static class AlgorithmsAndCaching
{
    #region Sorting Algorithms

    /// <summary>
    /// Quick Sort: Average O(n log n), worst case O(n²).
    /// Use for: General-purpose sorting, in-place sorting needed.
    /// </summary>
    public static void QuickSort<T>(T[] array, int low, int high) where T : IComparable<T>
    {
        if (low < high)
        {
            var pi = Partition(array, low, high);
            QuickSort(array, low, pi - 1);
            QuickSort(array, pi + 1, high);
        }
    }

    private static int Partition<T>(T[] array, int low, int high) where T : IComparable<T>
    {
        var pivot = array[high];
        var i = low - 1;

        for (var j = low; j < high; j++)
        {
            if (array[j].CompareTo(pivot) <= 0)
            {
                i++;
                (array[i], array[j]) = (array[j], array[i]);
            }
        }

        (array[i + 1], array[high]) = (array[high], array[i + 1]);
        return i + 1;
    }

    /// <summary>
    /// Merge Sort: O(n log n) guaranteed, stable sort.
    /// Use for: Guaranteed performance, need stable sort.
    /// </summary>
    public static T[] MergeSort<T>(T[] array) where T : IComparable<T>
    {
        if (array.Length <= 1)
            return array;

        var mid = array.Length / 2;
        var left = MergeSort(array.Take(mid).ToArray());
        var right = MergeSort(array.Skip(mid).ToArray());

        return Merge(left, right);
    }

    private static T[] Merge<T>(T[] left, T[] right) where T : IComparable<T>
    {
        var result = new T[left.Length + right.Length];
        int i = 0, j = 0, k = 0;

        while (i < left.Length && j < right.Length)
        {
            if (left[i].CompareTo(right[j]) <= 0)
            {
                result[k++] = left[i++];
            }
            else
            {
                result[k++] = right[j++];
            }
        }

        while (i < left.Length)
            result[k++] = left[i++];

        while (j < right.Length)
            result[k++] = right[j++];

        return result;
    }

    #endregion

    #region Searching Algorithms

    /// <summary>
    /// Binary Search: O(log n) for sorted arrays.
    /// Must be sorted first!
    /// </summary>
    public static int BinarySearch<T>(T[] sortedArray, T target) where T : IComparable<T>
    {
        var left = 0;
        var right = sortedArray.Length - 1;

        while (left <= right)
        {
            var mid = left + (right - left) / 2;
            var comparison = sortedArray[mid].CompareTo(target);

            if (comparison == 0)
                return mid;

            if (comparison < 0)
                left = mid + 1;
            else
                right = mid - 1;
        }

        return -1; // Not found
    }

    /// <summary>
    /// Linear Search: O(n), works on unsorted arrays.
    /// Use for: Small arrays, unsorted data.
    /// </summary>
    public static int LinearSearch<T>(T[] array, T target) where T : IEquatable<T>
    {
        for (var i = 0; i < array.Length; i++)
        {
            if (array[i].Equals(target))
                return i;
        }

        return -1;
    }

    #endregion

    #region Data Structures

    /// <summary>
    /// LRU Cache: Least Recently Used cache with O(1) operations.
    /// Use for: Fixed-size cache with automatic eviction.
    /// </summary>
    public class LruCache<TKey, TValue> where TKey : notnull
    {
        private readonly int _capacity;
        private readonly Dictionary<TKey, LinkedListNode<CacheItem>> _cache;
        private readonly LinkedList<CacheItem> _lruList;

        public LruCache(int capacity)
        {
            _capacity = capacity;
            _cache = new Dictionary<TKey, LinkedListNode<CacheItem>>(capacity);
            _lruList = new LinkedList<CacheItem>();
        }

        public bool TryGet(TKey key, out TValue? value)
        {
            if (_cache.TryGetValue(key, out var node))
            {
                // Move to front (most recently used)
                _lruList.Remove(node);
                _lruList.AddFirst(node);

                value = node.Value.Value;
                return true;
            }

            value = default;
            return false;
        }

        public void Add(TKey key, TValue value)
        {
            if (_cache.TryGetValue(key, out var existingNode))
            {
                // Update existing
                existingNode.Value.Value = value;
                _lruList.Remove(existingNode);
                _lruList.AddFirst(existingNode);
                return;
            }

            if (_cache.Count >= _capacity)
            {
                // Remove least recently used
                var last = _lruList.Last;
                if (last != null)
                {
                    _lruList.RemoveLast();
                    _cache.Remove(last.Value.Key);
                }
            }

            // Add new item
            var cacheItem = new CacheItem { Key = key, Value = value };
            var node = new LinkedListNode<CacheItem>(cacheItem);
            _lruList.AddFirst(node);
            _cache[key] = node;
        }

        private class CacheItem
        {
            public TKey Key { get; set; } = default!;
            public TValue Value { get; set; } = default!;
        }
    }

    /// <summary>
    /// Trie (Prefix Tree): O(m) operations where m is string length.
    /// Use for: Autocomplete, spell checking, IP routing.
    /// </summary>
    public class Trie
    {
        private class TrieNode
        {
            public Dictionary<char, TrieNode> Children { get; } = new();
            public bool IsEndOfWord { get; set; }
        }

        private readonly TrieNode _root = new();

        public void Insert(string word)
        {
            var node = _root;
            foreach (var ch in word)
            {
                if (!node.Children.ContainsKey(ch))
                {
                    node.Children[ch] = new TrieNode();
                }
                node = node.Children[ch];
            }
            node.IsEndOfWord = true;
        }

        public bool Search(string word)
        {
            var node = FindNode(word);
            return node != null && node.IsEndOfWord;
        }

        public bool StartsWith(string prefix)
        {
            return FindNode(prefix) != null;
        }

        private TrieNode? FindNode(string prefix)
        {
            var node = _root;
            foreach (var ch in prefix)
            {
                if (!node.Children.TryGetValue(ch, out var nextNode))
                {
                    return null;
                }
                node = nextNode;
            }
            return node;
        }

        public List<string> GetWordsWithPrefix(string prefix)
        {
            var results = new List<string>();
            var node = FindNode(prefix);

            if (node != null)
            {
                CollectWords(node, prefix, results);
            }

            return results;
        }

        private void CollectWords(TrieNode node, string currentWord, List<string> results)
        {
            if (node.IsEndOfWord)
            {
                results.Add(currentWord);
            }

            foreach (var (ch, childNode) in node.Children)
            {
                CollectWords(childNode, currentWord + ch, results);
            }
        }
    }

    #endregion

    #region Caching Strategies

    /// <summary>
    /// In-memory caching with IMemoryCache.
    /// Use for: Single-server applications, fast access needed.
    /// </summary>
    public class MemoryCacheExample
    {
        private readonly IMemoryCache _cache;

        public MemoryCacheExample(IMemoryCache cache)
        {
            _cache = cache;
        }

        public async Task<T> GetOrAddAsync<T>(
            string key,
            Func<Task<T>> factory,
            TimeSpan? absoluteExpiration = null)
        {
            if (_cache.TryGetValue(key, out T? cached))
            {
                return cached!;
            }

            var value = await factory();

            var options = new MemoryCacheEntryOptions();

            if (absoluteExpiration.HasValue)
            {
                options.AbsoluteExpirationRelativeToNow = absoluteExpiration;
            }
            else
            {
                // Default: Sliding expiration of 5 minutes
                options.SlidingExpiration = TimeSpan.FromMinutes(5);
            }

            // Size limit to prevent memory exhaustion
            options.Size = 1;

            _cache.Set(key, value, options);

            return value;
        }

        public void Remove(string key)
        {
            _cache.Remove(key);
        }
    }

    /// <summary>
    /// Two-level caching: Memory cache + distributed cache.
    /// Provides speed of memory cache with scalability of distributed cache.
    /// </summary>
    public class HybridCacheExample
    {
        private readonly IMemoryCache _memoryCache;
        private readonly TimeSpan _memoryExpiration = TimeSpan.FromMinutes(5);
        private readonly TimeSpan _distributedExpiration = TimeSpan.FromHours(1);

        public HybridCacheExample(IMemoryCache memoryCache)
        {
            _memoryCache = memoryCache;
        }

        public async Task<T?> GetOrAddAsync<T>(
            string key,
            Func<Task<T>> factory) where T : class
        {
            // Try memory cache first (fastest)
            if (_memoryCache.TryGetValue(key, out T? cached))
            {
                return cached;
            }

            // TODO: Try distributed cache (Redis, etc.)
            // var distributedValue = await _distributedCache.GetAsync<T>(key);
            // if (distributedValue != null) return distributedValue;

            // Load from source
            var value = await factory();

            // Store in both caches
            _memoryCache.Set(key, value, _memoryExpiration);
            // await _distributedCache.SetAsync(key, value, _distributedExpiration);

            return value;
        }
    }

    /// <summary>
    /// Cache-aside pattern with ConcurrentDictionary.
    /// Manual cache management for fine-grained control.
    /// </summary>
    public class CacheAsideExample<TKey, TValue> where TKey : notnull
    {
        private readonly ConcurrentDictionary<TKey, CachedItem<TValue>> _cache = new();
        private readonly TimeSpan _expiration;

        public CacheAsideExample(TimeSpan expiration)
        {
            _expiration = expiration;
        }

        public async Task<TValue> GetOrAddAsync(
            TKey key,
            Func<TKey, Task<TValue>> factory)
        {
            if (_cache.TryGetValue(key, out var cachedItem))
            {
                if (DateTime.UtcNow < cachedItem.Expiration)
                {
                    return cachedItem.Value;
                }

                // Expired - remove
                _cache.TryRemove(key, out _);
            }

            var value = await factory(key);

            _cache[key] = new CachedItem<TValue>
            {
                Value = value,
                Expiration = DateTime.UtcNow.Add(_expiration)
            };

            return value;
        }

        public void Invalidate(TKey key)
        {
            _cache.TryRemove(key, out _);
        }

        public void Clear()
        {
            _cache.Clear();
        }

        private class CachedItem<T>
        {
            public required T Value { get; init; }
            public required DateTime Expiration { get; init; }
        }
    }

    #endregion

    #region Rate Limiting

    /// <summary>
    /// Token bucket rate limiter: Smooth rate limiting.
    /// Use for: API rate limiting, resource throttling.
    /// </summary>
    public class TokenBucketRateLimiter
    {
        private readonly int _bucketSize;
        private readonly int _refillRate; // Tokens per second
        private int _tokens;
        private DateTime _lastRefill;
        private readonly SemaphoreSlim _lock = new(1, 1);

        public TokenBucketRateLimiter(int bucketSize, int refillRate)
        {
            _bucketSize = bucketSize;
            _refillRate = refillRate;
            _tokens = bucketSize;
            _lastRefill = DateTime.UtcNow;
        }

        public async Task<bool> TryConsumeAsync(int tokens = 1)
        {
            await _lock.WaitAsync();
            try
            {
                Refill();

                if (_tokens >= tokens)
                {
                    _tokens -= tokens;
                    return true;
                }

                return false;
            }
            finally
            {
                _lock.Release();
            }
        }

        private void Refill()
        {
            var now = DateTime.UtcNow;
            var elapsed = (now - _lastRefill).TotalSeconds;
            var tokensToAdd = (int)(elapsed * _refillRate);

            if (tokensToAdd > 0)
            {
                _tokens = Math.Min(_bucketSize, _tokens + tokensToAdd);
                _lastRefill = now;
            }
        }
    }

    /// <summary>
    /// Sliding window rate limiter: Precise time-based limiting.
    /// </summary>
    public class SlidingWindowRateLimiter
    {
        private readonly ConcurrentQueue<DateTime> _requests = new();
        private readonly int _maxRequests;
        private readonly TimeSpan _window;
        private readonly SemaphoreSlim _lock = new(1, 1);

        public SlidingWindowRateLimiter(int maxRequests, TimeSpan window)
        {
            _maxRequests = maxRequests;
            _window = window;
        }

        public async Task<bool> TryAcquireAsync()
        {
            await _lock.WaitAsync();
            try
            {
                var now = DateTime.UtcNow;
                var cutoff = now - _window;

                // Remove old requests
                while (_requests.TryPeek(out var timestamp) && timestamp < cutoff)
                {
                    _requests.TryDequeue(out _);
                }

                if (_requests.Count < _maxRequests)
                {
                    _requests.Enqueue(now);
                    return true;
                }

                return false;
            }
            finally
            {
                _lock.Release();
            }
        }
    }

    #endregion

    #region Performance Tips

    /// <summary>
    /// Demonstrates choosing the right data structure for the scenario.
    /// </summary>
    public static class DataStructureSelection
    {
        // Use List<T> when: Sequential access, indexed lookups, frequent Add()
        // Use LinkedList<T> when: Frequent insertions/deletions in middle
        // Use HashSet<T> when: Uniqueness, fast Contains()
        // Use Dictionary<K,V> when: Key-value lookup
        // Use SortedSet<T> when: Sorted unique items, range queries
        // Use Queue<T> when: FIFO processing
        // Use Stack<T> when: LIFO processing
        // Use ConcurrentDictionary when: Thread-safe dictionary needed
        // Use ConcurrentQueue when: Thread-safe FIFO needed

        public static void DemonstrateSelection()
        {
            // Fast lookups
            var uniqueItems = new HashSet<int> { 1, 2, 3 };
            var exists = uniqueItems.Contains(2); // O(1)

            // Key-value mapping
            var dict = new Dictionary<string, int> { ["key"] = 42 };
            var value = dict["key"]; // O(1)

            // Sorted items
            var sorted = new SortedSet<int> { 3, 1, 2 }; // Automatically sorted
            var range = sorted.GetViewBetween(1, 2); // Efficient range query
        }
    }

    #endregion
}

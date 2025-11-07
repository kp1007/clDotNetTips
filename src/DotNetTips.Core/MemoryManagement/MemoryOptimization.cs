using Microsoft.Extensions.ObjectPool;
using System.Buffers;
using System.Runtime.CompilerServices;

namespace DotNetTips.Core.MemoryManagement;

/// <summary>
/// Demonstrates advanced memory management techniques including IDisposable,
/// memory pooling, struct optimization, and GC management.
/// </summary>
public static class MemoryOptimization
{
    /// <summary>
    /// Demonstrates proper IDisposable implementation pattern.
    /// Always implement IDisposable for classes holding unmanaged resources.
    /// </summary>
    public class ResourceHolder : IDisposable
    {
        private FileStream? _fileStream;
        private bool _disposed;

        public ResourceHolder(string filePath)
        {
            _fileStream = File.OpenRead(filePath);
        }

        public void DoWork()
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            // Use _fileStream
        }

        // Public Dispose method
        public void Dispose()
        {
            Dispose(disposing: true);
            GC.SuppressFinalize(this); // Prevent finalizer from running
        }

        // Protected Dispose pattern
        protected virtual void Dispose(bool disposing)
        {
            if (_disposed) return;

            if (disposing)
            {
                // Dispose managed resources
                _fileStream?.Dispose();
                _fileStream = null;
            }

            // Free unmanaged resources here if any

            _disposed = true;
        }

        // Finalizer (only if holding unmanaged resources)
        ~ResourceHolder()
        {
            Dispose(disposing: false);
        }
    }

    /// <summary>
    /// Demonstrates using statement for automatic disposal.
    /// Compiler generates try-finally block with Dispose() call.
    /// </summary>
    public static void UseUsingStatement(string filePath)
    {
        using var resource = new ResourceHolder(filePath);
        resource.DoWork();
        // Dispose() called automatically at end of scope
    }

    /// <summary>
    /// Demonstrates using declaration (C# 8+) for cleaner code.
    /// </summary>
    public static string ReadFileContent(string filePath)
    {
        using var reader = new StreamReader(filePath);
        return reader.ReadToEnd();
        // reader.Dispose() called at end of method
    }

    /// <summary>
    /// Demonstrates ArrayPool&lt;T&gt; for efficient array reuse.
    /// Reduces GC pressure in high-throughput scenarios.
    /// CRITICAL: Always return arrays to pool in finally block.
    /// </summary>
    public static byte[] ProcessDataWithArrayPool(int size)
    {
        var buffer = ArrayPool<byte>.Shared.Rent(size);
        try
        {
            // Process data
            for (var i = 0; i < size; i++)
            {
                buffer[i] = (byte)(i % 256);
            }

            // Copy to result array
            var result = new byte[size];
            Array.Copy(buffer, result, size);
            return result;
        }
        finally
        {
            // CRITICAL: Always return to pool
            ArrayPool<byte>.Shared.Return(buffer, clearArray: true); // Clear for security
        }
    }

    /// <summary>
    /// Demonstrates MemoryPool&lt;T&gt; for managed memory buffers.
    /// Similar to ArrayPool but provides IMemoryOwner interface.
    /// </summary>
    public static ReadOnlyMemory<int> ProcessWithMemoryPool(int size)
    {
        using var memoryOwner = MemoryPool<int>.Shared.Rent(size);
        var memory = memoryOwner.Memory[..size];

        var span = memory.Span;
        for (var i = 0; i < span.Length; i++)
        {
            span[i] = i * 2;
        }

        // Copy to permanent storage before returning memory
        var result = new int[size];
        memory.CopyTo(result);
        return result;
    }

    /// <summary>
    /// Demonstrates ObjectPool&lt;T&gt; for expensive object reuse.
    /// Ideal for: StringBuilder, HttpClient, expensive objects.
    /// </summary>
    public class StringBuilderPoolPolicy : IPooledObjectPolicy<System.Text.StringBuilder>
    {
        public System.Text.StringBuilder Create()
        {
            return new System.Text.StringBuilder(256);
        }

        public bool Return(System.Text.StringBuilder obj)
        {
            if (obj.Capacity > 4096)
            {
                // Don't pool if too large
                return false;
            }

            obj.Clear();
            return true;
        }
    }

    public static string UseObjectPool(ObjectPool<System.Text.StringBuilder> pool, string[] parts)
    {
        var builder = pool.Get();
        try
        {
            foreach (var part in parts)
            {
                builder.Append(part);
            }
            return builder.ToString();
        }
        finally
        {
            pool.Return(builder);
        }
    }

    /// <summary>
    /// Demonstrates struct vs class performance implications.
    /// Structs: Stack allocated, no GC overhead, value semantics.
    /// Use for: Small data types (typically &lt;= 16 bytes), immutable data.
    /// </summary>
    public readonly struct Point // Readonly struct for immutability
    {
        public Point(int x, int y)
        {
            X = x;
            Y = y;
        }

        public int X { get; }
        public int Y { get; }

        // Implement equality for value semantics
        public override bool Equals(object? obj) =>
            obj is Point other && X == other.X && Y == other.Y;

        public override int GetHashCode() => HashCode.Combine(X, Y);
    }

    /// <summary>
    /// Demonstrates ref struct for stack-only types.
    /// Cannot be boxed, cannot be used as type parameter, cannot be on heap.
    /// Use for: High-performance scenarios, buffer manipulation.
    /// </summary>
    public ref struct BufferProcessor
    {
        private readonly Span<byte> _buffer;

        public BufferProcessor(Span<byte> buffer)
        {
            _buffer = buffer;
        }

        public void Process()
        {
            for (var i = 0; i < _buffer.Length; i++)
            {
                _buffer[i] = (byte)(~_buffer[i]);
            }
        }
    }

    /// <summary>
    /// Demonstrates Large Object Heap (LOH) considerations.
    /// Objects &gt;= 85,000 bytes go to LOH, which is collected less frequently.
    /// </summary>
    public static class LargeObjectHeap
    {
        // This array goes to LOH
        public static byte[] CreateLargeArray()
        {
            return new byte[100_000]; // > 85KB threshold
        }

        // Avoid LOH by using ArrayPool for large buffers
        public static void ProcessLargeDataEfficiently()
        {
            var size = 100_000;
            var buffer = ArrayPool<byte>.Shared.Rent(size);
            try
            {
                // Process large buffer without LOH allocation
            }
            finally
            {
                ArrayPool<byte>.Shared.Return(buffer);
            }
        }
    }

    /// <summary>
    /// Demonstrates GC.Collect() - use sparingly!
    /// Only call explicitly in very specific scenarios.
    /// </summary>
    public static void ForceGarbageCollection()
    {
        // WARNING: Only use in special cases like after loading large data
        GC.Collect(2, GCCollectionMode.Aggressive, blocking: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(2, GCCollectionMode.Aggressive, blocking: true);
    }

    /// <summary>
    /// Demonstrates WeakReference for cache-like scenarios.
    /// Allows GC to collect objects when memory is needed.
    /// </summary>
    public class ImageCache
    {
        private readonly Dictionary<string, WeakReference<byte[]>> _cache = new();

        public byte[]? GetOrLoad(string key, Func<byte[]> loader)
        {
            if (_cache.TryGetValue(key, out var weakRef) &&
                weakRef.TryGetTarget(out var cached))
            {
                return cached; // Cache hit
            }

            // Cache miss - load and cache
            var data = loader();
            _cache[key] = new WeakReference<byte[]>(data);
            return data;
        }
    }

    /// <summary>
    /// Demonstrates stackalloc for stack-allocated arrays.
    /// Zero GC pressure, very fast. Use for small, short-lived buffers.
    /// CRITICAL: Only for small arrays (typically &lt; 1KB) to avoid stack overflow.
    /// </summary>
    public static int ProcessWithStackAlloc(int count)
    {
        Span<int> numbers = stackalloc int[count]; // Stack allocation

        for (var i = 0; i < numbers.Length; i++)
        {
            numbers[i] = i * i;
        }

        var sum = 0;
        foreach (var num in numbers)
        {
            sum += num;
        }

        return sum;
    }

    /// <summary>
    /// Demonstrates Memory&lt;T&gt; and ReadOnlyMemory&lt;T&gt; for efficient buffer management.
    /// Provides a safe abstraction over arrays, strings, and native memory.
    /// </summary>
    public static ReadOnlyMemory<char> GetSubstring(string source, int start, int length)
    {
        // No string allocation - returns memory view
        return source.AsMemory(start, length);
    }

    /// <summary>
    /// Demonstrates IMemoryOwner&lt;T&gt; for owned memory blocks.
    /// Provides clear ownership semantics with IDisposable.
    /// </summary>
    public static IMemoryOwner<byte> AllocateBuffer(int size)
    {
        return MemoryPool<byte>.Shared.Rent(size);
    }

    public static void UseMemoryOwner(int size)
    {
        using var owner = AllocateBuffer(size);
        var memory = owner.Memory[..size];

        // Use memory
        memory.Span.Fill(42);
    }

    /// <summary>
    /// Demonstrates avoiding boxing with generic constraints.
    /// Boxing creates heap allocations for value types.
    /// </summary>
    public static class BoxingAvoidance
    {
        // Bad: Boxing occurs when passing struct to object parameter
        public static void ProcessValueBad(object value)
        {
            Console.WriteLine(value); // Struct is boxed
        }

        // Good: Generic with struct constraint avoids boxing
        public static void ProcessValueGood<T>(T value) where T : struct
        {
            Console.WriteLine(value); // No boxing
        }
    }

    /// <summary>
    /// Demonstrates inline arrays (C# 12+) for fixed-size buffers.
    /// More efficient than regular arrays for small, fixed-size data.
    /// </summary>
    [InlineArray(10)]
    public struct FixedBuffer
    {
        private int _element0;
    }

    public static int SumFixedBuffer(FixedBuffer buffer)
    {
        var sum = 0;
        for (var i = 0; i < 10; i++)
        {
            sum += buffer[i];
        }
        return sum;
    }

    /// <summary>
    /// Demonstrates avoiding closure allocations in LINQ/loops.
    /// Closures capture variables and create heap allocations.
    /// </summary>
    public static class ClosureAvoidance
    {
        // Bad: Creates closure allocation
        public static List<int> FilterBad(List<int> items, int threshold)
        {
            return items.Where(x => x > threshold).ToList(); // Closure captures 'threshold'
        }

        // Better: Use method group when possible
        public static List<int> FilterGood(List<int> items)
        {
            return items.Where(IsPositive).ToList(); // No closure
        }

        private static bool IsPositive(int x) => x > 0;
    }

    /// <summary>
    /// Demonstrates proper string interning for memory optimization.
    /// Use for: Configuration keys, enum-like strings, repeated literals.
    /// </summary>
    public static string InternFrequentString(string value)
    {
        return string.IsInterned(value) ?? string.Intern(value);
    }

    /// <summary>
    /// Demonstrates ConditionalWeakTable for associating data with objects.
    /// Doesn't prevent GC of key objects.
    /// </summary>
    private static readonly ConditionalWeakTable<object, string> _metadata = new();

    public static void AttachMetadata(object obj, string metadata)
    {
        _metadata.Add(obj, metadata);
    }

    public static string? GetMetadata(object obj)
    {
        return _metadata.TryGetValue(obj, out var metadata) ? metadata : null;
    }
}

using System.Runtime.CompilerServices;

namespace DotNetTips.Core.AsyncPatterns;

/// <summary>
/// Demonstrates async/await best practices, common pitfalls, and performance optimizations
/// for asynchronous programming in C#.
/// </summary>
public static class AsyncBestPractices
{
    /// <summary>
    /// ANTI-PATTERN: Blocking on async code causes deadlocks in UI/ASP.NET contexts.
    /// Never use .Result or .Wait() on async methods.
    /// </summary>
    public static void DeadlockExample()
    {
        // DON'T DO THIS - will deadlock in synchronization context
        // var result = GetDataAsync().Result;
    }

    /// <summary>
    /// CORRECT: Async all the way - use await throughout the call chain.
    /// </summary>
    public static async Task<string> CorrectAsyncPattern()
    {
        return await GetDataAsync();
    }

    private static async Task<string> GetDataAsync()
    {
        await Task.Delay(100);
        return "Data";
    }

    /// <summary>
    /// Demonstrates ConfigureAwait(false) to avoid capturing synchronization context.
    /// Use in library code to improve performance and avoid deadlocks.
    /// Rule: Use ConfigureAwait(false) in libraries, omit in application code.
    /// </summary>
    public static async Task<string> LibraryMethodOptimized()
    {
        // ConfigureAwait(false) prevents capturing SynchronizationContext
        // Improves performance by ~20% and prevents deadlocks
        await Task.Delay(100).ConfigureAwait(false);

        var data = await FetchDataAsync().ConfigureAwait(false);

        return ProcessData(data);
    }

    private static async Task<string> FetchDataAsync()
    {
        await Task.Delay(50).ConfigureAwait(false);
        return "Raw data";
    }

    private static string ProcessData(string data) => data.ToUpper();

    /// <summary>
    /// Demonstrates ValueTask for high-performance async scenarios.
    /// Use when: Result is often synchronously available (cached/pooled).
    /// Reduces allocations from ~96 bytes (Task) to ~0 bytes when sync.
    /// </summary>
    public static async ValueTask<int> HighPerformanceAsyncMethod(int id)
    {
        // Check cache first (synchronous path)
        if (TryGetFromCache(id, out var cachedValue))
        {
            return cachedValue; // No Task allocation
        }

        // Async path only when needed
        return await FetchFromDatabaseAsync(id);
    }

    private static bool TryGetFromCache(int id, out int value)
    {
        // Simulate cache lookup
        if (id < 100)
        {
            value = id * 10;
            return true;
        }
        value = 0;
        return false;
    }

    private static async Task<int> FetchFromDatabaseAsync(int id)
    {
        await Task.Delay(50);
        return id * 10;
    }

    /// <summary>
    /// Demonstrates parallel async operations using Task.WhenAll.
    /// Executes multiple async operations concurrently for better throughput.
    /// </summary>
    public static async Task<string[]> FetchMultipleResourcesParallel(int[] ids)
    {
        // Start all tasks concurrently
        var tasks = ids.Select(id => FetchResourceAsync(id)).ToArray();

        // Wait for all to complete
        var results = await Task.WhenAll(tasks);

        return results;
    }

    private static async Task<string> FetchResourceAsync(int id)
    {
        await Task.Delay(Random.Shared.Next(50, 150));
        return $"Resource_{id}";
    }

    /// <summary>
    /// Demonstrates Task.WhenAny for timeout or first-response scenarios.
    /// Useful for implementing timeout patterns or racing multiple providers.
    /// </summary>
    public static async Task<string> FetchWithTimeout(int timeoutMs)
    {
        var dataTask = FetchDataAsync();
        var timeoutTask = Task.Delay(timeoutMs);

        var completedTask = await Task.WhenAny(dataTask, timeoutTask);

        if (completedTask == timeoutTask)
        {
            throw new TimeoutException("Operation timed out");
        }

        return await dataTask;
    }

    /// <summary>
    /// Demonstrates proper exception handling in async methods.
    /// Exceptions are captured in the returned Task.
    /// </summary>
    public static async Task<string> AsyncExceptionHandling()
    {
        try
        {
            return await OperationThatMightFailAsync();
        }
        catch (InvalidOperationException ex)
        {
            // Log exception
            Console.WriteLine($"Operation failed: {ex.Message}");
            return "Fallback value";
        }
    }

    private static async Task<string> OperationThatMightFailAsync()
    {
        await Task.Delay(50);
        if (Random.Shared.Next(2) == 0)
        {
            throw new InvalidOperationException("Random failure");
        }
        return "Success";
    }

    /// <summary>
    /// Demonstrates async state machine optimization using aggressive inlining.
    /// For small, frequently-called async methods.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static async ValueTask<int> FastSmallAsyncOperation(int value)
    {
        if (value < 0) return 0;

        await Task.Yield(); // Minimal async operation

        return value * 2;
    }

    /// <summary>
    /// Demonstrates IAsyncEnumerable for streaming data efficiently.
    /// Yields results as they become available, reducing memory usage.
    /// Ideal for: Large datasets, streaming APIs, real-time data.
    /// </summary>
    public static async IAsyncEnumerable<int> StreamDataAsync(
        int count,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        for (var i = 0; i < count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Simulate async data fetch
            await Task.Delay(10, cancellationToken);

            yield return i;
        }
    }

    /// <summary>
    /// Demonstrates consuming IAsyncEnumerable with await foreach.
    /// </summary>
    public static async Task<int> ConsumeStreamAsync(CancellationToken cancellationToken = default)
    {
        var sum = 0;

        await foreach (var item in StreamDataAsync(100, cancellationToken))
        {
            sum += item;
        }

        return sum;
    }

    /// <summary>
    /// Demonstrates task parallelism with controlled concurrency.
    /// Limits concurrent operations to prevent resource exhaustion.
    /// </summary>
    public static async Task<List<string>> ProcessWithConcurrencyLimit(
        IEnumerable<int> items,
        int maxConcurrency)
    {
        var semaphore = new SemaphoreSlim(maxConcurrency);
        var tasks = new List<Task<string>>();

        foreach (var item in items)
        {
            await semaphore.WaitAsync();

            tasks.Add(Task.Run(async () =>
            {
                try
                {
                    return await ProcessItemAsync(item);
                }
                finally
                {
                    semaphore.Release();
                }
            }));
        }

        var results = await Task.WhenAll(tasks);
        return results.ToList();
    }

    private static async Task<string> ProcessItemAsync(int item)
    {
        await Task.Delay(Random.Shared.Next(50, 150));
        return $"Processed_{item}";
    }

    /// <summary>
    /// Demonstrates async lazy initialization pattern.
    /// Ensures expensive resource is initialized only once asynchronously.
    /// </summary>
    public class AsyncLazy<T>
    {
        private readonly Lazy<Task<T>> _instance;

        public AsyncLazy(Func<Task<T>> factory)
        {
            _instance = new Lazy<Task<T>>(() => Task.Run(factory));
        }

        public Task<T> Value => _instance.Value;
    }

    /// <summary>
    /// Demonstrates fire-and-forget pattern with proper error handling.
    /// CAUTION: Use sparingly - prefer awaiting tasks when possible.
    /// </summary>
    public static void FireAndForget(Func<Task> asyncAction)
    {
        _ = Task.Run(async () =>
        {
            try
            {
                await asyncAction();
            }
            catch (Exception ex)
            {
                // Always log exceptions in fire-and-forget scenarios
                Console.WriteLine($"Background task failed: {ex}");
            }
        });
    }

    /// <summary>
    /// Demonstrates async method that can be cancelled gracefully.
    /// Always accept and honor CancellationToken in long-running operations.
    /// </summary>
    public static async Task<int> CancellableOperation(
        int iterations,
        CancellationToken cancellationToken = default)
    {
        var result = 0;

        for (var i = 0; i < iterations; i++)
        {
            // Check for cancellation before expensive operation
            cancellationToken.ThrowIfCancellationRequested();

            await Task.Delay(10, cancellationToken);

            result += i;
        }

        return result;
    }

    /// <summary>
    /// Demonstrates async local variable for context flow across async calls.
    /// Useful for: Request IDs, user context, trace information.
    /// </summary>
    private static readonly AsyncLocal<string> RequestId = new();

    public static async Task ProcessRequestAsync(string requestId)
    {
        RequestId.Value = requestId;

        await DoWorkAsync();
        await DoMoreWorkAsync();

        // RequestId.Value is available throughout async call chain
    }

    private static async Task DoWorkAsync()
    {
        await Task.Delay(50);
        Console.WriteLine($"Processing request: {RequestId.Value}");
    }

    private static async Task DoMoreWorkAsync()
    {
        await Task.Delay(50);
        Console.WriteLine($"More work for request: {RequestId.Value}");
    }
}

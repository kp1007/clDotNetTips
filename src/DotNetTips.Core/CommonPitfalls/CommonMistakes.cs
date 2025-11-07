namespace DotNetTips.Core.CommonPitfalls;

/// <summary>
/// Documents common programming mistakes and anti-patterns with prevention strategies.
/// Learn from these to avoid bugs and performance issues.
/// </summary>
public static class CommonMistakes
{
    #region Exception Handling Anti-Patterns

    /// <summary>
    /// ANTI-PATTERN: Catching and swallowing exceptions.
    /// Problems: Hides errors, makes debugging impossible.
    /// </summary>
    public static class ExceptionHandlingMistakes
    {
        // BAD: Swallows all exceptions
        public static void BadExample()
        {
            try
            {
                // Some operation
                throw new InvalidOperationException("Something went wrong");
            }
            catch
            {
                // Exception lost forever - very bad!
            }
        }

        // BAD: Catching System.Exception
        public static void CatchingTooMuch()
        {
            try
            {
                // Operation
            }
            catch (Exception)
            {
                // Catches everything including OutOfMemoryException, StackOverflowException
                // These should not be caught!
            }
        }

        // GOOD: Catch specific exceptions, log and handle appropriately
        public static async Task<bool> GoodExample()
        {
            try
            {
                // Operation
                return true;
            }
            catch (InvalidOperationException ex)
            {
                // Log specific exception
                Console.WriteLine($"Invalid operation: {ex.Message}");
                // Handle or rethrow
                throw;
            }
            catch (ArgumentNullException ex)
            {
                Console.WriteLine($"Argument error: {ex.Message}");
                return false;
            }
        }

        // ANTI-PATTERN: Using exceptions for control flow
        public static bool IsNumericBad(string input)
        {
            try
            {
                int.Parse(input);
                return true;
            }
            catch
            {
                return false; // Expensive!
            }
        }

        // GOOD: Use TryParse methods
        public static bool IsNumericGood(string input)
        {
            return int.TryParse(input, out _);
        }

        // ANTI-PATTERN: Losing original exception
        public static void LosingStackTrace()
        {
            try
            {
                // Operation
                throw new InvalidOperationException("Original");
            }
            catch (Exception ex)
            {
                throw ex; // BAD: Resets stack trace!
            }
        }

        // GOOD: Preserve stack trace
        public static void PreservingStackTrace()
        {
            try
            {
                // Operation
            }
            catch (Exception)
            {
                throw; // GOOD: Preserves original stack trace
            }
        }
    }

    #endregion

    #region Memory Leak Patterns

    /// <summary>
    /// Common memory leak scenarios and how to prevent them.
    /// </summary>
    public static class MemoryLeaks
    {
        // MEMORY LEAK: Event handler not unsubscribed
        public class EventPublisher
        {
            public event EventHandler? DataChanged;

            public void TriggerEvent()
            {
                DataChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public class LeakySubscriber
        {
            private readonly EventPublisher _publisher;

            public LeakySubscriber(EventPublisher publisher)
            {
                _publisher = publisher;
                _publisher.DataChanged += OnDataChanged; // Subscribes but never unsubscribes!
            }

            private void OnDataChanged(object? sender, EventArgs e)
            {
                // Handle event
            }

            // MISSING: Dispose method to unsubscribe
        }

        // FIXED: Properly unsubscribe
        public class FixedSubscriber : IDisposable
        {
            private readonly EventPublisher _publisher;

            public FixedSubscriber(EventPublisher publisher)
            {
                _publisher = publisher;
                _publisher.DataChanged += OnDataChanged;
            }

            private void OnDataChanged(object? sender, EventArgs e)
            {
                // Handle event
            }

            public void Dispose()
            {
                _publisher.DataChanged -= OnDataChanged; // Unsubscribe!
            }
        }

        // MEMORY LEAK: Static reference keeping objects alive
        public class StaticReferenceLeaks
        {
            private static List<object> _cache = new(); // Never cleaned!

            public static void AddToCache(object item)
            {
                _cache.Add(item); // Items never removed
            }
        }

        // FIXED: Use WeakReference or implement cleanup
        public class FixedStaticCache
        {
            private static readonly List<WeakReference> _cache = new();

            public static void AddToCache(object item)
            {
                _cache.Add(new WeakReference(item));

                // Cleanup dead references periodically
                _cache.RemoveAll(wr => !wr.IsAlive);
            }
        }

        // MEMORY LEAK: Not disposing IDisposable objects
        public static void DisposableNotDisposed()
        {
            var stream = new FileStream("file.txt", FileMode.Create);
            // File handle never released!
        }

        // FIXED: Use using statement
        public static void DisposableProperlyDisposed()
        {
            using var stream = new FileStream("file.txt", FileMode.Create);
            // Automatically disposed
        }
    }

    #endregion

    #region Threading Issues

    /// <summary>
    /// Common threading mistakes and race conditions.
    /// </summary>
    public static class ThreadingMistakes
    {
        // RACE CONDITION: Non-atomic check-then-act
        private static Dictionary<int, string> _data = new();

        public static void RaceConditionBad(int key, string value)
        {
            if (!_data.ContainsKey(key)) // Thread 1 checks
            {
                // Thread 2 inserts here!
                _data.Add(key, value); // Thread 1 crashes - key already exists!
            }
        }

        // FIXED: Use TryAdd or lock
        private static readonly object _lock = new();

        public static void RaceConditionFixed(int key, string value)
        {
            lock (_lock)
            {
                if (!_data.ContainsKey(key))
                {
                    _data.Add(key, value);
                }
            }
        }

        // BETTER: Use ConcurrentDictionary
        private static System.Collections.Concurrent.ConcurrentDictionary<int, string> _concurrentData = new();

        public static void BestSolution(int key, string value)
        {
            _concurrentData.TryAdd(key, value);
        }

        // DEADLOCK: Different lock order
        private static readonly object _lock1 = new();
        private static readonly object _lock2 = new();

        public static void DeadlockMethod1()
        {
            lock (_lock1)
            {
                Thread.Sleep(10);
                lock (_lock2) { } // Waits for lock2
            }
        }

        public static void DeadlockMethod2()
        {
            lock (_lock2)
            {
                Thread.Sleep(10);
                lock (_lock1) { } // Waits for lock1 - DEADLOCK!
            }
        }

        // FIXED: Consistent lock ordering
        public static void DeadlockFixed1()
        {
            lock (_lock1)
            {
                lock (_lock2) { }
            }
        }

        public static void DeadlockFixed2()
        {
            lock (_lock1) // Same order
            {
                lock (_lock2) { }
            }
        }
    }

    #endregion

    #region String Performance Mistakes

    /// <summary>
    /// String handling anti-patterns.
    /// </summary>
    public static class StringMistakes
    {
        // BAD: String concatenation in loop
        public static string ConcatenateInLoopBad(int count)
        {
            var result = "";
            for (var i = 0; i < count; i++)
            {
                result += i.ToString(); // Creates new string each iteration!
            }
            return result;
        }

        // GOOD: Use StringBuilder
        public static string ConcatenateInLoopGood(int count)
        {
            var builder = new System.Text.StringBuilder(count * 10);
            for (var i = 0; i < count; i++)
            {
                builder.Append(i);
            }
            return builder.ToString();
        }

        // BAD: String.Format in hot path
        public static void StringFormatInLoop()
        {
            for (var i = 0; i < 1000000; i++)
            {
                var msg = string.Format("Value: {0}", i); // Slow!
            }
        }

        // GOOD: String interpolation or precompute
        public static void StringInterpolationInLoop()
        {
            for (var i = 0; i < 1000000; i++)
            {
                var msg = $"Value: {i}"; // Faster
            }
        }
    }

    #endregion

    #region LINQ Mistakes

    /// <summary>
    /// Common LINQ performance pitfalls.
    /// </summary>
    public static class LinqMistakes
    {
        // BAD: Multiple enumerations
        public static void MultipleEnumerationBad(IEnumerable<int> numbers)
        {
            var filtered = numbers.Where(n => n > 10);

            var count = filtered.Count(); // Enumerates
            var first = filtered.First(); // Enumerates again!
            var list = filtered.ToList(); // Enumerates third time!
        }

        // GOOD: Materialize once
        public static void MultipleEnumerationGood(IEnumerable<int> numbers)
        {
            var filtered = numbers.Where(n => n > 10).ToList(); // Enumerate once

            var count = filtered.Count; // Property access
            var first = filtered.First(); // No enumeration
        }

        // BAD: Count() > 0 for existence check
        public static bool ExistsCheckBad(IEnumerable<int> numbers)
        {
            return numbers.Count() > 0; // Counts all elements
        }

        // GOOD: Use Any()
        public static bool ExistsCheckGood(IEnumerable<int> numbers)
        {
            return numbers.Any(); // Stops at first element
        }

        // BAD: Where().FirstOrDefault()
        public static int FindBad(IEnumerable<int> numbers, int target)
        {
            return numbers.Where(n => n == target).FirstOrDefault();
        }

        // GOOD: FirstOrDefault with predicate
        public static int FindGood(IEnumerable<int> numbers, int target)
        {
            return numbers.FirstOrDefault(n => n == target);
        }
    }

    #endregion

    #region Async/Await Mistakes

    /// <summary>
    /// Async programming pitfalls.
    /// </summary>
    public static class AsyncMistakes
    {
        // DEADLOCK: Blocking on async code
        public static void DeadlockExample()
        {
            // DON'T DO THIS in UI/ASP.NET contexts!
            // var result = GetDataAsync().Result;
        }

        // GOOD: Async all the way
        public static async Task<string> NoDeadlock()
        {
            return await GetDataAsync();
        }

        private static async Task<string> GetDataAsync()
        {
            await Task.Delay(100);
            return "Data";
        }

        // BAD: Async void (except event handlers)
        public static async void AsyncVoidBad()
        {
            await Task.Delay(100);
            // Exceptions can't be caught!
        }

        // GOOD: Async Task
        public static async Task AsyncTaskGood()
        {
            await Task.Delay(100);
            // Exceptions propagate correctly
        }

        // BAD: Not passing CancellationToken
        public static async Task NoCancellationBad()
        {
            await Task.Delay(10000); // Can't be cancelled!
        }

        // GOOD: Always accept and use CancellationToken
        public static async Task WithCancellationGood(CancellationToken cancellationToken)
        {
            await Task.Delay(10000, cancellationToken);
        }
    }

    #endregion

    #region Collection Mistakes

    /// <summary>
    /// Collection usage anti-patterns.
    /// </summary>
    public static class CollectionMistakes
    {
        // BAD: List without initial capacity
        public static List<int> ListWithoutCapacity(int count)
        {
            var list = new List<int>(); // Will resize multiple times
            for (var i = 0; i < count; i++)
            {
                list.Add(i);
            }
            return list;
        }

        // GOOD: Set capacity when known
        public static List<int> ListWithCapacity(int count)
        {
            var list = new List<int>(count); // No resizing needed
            for (var i = 0; i < count; i++)
            {
                list.Add(i);
            }
            return list;
        }

        // BAD: Modifying collection during enumeration
        public static void ModifyDuringEnumerationBad(List<int> numbers)
        {
            foreach (var num in numbers)
            {
                if (num % 2 == 0)
                {
                    numbers.Remove(num); // Throws InvalidOperationException!
                }
            }
        }

        // GOOD: Use for loop or ToList()
        public static void ModifyDuringEnumerationGood(List<int> numbers)
        {
            for (var i = numbers.Count - 1; i >= 0; i--)
            {
                if (numbers[i] % 2 == 0)
                {
                    numbers.RemoveAt(i);
                }
            }
        }
    }

    #endregion

    #region Performance Bottlenecks

    /// <summary>
    /// Common performance bottlenecks.
    /// </summary>
    public static class PerformanceBottlenecks
    {
        // BAD: Boxing in tight loops
        public static void BoxingInLoopBad()
        {
            var list = new System.Collections.ArrayList(); // Non-generic
            for (var i = 0; i < 1000000; i++)
            {
                list.Add(i); // Boxing occurs - allocates on heap!
            }
        }

        // GOOD: Use generic collections
        public static void NoBoxingGood()
        {
            var list = new List<int>();
            for (var i = 0; i < 1000000; i++)
            {
                list.Add(i); // No boxing
            }
        }

        // BAD: Reflection in tight loop
        public static void ReflectionInLoopBad<T>(T obj, string propertyName, int iterations)
        {
            for (var i = 0; i < iterations; i++)
            {
                var property = typeof(T).GetProperty(propertyName); // Very slow!
                var value = property?.GetValue(obj);
            }
        }

        // GOOD: Cache reflection results
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, System.Reflection.PropertyInfo>
            _propertyCache = new();

        public static void ReflectionCachedGood<T>(T obj, string propertyName, int iterations)
        {
            var property = _propertyCache.GetOrAdd(
                $"{typeof(T).FullName}.{propertyName}",
                _ => typeof(T).GetProperty(propertyName)!);

            for (var i = 0; i < iterations; i++)
            {
                var value = property.GetValue(obj);
            }
        }

        // BAD: New object creation in loop
        public static void ObjectCreationInLoopBad()
        {
            for (var i = 0; i < 1000000; i++)
            {
                var list = new List<int>(); // Creates new list each iteration
                list.Add(i);
                // Use list
            }
        }

        // GOOD: Reuse objects
        public static void ObjectReuseGood()
        {
            var list = new List<int>(100);
            for (var i = 0; i < 1000000; i++)
            {
                list.Clear(); // Reuse existing list
                list.Add(i);
                // Use list
            }
        }
    }

    #endregion

    #region Disposal Mistakes

    /// <summary>
    /// IDisposable implementation mistakes.
    /// </summary>
    public static class DisposalMistakes
    {
        // BAD: Not disposing IDisposable
        public static void NotDisposingBad()
        {
            var stream = new FileStream("file.txt", FileMode.Create);
            // File handle leaked!
        }

        // GOOD: Use using statement
        public static void DisposingGood()
        {
            using (var stream = new FileStream("file.txt", FileMode.Create))
            {
                // Use stream
            } // Automatically disposed
        }

        // BETTER: Using declaration (C# 8+)
        public static void DisposingBetter()
        {
            using var stream = new FileStream("file.txt", FileMode.Create);
            // Use stream
            // Disposed at end of method
        }
    }

    #endregion

    #region Configuration Mistakes

    /// <summary>
    /// Common configuration and deployment mistakes.
    /// </summary>
    public static class ConfigurationMistakes
    {
        // BAD: Hardcoded connection strings
        public const string ConnectionStringBad = "Server=localhost;Database=mydb;User=admin;Password=secret123;";

        // GOOD: Use configuration
        public static string GetConnectionString()
        {
            return Environment.GetEnvironmentVariable("CONNECTION_STRING")
                ?? throw new InvalidOperationException("Connection string not configured");
        }

        // BAD: Secrets in code
        public const string ApiKeyBad = "sk-1234567890abcdef";

        // GOOD: Load from secure configuration
        public static string GetApiKey()
        {
            // Load from Azure Key Vault, AWS Secrets Manager, etc.
            return Environment.GetEnvironmentVariable("API_KEY")
                ?? throw new InvalidOperationException("API key not configured");
        }
    }

    #endregion
}

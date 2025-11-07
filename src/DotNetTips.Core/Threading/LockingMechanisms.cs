namespace DotNetTips.Core.Threading;

/// <summary>
/// Demonstrates thread synchronization mechanisms including lock, Monitor,
/// ReaderWriterLockSlim, Semaphore, and concurrent collections.
/// </summary>
public static class LockingMechanisms
{
    #region Lock Statement

    /// <summary>
    /// Lock statement: Simplest synchronization primitive.
    /// Use for: Quick critical sections, simple scenarios.
    /// Internally uses Monitor.Enter/Exit.
    /// </summary>
    public class SimpleLockExample
    {
        private readonly object _lock = new();
        private int _counter;

        public void Increment()
        {
            lock (_lock) // Compiler generates try-finally with Monitor
            {
                _counter++;
            }
        }

        public int GetCounter()
        {
            lock (_lock)
            {
                return _counter;
            }
        }
    }

    #endregion

    #region Monitor Class

    /// <summary>
    /// Monitor class: More control than lock statement.
    /// Supports TryEnter with timeout, Wait/Pulse for signaling.
    /// </summary>
    public class MonitorExample
    {
        private readonly object _lock = new();
        private int _value;

        /// <summary>
        /// Try to acquire lock with timeout.
        /// </summary>
        public bool TryUpdate(int newValue, TimeSpan timeout)
        {
            if (Monitor.TryEnter(_lock, timeout))
            {
                try
                {
                    _value = newValue;
                    return true;
                }
                finally
                {
                    Monitor.Exit(_lock);
                }
            }

            return false; // Could not acquire lock
        }

        /// <summary>
        /// Producer-consumer pattern with Wait/Pulse.
        /// </summary>
        public class ProducerConsumer
        {
            private readonly object _lock = new();
            private readonly Queue<int> _queue = new();
            private const int MaxSize = 10;

            public void Produce(int item)
            {
                lock (_lock)
                {
                    while (_queue.Count >= MaxSize)
                    {
                        Monitor.Wait(_lock); // Release lock and wait
                    }

                    _queue.Enqueue(item);
                    Monitor.Pulse(_lock); // Signal waiting consumer
                }
            }

            public int Consume()
            {
                lock (_lock)
                {
                    while (_queue.Count == 0)
                    {
                        Monitor.Wait(_lock); // Release lock and wait
                    }

                    var item = _queue.Dequeue();
                    Monitor.Pulse(_lock); // Signal waiting producer
                    return item;
                }
            }
        }
    }

    #endregion

    #region ReaderWriterLockSlim

    /// <summary>
    /// ReaderWriterLockSlim: Allows multiple readers OR single writer.
    /// Use for: Read-heavy scenarios with occasional writes.
    /// More efficient than lock when reads >> writes.
    /// </summary>
    public class ReaderWriterLockExample
    {
        private readonly ReaderWriterLockSlim _lock = new();
        private readonly Dictionary<int, string> _cache = new();

        /// <summary>
        /// Read operation - multiple threads can read simultaneously.
        /// </summary>
        public string? Read(int key)
        {
            _lock.EnterReadLock();
            try
            {
                return _cache.TryGetValue(key, out var value) ? value : null;
            }
            finally
            {
                _lock.ExitReadLock();
            }
        }

        /// <summary>
        /// Write operation - exclusive access required.
        /// </summary>
        public void Write(int key, string value)
        {
            _lock.EnterWriteLock();
            try
            {
                _cache[key] = value;
            }
            finally
            {
                _lock.ExitWriteLock();
            }
        }

        /// <summary>
        /// Upgradeable read lock - can be upgraded to write lock.
        /// Use when: Need to read, then conditionally write.
        /// </summary>
        public void UpdateIfNeeded(int key, string newValue, Func<string, bool> shouldUpdate)
        {
            _lock.EnterUpgradeableReadLock();
            try
            {
                if (_cache.TryGetValue(key, out var existing) && shouldUpdate(existing))
                {
                    _lock.EnterWriteLock();
                    try
                    {
                        _cache[key] = newValue;
                    }
                    finally
                    {
                        _lock.ExitWriteLock();
                    }
                }
            }
            finally
            {
                _lock.ExitUpgradeableReadLock();
            }
        }

        public void Dispose()
        {
            _lock.Dispose();
        }
    }

    #endregion

    #region SemaphoreSlim

    /// <summary>
    /// SemaphoreSlim: Limits number of threads accessing resource.
    /// Use for: Rate limiting, connection pooling, resource throttling.
    /// </summary>
    public class SemaphoreExample
    {
        private readonly SemaphoreSlim _semaphore;

        public SemaphoreExample(int maxConcurrency)
        {
            _semaphore = new SemaphoreSlim(maxConcurrency, maxConcurrency);
        }

        /// <summary>
        /// Execute operation with concurrency limit.
        /// </summary>
        public async Task<T> ExecuteWithLimitAsync<T>(Func<Task<T>> operation)
        {
            await _semaphore.WaitAsync();
            try
            {
                return await operation();
            }
            finally
            {
                _semaphore.Release();
            }
        }

        /// <summary>
        /// Try execute with timeout.
        /// </summary>
        public async Task<(bool success, T? result)> TryExecuteAsync<T>(
            Func<Task<T>> operation,
            TimeSpan timeout)
        {
            if (await _semaphore.WaitAsync(timeout))
            {
                try
                {
                    var result = await operation();
                    return (true, result);
                }
                finally
                {
                    _semaphore.Release();
                }
            }

            return (false, default);
        }

        public void Dispose()
        {
            _semaphore.Dispose();
        }
    }

    #endregion

    #region Interlocked Operations

    /// <summary>
    /// Interlocked class: Lock-free atomic operations.
    /// Use for: Simple counters, flags. Much faster than locks.
    /// </summary>
    public class InterlockedExample
    {
        private long _counter;
        private long _sum;

        /// <summary>
        /// Atomic increment - thread-safe without locks.
        /// </summary>
        public long Increment()
        {
            return Interlocked.Increment(ref _counter);
        }

        /// <summary>
        /// Atomic decrement.
        /// </summary>
        public long Decrement()
        {
            return Interlocked.Decrement(ref _counter);
        }

        /// <summary>
        /// Atomic add.
        /// </summary>
        public void AddToSum(long value)
        {
            Interlocked.Add(ref _sum, value);
        }

        /// <summary>
        /// Compare and swap (CAS) - foundational atomic operation.
        /// </summary>
        public bool TrySetValue(long expectedValue, long newValue)
        {
            var original = Interlocked.CompareExchange(ref _counter, newValue, expectedValue);
            return original == expectedValue;
        }

        /// <summary>
        /// Atomic exchange.
        /// </summary>
        public long SwapValue(long newValue)
        {
            return Interlocked.Exchange(ref _counter, newValue);
        }
    }

    #endregion

    #region Mutex

    /// <summary>
    /// Mutex: Cross-process synchronization.
    /// Use for: Ensuring single instance application, inter-process sync.
    /// Heavier than lock/Monitor - use only when needed.
    /// </summary>
    public class MutexExample
    {
        /// <summary>
        /// Ensure only one instance of application runs.
        /// </summary>
        public static bool TryAcquireSingleInstance(string mutexName, out Mutex? mutex)
        {
            try
            {
                mutex = new Mutex(true, mutexName, out var createdNew);
                return createdNew;
            }
            catch
            {
                mutex = null;
                return false;
            }
        }

        /// <summary>
        /// Example usage in Main method.
        /// </summary>
        public static void EnsureSingleInstance()
        {
            if (!TryAcquireSingleInstance("MyUniqueApp_Mutex", out var mutex))
            {
                Console.WriteLine("Application already running");
                Environment.Exit(1);
            }

            try
            {
                // Application runs here
            }
            finally
            {
                mutex?.ReleaseMutex();
                mutex?.Dispose();
            }
        }
    }

    #endregion

    #region Concurrent Collections

    /// <summary>
    /// Concurrent collections: Thread-safe without explicit locks.
    /// Use instead of lock + regular collection when possible.
    /// </summary>
    public static class ConcurrentCollectionsExample
    {
        /// <summary>
        /// ConcurrentDictionary: Thread-safe dictionary.
        /// </summary>
        public static void UseConcurrentDictionary()
        {
            var dict = new System.Collections.Concurrent.ConcurrentDictionary<int, string>();

            // Thread-safe add or update
            dict.AddOrUpdate(
                key: 1,
                addValueFactory: k => "New",
                updateValueFactory: (k, existing) => $"{existing}_Updated");

            // Thread-safe get or add
            var value = dict.GetOrAdd(2, k => $"Value_{k}");

            // Try operations
            dict.TryAdd(3, "Three");
            dict.TryGetValue(1, out var result);
            dict.TryRemove(3, out var removed);
        }

        /// <summary>
        /// ConcurrentQueue: Thread-safe FIFO queue.
        /// </summary>
        public static void UseConcurrentQueue()
        {
            var queue = new System.Collections.Concurrent.ConcurrentQueue<int>();

            // Thread-safe enqueue
            queue.Enqueue(1);
            queue.Enqueue(2);

            // Thread-safe dequeue
            if (queue.TryDequeue(out var item))
            {
                Console.WriteLine($"Dequeued: {item}");
            }

            // Peek without removing
            if (queue.TryPeek(out var peeked))
            {
                Console.WriteLine($"Front: {peeked}");
            }
        }

        /// <summary>
        /// ConcurrentBag: Thread-safe unordered collection.
        /// Best for: Thread-local storage pattern, temporary results.
        /// </summary>
        public static void UseConcurrentBag()
        {
            var bag = new System.Collections.Concurrent.ConcurrentBag<int>();

            Parallel.For(0, 100, i =>
            {
                bag.Add(i); // Very efficient from same thread
            });

            var results = bag.ToArray();
        }

        /// <summary>
        /// ConcurrentStack: Thread-safe LIFO stack.
        /// </summary>
        public static void UseConcurrentStack()
        {
            var stack = new System.Collections.Concurrent.ConcurrentStack<int>();

            stack.Push(1);
            stack.Push(2);

            if (stack.TryPop(out var item))
            {
                Console.WriteLine($"Popped: {item}");
            }

            // Try pop multiple items
            var buffer = new int[5];
            var count = stack.TryPopRange(buffer);
        }
    }

    #endregion

    #region Lazy Initialization

    /// <summary>
    /// Lazy&lt;T&gt;: Thread-safe lazy initialization.
    /// Ensures expensive object is created only once, on first access.
    /// </summary>
    public class LazyInitializationExample
    {
        private readonly Lazy<ExpensiveResource> _resource = new(() =>
        {
            Console.WriteLine("Creating expensive resource...");
            return new ExpensiveResource();
        });

        public ExpensiveResource Resource => _resource.Value;

        // Thread-safe lazy initialization with custom mode
        private readonly Lazy<string> _config = new(
            () => LoadConfiguration(),
            LazyThreadSafetyMode.ExecutionAndPublication);

        private static string LoadConfiguration()
        {
            // Load from file/database
            return "Configuration";
        }
    }

    public class ExpensiveResource
    {
        public ExpensiveResource()
        {
            Thread.Sleep(1000); // Simulate expensive initialization
        }
    }

    #endregion

    #region SpinLock and SpinWait

    /// <summary>
    /// SpinLock: Low-level lock that spins instead of context switching.
    /// Use for: Very short critical sections (&lt;100ns) in high-perf scenarios.
    /// WARNING: Can waste CPU cycles. Use regular lock for most cases.
    /// </summary>
    public class SpinLockExample
    {
        private SpinLock _spinLock = new(enableThreadOwnerTracking: false);
        private int _value;

        public void Update(int newValue)
        {
            var lockTaken = false;
            try
            {
                _spinLock.Enter(ref lockTaken);
                _value = newValue;
            }
            finally
            {
                if (lockTaken)
                {
                    _spinLock.Exit();
                }
            }
        }
    }

    /// <summary>
    /// SpinWait: Efficient waiting in tight loops.
    /// Hybrid spin-yield-sleep strategy.
    /// </summary>
    public class SpinWaitExample
    {
        private volatile bool _condition;

        public void WaitForCondition()
        {
            var spinner = new SpinWait();

            while (!_condition)
            {
                spinner.SpinOnce(); // Spins, then yields, then sleeps
            }
        }
    }

    #endregion

    #region Deadlock Prevention

    /// <summary>
    /// Deadlock prevention strategies.
    /// </summary>
    public static class DeadlockPrevention
    {
        // BAD: Potential deadlock - different lock order
        public class DeadlockExample
        {
            private readonly object _lock1 = new();
            private readonly object _lock2 = new();

            public void Method1()
            {
                lock (_lock1)
                {
                    Thread.Sleep(10);
                    lock (_lock2) // Thread 1 locks 1 then 2
                    {
                        // Work
                    }
                }
            }

            public void Method2()
            {
                lock (_lock2)
                {
                    Thread.Sleep(10);
                    lock (_lock1) // Thread 2 locks 2 then 1 - DEADLOCK!
                    {
                        // Work
                    }
                }
            }
        }

        // GOOD: Consistent lock ordering prevents deadlock
        public class SafeExample
        {
            private readonly object _lock1 = new();
            private readonly object _lock2 = new();

            public void Method1()
            {
                lock (_lock1)
                {
                    lock (_lock2) // Always lock in same order
                    {
                        // Work
                    }
                }
            }

            public void Method2()
            {
                lock (_lock1) // Same order as Method1
                {
                    lock (_lock2)
                    {
                        // Work
                    }
                }
            }
        }

        // BETTER: Use Monitor.TryEnter with timeout
        public class TimeoutExample
        {
            private readonly object _lock1 = new();
            private readonly object _lock2 = new();

            public bool TryOperation(TimeSpan timeout)
            {
                if (Monitor.TryEnter(_lock1, timeout))
                {
                    try
                    {
                        if (Monitor.TryEnter(_lock2, timeout))
                        {
                            try
                            {
                                // Work
                                return true;
                            }
                            finally
                            {
                                Monitor.Exit(_lock2);
                            }
                        }
                    }
                    finally
                    {
                        Monitor.Exit(_lock1);
                    }
                }

                return false; // Could not acquire locks
            }
        }
    }

    #endregion
}

using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DotNetTips.Core.BackgroundTasks;

/// <summary>
/// Demonstrates long-running background task patterns including BackgroundService,
/// IHostedService, cancellation, and graceful shutdown.
/// </summary>
public static class BackgroundTaskPatterns
{
    #region BackgroundService

    /// <summary>
    /// BackgroundService: Abstract class for long-running background tasks.
    /// Use for: Periodic work, message processing, monitoring.
    /// </summary>
    public class PeriodicBackgroundService : BackgroundService
    {
        private readonly ILogger<PeriodicBackgroundService> _logger;
        private readonly TimeSpan _period;

        public PeriodicBackgroundService(
            ILogger<PeriodicBackgroundService> logger,
            TimeSpan period)
        {
            _logger = logger;
            _period = period;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Periodic background service starting");

            // Use PeriodicTimer (. NET 6+) for efficient periodic execution
            using var timer = new PeriodicTimer(_period);

            try
            {
                while (await timer.WaitForNextTickAsync(stoppingToken))
                {
                    await DoWorkAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException)
            {
                _logger.LogInformation("Background service cancelled");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unexpected error in background service");
                throw; // Let host handle restart
            }
        }

        private async Task DoWorkAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Executing background work");

            try
            {
                // Perform work here
                await Task.Delay(100, cancellationToken);

                _logger.LogInformation("Background work completed");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during background work");
                // Don't throw - allow service to continue
            }
        }

        public override Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Background service stopping");
            return base.StopAsync(cancellationToken);
        }
    }

    #endregion

    #region IHostedService

    /// <summary>
    /// IHostedService: More control than BackgroundService.
    /// Implement StartAsync and StopAsync.
    /// </summary>
    public class CustomHostedService : IHostedService, IDisposable
    {
        private readonly ILogger<CustomHostedService> _logger;
        private Timer? _timer;
        private Task? _executingTask;
        private readonly CancellationTokenSource _stoppingCts = new();

        public CustomHostedService(ILogger<CustomHostedService> logger)
        {
            _logger = logger;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Custom hosted service starting");

            // Start timer
            _timer = new Timer(
                DoWork,
                null,
                TimeSpan.Zero,
                TimeSpan.FromMinutes(1));

            return Task.CompletedTask;
        }

        private void DoWork(object? state)
        {
            if (_executingTask != null && !_executingTask.IsCompleted)
            {
                _logger.LogWarning("Previous work still executing, skipping");
                return;
            }

            _executingTask = DoWorkAsync(_stoppingCts.Token);
        }

        private async Task DoWorkAsync(CancellationToken cancellationToken)
        {
            try
            {
                _logger.LogInformation("Executing work");
                await Task.Delay(100, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during work execution");
            }
        }

        public async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Custom hosted service stopping");

            _timer?.Change(Timeout.Infinite, 0);

            // Signal cancellation
            _stoppingCts.Cancel();

            // Wait for executing task with timeout
            if (_executingTask != null)
            {
                await Task.WhenAny(_executingTask, Task.Delay(Timeout.Infinite, cancellationToken));
            }
        }

        public void Dispose()
        {
            _timer?.Dispose();
            _stoppingCts.Dispose();
        }
    }

    #endregion

    #region Queue-Based Background Worker

    /// <summary>
    /// Queue-based background worker for processing items asynchronously.
    /// Producer-consumer pattern for scalable background processing.
    /// </summary>
    public interface IBackgroundTaskQueue
    {
        ValueTask QueueBackgroundWorkItemAsync(Func<CancellationToken, ValueTask> workItem);
        ValueTask<Func<CancellationToken, ValueTask>> DequeueAsync(CancellationToken cancellationToken);
    }

    public class BackgroundTaskQueue : IBackgroundTaskQueue
    {
        private readonly System.Threading.Channels.Channel<Func<CancellationToken, ValueTask>> _queue;

        public BackgroundTaskQueue(int capacity = 100)
        {
            var options = new System.Threading.Channels.BoundedChannelOptions(capacity)
            {
                FullMode = System.Threading.Channels.BoundedChannelFullMode.Wait
            };
            _queue = System.Threading.Channels.Channel.CreateBounded<Func<CancellationToken, ValueTask>>(options);
        }

        public async ValueTask QueueBackgroundWorkItemAsync(Func<CancellationToken, ValueTask> workItem)
        {
            if (workItem == null)
                throw new ArgumentNullException(nameof(workItem));

            await _queue.Writer.WriteAsync(workItem);
        }

        public async ValueTask<Func<CancellationToken, ValueTask>> DequeueAsync(CancellationToken cancellationToken)
        {
            return await _queue.Reader.ReadAsync(cancellationToken);
        }
    }

    public class QueuedHostedService : BackgroundService
    {
        private readonly IBackgroundTaskQueue _taskQueue;
        private readonly ILogger<QueuedHostedService> _logger;

        public QueuedHostedService(
            IBackgroundTaskQueue taskQueue,
            ILogger<QueuedHostedService> logger)
        {
            _taskQueue = taskQueue;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Queued hosted service starting");

            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    var workItem = await _taskQueue.DequeueAsync(stoppingToken);

                    await workItem(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    // Expected when cancelling
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred executing work item");
                }
            }

            _logger.LogInformation("Queued hosted service stopping");
        }
    }

    #endregion

    #region Cancellation Token Usage

    /// <summary>
    /// Demonstrates proper CancellationToken usage in background tasks.
    /// ALWAYS respect cancellation tokens for graceful shutdown.
    /// </summary>
    public static class CancellationExamples
    {
        /// <summary>
        /// Check cancellation before expensive operations.
        /// </summary>
        public static async Task ProcessItemsAsync(
            IEnumerable<int> items,
            CancellationToken cancellationToken)
        {
            foreach (var item in items)
            {
                // Check cancellation before processing
                cancellationToken.ThrowIfCancellationRequested();

                await ProcessItemAsync(item, cancellationToken);
            }
        }

        private static async Task ProcessItemAsync(int item, CancellationToken cancellationToken)
        {
            // Pass token to async methods
            await Task.Delay(100, cancellationToken);

            // Simulate work
            await Task.Run(() =>
            {
                for (var i = 0; i < 100; i++)
                {
                    // Check periodically in CPU-bound work
                    cancellationToken.ThrowIfCancellationRequested();
                    Thread.Sleep(10);
                }
            }, cancellationToken);
        }

        /// <summary>
        /// Linked cancellation tokens for composite cancellation.
        /// </summary>
        public static async Task ProcessWithTimeoutAsync(
            CancellationToken cancellationToken)
        {
            // Create timeout token
            using var timeoutCts = new CancellationTokenSource(TimeSpan.FromMinutes(5));

            // Link with external cancellation
            using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(
                cancellationToken,
                timeoutCts.Token);

            await ProcessItemsAsync(Enumerable.Range(1, 100), linkedCts.Token);
        }
    }

    #endregion

    #region Progress Reporting

    /// <summary>
    /// Progress reporting for long-running operations.
    /// Provides feedback without blocking main thread.
    /// </summary>
    public class ProgressReportingService : BackgroundService
    {
        private readonly ILogger<ProgressReportingService> _logger;

        public ProgressReportingService(ILogger<ProgressReportingService> logger)
        {
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            var progress = new Progress<ProgressReport>(report =>
            {
                _logger.LogInformation(
                    "Progress: {Percentage}% - {Message}",
                    report.PercentComplete,
                    report.Message);
            });

            await ProcessWithProgressAsync(progress, stoppingToken);
        }

        private async Task ProcessWithProgressAsync(
            IProgress<ProgressReport> progress,
            CancellationToken cancellationToken)
        {
            const int totalItems = 100;

            for (var i = 0; i < totalItems; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // Do work
                await Task.Delay(50, cancellationToken);

                // Report progress
                progress.Report(new ProgressReport
                {
                    PercentComplete = (i + 1) * 100 / totalItems,
                    Message = $"Processing item {i + 1} of {totalItems}"
                });
            }
        }
    }

    public class ProgressReport
    {
        public int PercentComplete { get; set; }
        public string Message { get; set; } = string.Empty;
    }

    #endregion

    #region Resource Cleanup

    /// <summary>
    /// Demonstrates proper resource cleanup in background services.
    /// </summary>
    public class ResourceCleanupService : BackgroundService
    {
        private readonly ILogger<ResourceCleanupService> _logger;
        private readonly HttpClient _httpClient;

        public ResourceCleanupService(
            ILogger<ResourceCleanupService> logger,
            IHttpClientFactory httpClientFactory)
        {
            _logger = logger;
            _httpClient = httpClientFactory.CreateClient();
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            try
            {
                while (!stoppingToken.IsCancellationRequested)
                {
                    await DoWorkAsync(stoppingToken);
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
            }
            finally
            {
                // Cleanup in finally block
                _logger.LogInformation("Cleaning up resources");
                await CleanupAsync();
            }
        }

        private async Task DoWorkAsync(CancellationToken cancellationToken)
        {
            try
            {
                var response = await _httpClient.GetAsync(
                    "https://api.example.com/data",
                    cancellationToken);

                response.EnsureSuccessStatusCode();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during work execution");
            }
        }

        private async Task CleanupAsync()
        {
            // Flush buffers, close connections, etc.
            _httpClient.Dispose();
            await Task.CompletedTask;
        }
    }

    #endregion

    #region Graceful Shutdown

    /// <summary>
    /// Demonstrates graceful shutdown pattern.
    /// Allows completing current work before stopping.
    /// </summary>
    public class GracefulShutdownService : BackgroundService
    {
        private readonly ILogger<GracefulShutdownService> _logger;
        private readonly SemaphoreSlim _activeWorkSemaphore = new(0);
        private int _activeWorkCount;

        public GracefulShutdownService(ILogger<GracefulShutdownService> logger)
        {
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    Interlocked.Increment(ref _activeWorkCount);

                    await DoWorkAsync(stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    // Expected
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in background work");
                }
                finally
                {
                    if (Interlocked.Decrement(ref _activeWorkCount) == 0)
                    {
                        _activeWorkSemaphore.Release();
                    }
                }

                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }

        private async Task DoWorkAsync(CancellationToken cancellationToken)
        {
            await Task.Delay(1000, cancellationToken);
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Waiting for active work to complete");

            // Wait for all active work to complete
            while (_activeWorkCount > 0)
            {
                await _activeWorkSemaphore.WaitAsync(cancellationToken);
            }

            _logger.LogInformation("All work completed, shutting down");
            await base.StopAsync(cancellationToken);
        }

        public override void Dispose()
        {
            _activeWorkSemaphore.Dispose();
            base.Dispose();
        }
    }

    #endregion
}

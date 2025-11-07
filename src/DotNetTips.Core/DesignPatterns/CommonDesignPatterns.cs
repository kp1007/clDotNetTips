namespace DotNetTips.Core.DesignPatterns;

/// <summary>
/// Demonstrates common design patterns: Factory, Repository, Strategy, Observer, Singleton.
/// These patterns solve recurring design problems and improve code maintainability.
/// </summary>
public static class CommonDesignPatterns
{
    #region Factory Pattern

    /// <summary>
    /// Factory Method Pattern: Creates objects without specifying exact class.
    /// Use when: Object creation logic is complex or varies based on context.
    /// </summary>
    public interface IPaymentProcessor
    {
        Task<PaymentResult> ProcessPaymentAsync(decimal amount);
    }

    public class CreditCardProcessor : IPaymentProcessor
    {
        public async Task<PaymentResult> ProcessPaymentAsync(decimal amount)
        {
            await Task.Delay(100);
            return new PaymentResult { Success = true, TransactionId = Guid.NewGuid().ToString() };
        }
    }

    public class PayPalProcessor : IPaymentProcessor
    {
        public async Task<PaymentResult> ProcessPaymentAsync(decimal amount)
        {
            await Task.Delay(150);
            return new PaymentResult { Success = true, TransactionId = Guid.NewGuid().ToString() };
        }
    }

    public class CryptoProcessor : IPaymentProcessor
    {
        public async Task<PaymentResult> ProcessPaymentAsync(decimal amount)
        {
            await Task.Delay(200);
            return new PaymentResult { Success = true, TransactionId = Guid.NewGuid().ToString() };
        }
    }

    public enum PaymentMethod
    {
        CreditCard,
        PayPal,
        Crypto
    }

    public class PaymentProcessorFactory
    {
        public IPaymentProcessor CreateProcessor(PaymentMethod method)
        {
            return method switch
            {
                PaymentMethod.CreditCard => new CreditCardProcessor(),
                PaymentMethod.PayPal => new PayPalProcessor(),
                PaymentMethod.Crypto => new CryptoProcessor(),
                _ => throw new ArgumentException("Unknown payment method", nameof(method))
            };
        }
    }

    public class PaymentResult
    {
        public bool Success { get; set; }
        public string TransactionId { get; set; } = string.Empty;
        public string? ErrorMessage { get; set; }
    }

    #endregion

    #region Repository Pattern

    /// <summary>
    /// Repository Pattern: Abstracts data access logic from business logic.
    /// Use when: Need to centralize data access, enable unit testing, switch data sources.
    /// </summary>
    public interface IRepository<T> where T : class
    {
        Task<T?> GetByIdAsync(int id);
        Task<IEnumerable<T>> GetAllAsync();
        Task<T> AddAsync(T entity);
        Task UpdateAsync(T entity);
        Task DeleteAsync(int id);
    }

    public class InMemoryRepository<T> : IRepository<T> where T : class, IEntity
    {
        private readonly List<T> _entities = new();
        private int _nextId = 1;

        public Task<T?> GetByIdAsync(int id)
        {
            var entity = _entities.FirstOrDefault(e => e.Id == id);
            return Task.FromResult(entity);
        }

        public Task<IEnumerable<T>> GetAllAsync()
        {
            return Task.FromResult<IEnumerable<T>>(_entities.ToList());
        }

        public Task<T> AddAsync(T entity)
        {
            entity.Id = _nextId++;
            _entities.Add(entity);
            return Task.FromResult(entity);
        }

        public Task UpdateAsync(T entity)
        {
            var existing = _entities.FirstOrDefault(e => e.Id == entity.Id);
            if (existing != null)
            {
                var index = _entities.IndexOf(existing);
                _entities[index] = entity;
            }
            return Task.CompletedTask;
        }

        public Task DeleteAsync(int id)
        {
            var entity = _entities.FirstOrDefault(e => e.Id == id);
            if (entity != null)
            {
                _entities.Remove(entity);
            }
            return Task.CompletedTask;
        }
    }

    public interface IEntity
    {
        int Id { get; set; }
    }

    public class ProductEntity : IEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }

    #endregion

    #region Strategy Pattern

    /// <summary>
    /// Strategy Pattern: Defines family of algorithms, encapsulates each one.
    /// Use when: Multiple algorithms for same task, need to switch at runtime.
    /// </summary>
    public interface ISortStrategy<T>
    {
        IEnumerable<T> Sort(IEnumerable<T> items);
    }

    public class QuickSortStrategy<T> : ISortStrategy<T> where T : IComparable<T>
    {
        public IEnumerable<T> Sort(IEnumerable<T> items)
        {
            var list = items.ToList();
            QuickSort(list, 0, list.Count - 1);
            return list;
        }

        private void QuickSort(List<T> list, int low, int high)
        {
            if (low < high)
            {
                var pi = Partition(list, low, high);
                QuickSort(list, low, pi - 1);
                QuickSort(list, pi + 1, high);
            }
        }

        private int Partition(List<T> list, int low, int high)
        {
            var pivot = list[high];
            var i = low - 1;

            for (var j = low; j < high; j++)
            {
                if (list[j].CompareTo(pivot) <= 0)
                {
                    i++;
                    (list[i], list[j]) = (list[j], list[i]);
                }
            }

            (list[i + 1], list[high]) = (list[high], list[i + 1]);
            return i + 1;
        }
    }

    public class MergeSortStrategy<T> : ISortStrategy<T> where T : IComparable<T>
    {
        public IEnumerable<T> Sort(IEnumerable<T> items)
        {
            var list = items.ToList();
            return MergeSort(list);
        }

        private List<T> MergeSort(List<T> list)
        {
            if (list.Count <= 1)
                return list;

            var mid = list.Count / 2;
            var left = MergeSort(list.Take(mid).ToList());
            var right = MergeSort(list.Skip(mid).ToList());

            return Merge(left, right);
        }

        private List<T> Merge(List<T> left, List<T> right)
        {
            var result = new List<T>();
            int i = 0, j = 0;

            while (i < left.Count && j < right.Count)
            {
                if (left[i].CompareTo(right[j]) <= 0)
                {
                    result.Add(left[i++]);
                }
                else
                {
                    result.Add(right[j++]);
                }
            }

            result.AddRange(left.Skip(i));
            result.AddRange(right.Skip(j));
            return result;
        }
    }

    public class SortContext<T> where T : IComparable<T>
    {
        private ISortStrategy<T> _strategy;

        public SortContext(ISortStrategy<T> strategy)
        {
            _strategy = strategy;
        }

        public void SetStrategy(ISortStrategy<T> strategy)
        {
            _strategy = strategy;
        }

        public IEnumerable<T> ExecuteSort(IEnumerable<T> items)
        {
            return _strategy.Sort(items);
        }
    }

    #endregion

    #region Observer Pattern

    /// <summary>
    /// Observer Pattern: One-to-many dependency between objects.
    /// Use when: Multiple objects need notification when state changes.
    /// </summary>
    public interface IObserver<T>
    {
        void Update(T data);
    }

    public interface ISubject<T>
    {
        void Attach(IObserver<T> observer);
        void Detach(IObserver<T> observer);
        void Notify(T data);
    }

    public class StockPriceSubject : ISubject<StockPrice>
    {
        private readonly List<IObserver<StockPrice>> _observers = new();
        private StockPrice? _currentPrice;

        public void Attach(IObserver<StockPrice> observer)
        {
            if (!_observers.Contains(observer))
            {
                _observers.Add(observer);
            }
        }

        public void Detach(IObserver<StockPrice> observer)
        {
            _observers.Remove(observer);
        }

        public void Notify(StockPrice data)
        {
            foreach (var observer in _observers)
            {
                observer.Update(data);
            }
        }

        public void UpdatePrice(string symbol, decimal price)
        {
            _currentPrice = new StockPrice { Symbol = symbol, Price = price, Timestamp = DateTime.UtcNow };
            Notify(_currentPrice);
        }
    }

    public class StockPrice
    {
        public string Symbol { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public DateTime Timestamp { get; set; }
    }

    public class EmailAlertObserver : IObserver<StockPrice>
    {
        private readonly string _emailAddress;
        private readonly decimal _threshold;

        public EmailAlertObserver(string emailAddress, decimal threshold)
        {
            _emailAddress = emailAddress;
            _threshold = threshold;
        }

        public void Update(StockPrice data)
        {
            if (data.Price > _threshold)
            {
                Console.WriteLine($"Email alert to {_emailAddress}: {data.Symbol} reached ${data.Price}");
            }
        }
    }

    public class LoggerObserver : IObserver<StockPrice>
    {
        public void Update(StockPrice data)
        {
            Console.WriteLine($"[LOG] {data.Timestamp:HH:mm:ss} - {data.Symbol}: ${data.Price}");
        }
    }

    #endregion

    #region Singleton Pattern

    /// <summary>
    /// Singleton Pattern: Ensures class has only one instance.
    /// Use when: Need exactly one instance (config, cache, connection pool).
    /// Thread-safe implementation using Lazy&lt;T&gt;.
    /// </summary>
    public sealed class ConfigurationManager
    {
        private static readonly Lazy<ConfigurationManager> _instance =
            new(() => new ConfigurationManager());

        private readonly Dictionary<string, string> _settings = new();

        // Private constructor prevents external instantiation
        private ConfigurationManager()
        {
            LoadConfiguration();
        }

        public static ConfigurationManager Instance => _instance.Value;

        private void LoadConfiguration()
        {
            // Load from file or environment
            _settings["ApiUrl"] = "https://api.example.com";
            _settings["Timeout"] = "30";
        }

        public string GetSetting(string key)
        {
            return _settings.TryGetValue(key, out var value) ? value : string.Empty;
        }

        public void SetSetting(string key, string value)
        {
            _settings[key] = value;
        }
    }

    #endregion

    #region Builder Pattern

    /// <summary>
    /// Builder Pattern: Constructs complex objects step by step.
    /// Use when: Object construction is complex, many optional parameters.
    /// </summary>
    public class EmailMessage
    {
        public string To { get; set; } = string.Empty;
        public string From { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public List<string> Cc { get; set; } = new();
        public List<string> Bcc { get; set; } = new();
        public List<string> Attachments { get; set; } = new();
        public bool IsHtml { get; set; }
        public int Priority { get; set; }
    }

    public class EmailMessageBuilder
    {
        private readonly EmailMessage _email = new();

        public EmailMessageBuilder To(string address)
        {
            _email.To = address;
            return this;
        }

        public EmailMessageBuilder From(string address)
        {
            _email.From = address;
            return this;
        }

        public EmailMessageBuilder WithSubject(string subject)
        {
            _email.Subject = subject;
            return this;
        }

        public EmailMessageBuilder WithBody(string body, bool isHtml = false)
        {
            _email.Body = body;
            _email.IsHtml = isHtml;
            return this;
        }

        public EmailMessageBuilder AddCc(string address)
        {
            _email.Cc.Add(address);
            return this;
        }

        public EmailMessageBuilder AddAttachment(string filePath)
        {
            _email.Attachments.Add(filePath);
            return this;
        }

        public EmailMessageBuilder WithPriority(int priority)
        {
            _email.Priority = priority;
            return this;
        }

        public EmailMessage Build()
        {
            if (string.IsNullOrEmpty(_email.To))
                throw new InvalidOperationException("Recipient is required");

            if (string.IsNullOrEmpty(_email.From))
                throw new InvalidOperationException("Sender is required");

            return _email;
        }
    }

    #endregion

    #region Decorator Pattern

    /// <summary>
    /// Decorator Pattern: Adds responsibilities to objects dynamically.
    /// Use when: Need to add functionality without modifying existing code.
    /// </summary>
    public interface IDataProcessor
    {
        string Process(string data);
    }

    public class BaseDataProcessor : IDataProcessor
    {
        public string Process(string data)
        {
            return data;
        }
    }

    public abstract class DataProcessorDecorator : IDataProcessor
    {
        protected readonly IDataProcessor _processor;

        protected DataProcessorDecorator(IDataProcessor processor)
        {
            _processor = processor;
        }

        public virtual string Process(string data)
        {
            return _processor.Process(data);
        }
    }

    public class EncryptionDecorator : DataProcessorDecorator
    {
        public EncryptionDecorator(IDataProcessor processor) : base(processor) { }

        public override string Process(string data)
        {
            var processed = base.Process(data);
            return $"[ENCRYPTED]{processed}[/ENCRYPTED]";
        }
    }

    public class CompressionDecorator : DataProcessorDecorator
    {
        public CompressionDecorator(IDataProcessor processor) : base(processor) { }

        public override string Process(string data)
        {
            var processed = base.Process(data);
            return $"[COMPRESSED]{processed}[/COMPRESSED]";
        }
    }

    public class LoggingDecorator : DataProcessorDecorator
    {
        public LoggingDecorator(IDataProcessor processor) : base(processor) { }

        public override string Process(string data)
        {
            Console.WriteLine($"Processing data: {data.Length} characters");
            var result = base.Process(data);
            Console.WriteLine($"Result: {result.Length} characters");
            return result;
        }
    }

    #endregion
}

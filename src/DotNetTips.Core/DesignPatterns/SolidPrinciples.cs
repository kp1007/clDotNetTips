namespace DotNetTips.Core.DesignPatterns;

/// <summary>
/// Demonstrates SOLID principles with practical examples.
/// SOLID: Single Responsibility, Open/Closed, Liskov Substitution,
/// Interface Segregation, Dependency Inversion.
/// </summary>
public static class SolidPrinciples
{
    #region Single Responsibility Principle (SRP)

    /// <summary>
    /// BAD: Class has multiple responsibilities (violates SRP).
    /// </summary>
    public class UserServiceBad
    {
        public void CreateUser(string name, string email)
        {
            // Validates user
            if (string.IsNullOrEmpty(name))
                throw new ArgumentException(nameof(name));

            // Saves to database
            // SaveToDatabase(user);

            // Sends email
            // SendWelcomeEmail(email);

            // Logs activity
            // Log("User created");
        }
    }

    /// <summary>
    /// GOOD: Each class has single responsibility (follows SRP).
    /// </summary>
    public class UserServiceGood
    {
        private readonly IUserValidator _validator;
        private readonly IUserRepository _repository;
        private readonly IEmailService _emailService;
        private readonly ILogger _logger;

        public UserServiceGood(
            IUserValidator validator,
            IUserRepository repository,
            IEmailService emailService,
            ILogger logger)
        {
            _validator = validator;
            _repository = repository;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task CreateUserAsync(string name, string email)
        {
            _validator.Validate(name, email);
            await _repository.AddAsync(new User { Name = name, Email = email });
            await _emailService.SendWelcomeEmailAsync(email);
            _logger.Log("User created");
        }
    }

    public interface IUserValidator
    {
        void Validate(string name, string email);
    }

    public interface IUserRepository
    {
        Task AddAsync(User user);
    }

    public interface IEmailService
    {
        Task SendWelcomeEmailAsync(string email);
    }

    public interface ILogger
    {
        void Log(string message);
    }

    public class User
    {
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }

    #endregion

    #region Open/Closed Principle (OCP)

    /// <summary>
    /// BAD: Class requires modification to add new discount types (violates OCP).
    /// </summary>
    public class DiscountCalculatorBad
    {
        public decimal CalculateDiscount(decimal price, string discountType)
        {
            return discountType switch
            {
                "Percentage" => price * 0.1m,
                "Fixed" => price - 10m,
                // Adding new type requires modifying this method
                _ => price
            };
        }
    }

    /// <summary>
    /// GOOD: Open for extension, closed for modification (follows OCP).
    /// </summary>
    public interface IDiscountStrategy
    {
        decimal ApplyDiscount(decimal price);
    }

    public class PercentageDiscount : IDiscountStrategy
    {
        private readonly decimal _percentage;

        public PercentageDiscount(decimal percentage)
        {
            _percentage = percentage;
        }

        public decimal ApplyDiscount(decimal price) => price * (1 - _percentage);
    }

    public class FixedAmountDiscount : IDiscountStrategy
    {
        private readonly decimal _amount;

        public FixedAmountDiscount(decimal amount)
        {
            _amount = amount;
        }

        public decimal ApplyDiscount(decimal price) => Math.Max(0, price - _amount);
    }

    public class DiscountCalculatorGood
    {
        public decimal CalculateDiscount(decimal price, IDiscountStrategy strategy)
        {
            return strategy.ApplyDiscount(price);
        }
    }

    #endregion

    #region Liskov Substitution Principle (LSP)

    /// <summary>
    /// BAD: Derived class changes behavior unexpectedly (violates LSP).
    /// </summary>
    public class RectangleBad
    {
        public virtual int Width { get; set; }
        public virtual int Height { get; set; }

        public int GetArea() => Width * Height;
    }

    public class SquareBad : RectangleBad
    {
        public override int Width
        {
            get => base.Width;
            set
            {
                base.Width = value;
                base.Height = value; // Violates LSP - unexpected side effect
            }
        }

        public override int Height
        {
            get => base.Height;
            set
            {
                base.Height = value;
                base.Width = value; // Violates LSP - unexpected side effect
            }
        }
    }

    /// <summary>
    /// GOOD: Use composition or separate hierarchies (follows LSP).
    /// </summary>
    public interface IShape
    {
        int GetArea();
    }

    public class RectangleGood : IShape
    {
        public int Width { get; set; }
        public int Height { get; set; }

        public int GetArea() => Width * Height;
    }

    public class SquareGood : IShape
    {
        public int Side { get; set; }

        public int GetArea() => Side * Side;
    }

    #endregion

    #region Interface Segregation Principle (ISP)

    /// <summary>
    /// BAD: Fat interface forces clients to depend on methods they don't use (violates ISP).
    /// </summary>
    public interface IWorkerBad
    {
        void Work();
        void Eat();
        void Sleep();
    }

    /// <summary>
    /// GOOD: Segregated interfaces - clients depend only on what they use (follows ISP).
    /// </summary>
    public interface IWorkable
    {
        void Work();
    }

    public interface IFeedable
    {
        void Eat();
    }

    public interface ISleepable
    {
        void Sleep();
    }

    public class Human : IWorkable, IFeedable, ISleepable
    {
        public void Work() => Console.WriteLine("Human working");
        public void Eat() => Console.WriteLine("Human eating");
        public void Sleep() => Console.WriteLine("Human sleeping");
    }

    public class Robot : IWorkable
    {
        public void Work() => Console.WriteLine("Robot working");
        // Robot doesn't need Eat() or Sleep()
    }

    #endregion

    #region Dependency Inversion Principle (DIP)

    /// <summary>
    /// BAD: High-level module depends on low-level module (violates DIP).
    /// </summary>
    public class EmailSenderBad
    {
        public void SendEmail(string message)
        {
            // Direct dependency on concrete implementation
            var smtpClient = new SmtpClient();
            smtpClient.Send(message);
        }
    }

    public class SmtpClient
    {
        public void Send(string message) { }
    }

    /// <summary>
    /// GOOD: Both depend on abstraction (follows DIP).
    /// </summary>
    public interface IMessageSender
    {
        Task SendAsync(string message);
    }

    public class EmailSenderGood : IMessageSender
    {
        public async Task SendAsync(string message)
        {
            await Task.Delay(100);
            Console.WriteLine($"Email sent: {message}");
        }
    }

    public class SmsSender : IMessageSender
    {
        public async Task SendAsync(string message)
        {
            await Task.Delay(50);
            Console.WriteLine($"SMS sent: {message}");
        }
    }

    public class NotificationService
    {
        private readonly IMessageSender _messageSender;

        public NotificationService(IMessageSender messageSender)
        {
            _messageSender = messageSender; // Depends on abstraction
        }

        public async Task NotifyAsync(string message)
        {
            await _messageSender.SendAsync(message);
        }
    }

    #endregion
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using AutoMapper;

namespace DotNetTips.Core.Transactions;

/// <summary>
/// Demonstrates transaction management patterns including database transactions,
/// distributed transactions, and data transformation best practices.
/// </summary>
public static class TransactionPatterns
{
    #region Database Transactions

    /// <summary>
    /// Basic transaction pattern with EF Core.
    /// Use when: Multiple operations must succeed or fail together.
    /// </summary>
    public class BasicTransactionExample
    {
        public static async Task<bool> TransferFundsAsync(
            DbContext context,
            int fromAccountId,
            int toAccountId,
            decimal amount)
        {
            // Start transaction
            using var transaction = await context.Database.BeginTransactionAsync();

            try
            {
                // Debit from account
                var fromAccount = await context.Set<Account>()
                    .FirstOrDefaultAsync(a => a.Id == fromAccountId);

                if (fromAccount == null || fromAccount.Balance < amount)
                    return false;

                fromAccount.Balance -= amount;

                // Credit to account
                var toAccount = await context.Set<Account>()
                    .FirstOrDefaultAsync(a => a.Id == toAccountId);

                if (toAccount == null)
                    return false;

                toAccount.Balance += amount;

                // Save changes
                await context.SaveChangesAsync();

                // Commit transaction
                await transaction.CommitAsync();

                return true;
            }
            catch
            {
                // Transaction will be rolled back automatically when disposed
                throw;
            }
        }
    }

    public class Account
    {
        public int Id { get; set; }
        public decimal Balance { get; set; }
        public string AccountNumber { get; set; } = string.Empty;
    }

    #endregion

    #region Transaction Scope

    /// <summary>
    /// Transaction with explicit savepoint for partial rollback.
    /// </summary>
    public class SavepointExample
    {
        public static async Task ProcessOrderWithSavepointAsync(DbContext context, OrderData order)
        {
            using var transaction = await context.Database.BeginTransactionAsync();

            try
            {
                // Save order header
                context.Set<OrderData>().Add(order);
                await context.SaveChangesAsync();

                // Create savepoint before order items
                await transaction.CreateSavepointAsync("BeforeOrderItems");

                try
                {
                    // Process order items
                    foreach (var item in order.Items)
                    {
                        context.Set<OrderItemData>().Add(item);
                    }
                    await context.SaveChangesAsync();
                }
                catch
                {
                    // Rollback to savepoint - order header remains
                    await transaction.RollbackToSavepointAsync("BeforeOrderItems");
                    throw;
                }

                await transaction.CommitAsync();
            }
            catch
            {
                // Full rollback if commit fails
                throw;
            }
        }
    }

    public class OrderData
    {
        public int Id { get; set; }
        public DateTime OrderDate { get; set; }
        public List<OrderItemData> Items { get; set; } = new();
    }

    public class OrderItemData
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }

    #endregion

    #region Transaction Isolation Levels

    /// <summary>
    /// Demonstrates transaction isolation levels.
    /// Choose based on consistency vs performance requirements.
    /// </summary>
    public class IsolationLevelExample
    {
        /// <summary>
        /// ReadCommitted: Default level, prevents dirty reads.
        /// </summary>
        public static async Task<decimal> GetBalanceReadCommittedAsync(DbContext context, int accountId)
        {
            using var transaction = await context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.ReadCommitted);

            var account = await context.Set<Account>()
                .FirstOrDefaultAsync(a => a.Id == accountId);

            await transaction.CommitAsync();

            return account?.Balance ?? 0;
        }

        /// <summary>
        /// Serializable: Highest isolation, prevents all anomalies but slowest.
        /// Use when: Absolute consistency required, low concurrency.
        /// </summary>
        public static async Task<bool> TransferSerializableAsync(
            DbContext context,
            int fromId,
            int toId,
            decimal amount)
        {
            using var transaction = await context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable);

            // Operations are fully isolated
            // ...

            await transaction.CommitAsync();
            return true;
        }

        /// <summary>
        /// ReadUncommitted: Fastest but allows dirty reads.
        /// Use when: Approximate results acceptable (reports, dashboards).
        /// </summary>
        public static async Task<int> GetApproximateCountAsync(DbContext context)
        {
            using var transaction = await context.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.ReadUncommitted);

            var count = await context.Set<Account>().CountAsync();

            await transaction.CommitAsync();

            return count;
        }
    }

    #endregion

    #region Optimistic Concurrency

    /// <summary>
    /// Optimistic concurrency control using row versioning.
    /// Prevents lost updates without locks.
    /// </summary>
    public class OptimisticConcurrencyExample
    {
        /// <summary>
        /// Entity with concurrency token.
        /// EF Core: Add [Timestamp] or [ConcurrencyCheck] attribute.
        /// </summary>
        public class Product
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public decimal Price { get; set; }

            // Concurrency token - updated on every change
            public byte[] RowVersion { get; set; } = Array.Empty<byte>();
        }

        public static async Task<bool> UpdateWithConcurrencyCheckAsync(
            DbContext context,
            int productId,
            decimal newPrice)
        {
            const int maxRetries = 3;

            for (var retry = 0; retry < maxRetries; retry++)
            {
                try
                {
                    var product = await context.Set<Product>()
                        .FirstOrDefaultAsync(p => p.Id == productId);

                    if (product == null)
                        return false;

                    product.Price = newPrice;

                    await context.SaveChangesAsync();
                    return true;
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (retry == maxRetries - 1)
                        throw;

                    // Retry with exponential backoff
                    await Task.Delay(TimeSpan.FromMilliseconds(100 * Math.Pow(2, retry)));
                }
            }

            return false;
        }
    }

    #endregion

    #region Data Mapping with AutoMapper

    /// <summary>
    /// AutoMapper configuration for efficient data transformation.
    /// </summary>
    public class MappingExample
    {
        /// <summary>
        /// Configure AutoMapper profiles.
        /// </summary>
        public class ProductMappingProfile : Profile
        {
            public ProductMappingProfile()
            {
                // Simple mapping
                CreateMap<ProductEntity, ProductDto>();

                // Custom mapping with transformations
                CreateMap<ProductEntity, ProductDetailDto>()
                    .ForMember(dest => dest.FullName,
                        opt => opt.MapFrom(src => $"{src.Name} - {src.Category}"))
                    .ForMember(dest => dest.PriceWithTax,
                        opt => opt.MapFrom(src => src.Price * 1.2m));

                // Reverse mapping
                CreateMap<ProductDto, ProductEntity>();
            }
        }

        public class ProductEntity
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public string Category { get; set; } = string.Empty;
            public decimal Price { get; set; }
        }

        public class ProductDto
        {
            public int Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public decimal Price { get; set; }
        }

        public class ProductDetailDto
        {
            public int Id { get; set; }
            public string FullName { get; set; } = string.Empty;
            public decimal PriceWithTax { get; set; }
        }

        /// <summary>
        /// Use AutoMapper with projection for efficient queries.
        /// Projects to DTO at database level, reducing data transfer.
        /// </summary>
        public static async Task<List<ProductDto>> GetProductsEfficientlyAsync(
            IQueryable<ProductEntity> query,
            IMapper mapper)
        {
            // ProjectTo translates to SELECT in database
            return await mapper
                .ProjectTo<ProductDto>(query)
                .ToListAsync();
        }
    }

    #endregion

    #region Bulk Operations

    /// <summary>
    /// Bulk operations for high-performance data processing.
    /// </summary>
    public class BulkOperationExample
    {
        /// <summary>
        /// Batch insert with optimized settings.
        /// </summary>
        public static async Task<int> BulkInsertAsync(
            DbContext context,
            List<ProductEntity> products)
        {
            // Disable change tracking for better performance
            context.ChangeTracker.AutoDetectChangesEnabled = false;

            try
            {
                const int batchSize = 1000;

                for (var i = 0; i < products.Count; i += batchSize)
                {
                    var batch = products.Skip(i).Take(batchSize).ToList();

                    await context.Set<ProductEntity>().AddRangeAsync(batch);
                    await context.SaveChangesAsync();

                    // Clear tracked entities to free memory
                    context.ChangeTracker.Clear();
                }

                return products.Count;
            }
            finally
            {
                context.ChangeTracker.AutoDetectChangesEnabled = true;
            }
        }

        /// <summary>
        /// Batch update using ExecuteUpdateAsync (EF Core 7+).
        /// Most efficient - no entity loading required.
        /// </summary>
        public static async Task<int> BulkUpdatePricesAsync(
            DbContext context,
            decimal multiplier)
        {
            return await context.Set<ProductEntity>()
                .Where(p => p.Price > 0)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(p => p.Price, p => p.Price * multiplier));
        }

        /// <summary>
        /// Batch delete using ExecuteDeleteAsync (EF Core 7+).
        /// </summary>
        public static async Task<int> BulkDeleteAsync(
            DbContext context,
            DateTime beforeDate)
        {
            return await context.Set<OrderData>()
                .Where(o => o.OrderDate < beforeDate)
                .ExecuteDeleteAsync();
        }
    }

    public class ProductEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public decimal Price { get; set; }
    }

    #endregion

    #region Unit of Work Pattern

    /// <summary>
    /// Unit of Work pattern for coordinating multiple repositories.
    /// </summary>
    public interface IUnitOfWork : IDisposable
    {
        IRepository<Product> Products { get; }
        IRepository<OrderData> Orders { get; }
        Task<int> SaveChangesAsync();
        Task<IDbContextTransaction> BeginTransactionAsync();
    }

    public interface IRepository<T> where T : class
    {
        Task<T?> GetByIdAsync(int id);
        Task<IEnumerable<T>> GetAllAsync();
        Task AddAsync(T entity);
        void Update(T entity);
        void Delete(T entity);
    }

    public class UnitOfWork : IUnitOfWork
    {
        private readonly DbContext _context;
        private IRepository<Product>? _products;
        private IRepository<OrderData>? _orders;

        public UnitOfWork(DbContext context)
        {
            _context = context;
        }

        public IRepository<Product> Products =>
            _products ??= new Repository<Product>(_context);

        public IRepository<OrderData> Orders =>
            _orders ??= new Repository<OrderData>(_context);

        public async Task<int> SaveChangesAsync()
        {
            return await _context.SaveChangesAsync();
        }

        public async Task<IDbContextTransaction> BeginTransactionAsync()
        {
            return await _context.Database.BeginTransactionAsync();
        }

        public void Dispose()
        {
            _context.Dispose();
        }
    }

    public class Repository<T> : IRepository<T> where T : class
    {
        private readonly DbContext _context;
        private readonly DbSet<T> _dbSet;

        public Repository(DbContext context)
        {
            _context = context;
            _dbSet = context.Set<T>();
        }

        public async Task<T?> GetByIdAsync(int id)
        {
            return await _dbSet.FindAsync(id);
        }

        public async Task<IEnumerable<T>> GetAllAsync()
        {
            return await _dbSet.ToListAsync();
        }

        public async Task AddAsync(T entity)
        {
            await _dbSet.AddAsync(entity);
        }

        public void Update(T entity)
        {
            _dbSet.Update(entity);
        }

        public void Delete(T entity)
        {
            _dbSet.Remove(entity);
        }
    }

    public class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    #endregion
}

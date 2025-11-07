using Microsoft.EntityFrameworkCore;

namespace DotNetTips.Core.DataAccess;

/// <summary>
/// Demonstrates Entity Framework Core optimization techniques including
/// query optimization, change tracking, connection pooling, and bulk operations.
/// </summary>
public static class EfCoreOptimization
{
    /// <summary>
    /// CRITICAL: AsNoTracking() for read-only queries.
    /// Disables change tracking, improving performance by ~30-40%.
    /// Use for: Read-only queries, reports, API responses.
    /// </summary>
    public static async Task<List<Product>> GetProductsReadOnly(AppDbContext context)
    {
        return await context.Products
            .AsNoTracking() // Disables change tracking
            .Where(p => p.InStock)
            .ToListAsync();
    }

    /// <summary>
    /// Demonstrates AsNoTrackingWithIdentityResolution for read-only queries
    /// with related entities. Resolves entity instances but doesn't track changes.
    /// Use when: Need identity resolution but no updates.
    /// </summary>
    public static async Task<List<Product>> GetProductsWithCategoryNoTracking(AppDbContext context)
    {
        return await context.Products
            .AsNoTrackingWithIdentityResolution()
            .Include(p => p.CategoryNavigation)
            .ToListAsync();
    }

    /// <summary>
    /// ANTI-PATTERN: N+1 query problem - most common EF Core performance issue.
    /// Loading related data in a loop causes N+1 database queries.
    /// </summary>
    public static async Task<List<string>> GetProductCategoriesNPlusOne(AppDbContext context)
    {
        var products = await context.Products.ToListAsync(); // 1 query

        var categories = new List<string>();
        foreach (var product in products)
        {
            // BAD: Each iteration executes a separate query (N queries)
            var category = await context.Categories
                .FirstOrDefaultAsync(c => c.Id == product.CategoryId);

            if (category != null)
            {
                categories.Add(category.Name);
            }
        }

        return categories;
    }

    /// <summary>
    /// CORRECT: Use Include() for eager loading to avoid N+1 problem.
    /// Executes a single query with JOIN.
    /// </summary>
    public static async Task<List<string>> GetProductCategoriesOptimized(AppDbContext context)
    {
        return await context.Products
            .Include(p => p.CategoryNavigation) // Single query with JOIN
            .Select(p => p.CategoryNavigation!.Name)
            .ToListAsync();
    }

    /// <summary>
    /// Demonstrates Select() projection to load only needed columns.
    /// Reduces data transfer and memory usage. More efficient than Include().
    /// </summary>
    public static async Task<List<ProductDto>> GetProductsSummary(AppDbContext context)
    {
        return await context.Products
            .Select(p => new ProductDto
            {
                Id = p.Id,
                Name = p.Name,
                Price = p.Price,
                CategoryName = p.CategoryNavigation!.Name
            })
            .ToListAsync();
    }

    /// <summary>
    /// Demonstrates AsSplitQuery() for multiple Include() to avoid cartesian explosion.
    /// Use when: Including multiple collections causes performance issues.
    /// </summary>
    public static async Task<List<Order>> GetOrdersWithRelatedData(AppDbContext context)
    {
        return await context.Orders
            .Include(o => o.Items)
            .Include(o => o.Customer)
            .AsSplitQuery() // Executes separate queries for each Include
            .ToListAsync();
    }

    /// <summary>
    /// Demonstrates efficient bulk insert with AddRange().
    /// More efficient than adding entities one by one.
    /// </summary>
    public static async Task<int> BulkInsertProducts(AppDbContext context, List<Product> products)
    {
        // Disable auto-detect changes for better performance
        context.ChangeTracker.AutoDetectChangesEnabled = false;
        try
        {
            await context.Products.AddRangeAsync(products);
            return await context.SaveChangesAsync();
        }
        finally
        {
            context.ChangeTracker.AutoDetectChangesEnabled = true;
        }
    }

    /// <summary>
    /// Demonstrates efficient bulk update pattern.
    /// Loads only entities that need updating, not entire table.
    /// </summary>
    public static async Task<int> BulkUpdatePrices(AppDbContext context, Dictionary<int, decimal> priceUpdates)
    {
        var productIds = priceUpdates.Keys.ToList();

        // Load only affected entities
        var products = await context.Products
            .Where(p => productIds.Contains(p.Id))
            .ToListAsync();

        foreach (var product in products)
        {
            if (priceUpdates.TryGetValue(product.Id, out var newPrice))
            {
                product.Price = newPrice;
            }
        }

        return await context.SaveChangesAsync();
    }

    /// <summary>
    /// Demonstrates ExecuteUpdate() for efficient bulk updates (EF Core 7+).
    /// Updates database directly without loading entities into memory.
    /// </summary>
    public static async Task<int> BulkUpdatePricesEfficient(AppDbContext context, decimal multiplier)
    {
        return await context.Products
            .Where(p => p.InStock)
            .ExecuteUpdateAsync(setters => setters
                .SetProperty(p => p.Price, p => p.Price * multiplier));
    }

    /// <summary>
    /// Demonstrates ExecuteDelete() for efficient bulk deletes (EF Core 7+).
    /// Deletes from database directly without loading entities.
    /// </summary>
    public static async Task<int> BulkDeleteOutOfStock(AppDbContext context)
    {
        return await context.Products
            .Where(p => !p.InStock)
            .ExecuteDeleteAsync();
    }

    /// <summary>
    /// Demonstrates compiled queries for frequently executed queries.
    /// Compiles query once, reuses compiled version for better performance.
    /// </summary>
    private static readonly Func<AppDbContext, int, Task<Product?>> GetProductByIdCompiled =
        EF.CompileAsyncQuery((AppDbContext context, int id) =>
            context.Products.FirstOrDefault(p => p.Id == id));

    public static Task<Product?> GetProductById(AppDbContext context, int id)
    {
        return GetProductByIdCompiled(context, id);
    }

    /// <summary>
    /// Demonstrates proper DbContext lifetime management.
    /// DbContext should be short-lived - create per unit of work.
    /// </summary>
    public static async Task<ProductDto?> GetProductWithProperLifetime(int productId, AppDbContext context)
    {
        // Use context for single unit of work, then dispose
        var product = await context.Products
            .AsNoTracking()
            .Where(p => p.Id == productId)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                Name = p.Name,
                Price = p.Price
            })
            .FirstOrDefaultAsync();

        return product;
    }

    /// <summary>
    /// Demonstrates connection resiliency for transient failures.
    /// Automatically retries failed operations due to transient errors.
    /// </summary>
    public static void ConfigureConnectionResiliency(DbContextOptionsBuilder options, string connectionString)
    {
        options.UseSqlServer(connectionString, sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 3,
                maxRetryDelay: TimeSpan.FromSeconds(5),
                errorNumbersToAdd: null);
        });
    }

    /// <summary>
    /// Demonstrates query filters for soft deletes and multi-tenancy.
    /// Automatically applied to all queries.
    /// </summary>
    public static void ConfigureQueryFilters(ModelBuilder modelBuilder, string tenantId)
    {
        modelBuilder.Entity<Product>().HasQueryFilter(p => !p.IsDeleted && p.TenantId == tenantId);
    }

    /// <summary>
    /// Demonstrates IgnoreQueryFilters() to bypass global filters when needed.
    /// </summary>
    public static async Task<List<Product>> GetAllProductsIncludingDeleted(AppDbContext context)
    {
        return await context.Products
            .IgnoreQueryFilters() // Bypass global query filters
            .ToListAsync();
    }

    /// <summary>
    /// Demonstrates pagination with efficient counting.
    /// Avoid Count() with large datasets - use async version.
    /// </summary>
    public static async Task<PagedResult<Product>> GetProductsPaged(
        AppDbContext context,
        int pageNumber,
        int pageSize)
    {
        var query = context.Products.AsNoTracking().Where(p => p.InStock);

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderBy(p => p.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<Product>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    /// <summary>
    /// Demonstrates FromSqlRaw for complex queries that are difficult to express in LINQ.
    /// Use parameterized queries to prevent SQL injection.
    /// </summary>
    public static async Task<List<Product>> GetProductsWithRawSql(AppDbContext context, decimal minPrice)
    {
        return await context.Products
            .FromSqlRaw("SELECT * FROM Products WHERE Price > {0} AND InStock = 1", minPrice)
            .ToListAsync();
    }

    /// <summary>
    /// Demonstrates efficient existence check without loading data.
    /// Use AnyAsync() instead of FirstOrDefaultAsync() != null.
    /// </summary>
    public static async Task<bool> ProductExists(AppDbContext context, int productId)
    {
        return await context.Products
            .Where(p => p.Id == productId)
            .AnyAsync();
    }

    /// <summary>
    /// Demonstrates batching for better performance.
    /// EF Core automatically batches multiple commands in SaveChanges().
    /// </summary>
    public static async Task<int> BatchOperations(AppDbContext context, List<Product> products)
    {
        foreach (var product in products)
        {
            product.Price *= 1.1m;
        }

        // EF Core batches all updates into fewer database round trips
        return await context.SaveChangesAsync();
    }
}

/// <summary>
/// Sample DbContext for demonstration
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<Customer> Customer => Set<Customer>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure relationships
        modelBuilder.Entity<Product>()
            .HasOne(p => p.CategoryNavigation)
            .WithMany()
            .HasForeignKey(p => p.CategoryId);
    }
}

/// <summary>
/// Extended Product entity with EF Core specific properties
/// </summary>
public partial class Product
{
    public Category? CategoryNavigation { get; set; }
    public bool IsDeleted { get; set; }
    public string TenantId { get; set; } = string.Empty;
}

/// <summary>
/// Customer entity
/// </summary>
public class Customer
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
}

/// <summary>
/// Extended Order entity
/// </summary>
public partial class Order
{
    public Customer? Customer { get; set; }
}

/// <summary>
/// DTO for efficient data transfer
/// </summary>
public class ProductDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string CategoryName { get; set; } = string.Empty;
}

/// <summary>
/// Paged result helper class
/// </summary>
public class PagedResult<T>
{
    public List<T> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

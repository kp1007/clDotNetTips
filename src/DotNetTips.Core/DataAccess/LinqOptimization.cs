namespace DotNetTips.Core.DataAccess;

/// <summary>
/// Demonstrates LINQ optimization techniques and common performance pitfalls.
/// Includes deferred execution, materialization strategies, and query composition patterns.
/// </summary>
public static class LinqOptimization
{
    /// <summary>
    /// ANTI-PATTERN: Multiple enumerations cause repeated execution.
    /// Each access to 'query' re-executes the LINQ expression.
    /// </summary>
    public static void MultipleEnumerationProblem(IEnumerable<int> source)
    {
        var query = source.Where(x => x > 10).Select(x => x * 2);

        // BAD: Enumerates twice
        var count = query.Count(); // First enumeration
        var first = query.First(); // Second enumeration
    }

    /// <summary>
    /// CORRECT: Materialize once with ToList() or ToArray().
    /// Use ToList() when you need to add/remove, ToArray() when size is fixed.
    /// </summary>
    public static void MaterializeOnce(IEnumerable<int> source)
    {
        var query = source.Where(x => x > 10).Select(x => x * 2).ToList();

        var count = query.Count; // Property access - no enumeration
        var first = query.First(); // Accesses materialized collection
    }

    /// <summary>
    /// Demonstrates the performance difference between IEnumerable vs IQueryable.
    /// IEnumerable: Filtering happens in memory (LINQ to Objects).
    /// IQueryable: Filtering translates to SQL/database query.
    /// </summary>
    public static class EnumerableVsQueryable
    {
        // Inefficient: Loads ALL records into memory, then filters
        public static List<string> FilterWithEnumerable(IEnumerable<Product> products)
        {
            return products
                .Where(p => p.Price > 100) // Executed in-memory
                .Select(p => p.Name)
                .ToList();
        }

        // Efficient: Filtering happens at database level
        public static List<string> FilterWithQueryable(IQueryable<Product> products)
        {
            return products
                .Where(p => p.Price > 100) // Translated to SQL WHERE clause
                .Select(p => p.Name) // Translated to SQL SELECT
                .ToList();
        }
    }

    /// <summary>
    /// Demonstrates query composition for building dynamic queries efficiently.
    /// </summary>
    public static IQueryable<Product> BuildDynamicQuery(
        IQueryable<Product> query,
        decimal? minPrice = null,
        string? category = null,
        bool? inStock = null)
    {
        // Compose query based on parameters
        if (minPrice.HasValue)
        {
            query = query.Where(p => p.Price >= minPrice.Value);
        }

        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(p => p.Category == category);
        }

        if (inStock.HasValue)
        {
            query = query.Where(p => p.InStock == inStock.Value);
        }

        return query; // Query is not executed yet (deferred execution)
    }

    /// <summary>
    /// Demonstrates the performance impact of Select() vs projection in Where().
    /// Select after Where is more efficient.
    /// </summary>
    public static class SelectOptimization
    {
        // Less efficient: Projects all records, then filters
        public static List<string> ProjectThenFilter(IQueryable<Product> products)
        {
            return products
                .Select(p => p.Name) // Projects all records
                .Where(name => name.Length > 5) // Filters in-memory
                .ToList();
        }

        // More efficient: Filters first, then projects
        public static List<string> FilterThenProject(IQueryable<Product> products)
        {
            return products
                .Where(p => p.Name.Length > 5) // Filters at database
                .Select(p => p.Name) // Projects only filtered records
                .ToList();
        }
    }

    /// <summary>
    /// Demonstrates Any() vs Count() > 0 for existence checks.
    /// Any() is more efficient as it stops at first match.
    /// </summary>
    public static class ExistenceCheck
    {
        // Inefficient: Counts all matching records
        public static bool CheckExistsWithCount(IQueryable<Product> products, string category)
        {
            return products.Count(p => p.Category == category) > 0;
        }

        // Efficient: Stops at first match
        public static bool CheckExistsWithAny(IQueryable<Product> products, string category)
        {
            return products.Any(p => p.Category == category);
        }
    }

    /// <summary>
    /// Demonstrates FirstOrDefault() vs Where().FirstOrDefault() optimization.
    /// FirstOrDefault() with predicate is more efficient.
    /// </summary>
    public static class FirstOptimization
    {
        // Less efficient: Two operations
        public static Product? FindProductInefficient(IQueryable<Product> products, int id)
        {
            return products.Where(p => p.Id == id).FirstOrDefault();
        }

        // More efficient: Single operation
        public static Product? FindProductEfficient(IQueryable<Product> products, int id)
        {
            return products.FirstOrDefault(p => p.Id == id);
        }
    }

    /// <summary>
    /// Demonstrates Skip() and Take() for efficient pagination.
    /// Always use together for consistent results - order matters!
    /// </summary>
    public static List<Product> GetPage(IQueryable<Product> products, int pageNumber, int pageSize)
    {
        return products
            .OrderBy(p => p.Id) // REQUIRED for consistent pagination
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();
    }

    /// <summary>
    /// Demonstrates AsEnumerable() to switch from IQueryable to IEnumerable.
    /// Use when you need to execute complex logic that can't be translated to SQL.
    /// </summary>
    public static List<Product> MixDatabaseAndMemoryOperations(IQueryable<Product> products)
    {
        return products
            .Where(p => p.Price > 50) // Executed at database
            .AsEnumerable() // Switch to LINQ to Objects
            .Where(p => ComplexLogic(p)) // Executed in-memory
            .ToList();
    }

    private static bool ComplexLogic(Product product)
    {
        // Complex logic that can't be translated to SQL
        return product.Name.Split(' ').Length > 2;
    }

    /// <summary>
    /// Demonstrates GroupBy optimization for aggregations.
    /// Perform aggregations at database level when possible.
    /// </summary>
    public static Dictionary<string, decimal> GetAveragePriceByCategory(IQueryable<Product> products)
    {
        return products
            .GroupBy(p => p.Category) // Translated to SQL GROUP BY
            .Select(g => new
            {
                Category = g.Key,
                AveragePrice = g.Average(p => p.Price)
            })
            .ToDictionary(x => x.Category, x => x.AveragePrice);
    }

    /// <summary>
    /// Demonstrates let clause for reusing computed values in query.
    /// Improves readability and potentially performance.
    /// </summary>
    public static List<ProductSummary> UseLetClause(IQueryable<Product> products)
    {
        return (from p in products
                let discountedPrice = p.Price * 0.9m
                where discountedPrice > 50
                select new ProductSummary
                {
                    Name = p.Name,
                    OriginalPrice = p.Price,
                    DiscountedPrice = discountedPrice
                }).ToList();
    }

    /// <summary>
    /// Demonstrates SelectMany for flattening nested collections efficiently.
    /// </summary>
    public static List<OrderItem> GetAllOrderItems(IQueryable<Order> orders)
    {
        return orders
            .SelectMany(o => o.Items) // Flattens nested collection
            .Where(item => item.Quantity > 1)
            .ToList();
    }

    /// <summary>
    /// Demonstrates Distinct() with proper equality comparison.
    /// Use with custom comparers for complex types.
    /// </summary>
    public static List<string> GetUniqueCategories(IQueryable<Product> products)
    {
        return products
            .Select(p => p.Category)
            .Distinct() // Translated to SQL DISTINCT
            .ToList();
    }

    /// <summary>
    /// Demonstrates efficient Join operations.
    /// Let database handle joins when possible.
    /// </summary>
    public static List<ProductWithCategory> JoinEfficiently(
        IQueryable<Product> products,
        IQueryable<Category> categories)
    {
        return (from p in products
                join c in categories on p.CategoryId equals c.Id
                select new ProductWithCategory
                {
                    ProductName = p.Name,
                    CategoryName = c.Name,
                    Price = p.Price
                }).ToList();
    }
}

/// <summary>
/// Sample entity classes for demonstration
/// </summary>
public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Category { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public bool InStock { get; set; }
}

public class Category
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
}

public class Order
{
    public int Id { get; set; }
    public List<OrderItem> Items { get; set; } = new();
}

public class OrderItem
{
    public int Id { get; set; }
    public int Quantity { get; set; }
    public decimal Price { get; set; }
}

public class ProductSummary
{
    public string Name { get; set; } = string.Empty;
    public decimal OriginalPrice { get; set; }
    public decimal DiscountedPrice { get; set; }
}

public class ProductWithCategory
{
    public string ProductName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal Price { get; set; }
}

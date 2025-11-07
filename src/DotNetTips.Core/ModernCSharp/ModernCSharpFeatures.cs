namespace DotNetTips.Core.ModernCSharp;

/// <summary>
/// Demonstrates modern C# features from C# 8-12 including records, pattern matching,
/// nullable reference types, and other language improvements.
/// </summary>
public static class ModernCSharpFeatures
{
    #region Record Types (C# 9+)

    /// <summary>
    /// Record: Immutable reference type with value-based equality.
    /// Use for: DTOs, value objects, immutable data.
    /// Benefits: Built-in ToString, Equals, GetHashCode, with-expressions.
    /// </summary>
    public record Person(string FirstName, string LastName, int Age)
    {
        // Additional members can be added
        public string FullName => $"{FirstName} {LastName}";
    }

    /// <summary>
    /// Record class (explicit): Same as record, but makes it clear it's a reference type.
    /// </summary>
    public record class Employee(string Name, string Department, decimal Salary);

    /// <summary>
    /// Record struct (C# 10+): Value type with record semantics.
    /// Use for: Small immutable value types.
    /// </summary>
    public readonly record struct Point(int X, int Y)
    {
        public double DistanceFromOrigin => Math.Sqrt(X * X + Y * Y);
    }

    /// <summary>
    /// Demonstrates with-expressions for non-destructive mutation.
    /// Creates new instance with modified properties.
    /// </summary>
    public static Person UpdateAge(Person person, int newAge)
    {
        return person with { Age = newAge };
    }

    #endregion

    #region Pattern Matching

    /// <summary>
    /// Type pattern matching with is expression.
    /// </summary>
    public static string GetTypeInfo(object obj)
    {
        return obj switch
        {
            int i => $"Integer: {i}",
            string s => $"String: {s}",
            Person p => $"Person: {p.FullName}",
            null => "Null value",
            _ => "Unknown type"
        };
    }

    /// <summary>
    /// Property pattern matching.
    /// </summary>
    public static string ClassifyPerson(Person person)
    {
        return person switch
        {
            { Age: < 18 } => "Minor",
            { Age: >= 18 and < 65 } => "Adult",
            { Age: >= 65 } => "Senior",
            _ => "Unknown"
        };
    }

    /// <summary>
    /// Positional pattern matching with records.
    /// </summary>
    public static string DescribePoint(Point point)
    {
        return point switch
        {
            (0, 0) => "Origin",
            (var x, 0) => $"On X-axis at {x}",
            (0, var y) => $"On Y-axis at {y}",
            (var x, var y) when x == y => $"On diagonal at ({x}, {y})",
            (var x, var y) => $"Point at ({x}, {y})"
        };
    }

    /// <summary>
    /// Relational patterns (C# 9+).
    /// </summary>
    public static string GetTemperatureDescription(double celsius)
    {
        return celsius switch
        {
            < -40 => "Extremely cold",
            >= -40 and < 0 => "Freezing",
            >= 0 and < 10 => "Cold",
            >= 10 and < 20 => "Cool",
            >= 20 and < 30 => "Comfortable",
            >= 30 => "Hot",
            _ => "Invalid"
        };
    }

    /// <summary>
    /// List patterns (C# 11+).
    /// </summary>
    public static string AnalyzeArray(int[] numbers)
    {
        return numbers switch
        {
            [] => "Empty array",
            [var single] => $"Single element: {single}",
            [var first, var second] => $"Two elements: {first}, {second}",
            [var first, .., var last] => $"Multiple elements, first: {first}, last: {last}",
            _ => "Unknown"
        };
    }

    #endregion

    #region Nullable Reference Types (C# 8+)

    /// <summary>
    /// Nullable reference types help prevent null reference exceptions.
    /// Enable with: &lt;Nullable&gt;enable&lt;/Nullable&gt; in project file.
    /// </summary>
    public class NullableDemo
    {
        // Non-nullable reference - must be initialized
        public string Name { get; set; } = string.Empty;

        // Nullable reference - can be null
        public string? MiddleName { get; set; }

        public string GetFullName()
        {
            // Null-coalescing operator
            var middle = MiddleName ?? "";
            return $"{Name} {middle}".Trim();
        }

        public int GetMiddleNameLength()
        {
            // Null-conditional operator with null-coalescing
            return MiddleName?.Length ?? 0;
        }

        public void ProcessName(string? input)
        {
            // Null-forgiving operator (use with caution!)
            var length = input!.Length; // Tells compiler: trust me, it's not null

            // Better: Null check
            if (input is not null)
            {
                var safeLength = input.Length;
            }
        }
    }

    #endregion

    #region Init-only Properties (C# 9+)

    /// <summary>
    /// Init-only properties: Can only be set during initialization.
    /// Enables immutability with object initializers.
    /// </summary>
    public class ImmutablePerson
    {
        public string FirstName { get; init; } = string.Empty;
        public string LastName { get; init; } = string.Empty;
        public int Age { get; init; }

        // Can set during construction, but not after
        // var person = new ImmutablePerson { FirstName = "John", Age = 30 };
        // person.Age = 31; // Compile error!
    }

    /// <summary>
    /// Required properties (C# 11+): Must be initialized.
    /// </summary>
    public class PersonWithRequired
    {
        public required string FirstName { get; init; }
        public required string LastName { get; init; }
        public int Age { get; init; }
    }

    #endregion

    #region Top-level Statements and Global Usings

    // Top-level statements (C# 9+): Simplify Program.cs
    // No need for class and Main method
    // Example in Program.cs:
    // Console.WriteLine("Hello, World!");

    // Global usings (C# 10+): Import namespaces globally
    // Create GlobalUsings.cs with:
    // global using System;
    // global using System.Collections.Generic;

    #endregion

    #region File-scoped Namespaces (C# 10+)

    // File-scoped namespace: Reduces indentation
    // namespace DotNetTips.Core.ModernCSharp; // <- at top of file
    // This applies to entire file

    #endregion

    #region Raw String Literals (C# 11+)

    /// <summary>
    /// Raw string literals: Multi-line strings without escaping.
    /// </summary>
    public static class RawStringLiterals
    {
        public static string GetJsonTemplate()
        {
            // Three quotes for raw string literal
            return """
                {
                    "name": "John",
                    "age": 30,
                    "email": "john@example.com"
                }
                """;
        }

        public static string GetSqlQuery()
        {
            var tableName = "Users";

            // Raw string with interpolation
            return $$"""
                SELECT *
                FROM {{tableName}}
                WHERE Age > 18
                ORDER BY Name
                """;
        }
    }

    #endregion

    #region Static Abstract Members in Interfaces (C# 11+)

    /// <summary>
    /// Static abstract members: Enable generic math and factory patterns.
    /// </summary>
    public interface IParseable<T> where T : IParseable<T>
    {
        static abstract T Parse(string value);
        static abstract bool TryParse(string value, out T? result);
    }

    public record Temperature : IParseable<Temperature>
    {
        public double Celsius { get; init; }

        public static Temperature Parse(string value)
        {
            if (double.TryParse(value, out var celsius))
            {
                return new Temperature { Celsius = celsius };
            }
            throw new FormatException("Invalid temperature format");
        }

        public static bool TryParse(string value, out Temperature? result)
        {
            if (double.TryParse(value, out var celsius))
            {
                result = new Temperature { Celsius = celsius };
                return true;
            }
            result = null;
            return false;
        }
    }

    #endregion

    #region Primary Constructors (C# 12+)

    /// <summary>
    /// Primary constructors for classes (C# 12+).
    /// Reduces boilerplate for dependency injection.
    /// </summary>
    public class UserService(IUserRepository repository, ILogger logger)
    {
        // Parameters become private fields automatically
        public async Task<User> GetUserAsync(int id)
        {
            logger.Log($"Fetching user {id}");
            return await repository.GetByIdAsync(id);
        }
    }

    public interface IUserRepository
    {
        Task<User> GetByIdAsync(int id);
    }

    public interface ILogger
    {
        void Log(string message);
    }

    public class User
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    #endregion

    #region Collection Expressions (C# 12+)

    /// <summary>
    /// Collection expressions: Simplified collection creation.
    /// </summary>
    public static class CollectionExpressions
    {
        public static void DemonstrateCollectionExpressions()
        {
            // Array
            int[] numbers = [1, 2, 3, 4, 5];

            // List
            List<string> names = ["Alice", "Bob", "Charlie"];

            // Spread operator
            int[] moreNumbers = [0, .. numbers, 6, 7];

            // Conditional elements
            var includeZero = true;
            int[] conditional = [.. (includeZero ? [0] : []), 1, 2, 3];
        }
    }

    #endregion

    #region Lambda Improvements

    /// <summary>
    /// Lambda improvements: Natural type, attributes, return type.
    /// </summary>
    public static class LambdaImprovements
    {
        // Lambda with explicit return type (C# 10+)
        public static Func<int, int> GetMultiplier(int factor) =>
            (int x) => x * factor;

        // Lambda with attributes (C# 10+)
        public static Action<string> GetLogger() =>
            [System.Diagnostics.Conditional("DEBUG")]
        (string message) => Console.WriteLine(message);
    }

    #endregion

    #region Extended Property Patterns

    /// <summary>
    /// Extended property patterns for nested properties.
    /// </summary>
    public record Address(string City, string Country);
    public record PersonWithAddress(string Name, Address Address);

    public static string GetLocation(PersonWithAddress person)
    {
        return person switch
        {
            { Address.Country: "USA", Address.City: "New York" } => "NYC, USA",
            { Address.Country: "USA" } => $"{person.Address.City}, USA",
            { Address: { City: var city, Country: var country } } => $"{city}, {country}",
            _ => "Unknown location"
        };
    }

    #endregion

    #region Indices and Ranges (C# 8+)

    /// <summary>
    /// Indices and ranges for array/string slicing.
    /// </summary>
    public static class IndicesAndRanges
    {
        public static void DemonstrateRanges()
        {
            var numbers = new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };

            // Index from end using ^
            var lastElement = numbers[^1]; // 9
            var secondToLast = numbers[^2]; // 8

            // Range operator ..
            var firstThree = numbers[..3]; // [0, 1, 2]
            var lastThree = numbers[^3..]; // [7, 8, 9]
            var middle = numbers[2..5]; // [2, 3, 4]
            var allButFirstAndLast = numbers[1..^1]; // [1, 2, 3, 4, 5, 6, 7, 8]
        }
    }

    #endregion

    #region Switch Expressions

    /// <summary>
    /// Switch expressions: Concise alternative to switch statements.
    /// </summary>
    public static string GetDayType(DayOfWeek day) => day switch
    {
        DayOfWeek.Saturday or DayOfWeek.Sunday => "Weekend",
        DayOfWeek.Monday => "Start of week",
        DayOfWeek.Friday => "End of week",
        _ => "Weekday"
    };

    /// <summary>
    /// Tuple patterns in switch expressions.
    /// </summary>
    public static string GetQuadrant(int x, int y) => (x, y) switch
    {
        (> 0, > 0) => "Quadrant I",
        (< 0, > 0) => "Quadrant II",
        (< 0, < 0) => "Quadrant III",
        (> 0, < 0) => "Quadrant IV",
        (0, 0) => "Origin",
        _ => "On axis"
    };

    #endregion

    #region Using Declarations

    /// <summary>
    /// Using declarations: Automatic disposal at end of scope.
    /// </summary>
    public static async Task<string> ReadFileWithUsingDeclaration(string path)
    {
        using var reader = new StreamReader(path);
        return await reader.ReadToEndAsync();
        // reader disposed here automatically
    }

    #endregion

    #region Default Interface Methods (C# 8+)

    /// <summary>
    /// Default interface methods: Add methods without breaking implementations.
    /// </summary>
    public interface ICustomer
    {
        string Name { get; }

        // Default implementation
        string GetGreeting() => $"Hello, {Name}!";

        // Virtual default method
        string GetFormalGreeting() => $"Dear {Name},";
    }

    public class PremiumCustomer : ICustomer
    {
        public string Name { get; set; } = string.Empty;

        // Can override default implementation
        public string GetGreeting() => $"Welcome back, valued customer {Name}!";
    }

    #endregion
}

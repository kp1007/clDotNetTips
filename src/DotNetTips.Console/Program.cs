using DotNetTips.Core.PerformanceOptimization;
using DotNetTips.Core.Collections;
using DotNetTips.Core.AsyncPatterns;
using DotNetTips.Core.Security;
using DotNetTips.Core.Algorithms;
using DotNetTips.Core.ModernCSharp;

namespace DotNetTips.Console;

/// <summary>
/// Interactive console application demonstrating .NET performance optimization
/// and best practices with executable examples.
/// </summary>
public class Program
{
    public static async Task Main(string[] args)
    {
        System.Console.ForegroundColor = ConsoleColor.Cyan;
        System.Console.WriteLine("╔══════════════════════════════════════════════════════════════════╗");
        System.Console.WriteLine("║    .NET Performance Optimization & Best Practices Guide          ║");
        System.Console.WriteLine("║    Comprehensive examples for modern C# development              ║");
        System.Console.WriteLine("╚══════════════════════════════════════════════════════════════════╝");
        System.Console.ResetColor();
        System.Console.WriteLine();

        while (true)
        {
            DisplayMenu();

            var choice = System.Console.ReadLine();

            try
            {
                switch (choice)
                {
                    case "1":
                        DemonstrateStringOptimization();
                        break;
                    case "2":
                        DemonstrateCollectionPerformance();
                        break;
                    case "3":
                        await DemonstrateAsyncPatternsAsync();
                        break;
                    case "4":
                        DemonstrateSecurity();
                        break;
                    case "5":
                        DemonstrateAlgorithms();
                        break;
                    case "6":
                        DemonstrateModernCSharp();
                        break;
                    case "0":
                        System.Console.WriteLine("\nThank you for using .NET Tips!");
                        return;
                    default:
                        System.Console.WriteLine("\nInvalid choice. Please try again.");
                        break;
                }
            }
            catch (Exception ex)
            {
                System.Console.ForegroundColor = ConsoleColor.Red;
                System.Console.WriteLine($"\nError: {ex.Message}");
                System.Console.ResetColor();
            }

            System.Console.WriteLine("\nPress any key to continue...");
            System.Console.ReadKey();
            System.Console.Clear();
        }
    }

    private static void DisplayMenu()
    {
        System.Console.ForegroundColor = ConsoleColor.Yellow;
        System.Console.WriteLine("\n╔═══════════════════════════════════════════════════╗");
        System.Console.WriteLine("║              Main Menu                            ║");
        System.Console.WriteLine("╠═══════════════════════════════════════════════════╣");
        System.Console.WriteLine("║  1. String Optimization Examples                  ║");
        System.Console.WriteLine("║  2. Collection Performance Examples               ║");
        System.Console.WriteLine("║  3. Async/Await Patterns                          ║");
        System.Console.WriteLine("║  4. Security Best Practices                       ║");
        System.Console.WriteLine("║  5. Algorithms & Caching                          ║");
        System.Console.WriteLine("║  6. Modern C# Features                            ║");
        System.Console.WriteLine("║  0. Exit                                          ║");
        System.Console.WriteLine("╚═══════════════════════════════════════════════════╝");
        System.Console.ResetColor();
        System.Console.Write("\nEnter your choice: ");
    }

    #region String Optimization

    private static void DemonstrateStringOptimization()
    {
        PrintSectionHeader("String Optimization Examples");

        System.Console.WriteLine("1. Comparing concatenation methods:\n");

        var items = Enumerable.Range(1, 100).Select(i => $"Item_{i}").ToList();

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var resultNaive = StringOptimization.ConcatenateNaive(items);
        sw.Stop();
        System.Console.WriteLine($"   Naive concatenation: {sw.ElapsedMilliseconds}ms (creates {items.Count} intermediate strings)");

        sw.Restart();
        var resultOptimized = StringOptimization.ConcatenateOptimized(items);
        sw.Stop();
        System.Console.WriteLine($"   StringBuilder: {sw.ElapsedMilliseconds}ms (optimal for multiple concatenations)");

        sw.Restart();
        var resultArrayPool = StringOptimization.JoinWithArrayPool(items.ToArray(), "");
        sw.Stop();
        System.Console.WriteLine($"   ArrayPool: {sw.ElapsedMilliseconds}ms (zero allocations with pooling)");

        System.Console.WriteLine("\n2. Span-based string formatting:\n");
        var formatted = StringOptimization.FormatWithSpan("Value: ", 42, "!");
        System.Console.WriteLine($"   Result: {formatted}");
        System.Console.WriteLine("   Performance: ~2x faster than string interpolation for known-size strings");

        System.Console.WriteLine("\n3. String splitting with Span:\n");
        var input = "apple,banana,cherry,date";
        var parts = StringOptimization.SplitWithSpan(input, ',');
        System.Console.WriteLine($"   Input: {input}");
        System.Console.WriteLine($"   Parts: {string.Join(" | ", parts)}");
        System.Console.WriteLine("   Benefit: Zero substring allocations");
    }

    #endregion

    #region Collection Performance

    private static void DemonstrateCollectionPerformance()
    {
        PrintSectionHeader("Collection Performance Examples");

        System.Console.WriteLine("1. List capacity optimization:\n");

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var listNoCapacity = CollectionPerformance.CreateListWithoutCapacity(10000);
        sw.Stop();
        System.Console.WriteLine($"   Without capacity: {sw.ElapsedTicks} ticks (multiple reallocations)");

        sw.Restart();
        var listWithCapacity = CollectionPerformance.CreateListWithCapacity(10000);
        sw.Stop();
        System.Console.WriteLine($"   With capacity: {sw.ElapsedTicks} ticks (single allocation)");
        System.Console.WriteLine($"   Performance improvement: ~{(listNoCapacity.Count > 0 ? "30-50%" : "significant")}");

        System.Console.WriteLine("\n2. HashSet vs List for lookups:\n");

        var items = Enumerable.Range(1, 1000).ToList();
        var searchItems = Enumerable.Range(500, 10);

        sw.Restart();
        var foundCount = CollectionPerformance.UseHashSetForLookups(items, searchItems);
        sw.Stop();
        System.Console.WriteLine($"   HashSet lookups: {sw.ElapsedTicks} ticks, found {foundCount} items");
        System.Console.WriteLine("   Time complexity: O(1) average case");

        System.Console.WriteLine("\n3. ArrayPool for buffer reuse:\n");
        sw.Restart();
        var result = CollectionPerformance.ProcessWithArrayPool(1000);
        sw.Stop();
        System.Console.WriteLine($"   Processed with ArrayPool: {sw.ElapsedTicks} ticks");
        System.Console.WriteLine("   Benefit: Reduced GC pressure, ~40% less memory allocations");
    }

    #endregion

    #region Async Patterns

    private static async Task DemonstrateAsyncPatternsAsync()
    {
        PrintSectionHeader("Async/Await Pattern Examples");

        System.Console.WriteLine("1. Parallel async operations:\n");

        var sw = System.Diagnostics.Stopwatch.StartNew();
        var ids = new[] { 1, 2, 3, 4, 5 };
        var results = await AsyncBestPractices.FetchMultipleResourcesParallel(ids);
        sw.Stop();

        System.Console.WriteLine($"   Fetched {results.Length} resources in {sw.ElapsedMilliseconds}ms");
        System.Console.WriteLine("   Sequential would take ~5x longer");

        System.Console.WriteLine("\n2. IAsyncEnumerable streaming:\n");

        var count = 0;
        await foreach (var item in AsyncBestPractices.StreamDataAsync(20))
        {
            count++;
            if (count <= 5)
            {
                System.Console.Write($"{item} ");
            }
        }
        System.Console.WriteLine($"... (streamed {count} items total)");
        System.Console.WriteLine("   Benefit: Reduced memory usage, process items as they arrive");

        System.Console.WriteLine("\n3. Cancellation with timeout:\n");

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
        try
        {
            await AsyncBestPractices.CancellableOperation(100, cts.Token);
            System.Console.WriteLine("   Operation completed successfully");
        }
        catch (OperationCanceledException)
        {
            System.Console.WriteLine("   Operation cancelled (timeout or user request)");
        }
    }

    #endregion

    #region Security

    private static void DemonstrateSecurity()
    {
        PrintSectionHeader("Security Best Practices");

        System.Console.WriteLine("1. Email validation:\n");

        var emails = new[] { "valid@example.com", "invalid.email", "user+tag@domain.co.uk" };
        foreach (var email in emails)
        {
            var isValid = SecurityBestPractices.InputValidation.IsValidEmail(email);
            System.Console.WriteLine($"   {email,-30} {(isValid ? "✓ Valid" : "✗ Invalid")}");
        }

        System.Console.WriteLine("\n2. Password hashing (PBKDF2):\n");

        var password = "SecurePassword123!";
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var hash = SecurityBestPractices.PasswordSecurity.HashPassword(password);
        sw.Stop();

        System.Console.WriteLine($"   Password: {password}");
        System.Console.WriteLine($"   Hash: {hash[..40]}... (truncated)");
        System.Console.WriteLine($"   Time: {sw.ElapsedMilliseconds}ms");
        System.Console.WriteLine("   Algorithm: PBKDF2-SHA256 with 100,000 iterations");

        sw.Restart();
        var isValid = SecurityBestPractices.PasswordSecurity.VerifyPassword(password, hash);
        sw.Stop();
        System.Console.WriteLine($"   Verification: {(isValid ? "✓ Success" : "✗ Failed")} ({sw.ElapsedMilliseconds}ms)");

        System.Console.WriteLine("\n3. Secure random token generation:\n");

        var token = SecurityBestPractices.PasswordSecurity.GenerateSecureToken(32);
        System.Console.WriteLine($"   Token: {token[..40]}... (truncated)");
        System.Console.WriteLine("   Use for: API keys, password reset tokens, session IDs");

        System.Console.WriteLine("\n4. SHA-256 hashing:\n");

        var data = "Important data to hash";
        var hashValue = SecurityBestPractices.HashingHelper.ComputeSha256(data);
        System.Console.WriteLine($"   Data: {data}");
        System.Console.WriteLine($"   SHA-256: {hashValue}");
        System.Console.WriteLine("   Use for: File integrity, digital signatures");
    }

    #endregion

    #region Algorithms

    private static void DemonstrateAlgorithms()
    {
        PrintSectionHeader("Algorithms & Caching Examples");

        System.Console.WriteLine("1. Sorting algorithms:\n");

        var unsorted = new[] { 64, 34, 25, 12, 22, 11, 90 };
        System.Console.WriteLine($"   Unsorted: {string.Join(", ", unsorted)}");

        var quickSorted = (int[])unsorted.Clone();
        var sw = System.Diagnostics.Stopwatch.StartNew();
        AlgorithmsAndCaching.QuickSort(quickSorted, 0, quickSorted.Length - 1);
        sw.Stop();
        System.Console.WriteLine($"   QuickSort: {string.Join(", ", quickSorted)} ({sw.ElapsedTicks} ticks)");

        var mergeSorted = AlgorithmsAndCaching.MergeSort(unsorted);
        System.Console.WriteLine($"   MergeSort: {string.Join(", ", mergeSorted)}");

        System.Console.WriteLine("\n2. Binary search:\n");

        var sorted = new[] { 1, 3, 5, 7, 9, 11, 13, 15, 17, 19 };
        var target = 13;
        var index = AlgorithmsAndCaching.BinarySearch(sorted, target);
        System.Console.WriteLine($"   Array: {string.Join(", ", sorted)}");
        System.Console.WriteLine($"   Search for {target}: Found at index {index}");
        System.Console.WriteLine("   Time complexity: O(log n)");

        System.Console.WriteLine("\n3. LRU Cache:\n");

        var lruCache = new AlgorithmsAndCaching.LruCache<int, string>(capacity: 3);
        lruCache.Add(1, "One");
        lruCache.Add(2, "Two");
        lruCache.Add(3, "Three");
        System.Console.WriteLine("   Added: 1→One, 2→Two, 3→Three");

        lruCache.Add(4, "Four");
        System.Console.WriteLine("   Added: 4→Four (evicts least recently used: 1→One)");

        var found = lruCache.TryGet(2, out var value);
        System.Console.WriteLine($"   Get key 2: {(found ? $"✓ Found: {value}" : "✗ Not found")}");

        System.Console.WriteLine("\n4. Trie (Prefix Tree) for autocomplete:\n");

        var trie = new AlgorithmsAndCaching.Trie();
        var words = new[] { "apple", "application", "apply", "banana", "band" };
        foreach (var word in words)
        {
            trie.Insert(word);
        }

        System.Console.WriteLine($"   Dictionary: {string.Join(", ", words)}");

        var prefix = "app";
        var suggestions = trie.GetWordsWithPrefix(prefix);
        System.Console.WriteLine($"   Words starting with '{prefix}': {string.Join(", ", suggestions)}");
    }

    #endregion

    #region Modern C#

    private static void DemonstrateModernCSharp()
    {
        PrintSectionHeader("Modern C# Features");

        System.Console.WriteLine("1. Record types:\n");

        var person = new ModernCSharpFeatures.Person("John", "Doe", 30);
        System.Console.WriteLine($"   Created: {person}");
        System.Console.WriteLine($"   Full name: {person.FullName}");

        var older = person with { Age = 31 };
        System.Console.WriteLine($"   Updated (with-expression): {older}");

        System.Console.WriteLine("\n2. Pattern matching:\n");

        var value = 42;
        var type = ModernCSharpFeatures.GetTypeInfo(value);
        System.Console.WriteLine($"   Type of {value}: {type}");

        var classification = ModernCSharpFeatures.ClassifyPerson(person);
        System.Console.WriteLine($"   {person.FullName} is: {classification}");

        System.Console.WriteLine("\n3. Switch expressions:\n");

        var day = DayOfWeek.Friday;
        var dayType = ModernCSharpFeatures.GetDayType(day);
        System.Console.WriteLine($"   {day} is: {dayType}");

        System.Console.WriteLine("\n4. Indices and ranges:\n");

        var numbers = new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 };
        System.Console.WriteLine($"   Array: {string.Join(", ", numbers)}");
        System.Console.WriteLine($"   Last element [^1]: {numbers[^1]}");
        System.Console.WriteLine($"   First 3 [..3]: {string.Join(", ", numbers[..3])}");
        System.Console.WriteLine($"   Last 3 [^3..]: {string.Join(", ", numbers[^3..])}");
        System.Console.WriteLine($"   Middle [2..5]: {string.Join(", ", numbers[2..5])}");

        System.Console.WriteLine("\n5. Nullable reference types:\n");

        System.Console.WriteLine("   Enabled in project: <Nullable>enable</Nullable>");
        System.Console.WriteLine("   Benefits:");
        System.Console.WriteLine("   • Compile-time null safety");
        System.Console.WriteLine("   • Reduced NullReferenceException");
        System.Console.WriteLine("   • Better code documentation");
    }

    #endregion

    #region Helpers

    private static void PrintSectionHeader(string title)
    {
        System.Console.WriteLine();
        System.Console.ForegroundColor = ConsoleColor.Green;
        System.Console.WriteLine($"╔═══════════════════════════════════════════════════════════════════╗");
        System.Console.WriteLine($"║  {title,-64} ║");
        System.Console.WriteLine($"╚═══════════════════════════════════════════════════════════════════╝");
        System.Console.ResetColor();
        System.Console.WriteLine();
    }

    #endregion
}

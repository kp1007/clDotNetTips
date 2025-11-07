using System.Buffers;
using System.Runtime.CompilerServices;
using System.Text;

namespace DotNetTips.Core.PerformanceOptimization;

/// <summary>
/// Demonstrates string manipulation optimization techniques including StringBuilder,
/// Span&lt;T&gt;, Memory&lt;T&gt;, and string pooling for high-performance scenarios.
/// </summary>
public static class StringOptimization
{
    /// <summary>
    /// Inefficient string concatenation using the + operator.
    /// Creates multiple intermediate string objects, causing GC pressure.
    /// Time Complexity: O(n²) due to string immutability.
    /// </summary>
    /// <param name="items">Items to concatenate</param>
    /// <returns>Concatenated string</returns>
    public static string ConcatenateNaive(IEnumerable<string> items)
    {
        var result = string.Empty;
        foreach (var item in items)
        {
            result += item; // Creates new string object each iteration
        }
        return result;
    }

    /// <summary>
    /// Efficient string concatenation using StringBuilder.
    /// Reduces memory allocations by using a resizable buffer.
    /// Time Complexity: O(n) - optimal for multiple concatenations.
    /// </summary>
    /// <param name="items">Items to concatenate</param>
    /// <param name="capacity">Initial capacity (default: 256)</param>
    /// <returns>Concatenated string</returns>
    public static string ConcatenateOptimized(IEnumerable<string> items, int capacity = 256)
    {
        var builder = new StringBuilder(capacity);
        foreach (var item in items)
        {
            builder.Append(item);
        }
        return builder.ToString();
    }

    /// <summary>
    /// Ultra-fast string concatenation using Span&lt;char&gt; for stack-allocated buffers.
    /// Best for small, predictable string operations where size is known.
    /// Zero heap allocations for small strings.
    /// </summary>
    /// <param name="prefix">String prefix</param>
    /// <param name="value">Integer value</param>
    /// <param name="suffix">String suffix</param>
    /// <returns>Formatted string</returns>
    public static string FormatWithSpan(string prefix, int value, string suffix)
    {
        Span<char> buffer = stackalloc char[128]; // Stack allocation - very fast
        var position = 0;

        // Copy prefix
        prefix.AsSpan().CopyTo(buffer[position..]);
        position += prefix.Length;

        // Format integer
        if (value.TryFormat(buffer[position..], out var charsWritten))
        {
            position += charsWritten;
        }

        // Copy suffix
        suffix.AsSpan().CopyTo(buffer[position..]);
        position += suffix.Length;

        return new string(buffer[..position]);
    }

    /// <summary>
    /// Uses ArrayPool for efficient buffer reuse, reducing GC pressure.
    /// Ideal for scenarios with frequent string operations of varying sizes.
    /// </summary>
    /// <param name="parts">String parts to join</param>
    /// <param name="separator">Separator between parts</param>
    /// <returns>Joined string</returns>
    public static string JoinWithArrayPool(string[] parts, string separator)
    {
        // Calculate required size
        var totalLength = 0;
        for (var i = 0; i < parts.Length; i++)
        {
            totalLength += parts[i].Length;
            if (i < parts.Length - 1)
            {
                totalLength += separator.Length;
            }
        }

        // Rent buffer from pool
        var buffer = ArrayPool<char>.Shared.Rent(totalLength);
        try
        {
            var span = buffer.AsSpan();
            var position = 0;

            for (var i = 0; i < parts.Length; i++)
            {
                parts[i].AsSpan().CopyTo(span[position..]);
                position += parts[i].Length;

                if (i < parts.Length - 1)
                {
                    separator.AsSpan().CopyTo(span[position..]);
                    position += separator.Length;
                }
            }

            return new string(span[..position]);
        }
        finally
        {
            // Always return buffer to pool
            ArrayPool<char>.Shared.Return(buffer);
        }
    }

    /// <summary>
    /// Demonstrates string interning for memory optimization when dealing with
    /// many duplicate string values (e.g., configuration keys, enum values).
    /// </summary>
    /// <param name="value">String to intern</param>
    /// <returns>Interned string reference</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static string InternString(string value)
    {
        // Returns reference to existing string in intern pool if exists,
        // otherwise adds to pool and returns reference
        return string.Intern(value);
    }

    /// <summary>
    /// Efficient string parsing using Span&lt;char&gt; to avoid allocations.
    /// Ideal for parsing CSV, TSV, or other delimited data.
    /// </summary>
    /// <param name="input">Input string to parse</param>
    /// <param name="delimiter">Delimiter character</param>
    /// <returns>Array of parsed segments</returns>
    public static string[] SplitWithSpan(ReadOnlySpan<char> input, char delimiter)
    {
        var count = 0;
        var span = input;

        // Count segments
        foreach (var ch in span)
        {
            if (ch == delimiter) count++;
        }

        var result = new string[count + 1];
        var index = 0;
        var start = 0;

        for (var i = 0; i < span.Length; i++)
        {
            if (span[i] == delimiter)
            {
                result[index++] = new string(span[start..i]);
                start = i + 1;
            }
        }

        // Add last segment
        if (start <= span.Length)
        {
            result[index] = new string(span[start..]);
        }

        return result;
    }

    /// <summary>
    /// High-performance string comparison using Span and SequenceEqual.
    /// Avoids substring allocations compared to traditional string methods.
    /// </summary>
    /// <param name="source">Source string</param>
    /// <param name="startIndex">Start index</param>
    /// <param name="value">Value to compare</param>
    /// <returns>True if spans match</returns>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static bool CompareSpan(string source, int startIndex, ReadOnlySpan<char> value)
    {
        if (startIndex + value.Length > source.Length)
            return false;

        return source.AsSpan(startIndex, value.Length).SequenceEqual(value);
    }

    /// <summary>
    /// Demonstrates string formatting with interpolation handlers (C# 10+)
    /// for improved performance with string interpolation.
    /// </summary>
    /// <param name="name">Name parameter</param>
    /// <param name="age">Age parameter</param>
    /// <param name="city">City parameter</param>
    /// <returns>Formatted string</returns>
    public static string FormatWithInterpolation(string name, int age, string city)
    {
        // String interpolation uses DefaultInterpolatedStringHandler internally
        // which provides better performance than string.Format
        return $"Person: {name}, Age: {age}, City: {city}";
    }

    /// <summary>
    /// Creates a formatted string using string.Create for zero-allocation scenarios.
    /// Most efficient for formatting operations with known length.
    /// </summary>
    /// <param name="template">Template string</param>
    /// <param name="value">Value to insert</param>
    /// <returns>Formatted string</returns>
    public static string CreateStringEfficiently(string template, int value)
    {
        var valueLength = value.ToString().Length;
        var totalLength = template.Length + valueLength;

        return string.Create(totalLength, (template, value), (span, state) =>
        {
            var pos = 0;
            state.template.AsSpan().CopyTo(span[pos..]);
            pos += state.template.Length;
            state.value.TryFormat(span[pos..], out _);
        });
    }
}

using DotNetTips.Core.PerformanceOptimization;
using FluentAssertions;
using Xunit;

namespace DotNetTips.Tests;

public class StringOptimizationTests
{
    [Fact]
    public void ConcatenateNaive_ShouldJoinStrings()
    {
        // Arrange
        var items = new[] { "Hello", "World", "Test" };

        // Act
        var result = StringOptimization.ConcatenateNaive(items);

        // Assert
        result.Should().Be("HelloWorldTest");
    }

    [Fact]
    public void ConcatenateOptimized_ShouldJoinStrings()
    {
        // Arrange
        var items = new[] { "Hello", "World", "Test" };

        // Act
        var result = StringOptimization.ConcatenateOptimized(items);

        // Assert
        result.Should().Be("HelloWorldTest");
    }

    [Fact]
    public void JoinWithArrayPool_ShouldJoinWithSeparator()
    {
        // Arrange
        var items = new[] { "A", "B", "C" };

        // Act
        var result = StringOptimization.JoinWithArrayPool(items, ",");

        // Assert
        result.Should().Be("A,B,C");
    }

    [Fact]
    public void FormatWithSpan_ShouldFormatCorrectly()
    {
        // Act
        var result = StringOptimization.FormatWithSpan("Value: ", 42, "!");

        // Assert
        result.Should().Be("Value: 42!");
    }

    [Fact]
    public void SplitWithSpan_ShouldSplitString()
    {
        // Arrange
        var input = "apple,banana,cherry";

        // Act
        var result = StringOptimization.SplitWithSpan(input, ',');

        // Assert
        result.Should().HaveCount(3);
        result[0].Should().Be("apple");
        result[1].Should().Be("banana");
        result[2].Should().Be("cherry");
    }

    [Fact]
    public void CompareSpan_ShouldReturnTrueForMatch()
    {
        // Arrange
        var source = "Hello World";
        var value = "World".AsSpan();

        // Act
        var result = StringOptimization.CompareSpan(source, 6, value);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void CompareSpan_ShouldReturnFalseForNoMatch()
    {
        // Arrange
        var source = "Hello World";
        var value = "Test".AsSpan();

        // Act
        var result = StringOptimization.CompareSpan(source, 6, value);

        // Assert
        result.Should().BeFalse();
    }
}

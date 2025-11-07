using DotNetTips.Core.Collections;
using FluentAssertions;
using Xunit;

namespace DotNetTips.Tests;

public class CollectionPerformanceTests
{
    [Fact]
    public void CreateListWithCapacity_ShouldCreateCorrectSize()
    {
        // Arrange
        const int count = 100;

        // Act
        var result = CollectionPerformance.CreateListWithCapacity(count);

        // Assert
        result.Should().HaveCount(count);
        result[0].Should().Be(0);
        result[99].Should().Be(99);
    }

    [Fact]
    public void ProcessWithSpan_ShouldCalculateSum()
    {
        // Arrange
        const int count = 10;

        // Act
        var result = CollectionPerformance.ProcessWithSpan(count);

        // Assert
        result.Should().Be(45); // 0+1+2+3+4+5+6+7+8+9 = 45
    }

    [Fact]
    public void UseHashSetForLookups_ShouldFindItems()
    {
        // Arrange
        var items = Enumerable.Range(1, 100);
        var searchItems = new[] { 10, 50, 101 };

        // Act
        var result = CollectionPerformance.UseHashSetForLookups(items, searchItems);

        // Assert
        result.Should().Be(2); // 10 and 50 found, 101 not found
    }

    [Fact]
    public void UseConcurrentDictionary_ShouldHandleParallelOperations()
    {
        // Arrange
        var items = Enumerable.Range(1, 100);

        // Act
        var result = CollectionPerformance.UseConcurrentDictionary(items);

        // Assert
        result.Should().HaveCount(100);
        result[1].Should().Contain("Value_1");
    }

    [Fact]
    public void AccessListInternalSpan_ShouldCalculateSum()
    {
        // Arrange
        var list = new List<int> { 1, 2, 3, 4, 5 };

        // Act
        var result = CollectionPerformance.AccessListInternalSpan(list);

        // Assert
        result.Should().Be(15);
    }

    [Fact]
    public void OptimizedIntCollection_ShouldEnumerate()
    {
        // Arrange
        var items = new[] { 1, 2, 3, 4, 5 };
        var collection = new CollectionPerformance.OptimizedIntCollection(items);

        // Act
        var sum = 0;
        foreach (var item in collection)
        {
            sum += item;
        }

        // Assert
        sum.Should().Be(15);
    }
}

# Source Projects

## DotNetTips.Core

Core library containing all performance optimization examples and best practices implementations. This is the main educational content organized by topic.

### Modules

- **PerformanceOptimization**: String manipulation, Span<T>, Memory<T>
- **Collections**: Collection performance comparisons and optimizations
- **AsyncPatterns**: Async/await best practices
- **DataAccess**: LINQ and EF Core optimization
- **MemoryManagement**: IDisposable, pooling, GC optimization
- **DesignPatterns**: SOLID principles and common patterns
- **ModernCSharp**: C# 8-12 language features
- **Transactions**: Database transactions and data mapping
- **JsonHandling**: JSON serialization optimization
- **Security**: Input validation, cryptography, authentication
- **BackgroundTasks**: Long-running services and cancellation
- **Threading**: Locking mechanisms and synchronization
- **Algorithms**: Data structures, sorting, caching
- **CommonPitfalls**: Anti-patterns and how to avoid them

## DotNetTips.Console

Interactive console application that demonstrates all features with executable examples. Run this to explore different optimization techniques interactively.

## DotNetTips.Benchmarks

Performance benchmarks using BenchmarkDotNet to measure and compare different implementation approaches. Always run in Release mode for accurate results.

### Running Benchmarks

```bash
dotnet run -c Release --project DotNetTips.Benchmarks
```

### Available Benchmarks

- `StringBenchmarks`: String concatenation methods
- `CollectionBenchmarks`: Collection creation and access patterns

Add `--filter <BenchmarkName>` to run specific benchmarks.

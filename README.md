# .NET Performance Optimization & Best Practices Guide

A comprehensive educational showcase demonstrating C# performance optimization techniques, best practices, and modern development patterns for .NET 8+.

## 🎯 Overview

This repository serves as a complete reference guide for intermediate to advanced C# developers looking to improve code quality, performance, and maintainability. It includes executable examples, performance benchmarks, and detailed explanations of real-world scenarios.

## 📋 Table of Contents

- [Features](#features)
- [Getting Started](#getting-started)
- [Project Structure](#project-structure)
- [Topics Covered](#topics-covered)
- [Running Examples](#running-examples)
- [Performance Benchmarks](#performance-benchmarks)
- [Testing](#testing)
- [Best Practices Summary](#best-practices-summary)
- [Contributing](#contributing)

## ✨ Features

- **Production-Ready Code**: All examples follow enterprise coding standards
- **Performance Benchmarks**: BenchmarkDotNet integration for accurate measurements
- **Comprehensive Tests**: xUnit tests with FluentAssertions
- **Modern C# (12+)**: Latest language features and patterns
- **Clean Architecture**: Proper separation of concerns
- **Detailed Documentation**: XML comments and inline explanations

## 🚀 Getting Started

### Prerequisites

- .NET 8 SDK or later
- C# 12 compiler
- (Optional) Visual Studio 2022 or JetBrains Rider

### Installation

```bash
# Clone the repository
git clone https://github.com/yourusername/clDotNetTips.git
cd clDotNetTips

# Restore dependencies
dotnet restore

# Build the solution
dotnet build

# Run tests
dotnet test

# Run the interactive console application
dotnet run --project src/DotNetTips.Console

# Run benchmarks (Release mode required)
dotnet run --project src/DotNetTips.Benchmarks -c Release
```

## 📁 Project Structure

```
clDotNetTips/
├── src/
│   ├── DotNetTips.Core/              # Core library with all examples
│   │   ├── PerformanceOptimization/  # String and memory optimization
│   │   ├── Collections/              # Collection performance patterns
│   │   ├── AsyncPatterns/            # Async/await best practices
│   │   ├── DataAccess/               # LINQ and EF Core optimization
│   │   ├── MemoryManagement/         # Advanced memory patterns
│   │   ├── DesignPatterns/           # SOLID and design patterns
│   │   ├── ModernCSharp/             # C# 8-12 features
│   │   ├── Transactions/             # Transaction patterns
│   │   ├── JsonHandling/             # JSON optimization
│   │   ├── Security/                 # Security best practices
│   │   ├── BackgroundTasks/          # Long-running tasks
│   │   ├── Threading/                # Locking mechanisms
│   │   ├── Algorithms/               # Algorithms and caching
│   │   └── CommonPitfalls/           # Anti-patterns and mistakes
│   ├── DotNetTips.Console/           # Interactive demonstration app
│   └── DotNetTips.Benchmarks/        # Performance benchmarks
└── tests/
    └── DotNetTips.Tests/             # Unit tests
```

## 📚 Topics Covered

### 1. Performance Optimization

- **String Manipulation**
  - StringBuilder vs concatenation
  - Span<T> and Memory<T> usage
  - String interning and pooling
  - ArrayPool for buffer reuse

- **Collection Performance**
  - Capacity optimization
  - Choosing the right collection type
  - Span<T> for stack allocation
  - Concurrent collections

### 2. Async/Await Patterns

- ConfigureAwait best practices
- ValueTask optimization
- Parallel async operations
- IAsyncEnumerable streaming
- Cancellation token patterns

### 3. Data Access

- **LINQ Optimization**
  - Query composition
  - Deferred execution
  - Materialization strategies

- **EF Core Best Practices**
  - AsNoTracking for read-only queries
  - N+1 query prevention
  - Bulk operations
  - Connection pooling

### 4. Memory Management

- IDisposable patterns
- ArrayPool and MemoryPool
- Struct vs class decisions
- Large Object Heap considerations
- WeakReference for caching

### 5. Design Patterns & SOLID

- SOLID principles with examples
- Factory, Repository, Strategy patterns
- Observer, Builder, Decorator patterns
- Dependency injection

### 6. Modern C# Features

- Record types and with-expressions
- Pattern matching
- Nullable reference types
- Init-only properties
- File-scoped namespaces
- Raw string literals
- Primary constructors (C# 12)

### 7. Security Best Practices

- Input validation and sanitization
- Password hashing (PBKDF2)
- AES-256-GCM encryption
- Cryptographic random generation
- Rate limiting
- SQL injection prevention

### 8. Threading & Concurrency

- Lock vs Monitor
- ReaderWriterLockSlim
- SemaphoreSlim
- Interlocked operations
- Concurrent collections
- Deadlock prevention

### 9. Background Tasks

- BackgroundService patterns
- IHostedService implementation
- Queue-based workers
- Graceful shutdown
- Progress reporting

### 10. Algorithms & Caching

- Sorting algorithms (Quick, Merge)
- Binary search
- LRU Cache implementation
- Trie for autocomplete
- Rate limiting algorithms
- Memory cache vs distributed cache

### 11. Common Pitfalls

- Exception handling anti-patterns
- Memory leak scenarios
- Threading issues and race conditions
- String performance mistakes
- LINQ pitfalls
- Async/await mistakes

## 🎮 Running Examples

### Interactive Console Application

```bash
dotnet run --project src/DotNetTips.Console
```

The console app provides an interactive menu to explore:
- String optimization comparisons
- Collection performance demonstrations
- Async pattern examples
- Security implementations
- Algorithm visualizations
- Modern C# features

### Code Examples

All examples are in the `DotNetTips.Core` project and can be referenced directly:

```csharp
using DotNetTips.Core.PerformanceOptimization;

// String optimization
var result = StringOptimization.ConcatenateOptimized(items);

// Span-based formatting
var formatted = StringOptimization.FormatWithSpan("Value: ", 42, "!");
```

## ⚡ Performance Benchmarks

Run benchmarks to see performance differences:

```bash
dotnet run --project src/DotNetTips.Benchmarks -c Release
```

Example output:

```
|                Method |      Mean |    Error |   StdDev | Ratio |  Allocated |
|---------------------- |----------:|---------:|---------:|------:|-----------:|
|     ConcatenateNaive | 45.23 μs | 0.892 μs | 0.834 μs |  1.00 |   156.25 KB|
| ConcatenateOptimized |  2.34 μs | 0.045 μs | 0.042 μs |  0.05 |     2.34 KB|
|   JoinWithArrayPool  |  1.89 μs | 0.037 μs | 0.035 μs |  0.04 |     0.78 KB|
```

## 🧪 Testing

Run all tests:

```bash
dotnet test
```

Run specific test class:

```bash
dotnet test --filter StringOptimizationTests
```

View test coverage:

```bash
dotnet test /p:CollectCoverage=true
```

## 📖 Best Practices Summary

### Performance

✅ **DO:**
- Use StringBuilder for multiple concatenations
- Set collection capacity when size is known
- Use AsNoTracking() for read-only EF queries
- Leverage ArrayPool for temporary buffers
- Use ValueTask for high-frequency async methods

❌ **DON'T:**
- Concatenate strings in loops with +
- Block on async code with .Result or .Wait()
- Use reflection in tight loops without caching
- Create new collections in hot paths
- Ignore IDisposable - always dispose resources

### Security

✅ **DO:**
- Validate and sanitize all user input
- Use PBKDF2 or Argon2 for password hashing
- Generate tokens with cryptographic RNG
- Use parameterized queries (never concatenate SQL)
- Implement rate limiting for APIs

❌ **DON'T:**
- Store passwords in plain text
- Use weak hashing (MD5, SHA1 for passwords)
- Hardcode secrets in source code
- Trust user input without validation
- Ignore security headers and CORS

### Async/Await

✅ **DO:**
- Use async all the way through call chain
- Accept CancellationToken parameters
- Use ConfigureAwait(false) in libraries
- Handle OperationCanceledException
- Use IAsyncEnumerable for streaming

❌ **DON'T:**
- Mix blocking and async code
- Use async void (except event handlers)
- Ignore cancellation tokens
- Swallow exceptions in async methods
- Use Task.Run for fake async

## 🤝 Contributing

Contributions are welcome! Please feel free to submit pull requests, report issues, or suggest new topics.

## 📄 License

This project is licensed under the MIT License - see the LICENSE file for details.

## 🙏 Acknowledgments

- Microsoft .NET Team for excellent documentation
- BenchmarkDotNet team for performance testing tools
- Community contributors and reviewers

## 📞 Contact

For questions or feedback, please open an issue on GitHub.

---

**Happy Coding!** 🚀

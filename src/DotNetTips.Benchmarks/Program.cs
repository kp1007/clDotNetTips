using BenchmarkDotNet.Running;

namespace DotNetTips.Benchmarks;

/// <summary>
/// BenchmarkDotNet runner for performance comparisons.
/// Run with: dotnet run -c Release
/// </summary>
public class Program
{
    public static void Main(string[] args)
    {
        var summary = BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}

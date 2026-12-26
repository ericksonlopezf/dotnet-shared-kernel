// Copyright © Erickson Lopez. MIT License.
using BenchmarkDotNet.Running;

namespace EricksonLopez.SharedKernel.Benchmarks;

/// <summary>
/// Defines the benchmark runner entry point for shared kernel benchmarks.
/// </summary>
public static class Program
{
    /// <summary>
    /// Executes benchmark suites matching command-line arguments.
    /// </summary>
    /// <param name="args">The command-line arguments passed to the runner.</param>
    public static void Main(string[] args)
    {
        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}

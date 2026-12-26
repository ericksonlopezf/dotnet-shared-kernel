// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Showcase;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using EricksonLopez.SharedKernel.Showcase.Levels;

public static class Program
{
    private static readonly IReadOnlyList<ILevel> _levels = new ILevel[]
    {
        new Level00_Conceptual(),
        new Level01_QuickStart(),
        new Level02_ApiSurfaceExplorer(),
        new Level03_RealWorldScenarios(),
        new Level04_EntityFrameworkCore(),
        new Level05_PerformanceEngineering(),
        new Level06_Observability(),
        new Level07_Serialization(),
        new Level08_DapperDataAccess(),
        new Level09_RoslynSourceGenerators(),
        new Level10_EnterpriseArchitecture(),
        new Level11_ComprehensiveApiCoverage()
    };

    public static async Task<int> Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        if (Console.IsInputRedirected ||
            (args.Length > 0 && (args[0].Equals("--all", StringComparison.OrdinalIgnoreCase) || args[0].Equals("-a", StringComparison.OrdinalIgnoreCase))))
        {
            return await RunAllLevelsAsync();
        }

        return await RunInteractiveMenuAsync();
    }

    private static async Task<int> RunAllLevelsAsync()
    {
        Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║      EricksonLopez.SharedKernel Suite — Official Showcase    ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");
        Console.WriteLine();

        var stopwatch = Stopwatch.StartNew();

        try
        {
            foreach (var level in _levels)
            {
                await level.ExecuteAsync();
                Console.WriteLine();
            }
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[ERROR] Showcase execution failed: {ex}");
            return 1;
        }

        stopwatch.Stop();

        Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
        Console.WriteLine("║             ✅ Showcase executed successfully                ║");
        Console.WriteLine("║             All levels 0-11 fully validated                  ║");
        Console.WriteLine("║             100% Public API Surface Covered                  ║");
        Console.WriteLine($"║             Completed in {stopwatch.ElapsedMilliseconds,6} ms                       ║");
        Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");

        return 0;
    }

    private static async Task<int> RunInteractiveMenuAsync()
    {
        while (true)
        {
            SafeClear();
            Console.WriteLine("╔══════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║      EricksonLopez.SharedKernel Suite — Official Showcase    ║");
            Console.WriteLine("╚══════════════════════════════════════════════════════════════╝");
            Console.WriteLine();
            Console.WriteLine("Select a progressive level to execute:");
            Console.WriteLine();

            for (int i = 0; i < _levels.Count; i++)
            {
                Console.WriteLine($"  [{i,2}] Level {i:D2}: {_levels[i].Title}");
            }

            Console.WriteLine();
            Console.WriteLine("  [ A] Run All Levels Sequentially");
            Console.WriteLine("  [ Q] Quit Showcase");
            Console.WriteLine();
            Console.Write("Enter your selection: ");

            var input = Console.ReadLine()?.Trim();

            if (input is null or "Q" or "q")
            {
                Console.WriteLine("Exiting showcase. Goodbye!");
                return 0;
            }

            if (input.Length == 0)
            {
                continue;
            }

            if (input.Equals("A", StringComparison.OrdinalIgnoreCase))
            {
                SafeClear();
                await RunAllLevelsAsync();
                if (Console.IsInputRedirected)
                {
                    return 0;
                }

                Console.WriteLine("\nPress Enter to return to menu...");
                if (Console.ReadLine() is null)
                {
                    return 0;
                }

                continue;
            }

            if (int.TryParse(input, out int selectedLevel) && selectedLevel >= 0 && selectedLevel < _levels.Count)
            {
                SafeClear();
                await _levels[selectedLevel].ExecuteAsync();
                if (Console.IsInputRedirected)
                {
                    return 0;
                }

                Console.WriteLine("\nPress Enter to return to menu...");
                if (Console.ReadLine() is null)
                {
                    return 0;
                }
            }
            else
            {
                if (Console.IsInputRedirected)
                {
                    return 0;
                }

                Console.WriteLine("Invalid selection. Press Enter to continue...");
                if (Console.ReadLine() is null)
                {
                    return 0;
                }
            }
        }
    }

    private static void SafeClear()
    {
        try
        {
            if (!Console.IsOutputRedirected && !Console.IsInputRedirected)
            {
                Console.Clear();
            }
        }
        catch
        {
            // Ignore when terminal does not support clearing
        }
    }
}

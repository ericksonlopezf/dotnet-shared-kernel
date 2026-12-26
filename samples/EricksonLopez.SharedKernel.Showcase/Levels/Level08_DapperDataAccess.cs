// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Showcase.Levels;

using System;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Threading.Tasks;
using EricksonLopez.SharedKernel.Dapper;
using EricksonLopez.SharedKernel.Sample.Data;
using EricksonLopez.SharedKernel.Sample.Types;
using EricksonLopez.SharedKernel.Showcase.Support;

public sealed class Level08_DapperDataAccess : ILevel
{
    public int Number => 8;
    public string Title => "Data Access & Dapper Type Handlers";

    public ValueTask ExecuteAsync()
    {
        Showcase.PrintHeader($"Level {Number} — {Title}");

        if (System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
        {
            // AOT-safe explicit registration with Dapper SqlMapper
            DapperStrongIdRegistry.Register<OrderId, Guid>();
            DapperStrongIdRegistry.Register<CustomerId, Guid>();
            DapperStrongIdRegistry.Register<CustomerReferenceCode, string>();
            DapperStrongIdRegistry.Register<SequenceNumber, long>();
            DapperStrongIdRegistry.Register<DepartmentNumber, int>();
            Console.WriteLine("    Registered OrderId (Guid), CustomerId (Guid), CustomerReferenceCode (string), SequenceNumber (long), DepartmentNumber (int) with Dapper ✓");
        }
        else
        {
            Console.WriteLine("    [Native AOT] Dapper SqlMapper registration requires source generators in AOT; testing StrongIdTypeHandler direct pipeline ✓");
        }

        // Verify StrongIdTypeHandler SetValue and Parse behavior directly (100% AOT safe, zero reflection)
        var handler = new StrongIdTypeHandler<OrderId, Guid>();
        var fakeParam = new FakeDbParameter();
        var sampleOrderId = OrderId.Create(Guid.CreateVersion7());

        handler.SetValue(fakeParam, sampleOrderId);
        Console.WriteLine($"    TypeHandler.SetValue parameter.Value: {fakeParam.Value}");

        var parsedOrderId = handler.Parse(fakeParam.Value!);
        Console.WriteLine($"    TypeHandler.Parse returned OrderId: {parsedOrderId.Value} (match: {parsedOrderId == sampleOrderId}) ✓");
        Console.WriteLine();

        // ── 8b: DapperStrongIdRegistry.RegisterFromAssembly() — reflection-based scan ────
        Console.WriteLine("  [8b] DapperStrongIdRegistry.RegisterFromAssembly() — Reflection-based assembly scan (non-AOT):");
        Console.WriteLine("    AOT-INCOMPATIBLE: Uses assembly.GetTypes() and Activator.CreateInstance for generic handlers.");
        Console.WriteLine("    AOT-safe alternative: Use DapperStrongIdRegistry.Register<TSelf,TValue>() per type.");
        if (System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
        {
            ExecuteAssemblyRegistrationDemo();
        }
        else
        {
            Console.WriteLine("    [Native AOT] RegisterFromAssembly not AOT-compatible; use Register<TSelf,TValue>() ✓");
        }
        Console.WriteLine();

        return ValueTask.CompletedTask;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Guarded by RuntimeFeature.IsDynamicCodeSupported check")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Guarded by RuntimeFeature.IsDynamicCodeSupported check")]
    private static void ExecuteAssemblyRegistrationDemo()
    {
        DapperStrongIdRegistry.RegisterFromAssembly(Assembly.GetExecutingAssembly());
        Console.WriteLine($"    RegisterFromAssembly({Assembly.GetExecutingAssembly().GetName().Name}) — all IStrongId types registered ✓");

        Console.WriteLine("  [8c] DapperStrongIdRegistry.RegisterFromAssemblies() — Multi-assembly scan overload (non-AOT):");
        DapperStrongIdRegistry.RegisterFromAssemblies(Assembly.GetExecutingAssembly());
        Console.WriteLine("    RegisterFromAssemblies(params Assembly[]) — variadic multi-assembly scan ✓");
        Console.WriteLine("    Idiomatic for multi-project solutions; handlers are idempotent if re-registered.");
    }
}

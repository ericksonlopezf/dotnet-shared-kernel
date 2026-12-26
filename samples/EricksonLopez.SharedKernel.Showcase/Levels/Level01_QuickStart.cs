// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Showcase.Levels;

using System;
using System.Threading.Tasks;
using EricksonLopez.SharedKernel.Sample.Domain;
using EricksonLopez.SharedKernel.Sample.Types;
using EricksonLopez.SharedKernel.Showcase.Support;

public sealed class Level01_QuickStart : ILevel
{
    public int Number => 1;
    public string Title => "Quick Start & First Functional Usage";

    public ValueTask ExecuteAsync()
    {
        Showcase.PrintHeader($"Level {Number} — {Title}");

        Console.WriteLine("  Installation:");
        Console.WriteLine("    dotnet add package EricksonLopez.SharedKernel");
        Console.WriteLine();
        Console.WriteLine("  Step 1: Define a Strongly-Typed ID");
        var customerId = CustomerId.Create(Guid.CreateVersion7());
        Console.WriteLine($"    CustomerId created → {customerId.Value}");

        Console.WriteLine();
        Console.WriteLine("  Step 2: Instantiate an Aggregate Root via Business Factory Method");
        var customer = Customer.Register(customerId, "Alice Smith", "alice@example.com");
        Console.WriteLine($"    Customer aggregate instantiated → ID: {customer.Id.Value}, Name: {customer.Name}");

        Console.WriteLine();
        Console.WriteLine("  Step 3: Atomic Domain Event Draining");
        var initialEvents = customer.DrainDomainEvents();
        Console.WriteLine($"    Domain events drained: {initialEvents.Count}");
        foreach (var @event in initialEvents)
        {
            Console.WriteLine($"      → {@event.GetType().Name} [EventId: {@event.Id}, OccurredAt: {@event.OccurredAt:O}]");
        }
        Console.WriteLine();

        return ValueTask.CompletedTask;
    }
}

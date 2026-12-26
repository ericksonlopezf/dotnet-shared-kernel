// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Showcase.Levels;

using System;
using System.Threading.Tasks;
using EricksonLopez.SharedKernel.Sample.Domain;
using EricksonLopez.SharedKernel.Sample.Types;
using EricksonLopez.SharedKernel.Showcase.Support;

public sealed class Level10_EnterpriseArchitecture : ILevel
{
    public int Number => 10;
    public string Title => "Enterprise Architecture & Multi-Bounded Contexts";

    public ValueTask ExecuteAsync()
    {
        Showcase.PrintHeader($"Level {Number} — {Title}");

        Console.WriteLine("""
          Autonomous Bounded Context Boundaries:
          ───────────────────────────────────────
          In distributed enterprise architectures, Aggregates in one Bounded Context (e.g., Sales)
          must NEVER hold direct object references to Aggregates in another Bounded Context (e.g., Inventory).
          Instead, reference the foreign Aggregate exclusively by its Strongly-Typed Identity.
        """);

        var foreignItemSku = new CustomerReferenceCode("WAREHOUSE-ITEM-99");
        var salesOrderRef = new SalesOrderBoundedContextAggregate(OrderId.Create(Guid.CreateVersion7()), foreignItemSku);

        Console.WriteLine("  Cross-Context Reference Demonstrated:");
        Console.WriteLine($"    Sales Order ID          : {salesOrderRef.Id.Value}");
        Console.WriteLine($"    Referenced Inventory SKU: {salesOrderRef.ItemSku.Value}");
        Console.WriteLine("    Autonomy preserved: Sales does not load or lock Inventory AggregateRoot ✓");
        Console.WriteLine();

        return ValueTask.CompletedTask;
    }
}

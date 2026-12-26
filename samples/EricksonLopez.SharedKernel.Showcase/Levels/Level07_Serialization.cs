// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Showcase.Levels;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using EricksonLopez.SharedKernel.Json;
using EricksonLopez.SharedKernel.Sample.Domain;
using EricksonLopez.SharedKernel.Sample.Types;
using EricksonLopez.SharedKernel.Showcase;
using EricksonLopez.SharedKernel.Showcase.Support;

public sealed class Level07_Serialization : ILevel
{
    public int Number => 7;
    public string Title => "Serialization & System.Text.Json Adapters";

    public ValueTask ExecuteAsync()
    {
        Showcase.PrintHeader($"Level {Number} — {Title}");

        var sampleDto = new OrderSummaryDto(
            OrderId: OrderId.Create(Guid.CreateVersion7()),
            CustomerId: CustomerId.Create(Guid.CreateVersion7()),
            CustomerRef: new CustomerReferenceCode("CUST-USA-2026-99"),
            Sequence: new SequenceNumber(100500200L),
            Department: new DepartmentNumber(42),
            Total: 299.99m);

        Console.WriteLine("  AOT-Compliant Compile-Time JSON Source Generation (SharedKernelShowcaseJsonContext):");
        string serializedJson = JsonSerializer.Serialize(sampleDto, SharedKernelShowcaseJsonContext.Default.OrderSummaryDto);
        Console.WriteLine("  Serialized DTO with Diverse Strongly-Typed IDs to JSON:");
        Console.WriteLine(serializedJson);

        var deserializedDto = JsonSerializer.Deserialize(serializedJson, SharedKernelShowcaseJsonContext.Default.OrderSummaryDto)!;
        Console.WriteLine("  Deserialized DTO verification:");
        Console.WriteLine($"    OrderId.Value      : {deserializedDto.OrderId.Value}");
        Console.WriteLine($"    CustomerRef.Value  : {deserializedDto.CustomerRef.Value}");
        Console.WriteLine($"    Sequence.Value     : {deserializedDto.Sequence.Value}");
        Console.WriteLine($"    Department.Value   : {deserializedDto.Department.Value}");
        Console.WriteLine($"    Equality match     : {sampleDto == deserializedDto} ✓");
        Console.WriteLine();

        // ── 7b: StrongIdJsonConverter<TSelf,TValue> — direct usage ───────────────────────
        Console.WriteLine("  [7b] StrongIdJsonConverter<TSelf,TValue> & Dynamic Fallback demonstration:");
        if (System.Runtime.CompilerServices.RuntimeFeature.IsDynamicCodeSupported)
        {
            ExecuteDynamicSerializationDemo();
        }
        else
        {
            Console.WriteLine("    [Native AOT] Reflection-based JsonSerializer is disabled; JsonSourceGenerator is required for AOT serialization ✓");
        }
        Console.WriteLine();

        return ValueTask.CompletedTask;
    }

    [UnconditionalSuppressMessage("Trimming", "IL2026", Justification = "Guarded by RuntimeFeature.IsDynamicCodeSupported check")]
    [UnconditionalSuppressMessage("AOT", "IL3050", Justification = "Guarded by RuntimeFeature.IsDynamicCodeSupported check")]
    private static void ExecuteDynamicSerializationDemo()
    {
        var targetId = CustomerId.Create(Guid.CreateVersion7());
        var directConverter = new StrongIdJsonConverter<CustomerId, Guid>();
        var directOptions = new JsonSerializerOptions();
        directOptions.Converters.Add(directConverter);

        var directJson = JsonSerializer.Serialize(targetId, directOptions);
        Console.WriteLine($"    Write (serialize CustomerId) : {directJson}");

        var directRead = JsonSerializer.Deserialize<CustomerId>(directJson, directOptions);
        Console.WriteLine($"    Read  (deserialize CustomerId): {directRead.Value}");
        Console.WriteLine($"    Round-trip equality            : {directRead == targetId} ✓");

        Console.WriteLine("  [7c] StrongIdJsonConverterFactory — CanConvert() and CreateConverter() directly:");
        var factory7c = new StrongIdJsonConverterFactory();
        var factoryOptions7c = new JsonSerializerOptions();

        Console.WriteLine($"    factory.CanConvert(typeof(CustomerId))    : {factory7c.CanConvert(typeof(CustomerId))}");
        Console.WriteLine($"    factory.CanConvert(typeof(OrderId))       : {factory7c.CanConvert(typeof(OrderId))}");
        Console.WriteLine($"    factory.CanConvert(typeof(string))        : {factory7c.CanConvert(typeof(string))}");
        Console.WriteLine($"    factory.CanConvert(typeof(Guid))          : {factory7c.CanConvert(typeof(Guid))}");

        var createdConverter7c = factory7c.CreateConverter(typeof(CustomerId), factoryOptions7c);
        Console.WriteLine($"    factory.CreateConverter(typeof(CustomerId)): {createdConverter7c.GetType().Name} ✓");

        var createdConverter7c2 = factory7c.CreateConverter(typeof(CustomerId), factoryOptions7c);
        Console.WriteLine($"    Converter cache active (same instance)    : {ReferenceEquals(createdConverter7c, createdConverter7c2)} ✓");

        Console.WriteLine("  [7d] StrongIdJsonConverter<TSelf,TValue>.WriteAsPropertyName & ReadAsPropertyName:");
        var dictOptions = new JsonSerializerOptions();
        dictOptions.Converters.Add(factory7c);
        var keyedBalances = new Dictionary<CustomerId, string>
        {
            [targetId] = "Preferred"
        };
        string dictJson = JsonSerializer.Serialize(keyedBalances, dictOptions);
        var deserializedDict = JsonSerializer.Deserialize<Dictionary<CustomerId, string>>(dictJson, dictOptions)!;
        Console.WriteLine($"    Dictionary<CustomerId, string> round-trip : {deserializedDict[targetId]} ✓");

        using var bufferStream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(bufferStream))
        {
            writer.WriteStartObject();
            directConverter.WriteAsPropertyName(writer, targetId, directOptions);
            writer.WriteStringValue("DirectKey");
            writer.WriteEndObject();
        }

        var propReader = new Utf8JsonReader(bufferStream.ToArray());
        propReader.Read(); // StartObject
        propReader.Read(); // PropertyName
        var readKey = directConverter.ReadAsPropertyName(ref propReader, typeof(CustomerId), directOptions);
        Console.WriteLine($"    Direct WriteAsPropertyName/ReadAsPropertyName: {readKey == targetId} ✓");
    }
}

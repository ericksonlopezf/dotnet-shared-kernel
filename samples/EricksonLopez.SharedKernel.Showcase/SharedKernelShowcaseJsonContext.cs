// Copyright © Erickson Lopez. MIT License.

namespace EricksonLopez.SharedKernel.Showcase;

using System;
using System.Text.Json.Serialization;
using EricksonLopez.SharedKernel.Sample.Domain;
using EricksonLopez.SharedKernel.Sample.Types;

[JsonSourceGenerationOptions(WriteIndented = true)]
[JsonSerializable(typeof(OrderSummaryDto))]
[JsonSerializable(typeof(CustomerId))]
[JsonSerializable(typeof(OrderId))]
[JsonSerializable(typeof(InvoiceId))]
[JsonSerializable(typeof(CustomerReferenceCode))]
[JsonSerializable(typeof(SequenceNumber))]
[JsonSerializable(typeof(DepartmentNumber))]
[JsonSerializable(typeof(CustomerRegisteredEvent))]
public partial class SharedKernelShowcaseJsonContext : JsonSerializerContext
{
}

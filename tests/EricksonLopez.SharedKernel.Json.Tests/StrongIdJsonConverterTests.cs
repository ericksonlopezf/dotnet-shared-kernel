// Copyright © Erickson Lopez. MIT License.
using System;
using System.Linq;

namespace EricksonLopez.SharedKernel.Json.Tests;

using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using AwesomeAssertions;
using EricksonLopez.DomainPrimitives;
using EricksonLopez.SharedKernel;
using EricksonLopez.SharedKernel.Json;
using EricksonLopez.SharedKernel.Json.Tests.Fakes;
using EricksonLopez.SharedKernel.TestingUtilities.Fakes;
using FsCheck;
using FsCheck.Xunit;
using Xunit;

public class StrongIdJsonConverterTests
{
    private readonly JsonSerializerOptions _options;

    public StrongIdJsonConverterTests()
    {
        _options = new JsonSerializerOptions();
        _options.Converters.Add(new StrongIdJsonConverterFactory());
    }

    #region Direct StrongIdJsonConverter Tests

    [Fact]
    public void Converter_Write_SerializesUnderlyingPrimitiveValue()
    {
        var converter = new StrongIdJsonConverter<OrderId, Guid>();
        var id = OrderId.Create(Guid.NewGuid());

        using var stream = new MemoryStream();
        using var writer = new Utf8JsonWriter(stream);

        converter.Write(writer, id, new JsonSerializerOptions());
        writer.Flush();

        var json = Encoding.UTF8.GetString(stream.ToArray());
        json.Should().Be($"\"{id.Value}\"");
    }

    [Fact]
    public void Converter_Write_WhenWriterIsNull_ThrowsArgumentNullException()
    {
        var converter = new StrongIdJsonConverter<OrderId, Guid>();
        var id = OrderId.Create(Guid.NewGuid());

        var act = () => converter.Write(null!, id, new JsonSerializerOptions());

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("writer");
    }

    [Fact]
    public void Converter_Write_WithVariousPrimitiveStrongIds_SerializesCorrectly()
    {
        // Int-backed
        var intConverter = new StrongIdJsonConverter<DepartmentId, int>();
        var deptId = DepartmentId.Create(42);
        using (var stream = new MemoryStream())
        using (var writer = new Utf8JsonWriter(stream))
        {
            intConverter.Write(writer, deptId, new JsonSerializerOptions());
            writer.Flush();
            Encoding.UTF8.GetString(stream.ToArray()).Should().Be("42");
        }

        // String-backed
        var strConverter = new StrongIdJsonConverter<ProductCode, string>();
        var prodCode = ProductCode.Create("SKU-999");
        using (var stream = new MemoryStream())
        using (var writer = new Utf8JsonWriter(stream))
        {
            strConverter.Write(writer, prodCode, new JsonSerializerOptions());
            writer.Flush();
            Encoding.UTF8.GetString(stream.ToArray()).Should().Be("\"SKU-999\"");
        }
    }

    [Fact]
    public void Converter_Read_ValidPrimitive_ReturnsStrongId()
    {
        var guid = Guid.NewGuid();
        var json = $"\"{guid}\"";
        var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));
        reader.Read();

        var converter = new StrongIdJsonConverter<OrderId, Guid>();
        var result = converter.Read(ref reader, typeof(OrderId), new JsonSerializerOptions());

        result.Value.Should().Be(guid);
    }

    [Fact]
    public void Converter_Read_NullToken_ThrowsJsonException()
    {
        var converter = new StrongIdJsonConverter<OrderId, Guid>();
        var json = "null";

        var act = () =>
        {
            var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));
            reader.Read();
            converter.Read(ref reader, typeof(OrderId), new JsonSerializerOptions());
        };

        act.Should().Throw<JsonException>()
            .WithMessage($"*Null is not a valid value for strong identifier '{typeof(OrderId).FullName}'.*");
    }

    [Fact]
    public void Converter_Read_WhenCreateThrowsArgumentException_ThrowsJsonException()
    {
        var converter = new StrongIdJsonConverter<OrderId, Guid>();
        var json = $"\"{Guid.Empty}\"";

        var act = () =>
        {
            var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));
            reader.Read();
            converter.Read(ref reader, typeof(OrderId), new JsonSerializerOptions());
        };

        var ex = act.Should().Throw<JsonException>()
            .WithMessage($"*The JSON value is invalid for strong identifier '{typeof(OrderId).FullName}'.*")
            .Which;

        ex.InnerException.Should().BeOfType<ArgumentException>();
    }

    [Fact]
    public void Converter_Read_WhenCreateThrowsFormatException_ThrowsJsonException()
    {
        var converter = new StrongIdJsonConverter<ProductCode, string>();
        var json = "\"FORMAT_ERROR\"";

        var act = () =>
        {
            var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));
            reader.Read();
            converter.Read(ref reader, typeof(ProductCode), new JsonSerializerOptions());
        };

        var ex = act.Should().Throw<JsonException>()
            .WithMessage($"*The JSON value is invalid for strong identifier '{typeof(ProductCode).FullName}'.*")
            .Which;

        ex.InnerException.Should().BeOfType<FormatException>();
    }

    [Fact]
    public void Converter_Read_WhenCreateThrowsOverflowException_ThrowsJsonException()
    {
        var converter = new StrongIdJsonConverter<NumericRangeId, int>();
        var json = "999";

        var act = () =>
        {
            var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));
            reader.Read();
            converter.Read(ref reader, typeof(NumericRangeId), new JsonSerializerOptions());
        };

        var ex = act.Should().Throw<JsonException>()
            .WithMessage($"*The JSON value is invalid for strong identifier '{typeof(NumericRangeId).FullName}'.*")
            .Which;

        ex.InnerException.Should().BeOfType<OverflowException>();
    }

    [Fact]
    public void Converter_Read_WhenPrimitiveDeserializesAsNull_ThrowsJsonException()
    {
        var converter = new StrongIdJsonConverter<ProductCode, string>();
        var options = new JsonSerializerOptions();
        options.Converters.Add(new NullReturningStringConverter());

        var json = "\"SOME_STRING\"";

        var act = () =>
        {
            var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(json));
            reader.Read();
            converter.Read(ref reader, typeof(ProductCode), options);
        };

        act.Should().Throw<JsonException>()
            .WithMessage($"*The underlying primitive value for strong identifier '{typeof(ProductCode).FullName}' cannot be null.*");
    }

    #endregion

    #region StrongIdJsonConverterFactory Tests

    [Fact]
    public void Factory_CanConvert_WithNullType_ThrowsArgumentNullException()
    {
        var factory = new StrongIdJsonConverterFactory();

        var act = () => factory.CanConvert(null!);

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("typeToConvert");
    }

    [Fact]
    public void Factory_CanConvert_WithStrongIdType_ReturnsTrue()
    {
        var factory = new StrongIdJsonConverterFactory();

        factory.CanConvert(typeof(OrderId)).Should().BeTrue();
        factory.CanConvert(typeof(ProductCode)).Should().BeTrue();
        factory.CanConvert(typeof(Quantity)).Should().BeTrue();
    }

    [Fact]
    public void Factory_CanConvert_WithNonStrongIdType_ReturnsFalse()
    {
        var factory = new StrongIdJsonConverterFactory();

        factory.CanConvert(typeof(NonStrongIdType)).Should().BeFalse();
        factory.CanConvert(typeof(string)).Should().BeFalse();
        factory.CanConvert(typeof(int)).Should().BeFalse();
    }

    [Fact]
    public void Factory_CreateConverter_WithNullType_ThrowsArgumentNullException()
    {
        var factory = new StrongIdJsonConverterFactory();

        var act = () => factory.CreateConverter(null!, new JsonSerializerOptions());

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("typeToConvert");
    }

    [Fact]
    public void Factory_CreateConverter_WithNullOptions_ThrowsArgumentNullException()
    {
        var factory = new StrongIdJsonConverterFactory();

        var act = () => factory.CreateConverter(typeof(OrderId), null!);

        act.Should().Throw<ArgumentNullException>()
            .WithParameterName("options");
    }

    [Fact]
    public void Factory_CreateConverter_WithNonStrongIdType_ThrowsInvalidOperationException()
    {
        var factory = new StrongIdJsonConverterFactory();

        var act = () => factory.CreateConverter(typeof(NonStrongIdType), new JsonSerializerOptions());

        act.Should().Throw<InvalidOperationException>()
            .WithMessage($"*Type '{typeof(NonStrongIdType).FullName}' does not implement '{typeof(IStrongId<,>).FullName}'.*");
    }

    [Fact]
    public void Factory_CreateConverter_ReturnsCachedConverterInstance()
    {
        var factory = new StrongIdJsonConverterFactory();
        var options = new JsonSerializerOptions();

        var converter1 = factory.CreateConverter(typeof(OrderId), options);
        var converter2 = factory.CreateConverter(typeof(OrderId), options);

        converter1.Should().NotBeNull();
        converter1.Should().BeOfType<StrongIdJsonConverter<OrderId, Guid>>();
        converter1.Should().BeSameAs(converter2);
    }

    #endregion

    #region Full JsonSerializer Integration Tests

    [Fact]
    public void JsonSerializer_SerializesAndDeserializes_ComplexDtoWithStrongIds()
    {
        var dto = new OrderDto
        {
            Id = OrderId.Create(Guid.NewGuid()),
            Code = ProductCode.Create("SKU-1234"),
            Quantity = Quantity.Create(42)
        };

        var json = JsonSerializer.Serialize(dto, _options);
        json.Should().Contain(dto.Id.Value.ToString());
        json.Should().Contain("SKU-1234");
        json.Should().Contain("42");

        var deserialized = JsonSerializer.Deserialize<OrderDto>(json, _options);
        deserialized.Should().NotBeNull();
        deserialized!.Id.Should().Be(dto.Id);
        deserialized.Code.Should().Be(dto.Code);
        deserialized.Quantity.Should().Be(dto.Quantity);
    }

    [Fact]
    public void JsonSerializer_DeserializingNullStrongIdProperty_ThrowsJsonException()
    {
        var json = "{\"Id\":null,\"Code\":\"SKU-1234\",\"Quantity\":42}";

        var act = () => JsonSerializer.Deserialize<OrderDto>(json, _options);

        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void JsonSerializer_DeserializingInvalidStrongIdValue_ThrowsJsonException()
    {
        var json = $"{{\"Id\":\"{Guid.NewGuid()}\",\"Code\":\"\",\"Quantity\":42}}";

        var act = () => JsonSerializer.Deserialize<OrderDto>(json, _options);

        act.Should().Throw<JsonException>();
    }

    #endregion

    #region Factory Tests & Cache Mutations

    [Fact]
    public void Factory_CreateConverter_CachesAndReturnsSameInstance()
    {
        var factory = new StrongIdJsonConverterFactory();

        var c1 = factory.CreateConverter(typeof(OrderId), _options);
        var c2 = factory.CreateConverter(typeof(OrderId), _options);

        c1.Should().NotBeNull();
        c2.Should().BeSameAs(c1);
    }

    [Fact]
    public void Factory_CreateConverter_WhenCacheReachesMaxCapacity_BypassesCache()
    {
        var factory = new StrongIdJsonConverterFactory();
        var cacheField = typeof(StrongIdJsonConverterFactory).GetField("_converterCache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var cache = (System.Collections.Concurrent.ConcurrentDictionary<Type, JsonConverter>)cacheField.GetValue(null)!;

        // Clear existing cache to have a known starting point
        cache.Clear();

        // Fill up to exactly 1024 dummy entries using 32x32 Tuple combinations
        var dummyConverter = new StrongIdJsonConverter<OrderId, Guid>();
        Type[] seedTypes =
        [
            typeof(int), typeof(long), typeof(short), typeof(byte), typeof(sbyte), typeof(uint), typeof(ulong), typeof(ushort),
            typeof(float), typeof(double), typeof(decimal), typeof(bool), typeof(char), typeof(string), typeof(DateTime), typeof(DateTimeOffset),
            typeof(TimeSpan), typeof(Guid), typeof(DayOfWeek), typeof(TypeCode), typeof(Uri), typeof(Version), typeof(System.Threading.CancellationToken), typeof(MemoryStream),
            typeof(Exception), typeof(Attribute), typeof(EventArgs), typeof(StringBuilder), typeof(ConsoleColor), typeof(PlatformID), typeof(MidpointRounding), typeof(GCCollectionMode)
        ];

        for (var i = 0; i < 32; i++)
        {
            for (var j = 0; j < 32; j++)
            {
                var uniqueType = typeof(Tuple<,>).MakeGenericType(seedTypes[i], seedTypes[j]);
                cache.TryAdd(uniqueType, dummyConverter);
            }
        }

        cache.TryRemove(typeof(CustomerId), out _);
        cache.Count.Should().BeGreaterThanOrEqualTo(1024);

        // Requesting a converter for a type not yet cached when cache is at capacity (>= 1024)
        // should create a valid instance WITHOUT adding it to _converterCache.
        var uncachedConverter = factory.CreateConverter(typeof(CustomerId), _options);

        uncachedConverter.Should().NotBeNull();
        cache.ContainsKey(typeof(CustomerId)).Should().BeFalse();

        // Clean up cache after test
        cache.Clear();
    }

    [Fact]
    public void Factory_CreateConverter_WhenCacheNotFull_AddsToCache()
    {
        var factory = new StrongIdJsonConverterFactory();
        var cacheField = typeof(StrongIdJsonConverterFactory).GetField("_converterCache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var cache = (System.Collections.Concurrent.ConcurrentDictionary<Type, JsonConverter>)cacheField.GetValue(null)!;
        cache.Clear();

        cache.ContainsKey(typeof(OrderId)).Should().BeFalse();
        var converter = factory.CreateConverter(typeof(OrderId), _options);
        converter.Should().NotBeNull();
        cache.ContainsKey(typeof(OrderId)).Should().BeTrue();
        cache[typeof(OrderId)].Should().BeSameAs(converter);

        cache.Clear();
    }

    [Fact]
    public void Factory_CreateConverter_WhenCacheAtCapacity_AndTypeAlreadyInCache_ReturnsCachedInstance()
    {
        var factory = new StrongIdJsonConverterFactory();
        var cacheField = typeof(StrongIdJsonConverterFactory).GetField("_converterCache", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var cache = (System.Collections.Concurrent.ConcurrentDictionary<Type, JsonConverter>)cacheField.GetValue(null)!;
        cache.Clear();

        var cachedConverter = factory.CreateConverter(typeof(OrderId), _options);
        cache.ContainsKey(typeof(OrderId)).Should().BeTrue();

        var dummyConverter = new StrongIdJsonConverter<OrderId, Guid>();
        Type[] seedTypes =
        [
            typeof(int), typeof(long), typeof(short), typeof(byte), typeof(sbyte), typeof(uint), typeof(ulong), typeof(ushort),
            typeof(float), typeof(double), typeof(decimal), typeof(bool), typeof(char), typeof(string), typeof(DateTime), typeof(DateTimeOffset),
            typeof(TimeSpan), typeof(Guid), typeof(DayOfWeek), typeof(TypeCode), typeof(Uri), typeof(Version), typeof(System.Threading.CancellationToken), typeof(MemoryStream),
            typeof(Exception), typeof(Attribute), typeof(EventArgs), typeof(StringBuilder), typeof(ConsoleColor), typeof(PlatformID), typeof(MidpointRounding), typeof(GCCollectionMode)
        ];

        for (var i = 0; i < 32; i++)
        {
            for (var j = 0; j < 32; j++)
            {
                if (cache.Count >= 1024) break;
                var uniqueType = typeof(Tuple<,>).MakeGenericType(seedTypes[i], seedTypes[j]);
                cache.TryAdd(uniqueType, dummyConverter);
            }
        }

        cache.Count.Should().Be(1024);

        var second = factory.CreateConverter(typeof(OrderId), _options);
        second.Should().BeSameAs(cachedConverter);

        cache.Clear();
    }

    [Fact]
    public void Factory_CreateConverter_NullArguments_ThrowsArgumentNullException()
    {
        var factory = new StrongIdJsonConverterFactory();

        var actNullType = () => factory.CreateConverter(null!, _options);
        actNullType.Should().Throw<ArgumentNullException>().WithParameterName("typeToConvert");

        var actNullOptions = () => factory.CreateConverter(typeof(OrderId), null!);
        actNullOptions.Should().Throw<ArgumentNullException>().WithParameterName("options");

        var actCanConvertNull = () => factory.CanConvert(null!);
        actCanConvertNull.Should().Throw<ArgumentNullException>().WithParameterName("typeToConvert");
    }

    [Fact]
    public void JsonSerializer_DictionaryWithStrongIdKeys_RoundTripsViaPropertyNameMethods()
    {
        var orderId = OrderId.Create(Guid.NewGuid());
        var code = ProductCode.Create("SKU-PROP-1");
        var deptId = DepartmentId.Create(77);

        var guidDict = new Dictionary<OrderId, string> { [orderId] = "order-val" };
        var guidJson = JsonSerializer.Serialize(guidDict, _options);
        var guidRoundTrip = JsonSerializer.Deserialize<Dictionary<OrderId, string>>(guidJson, _options);
        guidRoundTrip.Should().ContainKey(orderId).WhoseValue.Should().Be("order-val");

        var strDict = new Dictionary<ProductCode, int> { [code] = 99 };
        var strJson = JsonSerializer.Serialize(strDict, _options);
        var strRoundTrip = JsonSerializer.Deserialize<Dictionary<ProductCode, int>>(strJson, _options);
        strRoundTrip.Should().ContainKey(code).WhoseValue.Should().Be(99);

        var intDict = new Dictionary<DepartmentId, string> { [deptId] = "sales" };
        var intJson = JsonSerializer.Serialize(intDict, _options);
        var intRoundTrip = JsonSerializer.Deserialize<Dictionary<DepartmentId, string>>(intJson, _options);
        intRoundTrip.Should().ContainKey(deptId).WhoseValue.Should().Be("sales");
    }

    [Fact]
    public void Converter_PropertyNameMethods_WhenInvalidOrNullArguments_ThrowExpectedExceptions()
    {
        var converter = new StrongIdJsonConverter<OrderId, Guid>();
        var id = OrderId.Create(Guid.NewGuid());

        var actNullOptionsRead = () =>
        {
            var r = new Utf8JsonReader("{\"k\":1}"u8);
            r.Read();
            r.Read();
            converter.ReadAsPropertyName(ref r, typeof(OrderId), null!);
        };
        actNullOptionsRead.Should().Throw<ArgumentNullException>().WithParameterName("options");

        var actNullWriterWrite = () => converter.WriteAsPropertyName(null!, id, _options);
        actNullWriterWrite.Should().Throw<ArgumentNullException>().WithParameterName("writer");

        var actNullOptionsWrite = () =>
        {
            using var ms = new MemoryStream();
            using var w = new Utf8JsonWriter(ms);
            converter.WriteAsPropertyName(w, id, null!);
        };
        actNullOptionsWrite.Should().Throw<ArgumentNullException>().WithParameterName("options");

        var emptyGuidJson = $"{{\"{Guid.Empty}\":\"val\"}}";
        var actEmptyGuid = () => JsonSerializer.Deserialize<Dictionary<OrderId, string>>(emptyGuidJson, _options);
        actEmptyGuid.Should().Throw<JsonException>()
            .WithMessage($"The JSON value is invalid for strong identifier '{typeof(OrderId).FullName}'.");

        var actFormatErr = () => JsonSerializer.Deserialize<Dictionary<ProductCode, string>>("{\"FORMAT_ERROR\":\"val\"}", _options);
        actFormatErr.Should().Throw<JsonException>()
            .WithMessage($"The JSON value is invalid for strong identifier '{typeof(ProductCode).FullName}'.");

        var actOverflow = () => JsonSerializer.Deserialize<Dictionary<NumericRangeId, string>>("{\"999\":\"val\"}", _options);
        actOverflow.Should().Throw<JsonException>()
            .WithMessage($"The JSON value is invalid for strong identifier '{typeof(NumericRangeId).FullName}'.");

        var strConverter = new StrongIdJsonConverter<ProductCode, string>();
        var nullPropOpts = new JsonSerializerOptions();
        nullPropOpts.Converters.Add(new NullReturningStringConverter());
        var actNullProp = () =>
        {
            var r = new Utf8JsonReader("{\"k\":1}"u8);
            r.Read();
            r.Read();
            strConverter.ReadAsPropertyName(ref r, typeof(ProductCode), nullPropOpts);
        };
        actNullProp.Should().Throw<JsonException>()
            .WithMessage($"The underlying primitive value for strong identifier '{typeof(ProductCode).FullName}' cannot be null.");
    }

    [Fact]
    public async System.Threading.Tasks.Task Factory_CreateConverter_WhenInvokedConcurrently_ReturnsConsistentCachedInstances()
    {
        var factory = new StrongIdJsonConverterFactory();
        var options = new JsonSerializerOptions();
        const int workers = 16;
        using var ready = new System.Threading.CountdownEvent(workers);
        using var go = new System.Threading.ManualResetEventSlim(false);
        using var cts = new System.Threading.CancellationTokenSource(TimeSpan.FromSeconds(15));
        var results = new System.Collections.Concurrent.ConcurrentBag<JsonConverter>();

        var tasks = Enumerable.Range(0, workers).Select(_ => System.Threading.Tasks.Task.Factory.StartNew(() =>
        {
            ready.Signal();
            go.Wait(cts.Token);
            results.Add(factory.CreateConverter(typeof(OrderId), options)!);
        }, cts.Token, System.Threading.Tasks.TaskCreationOptions.LongRunning, System.Threading.Tasks.TaskScheduler.Default)).ToArray();

        ready.Wait(cts.Token);
        go.Set();
        await System.Threading.Tasks.Task.WhenAll(tasks);

        results.Should().HaveCount(workers);
        var distinct = results.Distinct().ToList();
        distinct.Should().ContainSingle();
    }

    #endregion

    #region Property-Based Tests (FsCheck)

    [Property]
    public Property SerializeAndDeserialize_GuidStrongId_PreservesValue(Guid idValue)
    {
        // Discard invalid domain generator values (Guid.Empty) via FsCheck precondition filtering
        if (idValue == Guid.Empty)
            return false.When(false);

        var id = OrderId.Create(idValue);
        var json = JsonSerializer.Serialize(id, _options);
        var deserialized = JsonSerializer.Deserialize<OrderId>(json, _options);

        return (deserialized == id && deserialized.Value == idValue).When(idValue != Guid.Empty);
    }

    [Property]
    public Property SerializeAndDeserialize_IntStrongId_PreservesValue(PositiveInt positiveInt)
    {
        var id = Quantity.Create(positiveInt.Get);
        var json = JsonSerializer.Serialize(id, _options);
        var deserialized = JsonSerializer.Deserialize<Quantity>(json, _options);

        return (deserialized == id && deserialized.Value == positiveInt.Get).When(positiveInt.Get >= 0);
    }

    [Property]
    public Property SerializeAndDeserialize_StringStrongId_PreservesValue(NonNull<string> nonNullString)
    {
        var raw = nonNullString.Get;
        // Discard whitespace and synthetic error token strings via FsCheck precondition filtering
        if (string.IsNullOrWhiteSpace(raw) || raw == "FORMAT_ERR" || raw == "FORMAT_ERROR")
            return false.When(false);

        var id = ProductCode.Create(raw);
        var json = JsonSerializer.Serialize(id, _options);
        var deserialized = JsonSerializer.Deserialize<ProductCode>(json, _options);

        return (deserialized == id && deserialized.Value == raw).ToProperty();
    }

    #endregion
}





using System.Text.Json;
using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace DotNetTips.Core.JsonHandling;

/// <summary>
/// Demonstrates JSON handling optimization including System.Text.Json vs Newtonsoft.Json,
/// custom converters, streaming, and performance best practices.
/// </summary>
public static class JsonOptimization
{
    #region System.Text.Json (Modern, Faster)

    /// <summary>
    /// System.Text.Json: Modern, high-performance JSON serializer.
    /// Benefits: ~2x faster than Newtonsoft, lower memory usage, span-based.
    /// Use for: New projects, performance-critical scenarios, ASP.NET Core.
    /// </summary>
    public static class SystemTextJsonExamples
    {
        private static readonly JsonSerializerOptions DefaultOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false, // Set to false for production (smaller payload)
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        /// <summary>
        /// Serialize object to JSON string.
        /// </summary>
        public static string Serialize<T>(T obj)
        {
            return System.Text.Json.JsonSerializer.Serialize(obj, DefaultOptions);
        }

        /// <summary>
        /// Deserialize JSON string to object.
        /// </summary>
        public static T? Deserialize<T>(string json)
        {
            return System.Text.Json.JsonSerializer.Deserialize<T>(json, DefaultOptions);
        }

        /// <summary>
        /// Async serialization to stream for large objects.
        /// Reduces memory usage by streaming directly to output.
        /// </summary>
        public static async Task SerializeToStreamAsync<T>(T obj, Stream stream)
        {
            await System.Text.Json.JsonSerializer.SerializeAsync(stream, obj, DefaultOptions);
        }

        /// <summary>
        /// Async deserialization from stream for large JSON.
        /// </summary>
        public static async Task<T?> DeserializeFromStreamAsync<T>(Stream stream)
        {
            return await System.Text.Json.JsonSerializer.DeserializeAsync<T>(stream, DefaultOptions);
        }

        /// <summary>
        /// UTF8 JsonReader for high-performance reading.
        /// Zero-allocation parsing using Span&lt;byte&gt;.
        /// </summary>
        public static List<string> ParseNamesWithUtf8Reader(ReadOnlySpan<byte> utf8Json)
        {
            var names = new List<string>();
            var reader = new Utf8JsonReader(utf8Json);

            while (reader.Read())
            {
                if (reader.TokenType == JsonTokenType.PropertyName &&
                    reader.GetString() == "name")
                {
                    reader.Read();
                    if (reader.TokenType == JsonTokenType.String)
                    {
                        names.Add(reader.GetString()!);
                    }
                }
            }

            return names;
        }

        /// <summary>
        /// UTF8 JsonWriter for high-performance writing.
        /// Direct byte writing, very efficient.
        /// </summary>
        public static byte[] WriteWithUtf8Writer(List<ProductData> products)
        {
            using var stream = new MemoryStream();
            using var writer = new Utf8JsonWriter(stream, new JsonWriterOptions
            {
                Indented = false,
                SkipValidation = false
            });

            writer.WriteStartArray();
            foreach (var product in products)
            {
                writer.WriteStartObject();
                writer.WriteString("name", product.Name);
                writer.WriteNumber("price", product.Price);
                writer.WriteBoolean("inStock", product.InStock);
                writer.WriteEndObject();
            }
            writer.WriteEndArray();

            writer.Flush();
            return stream.ToArray();
        }
    }

    #endregion

    #region Custom JsonConverter

    /// <summary>
    /// Custom JsonConverter for complex serialization logic.
    /// Use when: Need custom format, special handling, validation during deserialization.
    /// </summary>
    public class DateOnlyConverter : JsonConverter<DateOnly>
    {
        private const string Format = "yyyy-MM-dd";

        public override DateOnly Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var value = reader.GetString();
            if (string.IsNullOrEmpty(value))
            {
                throw new JsonException("Date value cannot be null or empty");
            }

            if (DateOnly.TryParseExact(value, Format, out var date))
            {
                return date;
            }

            throw new JsonException($"Invalid date format. Expected: {Format}");
        }

        public override void Write(Utf8JsonWriter writer, DateOnly value, JsonSerializerOptions options)
        {
            writer.WriteStringValue(value.ToString(Format));
        }
    }

    /// <summary>
    /// Enum converter with custom string values.
    /// </summary>
    public class CustomEnumConverter : JsonConverter<Status>
    {
        public override Status Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            var value = reader.GetString();
            return value switch
            {
                "active" => Status.Active,
                "inactive" => Status.Inactive,
                "pending" => Status.Pending,
                _ => throw new JsonException($"Unknown status: {value}")
            };
        }

        public override void Write(Utf8JsonWriter writer, Status value, JsonSerializerOptions options)
        {
            var stringValue = value switch
            {
                Status.Active => "active",
                Status.Inactive => "inactive",
                Status.Pending => "pending",
                _ => throw new ArgumentException($"Unknown status: {value}")
            };
            writer.WriteStringValue(stringValue);
        }
    }

    public enum Status
    {
        Active,
        Inactive,
        Pending
    }

    #endregion

    #region Source Generators (C# 9+)

    /// <summary>
    /// JSON source generator: Compile-time serialization code generation.
    /// Benefits: Faster startup, AOT-compatible, better performance.
    /// Use [JsonSerializable] attribute to generate serialization code.
    /// </summary>
    [JsonSerializable(typeof(ProductData))]
    [JsonSerializable(typeof(List<ProductData>))]
    [JsonSourceGenerationOptions(
        PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false)]
    public partial class ProductJsonContext : JsonSerializerContext
    {
    }

    /// <summary>
    /// Using source-generated context for serialization.
    /// </summary>
    public static string SerializeWithSourceGenerator(ProductData product)
    {
        return System.Text.Json.JsonSerializer.Serialize(product, ProductJsonContext.Default.ProductData);
    }

    #endregion

    #region Newtonsoft.Json (Legacy, Feature-Rich)

    /// <summary>
    /// Newtonsoft.Json: Mature, feature-rich JSON library.
    /// Use when: Need advanced features, legacy compatibility.
    /// Note: Slower than System.Text.Json but more features.
    /// </summary>
    public static class NewtonsoftJsonExamples
    {
        private static readonly JsonSerializerSettings DefaultSettings = new()
        {
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.None,
            ContractResolver = new Newtonsoft.Json.Serialization.CamelCasePropertyNamesContractResolver()
        };

        public static string Serialize<T>(T obj)
        {
            return JsonConvert.SerializeObject(obj, DefaultSettings);
        }

        public static T? Deserialize<T>(string json)
        {
            return JsonConvert.DeserializeObject<T>(json, DefaultSettings);
        }

        /// <summary>
        /// Streaming with JsonTextReader for large files.
        /// </summary>
        public static async Task<List<ProductData>> StreamReadLargeJsonAsync(Stream stream)
        {
            var products = new List<ProductData>();

            using var streamReader = new StreamReader(stream);
            using var jsonReader = new Newtonsoft.Json.JsonTextReader(streamReader);

            var serializer = new Newtonsoft.Json.JsonSerializer();

            while (await jsonReader.ReadAsync())
            {
                if (jsonReader.TokenType == Newtonsoft.Json.JsonToken.StartObject)
                {
                    var product = serializer.Deserialize<ProductData>(jsonReader);
                    if (product != null)
                    {
                        products.Add(product);
                    }
                }
            }

            return products;
        }
    }

    #endregion

    #region Performance Comparison

    /// <summary>
    /// Demonstrates performance differences between serializers.
    /// System.Text.Json: ~2x faster, ~40% less memory.
    /// Newtonsoft.Json: More features, better compatibility.
    /// </summary>
    public static class PerformanceComparison
    {
        public static void CompareSerializers(List<ProductData> products)
        {
            // System.Text.Json - faster
            var jsonSystemText = System.Text.Json.JsonSerializer.Serialize(products);

            // Newtonsoft.Json - more features
            var jsonNewtonsoft = JsonConvert.SerializeObject(products);
        }
    }

    #endregion

    #region Data Models

    /// <summary>
    /// Product data model with JSON attributes.
    /// </summary>
    public class ProductData
    {
        [JsonPropertyName("id")]
        public int Id { get; set; }

        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        [JsonPropertyName("price")]
        public decimal Price { get; set; }

        [JsonPropertyName("inStock")]
        public bool InStock { get; set; }

        [JsonIgnore] // Exclude from serialization
        public string InternalNotes { get; set; } = string.Empty;

        [JsonConverter(typeof(DateOnlyConverter))]
        public DateOnly CreatedDate { get; set; }

        [JsonConverter(typeof(CustomEnumConverter))]
        public Status Status { get; set; }
    }

    /// <summary>
    /// Polymorphic serialization with type discriminator (System.Text.Json).
    /// </summary>
    [JsonDerivedType(typeof(PhysicalProduct), typeDiscriminator: "physical")]
    [JsonDerivedType(typeof(DigitalProduct), typeDiscriminator: "digital")]
    public abstract class Product
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }

    public class PhysicalProduct : Product
    {
        public double Weight { get; set; }
        public string Dimensions { get; set; } = string.Empty;
    }

    public class DigitalProduct : Product
    {
        public string DownloadUrl { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
    }

    #endregion

    #region Streaming Large JSON

    /// <summary>
    /// Efficient streaming for large JSON arrays.
    /// Avoids loading entire JSON into memory.
    /// </summary>
    public static async IAsyncEnumerable<ProductData> StreamLargeJsonArrayAsync(Stream stream)
    {
        using var document = await JsonDocument.ParseAsync(stream);
        var root = document.RootElement;

        if (root.ValueKind == JsonValueKind.Array)
        {
            foreach (var element in root.EnumerateArray())
            {
                var product = System.Text.Json.JsonSerializer.Deserialize<ProductData>(element.GetRawText());
                if (product != null)
                {
                    yield return product;
                }
            }
        }
    }

    #endregion

    #region JSON Validation

    /// <summary>
    /// Validates JSON structure before deserialization.
    /// Prevents exceptions from malformed JSON.
    /// </summary>
    public static bool IsValidJson(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    /// <summary>
    /// Safe deserialization with error handling.
    /// </summary>
    public static (T? result, string? error) SafeDeserialize<T>(string json)
    {
        try
        {
            var result = System.Text.Json.JsonSerializer.Deserialize<T>(json);
            return (result, null);
        }
        catch (JsonException ex)
        {
            return (default, ex.Message);
        }
    }

    #endregion
}

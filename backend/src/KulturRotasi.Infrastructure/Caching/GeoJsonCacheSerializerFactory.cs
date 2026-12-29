using System.Buffers;
using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using KulturRotasi.Domain.Common;
using Microsoft.Extensions.Caching.Hybrid;
using NetTopologySuite.IO.Converters;

namespace KulturRotasi.Infrastructure.Caching;

/// <summary>
/// Stores cached values as JSON in Redis. The default serializer does not know NetTopologySuite geometries,
/// so this one adds the GeoJSON converter (province borders are cached as GeoJSON).
/// </summary>
internal sealed class GeoJsonCacheSerializerFactory : IHybridCacheSerializerFactory
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new GeoJsonConverterFactory(Geo.Factory) },
    };

    public bool TryCreateSerializer<T>([NotNullWhen(true)] out IHybridCacheSerializer<T>? serializer)
    {
        serializer = new JsonSerializer<T>();
        return true;
    }

    private sealed class JsonSerializer<T> : IHybridCacheSerializer<T>
    {
        public T Deserialize(ReadOnlySequence<byte> source)
        {
            var reader = new Utf8JsonReader(source);
            return JsonSerializer.Deserialize<T>(ref reader, Options)!;
        }

        public void Serialize(T value, IBufferWriter<byte> target)
        {
            using var writer = new Utf8JsonWriter(target);
            JsonSerializer.Serialize(writer, value, Options);
        }
    }
}

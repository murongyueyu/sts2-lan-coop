using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;

namespace Sts2LanCoop.Core;

public static class Utf8JsonBytes
{
    private static ReadOnlySpan<byte> Utf8Bom => [0xEF, 0xBB, 0xBF];

    // System.Text.Json byte-buffer APIs do not skip a leading UTF-8 BOM. Keep original
    // file bytes untouched for hashing/backup/transport and slice only the parsing view.
    public static ReadOnlySpan<byte> WithoutBom(ReadOnlySpan<byte> bytes) =>
        bytes.StartsWith(Utf8Bom) ? bytes[3..] : bytes;

    public static ReadOnlyMemory<byte> WithoutBom(ReadOnlyMemory<byte> bytes) =>
        bytes.Span.StartsWith(Utf8Bom) ? bytes[3..] : bytes;

    public static JsonDocument ParseDocument(byte[] bytes, JsonDocumentOptions options = default) =>
        JsonDocument.Parse(WithoutBom((ReadOnlyMemory<byte>)bytes), options);

    public static T? Deserialize<T>(byte[] bytes, JsonSerializerOptions? options = null) =>
        JsonSerializer.Deserialize<T>(WithoutBom(bytes), options);

    public static T? Deserialize<T>(byte[] bytes, JsonTypeInfo<T> typeInfo) =>
        JsonSerializer.Deserialize(WithoutBom(bytes), typeInfo);

    public static JsonNode? ParseNode(byte[] bytes) =>
        JsonNode.Parse(WithoutBom(bytes));
}

internal static class ModManifestJson
{
    public static JsonDocument Parse(byte[] bytes) => Utf8JsonBytes.ParseDocument(bytes);
}

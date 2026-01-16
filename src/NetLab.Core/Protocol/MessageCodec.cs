using System.Buffers.Binary;
using System.Text;
using System.Text.Json;

namespace NetLab.Core.Protocol;

/// <summary>
/// Converts NetMessage <-> raw frame payload bytes.
///
/// IMPORTANT:
/// The bytes returned by EncodeAsync are the *payload* that will be wrapped by
/// LengthPrefixedFraming.WriteFrameAsync.
/// </summary>
public static class MessageCodec
{
    /// <summary>
    /// Frame payload layout (common):
    /// [byte format][format-specific bytes...]
    ///
    /// Where format:
    /// - 0 => JSON
    /// - 1 => BINARY
    ///
    /// JSON encoding (UTF-8):
    /// {
    ///   "requestId": <int>,
    ///   "isResponse": <bool>,
    ///   "kind": "Ping" | "Echo" | "Add" | "JsonDocument",
    ///   "body": <any JSON value>
    /// }
    ///
    /// BINARY encoding:
    /// [int32 requestId LE]
    /// [byte flags]  (bit0 = isResponse)
    /// [byte kind]
    /// [int32 bodyLen LE]
    /// [body bytes...]
    ///
    /// Body meaning by kind (binary):
    /// - Ping: bodyLen=0
    /// - Echo request/response: body = UTF8 bytes of a string
    /// - Add request: body = int32 a LE + int32 b LE
    /// - Add response: body = int32 sum LE
    /// </summary>
    public static async Task<byte[]> EncodeAsync(NetMessage message, CancellationToken ct)
    {
        // TODO (Stage 1): Implement the above rules.
        // Notes:
        // - For JSON you can use Utf8JsonWriter.
        // - For binary use BinaryPrimitives to write LE integers.
        // - You must set the first byte to (byte)message.Format.
        throw new NotImplementedException("Fill me in (EncodeAsync)");
    }

    /// <summary>
    /// Decodes a frame payload back into a NetMessage.
    ///
    /// Must:
    /// - Read the first byte as WireFormat.
    /// - Parse JSON or binary accordingly.
    /// - For JSON: store body as JsonElement (from a JsonDocument) in message.BodyJson.
    /// - For binary: store body bytes in message.BodyBinary.
    ///
    /// Return:
    /// - NetMessage instance representing the payload.
    /// </summary>
    public static async Task<NetMessage> DecodeAsync(byte[] framePayload, CancellationToken ct)
    {
        // TODO (Stage 1): Implement decoding for both formats.
        throw new NotImplementedException("Fill me in (DecodeAsync)");
    }

    /// <summary>
    /// Utility: Given raw JSON bytes, return a JsonDocument.
    /// Use this in decoding when you need to keep the raw JSON for debugging.
    /// </summary>
    public static async Task<JsonDocument> ReadJsonDocumentAsync(ReadOnlyMemory<byte> jsonUtf8, CancellationToken ct)
    {
        // Implemented for you. This is here mainly so you can practice passing raw bytes into JSON.
        using var ms = new MemoryStream(jsonUtf8.ToArray());
        return await JsonDocument.ParseAsync(ms, cancellationToken: ct);
    }
}

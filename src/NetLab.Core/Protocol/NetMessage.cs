using System.Text.Json;

namespace NetLab.Core.Protocol;

/// <summary>
/// Transport-agnostic message.
///
/// Body rules:
/// - For WireFormat.Json: BodyJson must be set, BodyBinary must be null.
/// - For WireFormat.Binary: BodyBinary must be set, BodyJson must be default.
///
/// RequestId correlates request/response.
/// </summary>
public sealed record NetMessage(
    int RequestId,
    bool IsResponse,
    MessageKind Kind,
    WireFormat Format,
    JsonElement BodyJson,
    byte[]? BodyBinary
)
{
    public static NetMessage Json(int requestId, bool isResponse, MessageKind kind, JsonElement body)
        => new(requestId, isResponse, kind, WireFormat.Json, body, null);

    public static NetMessage Binary(int requestId, bool isResponse, MessageKind kind, byte[] body)
        => new(requestId, isResponse, kind, WireFormat.Binary, default, body);
}

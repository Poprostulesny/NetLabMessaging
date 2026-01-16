namespace NetLab.Core.Protocol;

/// <summary>
/// Logical message type used by both JSON and binary encodings.
/// Keep this small (byte) because the binary format uses a single byte.
/// </summary>
public enum MessageKind : byte
{
    Ping = 1,
    Echo = 2,
    Add = 3,
    JsonDocument = 4
}

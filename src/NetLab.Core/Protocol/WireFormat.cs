namespace NetLab.Core.Protocol;

/// <summary>
/// How the message is encoded inside a length-prefixed frame.
/// </summary>
public enum WireFormat : byte
{
    Json = 0,
    Binary = 1
}

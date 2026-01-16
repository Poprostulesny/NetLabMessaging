using System.Buffers.Binary;
using NetLab.Core.Utils;

namespace NetLab.Core.Protocol;

/// <summary>
/// Frame format over a stream:
/// [int32 length LE][payload bytes...]
/// where length is the number of payload bytes.
/// </summary>
public static class LengthPrefixedFraming
{
    /// <summary>
    /// Reads one frame payload.
    /// 
    /// Must:
    /// - read 4 bytes length prefix (little-endian int32)
    /// - then read exactly <length> payload bytes
    /// - throw EndOfStreamException if stream ends early
    /// 
    /// Returns:
    /// - payload bytes (exactly length bytes)
    /// </summary>
    public static async Task<byte[]> ReadFrameAsync(Stream stream, CancellationToken ct)
    {

        byte[] buf = new byte[4];
        byte[] buf_2;
        await stream.ReadExactlyAsync(buf, 0, 4, ct);
        int v = BinaryPrimitives.ReadInt32LittleEndian(buf);
        buf_2 = new byte[v];
        await stream.ReadExactlyAsync(buf_2, 0, v, ct);
        return buf_2;
  
    }

    /// <summary>
    /// Writes one frame payload.
    /// 
    /// Must:
    /// - write 4-byte little-endian length prefix
    /// - write payload bytes
    /// - flush the stream
    /// 
    /// Returns:
    /// - Task completing after the bytes are written and flushed.
    /// </summary>
    public static async Task WriteFrameAsync(Stream stream, ReadOnlyMemory<byte> payload, CancellationToken ct)
    {
        int len = payload.Length;
        byte[] pref = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(pref, len);
        await stream.WriteAsync(pref, 0, 4, ct);
        await stream.WriteAsync(payload, ct);
        await stream.FlushAsync(ct);
    }
}

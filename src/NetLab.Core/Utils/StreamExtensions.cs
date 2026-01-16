namespace NetLab.Core.Utils;

public static class StreamExtensions
{
    /// <summary>
    /// Reads exactly <paramref name="bytesToRead"/> bytes from <paramref name="stream"/> into <paramref name="buffer"/>.
    /// 
    /// Requirements:
    /// - Must keep reading until the requested byte count is satisfied or the stream ends.
    /// - If the stream ends (ReadAsync returns 0) before reading all bytes, throw EndOfStreamException.
    /// - Must be fully asynchronous and honor <paramref name="ct"/>.
    /// 
    /// Inputs:
    /// - buffer: destination array
    /// - offset: start index to write into buffer
    /// - bytesToRead: number of bytes to read
    /// 
    /// Returns:
    /// - Task that completes when all bytes were read.
    /// </summary>
    public static async Task ReadExactlyAsync(Stream stream, byte[] buffer, int offset, int bytesToRead, CancellationToken ct)
    {
        int read = 0;
        try
        {
            while (read < bytesToRead)
            {
                int p = await stream.ReadAsync(buffer, read, bytesToRead - read, ct);
                if (p == 0)
                {
                    break;
                }

                read += p;
            }
        }
        catch (OperationCanceledException)
        {

        }
        catch (Exception e)
        {
            throw new EndOfStreamException(e.Message);
        }

    }
}

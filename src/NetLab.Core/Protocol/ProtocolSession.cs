namespace NetLab.Core.Protocol;

/// <summary>
/// High-level API over a bidirectional stream.
/// Uses length-prefixed frames and MessageCodec.
/// All public methods are async.
/// </summary>
public sealed class ProtocolSession : IMessageEndpoint
{
    private readonly Stream _stream;

    public ProtocolSession(Stream stream)
    {
        _stream = stream;
    }

    public async Task SendAsync(NetMessage message, CancellationToken ct)
    {
        var payload = await MessageCodec.EncodeAsync(message, ct);
        await LengthPrefixedFraming.WriteFrameAsync(_stream, payload, ct);
    }

    public async Task<NetMessage> ReceiveAsync(CancellationToken ct)
    {
        var payload = await LengthPrefixedFraming.ReadFrameAsync(_stream, ct);
        return await MessageCodec.DecodeAsync(payload, ct);
    }

    public ValueTask DisposeAsync()
    {
        _stream.Dispose();
        return ValueTask.CompletedTask;
    }
}

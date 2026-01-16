using System.IO.Pipes;
using NetLab.Core.Protocol;

namespace NetLab.Core.Transports;

public sealed class NamedPipeConnection : ITransportConnection
{
    private readonly Stream _stream;
    public string Name { get; }

    public NamedPipeConnection(Stream stream, string name)
    {
        _stream = stream;
        Name = name;
    }

    public async Task SendAsync(NetMessage message, CancellationToken ct)
    {
        var payload = await MessageCodec.EncodeAsync(message, ct).ConfigureAwait(false);
        await LengthPrefixedFraming.WriteFrameAsync(_stream, payload, ct).ConfigureAwait(false);
    }

    public async Task<NetMessage> ReceiveAsync(CancellationToken ct)
    {
        var payload = await LengthPrefixedFraming.ReadFrameAsync(_stream, ct).ConfigureAwait(false);
        return await MessageCodec.DecodeAsync(payload, ct).ConfigureAwait(false);
    }

    public ValueTask DisposeAsync()
    {
        try { _stream.Dispose(); } catch { /* ignore */ }
        return ValueTask.CompletedTask;
    }
}

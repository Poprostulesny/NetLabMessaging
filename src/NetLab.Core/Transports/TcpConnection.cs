using System.Net.Sockets;
using NetLab.Core.Protocol;

namespace NetLab.Core.Transports;

public sealed class TcpConnection : ITransportConnection
{
    private readonly TcpClient _client;
    private readonly NetworkStream _stream;

    public string Name { get; }

    public TcpConnection(TcpClient client, string name)
    {
        _client = client;
        _stream = client.GetStream();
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
        try { _client.Dispose(); } catch { /* ignore */ }
        return ValueTask.CompletedTask;
    }
}

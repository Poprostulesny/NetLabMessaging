using NetLab.Core.Protocol;
using NetLab.Core.Transports;

namespace NetLab.Core.Server;

/// <summary>
/// A simple server that understands Ping/Echo/Add over both JSON and binary.
///
/// NOTE: The protocol layer (MessageCodec + LengthPrefixedFraming) is intentionally TODO.
/// Once you implement those, the server will work unchanged.
/// </summary>
public sealed class EchoServer
{
    private readonly Func<CancellationToken, Task<ITransportConnection>> _accept;

    public EchoServer(Func<CancellationToken, Task<ITransportConnection>> accept)
    {
        _accept = accept;
    }

    public async Task RunSingleClientAsync(CancellationToken ct)
    {
        await using var conn = await _accept(ct).ConfigureAwait(false);
        Console.WriteLine($"[server] Client connected: {conn.Name}");

        while (!ct.IsCancellationRequested)
        {
            NetMessage msg;
            try
            {
                msg = await conn.ReceiveAsync(ct).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { break; }
            catch (EndOfStreamException)
            {
                Console.WriteLine("[server] client disconnected");
                break;
            }

            var resp = Handle(msg);
            await conn.SendAsync(resp, ct).ConfigureAwait(false);
        }
    }

    private static NetMessage Handle(NetMessage msg)
    {
        // Always respond in the same wire format as the request.
        return msg.Kind switch
        {
            MessageKind.Ping => msg with { IsResponse = true },

            MessageKind.Echo => msg with { IsResponse = true },

            MessageKind.Add => HandleAdd(msg),

            MessageKind.JsonDocument => msg with { IsResponse = true },

            _ => msg with { IsResponse = true }
        };
    }

    private static NetMessage HandleAdd(NetMessage msg)
    {
        return msg with { IsResponse = true };
    }
}

using System.Net;
using NetLab.Core.Transports;

namespace NetLab.Core.Server;

public static class ServerHost
{
    public static async Task RunTcpOnceAsync(IPAddress ip, int port, CancellationToken ct)
    {
        var listener = await TcpTransport.StartServerAsync(ip, port, ct).ConfigureAwait(false);
        try
        {
            var server = new EchoServer(async c => await TcpTransport.AcceptAsync(listener, c).ConfigureAwait(false));
            await server.RunSingleClientAsync(ct).ConfigureAwait(false);
        }
        finally
        {
            try { listener.Stop(); } catch { /* ignore */ }
        }
    }

    public static async Task RunPipeOnceAsync(string pipeName, CancellationToken ct)
    {
        var pipeServer = await NamedPipeTransport.StartServerAsync(pipeName, ct).ConfigureAwait(false);
        try
        {
            var server = new EchoServer(async c => await NamedPipeTransport.AcceptAsync(pipeServer, c).ConfigureAwait(false));
            await server.RunSingleClientAsync(ct).ConfigureAwait(false);
        }
        finally
        {
            try { pipeServer.Dispose(); } catch { /* ignore */ }
        }
    }
}

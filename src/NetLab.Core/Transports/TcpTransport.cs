using System.Net;
using System.Net.Sockets;
using NetLab.Core.Protocol;
using NetLab.Core.Utils;

namespace NetLab.Core.Transports;

public static class TcpTransport
{
    public static async Task<ProtocolSession> ConnectAsync(string hostOrIp, int port, CancellationToken ct)
    {
        var endPoint = await DnsEndpointResolver.ParseOrResolveAsync(hostOrIp, port, ct);
        var client = new TcpClient(endPoint.AddressFamily);

        using (ct.Register(() => client.Dispose()))
        {
            await client.ConnectAsync(endPoint.Address, endPoint.Port, ct);
        }

        // NetworkStream owns the socket; disposing the stream closes the connection.
        return new ProtocolSession(client.GetStream());
    }

    public static Task<TcpListener> StartServerAsync(IPAddress ip, int port, CancellationToken ct)
    {
        var listener = new TcpListener(ip, port);
        listener.Start();
        return Task.FromResult(listener);
    }

    public static async Task<ITransportConnection> AcceptAsync(TcpListener listener, CancellationToken ct)
    {
        var tcpClient = await listener.AcceptTcpClientAsync(ct);
        return new TcpConnection(tcpClient, $"TCP:{tcpClient.Client.RemoteEndPoint}");
    }
}

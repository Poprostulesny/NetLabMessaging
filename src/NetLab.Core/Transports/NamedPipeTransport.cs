using System.IO.Pipes;
using NetLab.Core.Protocol;

namespace NetLab.Core.Transports;

public static class NamedPipeTransport
{
    public static async Task<ProtocolSession> ConnectAsync(string pipeName, CancellationToken ct)
    {
        var client = new NamedPipeClientStream(
            serverName: ".",
            pipeName: pipeName,
            direction: PipeDirection.InOut,
            options: PipeOptions.Asynchronous);

        await client.ConnectAsync(ct);
        return new ProtocolSession(client);
    }

    public static Task<NamedPipeServerStream> StartServerAsync(string pipeName, CancellationToken ct)
    {
        var server = new NamedPipeServerStream(
            pipeName: pipeName,
            direction: PipeDirection.InOut,
            maxNumberOfServerInstances: NamedPipeServerStream.MaxAllowedServerInstances,
            transmissionMode: PipeTransmissionMode.Byte,
            options: PipeOptions.Asynchronous);

        return Task.FromResult(server);
    }

    public static async Task<ITransportConnection> AcceptAsync(NamedPipeServerStream server, CancellationToken ct)
    {
        await server.WaitForConnectionAsync(ct);
        return new NamedPipeConnection(server, $"Pipe:{server.GetHashCode()}");
    }
}

using System.Net;
using NetLab.Core.Protocol;
using NetLab.Core.Transports;
using System.Text;
using System.Text.Json;

namespace NetLab.Core.Server;

public sealed class LabServer
{
    public const int DefaultTcpPort = 5055;
    public const string DefaultPipeName = "netlab_pipe_v1";
    public const string DefaultMmfName = "netlab_mmf_v1";

    /// <summary>
    /// Handles exactly one connected endpoint until cancellation or disconnect.
    /// The server is a "request -> response" router:
    /// - Ping -> Pong
    /// - Echo -> Echo (same text)
    /// - Add -> Sum
    ///
    /// Rules:
    /// - If the request is JSON, respond JSON.
    /// - If the request is Binary, respond Binary.
    /// - Keep RequestId.
    /// </summary>
    public async Task RunSessionAsync(IMessageEndpoint endpoint, CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            NetMessage request;
            try
            {
                request = await endpoint.ReceiveAsync(ct);
            }
            catch (EndOfStreamException)
            {
                break; // client disconnected
            }

            if (request.IsResponse)
                continue; // ignore unexpected

            var response = await HandleAsync(request, ct);
            await endpoint.SendAsync(response, ct);
        }
    }

    private static async Task<NetMessage> HandleAsync(NetMessage request, CancellationToken ct)
    {
        if (request.Format == WireFormat.Json)
        {
            // Expected JSON bodies:
            // - Ping: { }
            // - Echo: { "text": "..." }
            // - Add:  { "a": 1, "b": 2 }
            var body = request.BodyJson;

            return request.Kind switch
            {
                MessageKind.Ping => NetMessage.Json(request.RequestId, isResponse: true, MessageKind.Ping, JsonBody(new { ok = true, pong = true })),
                MessageKind.Echo => NetMessage.Json(request.RequestId, true, MessageKind.Echo, JsonBody(new { text = body.GetProperty("text").GetString() ?? "" })),
                MessageKind.Add => NetMessage.Json(request.RequestId, true, MessageKind.Add, JsonBody(new { sum = body.GetProperty("a").GetInt32() + body.GetProperty("b").GetInt32() })),
                _ => NetMessage.Json(request.RequestId, true, request.Kind, JsonBody(new { error = "UnknownKind" }))
            };
        }

        // Binary bodies:
        // - Ping: empty
        // - Echo: UTF8 bytes of string
        // - Add request: int32 a LE + int32 b LE
        // - Add response: int32 sum LE
        var bin = request.BodyBinary ?? Array.Empty<byte>();

        return request.Kind switch
        {
            MessageKind.Ping => NetMessage.Binary(request.RequestId, true, MessageKind.Ping, Array.Empty<byte>()),
            MessageKind.Echo => NetMessage.Binary(request.RequestId, true, MessageKind.Echo, bin),
            MessageKind.Add => NetMessage.Binary(request.RequestId, true, MessageKind.Add, SumBinary(bin)),
            _ => NetMessage.Binary(request.RequestId, true, request.Kind, Encoding.UTF8.GetBytes("UnknownKind"))
        };
    }

    private static byte[] SumBinary(byte[] body)
    {
        if (body.Length < 8) return BitConverter.GetBytes(0);
        var a = BitConverter.ToInt32(body, 0);
        var b = BitConverter.ToInt32(body, 4);
        return BitConverter.GetBytes(a + b);
    }

    private static JsonElement JsonBody<T>(T value)
    {
        // Convenience helper (NOT part of the lab tasks).
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value);
        using var doc = JsonDocument.Parse(bytes);
        return doc.RootElement.Clone();
    }

    // ---- Convenience hosts (used by the console apps + tests) ----

    public async Task RunTcpServerAsync(CancellationToken ct)
    {
        var listener = await TcpTransport.StartServerAsync(IPAddress.Loopback, DefaultTcpPort, ct);
        try
        {
            while (!ct.IsCancellationRequested)
            {
                ITransportConnection session;
                try
                {
                    session = await TcpTransport.AcceptAsync(listener, ct);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                _ = Task.Run(async () =>
                {
                    await using var endpoint = new TransportEndpoint(session);
                    await RunSessionAsync(endpoint, ct);
                }, CancellationToken.None);
            }
        }
        finally
        {
            try { listener.Stop(); } catch { /* ignore */ }
        }
    }

    public async Task RunPipeServerAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            var serverStream = await NamedPipeTransport.StartServerAsync(DefaultPipeName, ct);

            try
            {
                var session = await NamedPipeTransport.AcceptAsync(serverStream, ct);
                _ = Task.Run(async () =>
                {
                    await using var endpoint = new TransportEndpoint(session);
                    await RunSessionAsync(endpoint, ct);
                }, CancellationToken.None);
            }
            catch (OperationCanceledException)
            {
                serverStream.Dispose();
                break;
            }
            catch
            {
                serverStream.Dispose();
                throw;
            }
        }
    }

    public async Task RunMmfServerAsync(CancellationToken ct)
    {
        // Single server instance (no multi-client).
        var session = await MmfTransport.CreateServerAsync(DefaultMmfName, capacityBytes: 1024 * 1024, ct);
        await using var s = session;
        await RunSessionAsync(s, ct);
    }

    private sealed class TransportEndpoint : IMessageEndpoint, IAsyncDisposable
    {
        private readonly ITransportConnection _inner;

        public TransportEndpoint(ITransportConnection inner)
        {
            _inner = inner;
        }

        public Task SendAsync(NetMessage message, CancellationToken ct) => _inner.SendAsync(message, ct);

        public Task<NetMessage> ReceiveAsync(CancellationToken ct) => _inner.ReceiveAsync(ct);

        public ValueTask DisposeAsync() => _inner.DisposeAsync();
    }
}

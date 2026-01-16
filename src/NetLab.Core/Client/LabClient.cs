using System.Text;
using System.Text.Json;
using NetLab.Core.Protocol;

namespace NetLab.Core.Client;

public sealed class LabClient
{
    private int _nextId = 1;

    public async Task<NetMessage> SendPingJsonAsync(IMessageEndpoint ep, CancellationToken ct)
    {
        var id = Interlocked.Increment(ref _nextId);
        var req = NetMessage.Json(id, isResponse: false, MessageKind.Ping, JsonBody(new { }));
        await ep.SendAsync(req, ct);
        return await ep.ReceiveAsync(ct);
    }

    public async Task<NetMessage> SendEchoJsonAsync(IMessageEndpoint ep, string text, CancellationToken ct)
    {
        var id = Interlocked.Increment(ref _nextId);
        var req = NetMessage.Json(id, false, MessageKind.Echo, JsonBody(new { text }));
        await ep.SendAsync(req, ct);
        return await ep.ReceiveAsync(ct);
    }

    public async Task<NetMessage> SendAddJsonAsync(IMessageEndpoint ep, int a, int b, CancellationToken ct)
    {
        var id = Interlocked.Increment(ref _nextId);
        var req = NetMessage.Json(id, false, MessageKind.Add, JsonBody(new { a, b }));
        await ep.SendAsync(req, ct);
        return await ep.ReceiveAsync(ct);
    }

    public async Task<NetMessage> SendPingBinaryAsync(IMessageEndpoint ep, CancellationToken ct)
    {
        var id = Interlocked.Increment(ref _nextId);
        var req = NetMessage.Binary(id, false, MessageKind.Ping, Array.Empty<byte>());
        await ep.SendAsync(req, ct);
        return await ep.ReceiveAsync(ct);
    }

    public async Task<NetMessage> SendEchoBinaryAsync(IMessageEndpoint ep, string text, CancellationToken ct)
    {
        var id = Interlocked.Increment(ref _nextId);
        var req = NetMessage.Binary(id, false, MessageKind.Echo, Encoding.UTF8.GetBytes(text));
        await ep.SendAsync(req, ct);
        return await ep.ReceiveAsync(ct);
    }

    public async Task<NetMessage> SendAddBinaryAsync(IMessageEndpoint ep, int a, int b, CancellationToken ct)
    {
        var id = Interlocked.Increment(ref _nextId);
        var body = new byte[8];
        BitConverter.GetBytes(a).CopyTo(body, 0);
        BitConverter.GetBytes(b).CopyTo(body, 4);
        var req = NetMessage.Binary(id, false, MessageKind.Add, body);
        await ep.SendAsync(req, ct);
        return await ep.ReceiveAsync(ct);
    }

    private static JsonElement JsonBody<T>(T value)
    {
        var bytes = JsonSerializer.SerializeToUtf8Bytes(value);
        using var doc = JsonDocument.Parse(bytes);
        return doc.RootElement.Clone();
    }
}

namespace NetLab.Core.Protocol;

public interface IMessageEndpoint : IAsyncDisposable
{
    Task SendAsync(NetMessage message, CancellationToken ct);
    Task<NetMessage> ReceiveAsync(CancellationToken ct);
}

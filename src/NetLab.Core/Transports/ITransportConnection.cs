using NetLab.Core.Protocol;

namespace NetLab.Core.Transports;

/// <summary>
/// Abstraction for a duplex message connection.
/// Implementations wrap NetworkStream, NamedPipe, MMF, etc.
///
/// Every method is async per lab requirements.
/// </summary>
public interface ITransportConnection : IAsyncDisposable
{
    string Name { get; }

    Task SendAsync(NetMessage message, CancellationToken ct);

    /// <summary>
    /// Receives exactly one message.
    /// Implementations must block asynchronously until a full message is available.
    /// </summary>
    Task<NetMessage> ReceiveAsync(CancellationToken ct);
}

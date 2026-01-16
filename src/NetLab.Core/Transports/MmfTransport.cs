using System.IO.MemoryMappedFiles;
using System.Runtime.Versioning;
using System.Threading;
using NetLab.Core.Protocol;

namespace NetLab.Core.Transports;

/// <summary>
/// MemoryMappedFile based duplex connection (same machine).
///
/// Uses a very simple mailbox protocol per direction:
/// - Shared region stores: [int32 len][payload bytes...]
/// - Two EventWaitHandles per direction: hasData + consumed
///
/// This is intentionally "not fancy": single writer + single reader per direction.
/// Works great for a lab and demonstrates MMF + events.
/// </summary>
[SupportedOSPlatform("windows")]
public static class MmfTransport
{
    public static Task<MmfProtocolSession> CreateServerAsync(string baseName, int capacityBytes, CancellationToken ct)
    {
        var a2b = new MmfMailbox(Direction.AtoB, baseName, capacityBytes, create: true);
        var b2a = new MmfMailbox(Direction.BtoA, baseName, capacityBytes, create: true);
        return Task.FromResult(new MmfProtocolSession(a2b, b2a));
    }

    public static Task<MmfProtocolSession> CreateClientAsync(string baseName, int capacityBytes, CancellationToken ct)
    {
        var a2b = new MmfMailbox(Direction.AtoB, baseName, capacityBytes, create: false);
        var b2a = new MmfMailbox(Direction.BtoA, baseName, capacityBytes, create: false);
        // NOTE: client uses opposite mailbox direction when talking to server.
        return Task.FromResult(new MmfProtocolSession(send: b2a, recv: a2b));
    }

    internal enum Direction { AtoB, BtoA }

    internal sealed class MmfMailbox : IAsyncDisposable
    {
        private readonly MemoryMappedFile _mmf;
        private readonly MemoryMappedViewAccessor _acc;
        private readonly EventWaitHandle _hasData;
        private readonly EventWaitHandle _consumed;
        private readonly int _capacity;

        public MmfMailbox(Direction dir, string baseName, int capacityBytes, bool create)
        {
            _capacity = capacityBytes;

            var suffix = dir == Direction.AtoB ? ".a2b" : ".b2a";
            var mmfName = baseName + suffix + ".mmf";

            _mmf = create
                ? MemoryMappedFile.CreateOrOpen(mmfName, capacityBytes)
                : MemoryMappedFile.OpenExisting(mmfName);

            _acc = _mmf.CreateViewAccessor(0, capacityBytes, MemoryMappedFileAccess.ReadWrite);

            // AutoReset events are perfect here.
            var hasName = baseName + suffix + ".hasData";
            var conName = baseName + suffix + ".consumed";

            _hasData = create
                ? new EventWaitHandle(false, EventResetMode.AutoReset, hasName)
                : EventWaitHandle.OpenExisting(hasName);

            _consumed = create
                ? new EventWaitHandle(false, EventResetMode.AutoReset, conName)
                : EventWaitHandle.OpenExisting(conName);
        }

        public async Task SendFrameAsync(ReadOnlyMemory<byte> payload, CancellationToken ct)
        {
            if (payload.Length + 4 > _capacity)
                throw new InvalidOperationException($"MMF capacity {_capacity} too small for payload {payload.Length}.");

            // Write length prefix + bytes
            _acc.Write(0, payload.Length);
            var arr = payload.ToArray();
            _acc.WriteArray(4, arr, 0, arr.Length);
            _acc.Flush();

            _hasData.Set();

            // Wait until receiver consumes.
            await WaitHandleAsync(_consumed, ct);
        }

        public async Task<byte[]> ReceiveFrameAsync(CancellationToken ct)
        {
            await WaitHandleAsync(_hasData, ct);

            var len = _acc.ReadInt32(0);
            if (len < 0 || len + 4 > _capacity)
                throw new InvalidOperationException($"Corrupt length {len}.");

            var buf = new byte[len];
            _acc.ReadArray(4, buf, 0, len);

            _consumed.Set();
            return buf;
        }

        public ValueTask DisposeAsync()
        {
            _acc.Dispose();
            _mmf.Dispose();
            _hasData.Dispose();
            _consumed.Dispose();
            return ValueTask.CompletedTask;
        }

        private static Task WaitHandleAsync(WaitHandle handle, CancellationToken ct)
        {
            // Built-in WaitHandle doesn't have true async; for a lab, Task.Run is acceptable.
            // (You can optionally improve this later with ThreadPool.RegisterWaitForSingleObject.)
            return Task.Run(() =>
            {
                WaitHandle.WaitAny(new[] { handle, ct.WaitHandle });
                ct.ThrowIfCancellationRequested();
            }, ct);
        }
    }

    public sealed class MmfProtocolSession : IMessageEndpoint
    {
        private readonly MmfMailbox _send;
        private readonly MmfMailbox _recv;

        internal MmfProtocolSession(MmfMailbox send, MmfMailbox recv)
        {
            _send = send;
            _recv = recv;
        }

        public async Task SendAsync(NetMessage message, CancellationToken ct)
        {
            var payload = await MessageCodec.EncodeAsync(message, ct);
            await _send.SendFrameAsync(payload, ct);
        }

        public async Task<NetMessage> ReceiveAsync(CancellationToken ct)
        {
            var payload = await _recv.ReceiveFrameAsync(ct);
            return await MessageCodec.DecodeAsync(payload, ct);
        }

        public async ValueTask DisposeAsync()
        {
            await _send.DisposeAsync();
            await _recv.DisposeAsync();
        }
    }
}

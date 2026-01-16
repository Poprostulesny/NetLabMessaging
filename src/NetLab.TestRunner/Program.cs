using System.Net;
using NetLab.Core.Client;
using NetLab.Core.Protocol;
using NetLab.Core.Server;
using NetLab.Core.Transports;
using NetLab.Core.Utils;

var failures = new List<string>();

void AssertTrue(bool condition, string message)
{
    if (!condition) throw new Exception(message);
}

void AssertEqual<T>(T expected, T actual, string message) where T : IEquatable<T>
{
    if (!expected.Equals(actual))
        throw new Exception($"{message}. Expected={expected}; Actual={actual}");
}

async Task Run(string name, Func<Task> test)
{
    try
    {
        await test();
        Console.WriteLine($"[PASS] {name}");
    }
    catch (Exception ex)
    {
        failures.Add($"{name}: {ex.GetType().Name} - {ex.Message}");
        Console.WriteLine($"[FAIL] {name} -> {ex.Message}");
    }
}

await Run("DNS parse IP", async () =>
{
    var ep = await DnsEndpointResolver.ParseOrResolveAsync("127.0.0.1", 1234, CancellationToken.None);
    AssertEqual(1234, ep.Port, "Port must match");
    AssertTrue(ep.Address.Equals(IPAddress.Loopback), "IP must be loopback");
});

await Run("DNS resolve hostname", async () =>
{
    var ep = await DnsEndpointResolver.ParseOrResolveAsync("localhost", 1234, CancellationToken.None);
    AssertEqual(1234, ep.Port, "Port must match");
});

await Run("Framing roundtrip (MemoryStream)", async () =>
{
    using var ms = new MemoryStream();
    var p1 = new byte[] { 1, 2, 3 };
    var p2 = new byte[] { 9, 8, 7, 6 };

    await LengthPrefixedFraming.WriteFrameAsync(ms, p1, CancellationToken.None);
    await LengthPrefixedFraming.WriteFrameAsync(ms, p2, CancellationToken.None);

    ms.Position = 0;
    var r1 = await LengthPrefixedFraming.ReadFrameAsync(ms, CancellationToken.None);
    var r2 = await LengthPrefixedFraming.ReadFrameAsync(ms, CancellationToken.None);

    AssertTrue(p1.SequenceEqual(r1), "Frame1 mismatch");
    AssertTrue(p2.SequenceEqual(r2), "Frame2 mismatch");
});

await Run("Codec roundtrip JSON", async () =>
{
    var doc = System.Text.Json.JsonDocument.Parse("{\"text\":\"hi\"}");
    var msg = NetMessage.Json(42, false, MessageKind.Echo, doc.RootElement.Clone());

    var bytes = await MessageCodec.EncodeAsync(msg, CancellationToken.None);
    var decoded = await MessageCodec.DecodeAsync(bytes, CancellationToken.None);

    AssertTrue(decoded.Format == WireFormat.Json, "Format");
    AssertEqual(42, decoded.RequestId, "RequestId");
    AssertTrue(decoded.Kind == MessageKind.Echo, "Kind");
    AssertTrue(decoded.BodyJson.GetProperty("text").GetString() == "hi", "Body text");
});

await Run("Codec roundtrip Binary", async () =>
{
    var body = System.Text.Encoding.UTF8.GetBytes("hello");
    var msg = NetMessage.Binary(7, false, MessageKind.Echo, body);

    var bytes = await MessageCodec.EncodeAsync(msg, CancellationToken.None);
    var decoded = await MessageCodec.DecodeAsync(bytes, CancellationToken.None);

    AssertTrue(decoded.Format == WireFormat.Binary, "Format");
    AssertEqual(7, decoded.RequestId, "RequestId");
    AssertTrue(decoded.Kind == MessageKind.Echo, "Kind");
    AssertTrue((decoded.BodyBinary ?? Array.Empty<byte>()).SequenceEqual(body), "Body bytes");
});

async Task WithServer(Func<CancellationToken, Task> startServer, Func<Task> testBody)
{
    using var cts = new CancellationTokenSource();
    var serverTask = startServer(cts.Token);

    // Give the server a moment to bind / create.
    await Task.Delay(150);

    await testBody();

    cts.Cancel();
    try { await serverTask; } catch { /* ignore */ }
}

await Run("TCP end-to-end (JSON+Binary)", async () =>
{
    var server = new LabServer();
    await WithServer(server.RunTcpServerAsync, async () =>
    {
        await using var ep = await TcpTransport.ConnectAsync("127.0.0.1", LabServer.DefaultTcpPort, CancellationToken.None);
        var client = new LabClient();

        var r1 = await client.SendEchoJsonAsync(ep, "abc", CancellationToken.None);
        AssertTrue(r1.BodyJson.GetProperty("text").GetString() == "abc", "Echo JSON");

        var r2 = await client.SendAddBinaryAsync(ep, 11, 22, CancellationToken.None);
        var sum = BitConverter.ToInt32(r2.BodyBinary ?? Array.Empty<byte>(), 0);
        AssertEqual(33, sum, "Add BIN");
    });
});

await Run("NamedPipe end-to-end (JSON+Binary)", async () =>
{
    var server = new LabServer();
    await WithServer(server.RunPipeServerAsync, async () =>
    {
        await using var ep = await NamedPipeTransport.ConnectAsync(LabServer.DefaultPipeName, CancellationToken.None);
        var client = new LabClient();

        var r1 = await client.SendEchoJsonAsync(ep, "pipe", CancellationToken.None);
        AssertTrue(r1.BodyJson.GetProperty("text").GetString() == "pipe", "Echo JSON");

        var r2 = await client.SendEchoBinaryAsync(ep, "bin", CancellationToken.None);
        var text = System.Text.Encoding.UTF8.GetString(r2.BodyBinary ?? Array.Empty<byte>());
        AssertTrue(text == "bin", "Echo BIN");
    });
});

await Run("MMF end-to-end (bonus)", async () =>
{
    var server = new LabServer();
    await WithServer(server.RunMmfServerAsync, async () =>
    {
        await using var ep = await MmfTransport.CreateClientAsync(LabServer.DefaultMmfName, 1024 * 1024, CancellationToken.None);
        var client = new LabClient();

        var r1 = await client.SendAddJsonAsync(ep, 3, 4, CancellationToken.None);
        AssertEqual(7, r1.BodyJson.GetProperty("sum").GetInt32(), "Add JSON");
    });
});

Console.WriteLine();
if (failures.Count == 0)
{
    Console.WriteLine("All tests passed.");
    return;
}

Console.WriteLine("Failures:");
foreach (var f in failures) Console.WriteLine("  - " + f);
Environment.Exit(1);

using NetLab.Core.Client;
using NetLab.Core.Protocol;
using NetLab.Core.Server;
using NetLab.Core.Transports;

// Usage examples:
//   dotnet run --project src/NetLab.TcpClient -- tcp 127.0.0.1 5055
//   dotnet run --project src/NetLab.TcpClient -- tcp localhost 5055
//   dotnet run --project src/NetLab.TcpClient -- pipe netlab_pipe_v1
//   dotnet run --project src/NetLab.TcpClient -- mmf netlab_mmf_v1

var transport = args.Length > 0 ? args[0].ToLowerInvariant() : "tcp";

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

IMessageEndpoint endpoint;

switch (transport)
{
    case "tcp":
        var host = args.Length > 1 ? args[1] : "127.0.0.1";
        var port = args.Length > 2 && int.TryParse(args[2], out var p) ? p : LabServer.DefaultTcpPort;
        endpoint = await TcpTransport.ConnectAsync(host, port, cts.Token);
        break;
    case "pipe":
        var pipe = args.Length > 1 ? args[1] : LabServer.DefaultPipeName;
        endpoint = await NamedPipeTransport.ConnectAsync(pipe, cts.Token);
        break;
    case "mmf":
        var mmf = args.Length > 1 ? args[1] : LabServer.DefaultMmfName;
        endpoint = await MmfTransport.CreateClientAsync(mmf, capacityBytes: 1024 * 1024, cts.Token);
        break;
    default:
        Console.WriteLine("Unknown transport. Use tcp|pipe|mmf");
        return;
}

await using (endpoint)
{
    var client = new LabClient();

    Console.WriteLine("--- JSON ---");
    var pong = await client.SendPingJsonAsync(endpoint, cts.Token);
    Console.WriteLine($"Ping JSON => kind={pong.Kind} body={pong.BodyJson}");

    var echoJ = await client.SendEchoJsonAsync(endpoint, "hello json", cts.Token);
    Console.WriteLine($"Echo JSON => {echoJ.BodyJson.GetProperty("text").GetString()}");

    var addJ = await client.SendAddJsonAsync(endpoint, 2, 5, cts.Token);
    Console.WriteLine($"Add JSON => {addJ.BodyJson.GetProperty("sum").GetInt32()}");

    Console.WriteLine("--- Binary ---");
    var pingB = await client.SendPingBinaryAsync(endpoint, cts.Token);
    Console.WriteLine($"Ping BIN => kind={pingB.Kind} bodyLen={(pingB.BodyBinary?.Length ?? 0)}");

    var echoB = await client.SendEchoBinaryAsync(endpoint, "hello bin", cts.Token);
    Console.WriteLine($"Echo BIN => {System.Text.Encoding.UTF8.GetString(echoB.BodyBinary ?? Array.Empty<byte>())}");

    var addB = await client.SendAddBinaryAsync(endpoint, 10, 20, cts.Token);
    var sum = BitConverter.ToInt32(addB.BodyBinary ?? Array.Empty<byte>(), 0);
    Console.WriteLine($"Add BIN => {sum}");
}

using NetLab.Core.Server;

// Usage:
//   dotnet run --project src/NetLab.TcpServer -- tcp|pipe|mmf|all

var mode = args.Length > 0 ? args[0].ToLowerInvariant() : "all";

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

var server = new LabServer();

Console.WriteLine($"NetLab Server starting (mode={mode}). Press Ctrl+C to stop.");

var tasks = new List<Task>();
if (mode is "all" or "tcp") tasks.Add(server.RunTcpServerAsync(cts.Token));
if (mode is "all" or "pipe") tasks.Add(server.RunPipeServerAsync(cts.Token));
if (mode is "all" or "mmf") tasks.Add(server.RunMmfServerAsync(cts.Token));

await Task.WhenAll(tasks);

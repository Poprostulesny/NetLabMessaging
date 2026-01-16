# NetLabMessaging (learning scaffold)

See `docs/LAB.md` for the staged lab instructions.

## Projects
- `src/NetLab.Core` - protocol + transports
- `src/NetLab.TcpServer` - console server
- `src/NetLab.TcpClient` - console client
- `src/NetLab.TestRunner` - automated tests (no external packages)

## Typical workflow
1. Implement TODOs (search for `TODO (Stage 1)`)
2. Run `dotnet run --project src/NetLab.TestRunner`
3. Start server + client manually if you want:
   - `dotnet run --project src/NetLab.TcpServer -- all`
   - `dotnet run --project src/NetLab.TcpClient -- tcp localhost 5055`

# NetLab: Async messaging over TCP, Named Pipes, and Memory-Mapped Files (C#)

Goal: implement **serialization + deserialization** of messages in **JSON and a custom binary format**, sent **client <-> server** over:
- TCP (`NetworkStream`)
- Named Pipes (`NamedPipeServerStream/NamedPipeClientStream`)
- Bonus: MemoryMappedFile (MMF) mailbox

Everything is **async**: every public method returns `Task` / `Task<T>` and supports `CancellationToken`.

You will NOT use external packages (no MessagePack/Protobuf/etc.).

---

## What you already have
This repo contains:
- A server (`src/NetLab.TcpServer`) that can run in `tcp`, `pipe`, `mmf`, or `all` mode
- A client (`src/NetLab.TcpClient`) that can connect with any of those transports
- A `TestRunner` (`src/NetLab.TestRunner`) that runs automated end-to-end tests
- A Core library (`src/NetLab.Core`) that contains protocol + transports

Most infrastructure is implemented.
**Your job** is to fill the TODO methods that implement:
- reading/writing length-prefixed frames
- parsing IP vs resolving hostname via DNS
- encoding/decoding `NetMessage` into JSON or binary

When you complete the TODOs, `TestRunner` should pass.

---

## Stage 0 — Run (expect failures)
1. Open the folder in Visual Studio / Rider.
2. Build the solution (or build projects individually).
3. Run:
   - `dotnet run --project src/NetLab.TestRunner`

Expected now: tests fail with `NotImplementedException`.

---

## Stage 1 — Streaming: raw bytes <-> frames
### File: `src/NetLab.Core/Utils/StreamExtensions.cs`
#### Method to implement
##### `Task ReadExactlyAsync(Stream stream, byte[] buffer, int offset, int bytesToRead, CancellationToken ct)`
**What it must do:**
- Read *exactly* `bytesToRead` bytes from `stream`.
- Keep looping `await stream.ReadAsync(...)` until either:
  - you have read all requested bytes, or
  - the stream ends (ReadAsync returns 0) **before** you finish.
- If the stream ends early: throw `EndOfStreamException`.
- Must honor `ct`.

**Why this matters:** TCP and pipes can return partial reads; you cannot assume you get all bytes at once.

### File: `src/NetLab.Core/Protocol/LengthPrefixedFraming.cs`
#### Methods to implement
##### `Task<byte[]> ReadFrameAsync(Stream stream, CancellationToken ct)`
**Input:** a stream that contains a sequence of frames.

**Frame format:**
- `int32 length` (4 bytes, little-endian)
- `length` bytes of payload

**What it must do:**
- Read 4 bytes.
- Decode length as little-endian `int`.
- Read exactly `length` bytes.
- Return the payload byte array.
- If stream ends early: throw `EndOfStreamException`.

##### `Task WriteFrameAsync(Stream stream, ReadOnlyMemory<byte> payload, CancellationToken ct)`
**What it must do:**
- Write a 4-byte little-endian length prefix.
- Write the payload bytes.
- `await stream.FlushAsync(ct)`.

**Return:** completes when all bytes are written.

---

## Stage 2 — Hostname vs IP (DNS)
### File: `src/NetLab.Core/Utils/DnsEndpointResolver.cs`
#### Method to implement
##### `Task<IPEndPoint> ParseOrResolveAsync(string hostOrIp, int port, CancellationToken ct)`
**Goal:** accept either:
- an IP address string (like `127.0.0.1` or `::1`)
- OR a hostname (like `localhost`)

**What it must do:**
1. If `hostOrIp` parses as an `IPAddress`, return `new IPEndPoint(parsedIp, port)`.
2. Otherwise use DNS:
   - `Dns.GetHostAddressesAsync(hostOrIp)`
   - pick an address:
     - prefer IPv4 (`AddressFamily.InterNetwork`) if present
     - else take the first address
3. Return `new IPEndPoint(selectedAddress, port)`.
4. If DNS returns no addresses, throw an exception (your choice: `InvalidOperationException` is fine).
5. Must honor `ct`.

---

## Stage 3 — Message serialization: JSON + custom binary
### File: `src/NetLab.Core/Protocol/MessageCodec.cs`
#### Methods to implement
##### `Task<byte[]> EncodeAsync(NetMessage message, CancellationToken ct)`
**Input:** a `NetMessage`.

**Output:** a byte array representing the *frame payload* (NOT including the outer length prefix).

**Payload format (first byte is always present):**
- `[byte format]` where `0 = JSON`, `1 = BINARY`
- followed by format-specific bytes

**JSON encoding rules:**
- The remaining bytes are UTF-8 JSON representing an envelope object:
  ```json
  {
    "requestId": 123,
    "isResponse": false,
    "kind": "Echo",
    "body": { "text": "hello" }
  }
  ```
- `kind` is the enum *name* as a string.
- `body` must contain the JSON value from `message.BodyJson`.

**Binary encoding rules:**
- The remaining bytes follow:
  - `int32 requestId (LE)`
  - `byte flags` (bit0 = isResponse)
  - `byte kind` (enum numeric value)
  - `int32 bodyLen (LE)`
  - `bodyLen` raw body bytes
- The body bytes are `message.BodyBinary`.

##### `Task<NetMessage> DecodeAsync(byte[] framePayload, CancellationToken ct)`
**Input:** a frame payload byte array.

**What it must do:**
1. Read the first byte => `WireFormat`.
2. If JSON:
   - parse JSON from the remaining bytes
   - read `requestId`, `isResponse`, `kind`, `body`
   - produce `NetMessage.Json(...)` where `BodyJson` is the parsed `body`
3. If Binary:
   - parse the binary envelope
   - produce `NetMessage.Binary(...)` where `BodyBinary` is the parsed body bytes

**Important:** `DecodeAsync` must not lose the JSON body.
(Use `JsonElement.Clone()` where needed so it survives after disposing the `JsonDocument`.)

---

## Stage 4 — End-to-end verification (automated)
Run:
- `dotnet run --project src/NetLab.TestRunner`

You should see:
- DNS parse/resolve tests passing
- framing tests passing
- codec roundtrip tests passing
- TCP and NamedPipe end-to-end tests passing
- MMF end-to-end test passing (bonus)

---

## Stage 5 — Optional hard-mode upgrades (no extra packages)
Pick any 1–2:
1. **Robustness:** validate negative / insane lengths in framing and codec.
2. **Cancellation:** ensure cancellation tears down reads quickly.
3. **MMF wait improvement:** replace `Task.Run + WaitAny` with `ThreadPool.RegisterWaitForSingleObject`.
4. **Concurrent requests:** modify client to send multiple requests before receiving, and correlate by `RequestId`.

---

## Quick reference: message bodies expected by the server
Server routing is implemented in `NetLab.Core.Server.LabServer`.

JSON bodies expected:
- Ping: `{}`
- Echo: `{ "text": "..." }`
- Add:  `{ "a": 1, "b": 2 }`

Binary bodies expected:
- Ping: empty
- Echo: UTF-8 string bytes
- Add request: `int32 a (LE) + int32 b (LE)`
- Add response: `int32 sum (LE)`

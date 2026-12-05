using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Loopback handoff for the Fraytools publish plugin. The plugin cannot start a process
    /// (its frame is sandboxed), so it POSTs the stage folder here.
    /// </summary>
    public static class FrayStageExportServer
    {
        public const int Port = 47721;

        private static TcpListener? _listener;
        private static CancellationTokenSource? _cts;
        private static readonly SemaphoreSlim Gate = new(1, 1);

        public static bool StartBackground()
        {
            if (_listener != null)
                return true;
            try
            {
                var listener = new TcpListener(IPAddress.Loopback, Port);
                listener.Start();
                _listener = listener;
            }
            catch (Exception ex)
            {
                DebugLogger.Log("[fray-stage] listen failed " + ex.Message);
                Console.Error.WriteLine("Fray stage export listen failed: " + ex.Message);
                return false;
            }
            _cts = new CancellationTokenSource();
            _ = Task.Run(() => AcceptLoop(_cts.Token));
            DebugLogger.Log("[fray-stage] listening 127.0.0.1:" + Port);
            return true;
        }

        public static bool ListenForever()
        {
            if (!StartBackground())
                return false;
            new ManualResetEvent(false).WaitOne();
            return true;
        }

        private static async Task AcceptLoop(CancellationToken cancellationToken)
        {
            var listener = _listener;
            if (listener == null)
                return;
            while (!cancellationToken.IsCancellationRequested)
            {
                TcpClient client;
                try
                {
                    client = await listener.AcceptTcpClientAsync(cancellationToken);
                }
                catch
                {
                    break;
                }
                _ = Task.Run(() => Handle(client), cancellationToken);
            }
        }

        private static async Task Handle(TcpClient client)
        {
            using (client)
            using (var stream = client.GetStream())
            {
                stream.ReadTimeout = 15000;
                var headerText = await ReadHeadersAsync(stream);
                if (headerText == null)
                    return;
                var first = headerText.Split('\n')[0].Trim();
                var parts = first.Split(' ');
                var method = parts.Length > 0 ? parts[0] : "";
                var path = parts.Length > 1 ? parts[1] : "";
                if (method.Equals("OPTIONS", StringComparison.OrdinalIgnoreCase))
                {
                    await WriteAsync(stream, 204, "");
                    return;
                }
                if (!method.Equals("POST", StringComparison.OrdinalIgnoreCase)
                    || !path.StartsWith("/fray-stage-export", StringComparison.OrdinalIgnoreCase))
                {
                    await WriteAsync(stream, 404, "{\"ok\":false,\"error\":\"not found\"}");
                    return;
                }

                var length = ContentLength(headerText);
                var body = length > 0 ? await ReadBodyAsync(stream, length) : "";
                string? folder = null;
                try
                {
                    using var doc = JsonDocument.Parse(string.IsNullOrWhiteSpace(body) ? "{}" : body);
                    if (doc.RootElement.TryGetProperty("stageFolder", out var prop))
                        folder = prop.GetString();
                }
                catch
                {
                    await WriteAsync(stream, 400, "{\"ok\":false,\"error\":\"expected JSON\"}");
                    return;
                }
                if (string.IsNullOrWhiteSpace(folder))
                {
                    await WriteAsync(stream, 400, "{\"ok\":false,\"error\":\"stageFolder is required\"}");
                    return;
                }

                await Gate.WaitAsync();
                FrayStageExportService.ExportResult result;
                try
                {
                    result = await FrayStageExportService.ExportAsync(folder);
                }
                finally
                {
                    Gate.Release();
                }

                var payload = JsonSerializer.Serialize(new
                {
                    ok = result.Ok,
                    swf = result.Swf,
                    error = result.Ok ? "" : Trim(result.Log),
                });
                await WriteAsync(stream, result.Ok ? 200 : 500, payload);
            }
        }

        private static string Trim(string log)
        {
            if (string.IsNullOrEmpty(log))
                return "";
            const int max = 4000;
            return log.Length <= max ? log : log[^max..];
        }

        private static int ContentLength(string headers)
        {
            foreach (var line in headers.Split('\n'))
            {
                if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase)
                    && int.TryParse(line.Split(':')[1].Trim(), out var n))
                    return Math.Clamp(n, 0, 1_000_000);
            }
            return 0;
        }

        private static async Task<string?> ReadHeadersAsync(NetworkStream stream)
        {
            var buffer = new MemoryStream();
            var one = new byte[1];
            while (buffer.Length < 65536)
            {
                var n = await stream.ReadAsync(one.AsMemory(0, 1));
                if (n == 0)
                    break;
                buffer.WriteByte(one[0]);
                if (buffer.Length >= 4)
                {
                    var tail = buffer.ToArray();
                    var len = tail.Length;
                    if (tail[len - 4] == '\r' && tail[len - 3] == '\n' && tail[len - 2] == '\r' && tail[len - 1] == '\n')
                        return Encoding.ASCII.GetString(tail);
                }
            }
            return null;
        }

        private static async Task<string> ReadBodyAsync(NetworkStream stream, int length)
        {
            var data = new byte[length];
            var got = 0;
            while (got < length)
            {
                var n = await stream.ReadAsync(data.AsMemory(got, length - got));
                if (n == 0)
                    break;
                got += n;
            }
            return Encoding.UTF8.GetString(data, 0, got);
        }

        private static async Task WriteAsync(NetworkStream stream, int status, string body)
        {
            var reason = status switch
            {
                200 => "OK",
                204 => "No Content",
                400 => "Bad Request",
                404 => "Not Found",
                _ => "Error",
            };
            var bytes = Encoding.UTF8.GetBytes(body);
            var head = "HTTP/1.1 " + status + " " + reason + "\r\n"
                       + "Access-Control-Allow-Origin: *\r\n"
                       + "Access-Control-Allow-Methods: POST, OPTIONS\r\n"
                       + "Access-Control-Allow-Headers: *\r\n"
                       + "Content-Type: application/json\r\n"
                       + "Content-Length: " + bytes.Length + "\r\n"
                       + "Connection: close\r\n\r\n";
            var headBytes = Encoding.ASCII.GetBytes(head);
            await stream.WriteAsync(headBytes);
            if (bytes.Length > 0)
                await stream.WriteAsync(bytes);
        }
    }
}

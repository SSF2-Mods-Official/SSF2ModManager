using System;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Shared pooled <see cref="HttpClient"/> for the application so callers reuse
    /// TLS sessions and sockets instead of opening/tearing down a client per request.
    /// </summary>
    public static class SharedHttp
    {
        public const string BrowserUserAgent =
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36";

        private static readonly SocketsHttpHandler Handler = new()
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli,
            MaxConnectionsPerServer = 16,
            EnableMultipleHttp2Connections = true,
            ConnectCallback = ConnectIpv4PreferredAsync
        };

        private static readonly SocketsHttpHandler DownloadHandler = new()
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
            AutomaticDecompression = DecompressionMethods.None,
            MaxConnectionsPerServer = 16,
            EnableMultipleHttp2Connections = true,
            ConnectCallback = ConnectIpv4PreferredAsync
        };

        /// <summary>
        /// Long-timeout shared client. Callers needing shorter per-call timeouts should
        /// pass a linked <see cref="CancellationTokenSource"/> or use the helper methods.
        /// </summary>
        public static HttpClient Client { get; } = CreateClient(Handler, AppInfo.UserAgent);

        /// <summary>
        /// Dedicated client for binary archive downloads (no compression overhead, multi-range friendly,
        /// browser UA so CDN filecache nodes do not tarpit non-browser User-Agents).
        /// </summary>
        public static HttpClient DownloadClient { get; } = CreateClient(DownloadHandler, BrowserUserAgent);

        private static HttpClient CreateClient(HttpMessageHandler handler, string userAgent)
        {
            var client = new HttpClient(handler, disposeHandler: false)
            {
                Timeout = TimeSpan.FromMinutes(30),
                DefaultRequestVersion = HttpVersion.Version20,
                DefaultVersionPolicy = HttpVersionPolicy.RequestVersionOrLower
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd(userAgent);
            return client;
        }

        /// <summary>
        /// Prefers IPv4 addresses before falling back to IPv6. Some CDN hosts (notably GameBanana's
        /// <c>files.gamebanana.com</c> / <c>filecache*</c> nodes) advertise AAAA records that stall or
        /// time out on IPv6, adding 10-20s of connection delay per request under default dual-stack order.
        /// </summary>
        private static async ValueTask<Stream> ConnectIpv4PreferredAsync(
            SocketsHttpConnectionContext context,
            CancellationToken cancellationToken)
        {
            var addresses = await Dns.GetHostAddressesAsync(context.DnsEndPoint.Host, cancellationToken).ConfigureAwait(false);
            var ordered = addresses
                .OrderBy(a => a.AddressFamily == AddressFamily.InterNetwork ? 0 : 1)
                .ToArray();

            Exception? lastError = null;
            foreach (var ip in ordered)
            {
                var socket = new Socket(ip.AddressFamily, SocketType.Stream, ProtocolType.Tcp)
                {
                    NoDelay = true
                };
                try
                {
                    using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    connectCts.CancelAfter(TimeSpan.FromSeconds(8));
                    await socket.ConnectAsync(ip, context.DnsEndPoint.Port, connectCts.Token).ConfigureAwait(false);
                    return new NetworkStream(socket, ownsSocket: true);
                }
                catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
                {
                    socket.Dispose();
                    lastError = ex;
                }
                catch
                {
                    socket.Dispose();
                    throw;
                }
            }

            if (lastError is OperationCanceledException && !cancellationToken.IsCancellationRequested)
                throw new TimeoutException($"Timed out connecting to {context.DnsEndPoint.Host}:{context.DnsEndPoint.Port}.", lastError);

            throw lastError ?? new SocketException((int)SocketError.HostNotFound);
        }

        public static async Task<string> GetStringAsync(
            string url,
            TimeSpan? timeout = null,
            CancellationToken cancellationToken = default)
        {
            using var cts = CreateTimeoutCts(timeout, cancellationToken);
            return await Client.GetStringAsync(url, cts.Token).ConfigureAwait(false);
        }

        public static async Task<byte[]> GetByteArrayAsync(
            string url,
            TimeSpan? timeout = null,
            CancellationToken cancellationToken = default)
        {
            using var cts = CreateTimeoutCts(timeout, cancellationToken);
            return await Client.GetByteArrayAsync(url, cts.Token).ConfigureAwait(false);
        }

        public static HttpRequestMessage CreateGitHubRequest(
            HttpMethod method,
            string url,
            string accept = "application/vnd.github+json",
            string? bearerToken = null)
        {
            var req = new HttpRequestMessage(method, url);
            req.Headers.UserAgent.ParseAdd(AppInfo.UserAgent);
            if (!string.IsNullOrWhiteSpace(accept))
                req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(accept));
            if (!string.IsNullOrWhiteSpace(bearerToken))
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearerToken);
            return req;
        }

        public static async Task DownloadToFileAsync(
            string url,
            string destinationPath,
            TimeSpan? timeout = null,
            CancellationToken cancellationToken = default)
        {
            using var cts = CreateTimeoutCts(timeout, cancellationToken);
            using var response = await Client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cts.Token).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();
            var dir = Path.GetDirectoryName(destinationPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            await using var stream = await response.Content.ReadAsStreamAsync(cts.Token).ConfigureAwait(false);
            await using var file = File.Create(destinationPath);
            await stream.CopyToAsync(file, cts.Token).ConfigureAwait(false);
        }

        private static CancellationTokenSource CreateTimeoutCts(TimeSpan? timeout, CancellationToken ct)
        {
            var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            if (timeout is { } t && t > TimeSpan.Zero)
                cts.CancelAfter(t);
            return cts;
        }
    }
}

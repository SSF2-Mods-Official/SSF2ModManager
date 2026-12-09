using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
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
        private static readonly SocketsHttpHandler Handler = new()
        {
            PooledConnectionLifetime = TimeSpan.FromMinutes(5),
            PooledConnectionIdleTimeout = TimeSpan.FromMinutes(2),
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate | DecompressionMethods.Brotli,
            MaxConnectionsPerServer = 16
        };

        /// <summary>
        /// Long-timeout shared client. Callers needing shorter per-call timeouts should
        /// pass a linked <see cref="CancellationTokenSource"/> or use the helper methods.
        /// </summary>
        public static HttpClient Client { get; } = CreateClient();

        private static HttpClient CreateClient()
        {
            var client = new HttpClient(Handler, disposeHandler: false)
            {
                Timeout = TimeSpan.FromMinutes(30)
            };
            client.DefaultRequestHeaders.UserAgent.ParseAdd(AppInfo.UserAgent);
            return client;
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

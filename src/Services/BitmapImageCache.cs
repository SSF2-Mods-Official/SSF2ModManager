using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media.Imaging;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Shared WPF thumbnail decode cache (frozen <see cref="BitmapImage"/>, size-capped).
    /// Keyed by normalized path + decodePixelWidth so small thumbnails never poison large previews.
    /// </summary>
    public static class BitmapImageCache
    {
        public const int DefaultMaxEntries = 200;

        private readonly record struct CacheEntry(BitmapImage Image, LinkedListNode<string> Node);

        private static readonly object Gate = new();
        private static readonly LinkedList<string> Order = new();
        private static readonly Dictionary<string, CacheEntry> Entries = new(StringComparer.OrdinalIgnoreCase);
        private static int _maxEntries = DefaultMaxEntries;

        public static int MaxEntries
        {
            get => _maxEntries;
            set => _maxEntries = Math.Max(16, value);
        }

        public static BitmapImage? GetUri(string uri, int? decodePixelWidth = null)
        {
            if (string.IsNullOrWhiteSpace(uri))
                return null;
            return GetCore(uri.Trim(), decodePixelWidth, isFile: false);
        }

        public static BitmapImage? GetFile(string path, int? decodePixelWidth = null)
        {
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                return null;
            var full = Path.GetFullPath(path);
            return GetCore(full, decodePixelWidth, isFile: true);
        }

        public static void InvalidateFile(string? path)
        {
            if (string.IsNullOrWhiteSpace(path))
                return;
            string prefix;
            try { prefix = Path.GetFullPath(path) + "|"; }
            catch { return; }
            lock (Gate)
            {
                var toRemove = new List<string>();
                foreach (var key in Entries.Keys)
                {
                    if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        toRemove.Add(key);
                }
                foreach (var key in toRemove)
                {
                    if (Entries.TryGetValue(key, out var entry))
                    {
                        if (entry.Node.List == Order)
                            Order.Remove(entry.Node);
                        Entries.Remove(key);
                    }
                }
            }
        }

        private static string CacheKey(string source, int? decodePixelWidth) =>
            $"{source}|{decodePixelWidth ?? 0}";

        private static BitmapImage? GetCore(string source, int? decodePixelWidth, bool isFile)
        {
            var cacheKey = CacheKey(source, decodePixelWidth);
            if (isFile)
            {
                lock (Gate)
                {
                    if (Entries.TryGetValue(cacheKey, out var hit))
                    {
                        TouchLocked(hit.Node);
                        return hit.Image;
                    }
                }
            }

            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                if (decodePixelWidth is > 0)
                    bmp.DecodePixelWidth = decodePixelWidth.Value;
                bmp.UriSource = new Uri(source, UriKind.Absolute);
                if (isFile)
                {
                    // Local files: decode now and freeze for the shared cache.
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    bmp.Freeze();
                    lock (Gate)
                    {
                        if (Entries.TryGetValue(cacheKey, out var existing))
                        {
                            TouchLocked(existing.Node);
                            return existing.Image;
                        }
                        var node = Order.AddLast(cacheKey);
                        Entries[cacheKey] = new CacheEntry(bmp, node);
                        while (Order.Count > _maxEntries)
                        {
                            var oldNode = Order.First!;
                            Order.RemoveFirst();
                            Entries.Remove(oldNode.Value);
                        }
                    }
                    return bmp;
                }

                // Remote thumbs: OnDemand so WPF downloads when the Image shows.
                // Do not freeze or share — a frozen empty remote bitmap stays blank.
                bmp.CacheOption = BitmapCacheOption.OnDemand;
                bmp.EndInit();
                return bmp;
            }
            catch
            {
                return null;
            }
        }

        private static void TouchLocked(LinkedListNode<string> node)
        {
            if (node.List == Order && Order.Last != node)
            {
                Order.Remove(node);
                Order.AddLast(node);
            }
        }
    }
}

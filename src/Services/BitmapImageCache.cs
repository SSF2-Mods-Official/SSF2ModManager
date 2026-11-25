using System.Collections.Generic;
using System.IO;
using System.Windows.Media.Imaging;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Shared WPF thumbnail decode cache (frozen <see cref="BitmapImage"/>, size-capped).
    /// </summary>
    public static class BitmapImageCache
    {
        public const int DefaultMaxEntries = 200;

        private static readonly object Gate = new();
        private static readonly LinkedList<string> Order = new();
        private static readonly Dictionary<string, BitmapImage> Entries = new(StringComparer.OrdinalIgnoreCase);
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

        private static BitmapImage? GetCore(string key, int? decodePixelWidth, bool isFile)
        {
            lock (Gate)
            {
                if (Entries.TryGetValue(key, out var hit))
                {
                    Touch(key);
                    return hit;
                }
            }

            try
            {
                var bmp = new BitmapImage();
                bmp.BeginInit();
                bmp.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                if (decodePixelWidth is > 0)
                    bmp.DecodePixelWidth = decodePixelWidth.Value;
                bmp.UriSource = new Uri(key, UriKind.Absolute);
                if (isFile)
                {
                    // Local files: decode now and freeze for the shared cache.
                    bmp.CacheOption = BitmapCacheOption.OnLoad;
                    bmp.EndInit();
                    bmp.Freeze();
                    lock (Gate)
                    {
                        if (Entries.TryGetValue(key, out var existing))
                            return existing;
                        Entries[key] = bmp;
                        Order.AddLast(key);
                        while (Order.Count > _maxEntries)
                        {
                            var old = Order.First!.Value;
                            Order.RemoveFirst();
                            Entries.Remove(old);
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

        private static void Touch(string key)
        {
            for (var node = Order.First; node != null; node = node.Next)
            {
                if (!string.Equals(node.Value, key, StringComparison.OrdinalIgnoreCase))
                    continue;
                Order.Remove(node);
                Order.AddLast(key);
                break;
            }
        }
    }
}
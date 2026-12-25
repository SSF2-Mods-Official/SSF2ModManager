using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Merges default-package <c>SSF2Event</c> (DoABC2 from the v09b stub SWF) into a
    /// 0.9b character SWF so timeline Multinames resolve in the character domain.
    /// Engine-domain inject alone does not stop #1065.
    /// </summary>
    public static class SwfNineBSsf2Event
    {
        public const string MarkerFileName = ".ssf2event-merged";

        /// <summary>True when the SWF likely has bare timeline SSF2Event use.</summary>
        public static bool MayNeed(string swfPath)
        {
            if (string.IsNullOrWhiteSpace(swfPath) || !File.Exists(swfPath))
                return false;
            try
            {
                var bytes = File.ReadAllBytes(swfPath);
                // Compressed CWS: crude ASCII scan misses; decompress lightly when small header.
                if (bytes.Length >= 8 && bytes[0] == (byte)'C' && bytes[1] == (byte)'W' && bytes[2] == (byte)'S')
                {
                    try
                    {
                        using var ms = new MemoryStream(bytes, 8, bytes.Length - 8);
                        using var z = new ZLibStream(ms, CompressionMode.Decompress);
                        using var outMs = new MemoryStream();
                        z.CopyTo(outMs);
                        bytes = outMs.ToArray();
                    }
                    catch
                    {
                        // fall through to raw scan
                    }
                }
                return bytes.AsSpan().IndexOf("ssf2api.core"u8) >= 0
                    && bytes.AsSpan().IndexOf("SSF2Event"u8) >= 0;
            }
            catch
            {
                return false;
            }
        }

        public static bool IsMerged(string swfPath)
        {
            if (string.IsNullOrWhiteSpace(swfPath))
                return false;
            var dir = Path.GetDirectoryName(swfPath);
            if (string.IsNullOrEmpty(dir))
                return false;
            return File.Exists(Path.Combine(dir, MarkerFileName));
        }

        /// <summary>
        /// Inserts DoABC2 tags from <paramref name="stubSwfPath"/> into <paramref name="swfPath"/>
        /// before End. Idempotent via marker file next to the fighter SWF.
        /// Stub ABC ships with lazy init (flags=1); that never registers classes without a
        /// SymbolClass, so tags are forced eager (flags=0) before insert / on repair.
        /// </summary>
        public static bool MergeStubIntoFile(string swfPath, string stubSwfPath)
        {
            if (string.IsNullOrWhiteSpace(swfPath) || !File.Exists(swfPath))
                return false;
            if (string.IsNullOrWhiteSpace(stubSwfPath) || !File.Exists(stubSwfPath))
                return false;

            // Already merged: clear lazy on any stub ABC still flagged (older merges).
            if (IsMerged(swfPath))
                return ClearLazySsf2EventAbc(swfPath);

            if (!MayNeed(swfPath))
                return false;

            var (sig0, ver, body) = ReadSwf(swfPath);
            var abcTags = ExtractAbcTags(ReadSwf(stubSwfPath).Item3);
            if (abcTags.Count == 0)
                return false;

            if (body.AsSpan().IndexOf("com.mcleodgaming.ssf2api.core"u8) >= 0
                && body.AsSpan().IndexOf("SSF2API"u8) >= 0)
            {
                // SWF already defines packaged com.mcleodgaming.ssf2api.core.SSF2API;
                // merging default-package SSF2API before ShowFrame causes AVM2 Multiname #1065 collision.
                DeleteMergeFiles(Path.GetDirectoryName(swfPath));
                return false;
            }

            var insertAt = FindFirstShowFrameOffset(body);
            if (insertAt < 0)
                insertAt = FindEndTagOffset(body);
            if (insertAt < 0)
                return false;

            var dir = Path.GetDirectoryName(swfPath)!;
            if (body.AsSpan().IndexOf("StubMain"u8) >= 0)
            {
                DeleteMergeFiles(dir);
                return ClearLazySsf2EventAbc(swfPath);
            }

            var merged = new byte[insertAt + abcTags.Sum(t => t.Length) + (body.Length - insertAt)];
            Buffer.BlockCopy(body, 0, merged, 0, insertAt);
            var at = insertAt;
            foreach (var tag in abcTags)
            {
                Buffer.BlockCopy(tag, 0, merged, at, tag.Length);
                at += tag.Length;
            }
            Buffer.BlockCopy(body, insertAt, merged, at, body.Length - insertAt);
            if (sig0 == (byte)'C')
                WriteCws(swfPath, ver, merged);
            else
                WriteFws(swfPath, ver, merged);
            DeleteMergeFiles(dir);
            return true;
        }

        /// <summary>The character folder does not keep the merge marker or the pre-merge backup.</summary>
        public static void DeleteMergeFiles(string? dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir))
                return;
            try
            {
                var marker = Path.Combine(dir, MarkerFileName);
                if (File.Exists(marker))
                    File.Delete(marker);
            }
            catch { /* locked */ }
            try
            {
                foreach (var bak in Directory.GetFiles(dir, "*.bak-pre-ssf2event", SearchOption.TopDirectoryOnly))
                    File.Delete(bak);
            }
            catch { /* locked */ }
        }

        /// <summary>
        /// Clears kDoAbcLazyInitializeFlag on DoABC2 tags that define SSF2Event, and relocates
        /// any merged stub DoABC tag sitting after the first ShowFrame so Flash actually runs it.
        /// </summary>
        public static bool ClearLazySsf2EventAbc(string swfPath)
        {
            if (string.IsNullOrWhiteSpace(swfPath) || !File.Exists(swfPath))
                return false;
            var (sig0, ver, body) = ReadSwf(swfPath);
            var changed = false;
            var firstShowFrame = FindFirstShowFrameOffset(body);
            var postFrameStubs = new List<(int Start, int Len)>();
            foreach (var (type, start, totalLen) in EnumTags(body))
            {
                if (type != 82 || totalLen < 8)
                    continue;
                // Only the merged stub ABC (has StubMain). Do not touch the
                // character's own DoABC2 — that also contains packaged SSF2Event.
                var probe = Encoding.Latin1.GetString(body, start, totalLen);
                if (!probe.Contains("StubMain", StringComparison.Ordinal)
                    || !probe.Contains("SSF2Event", StringComparison.Ordinal))
                    continue;
                // header: short form 2 bytes, or long form 6 bytes
                var code = body[start] | (body[start + 1] << 8);
                var hdr = (code & 0x3F) == 0x3F ? 6 : 2;
                var flagsAt = start + hdr;
                var flags = body[flagsAt]
                    | (body[flagsAt + 1] << 8)
                    | (body[flagsAt + 2] << 16)
                    | (body[flagsAt + 3] << 24);
                if ((flags & 1) != 0)
                {
                    body[flagsAt] = (byte)(body[flagsAt] & ~1);
                    changed = true;
                }
                if (firstShowFrame >= 0 && start > firstShowFrame)
                {
                    postFrameStubs.Add((start, totalLen));
                    changed = true;
                }
            }
            if (!changed)
                return false;
            if (postFrameStubs.Count > 0 && firstShowFrame >= 0)
            {
                using var ms = new MemoryStream(body.Length);
                ms.Write(body, 0, firstShowFrame);
                foreach (var (s, l) in postFrameStubs)
                    ms.Write(body, s, l);
                var cursor = firstShowFrame;
                foreach (var (s, l) in postFrameStubs)
                {
                    if (s > cursor)
                        ms.Write(body, cursor, s - cursor);
                    cursor = s + l;
                }
                if (cursor < body.Length)
                    ms.Write(body, cursor, body.Length - cursor);
                body = ms.ToArray();
            }
            if (sig0 == (byte)'C')
                WriteCws(swfPath, ver, body);
            else
                WriteFws(swfPath, ver, body);
            DeleteMergeFiles(Path.GetDirectoryName(swfPath));
            return true;
        }

        public static async Task<bool> ApplyInFileAsync(
            string swfPath,
            string? stubSwfPath = null,
            CancellationToken cancellationToken = default)
        {
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();
            stubSwfPath ??= ResolveStubPath();
            if (stubSwfPath == null)
                return false;
            return MergeStubIntoFile(swfPath, stubSwfPath);
        }

        public static string? ResolveStubPath()
        {
            var shell = ShellWorkspaceService.FindShellFolder();
            if (!string.IsNullOrEmpty(shell))
            {
                var p = Path.Combine(shell, "data", "ssf2mm", "ssf2event_stub.swf");
                if (File.Exists(p))
                    return p;
                p = Path.GetFullPath(Path.Combine(shell, "..", "ssf2mm-src", "mods", "v09b", "assets", "ssf2event_stub.swf"));
                if (File.Exists(p))
                    return p;
                p = Path.Combine(shell, "ssf2mm-src", "mods", "v09b", "assets", "ssf2event_stub.swf");
                if (File.Exists(p))
                    return p;
            }
            return null;
        }

        private static (byte Sig0, byte Ver, byte[] Body) ReadSwf(string path)
        {
            var raw = File.ReadAllBytes(path);
            if (raw.Length < 8)
                throw new InvalidDataException("SWF too small");
            var ver = raw[3];
            byte[] body;
            if (raw[0] == (byte)'C' && raw[1] == (byte)'W' && raw[2] == (byte)'S')
            {
                using var ms = new MemoryStream(raw, 8, raw.Length - 8);
                using var z = new ZLibStream(ms, CompressionMode.Decompress);
                using var outMs = new MemoryStream();
                z.CopyTo(outMs);
                body = outMs.ToArray();
            }
            else if (raw[0] == (byte)'F' && raw[1] == (byte)'W' && raw[2] == (byte)'S')
            {
                body = new byte[raw.Length - 8];
                Buffer.BlockCopy(raw, 8, body, 0, body.Length);
            }
            else
                throw new InvalidDataException("Not a SWF");
            return (raw[0], ver, body);
        }

        private static List<byte[]> ExtractAbcTags(byte[] body)
        {
            var list = new List<byte[]>();
            foreach (var (type, start, totalLen) in EnumTags(body))
            {
                if (type is 72 or 82)
                {
                    var tag = new byte[totalLen];
                    Buffer.BlockCopy(body, start, tag, 0, totalLen);
                    // DoABC2: force eager init so classes register without SymbolClass.
                    if (type == 82 && tag.Length >= 8)
                    {
                        var code = tag[0] | (tag[1] << 8);
                        var hdr = (code & 0x3F) == 0x3F ? 6 : 2;
                        if (hdr + 4 <= tag.Length)
                            tag[hdr] = (byte)(tag[hdr] & ~1);
                    }
                    list.Add(tag);
                }
            }
            return list;
        }

        private static int FindFirstShowFrameOffset(byte[] body)
        {
            foreach (var (type, start, _) in EnumTags(body))
            {
                if (type == 1)
                    return start;
            }
            return -1;
        }

        private static int FindEndTagOffset(byte[] body)
        {
            foreach (var (type, start, _) in EnumTags(body))
            {
                if (type == 0)
                    return start;
            }
            return -1;
        }

        private static IEnumerable<(int Type, int Start, int TotalLen)> EnumTags(byte[] body)
        {
            var pos = 0;
            var nbits = body[pos] >> 3;
            var bits = 5 + nbits * 4;
            pos += (bits + 7) / 8;
            pos += 4;
            while (pos + 2 <= body.Length)
            {
                var code = body[pos] | (body[pos + 1] << 8);
                var type = code >> 6;
                var length = code & 0x3F;
                var header = 2;
                if (length == 0x3F)
                {
                    if (pos + 6 > body.Length)
                        yield break;
                    length = body[pos + 2]
                        | (body[pos + 3] << 8)
                        | (body[pos + 4] << 16)
                        | (body[pos + 5] << 24);
                    header = 6;
                }
                if (length < 0 || pos + header + length > body.Length)
                    yield break;
                yield return (type, pos, header + length);
                pos += header + length;
                if (type == 0)
                    yield break;
            }
        }

        private static void WriteFws(string path, byte ver, byte[] body)
        {
            using var fs = File.Create(path);
            fs.WriteByte((byte)'F');
            fs.WriteByte((byte)'W');
            fs.WriteByte((byte)'S');
            fs.WriteByte(ver);
            var total = 8 + body.Length;
            fs.WriteByte((byte)total);
            fs.WriteByte((byte)(total >> 8));
            fs.WriteByte((byte)(total >> 16));
            fs.WriteByte((byte)(total >> 24));
            fs.Write(body, 0, body.Length);
        }

        private static void WriteCws(string path, byte ver, byte[] body)
        {
            using var comp = new MemoryStream();
            using (var z = new ZLibStream(comp, CompressionLevel.Fastest, leaveOpen: true))
                z.Write(body, 0, body.Length);
            var compressed = comp.ToArray();
            using var fs = File.Create(path);
            fs.WriteByte((byte)'C');
            fs.WriteByte((byte)'W');
            fs.WriteByte((byte)'S');
            fs.WriteByte(ver);
            var total = 8 + body.Length;
            fs.WriteByte((byte)total);
            fs.WriteByte((byte)(total >> 8));
            fs.WriteByte((byte)(total >> 16));
            fs.WriteByte((byte)(total >> 24));
            fs.Write(compressed, 0, compressed.Length);
        }
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Reads and materializes Alternate Voices Plus <c>VPP1</c> tag-deduplicated archives
    /// (<c>voices.vpp</c>) directly in-process without running <c>Extract Voices Plus.exe</c>.
    /// </summary>
    public static class VoicesPlusVppArchive
    {
        private static readonly byte[] Magic = Encoding.ASCII.GetBytes("VPP1");

        public enum PackageKind : byte
        {
            Raw = 0,
            SsfCws = 1,
            SsfFws = 2,
            SwfCws = 3,
            SwfFws = 4
        }

        public readonly record struct SwfTag(ushort Type, bool ForceLongHeader, byte[] Payload);

        public sealed class VppEntry
        {
            public string RelativePath { get; init; } = "";
            public PackageKind Kind { get; init; }
            public byte[]? RawBytes { get; init; }
            public byte SwfVersion { get; init; }
            public byte[]? HeaderMid { get; init; }
            public int[]? TagRefs { get; init; }
        }

        public sealed class VppArchiveData
        {
            public SwfTag[] TagPool { get; init; } = Array.Empty<SwfTag>();
            public VppEntry[] Entries { get; init; } = Array.Empty<VppEntry>();
        }

        public static VppArchiveData Read(Stream vppStream)
        {
            if (vppStream == null)
                throw new ArgumentNullException(nameof(vppStream));

            var magic = new byte[4];
            ReadExactly(vppStream, magic);
            if (!magic.AsSpan().SequenceEqual(Magic))
                throw new InvalidDataException("Not a valid Voices Plus pack (expected VPP1 header).");

            using var gz = new GZipStream(vppStream, CompressionMode.Decompress, leaveOpen: true);
            using var reader = new BinaryReader(gz, Encoding.UTF8, leaveOpen: true);

            var tagCount = reader.ReadInt32();
            if (tagCount < 0)
                throw new InvalidDataException("Invalid VPP1 tag pool count.");
            var tagPool = new SwfTag[tagCount];
            for (var i = 0; i < tagCount; i++)
            {
                var type = reader.ReadUInt16();
                var forceLong = reader.ReadBoolean();
                var payloadLen = reader.ReadInt32();
                if (payloadLen < 0)
                    throw new InvalidDataException("Invalid VPP1 tag payload length.");
                var payload = payloadLen > 0 ? reader.ReadBytes(payloadLen) : Array.Empty<byte>();
                tagPool[i] = new SwfTag(type, forceLong, payload);
            }

            var entryCount = reader.ReadInt32();
            if (entryCount < 0)
                throw new InvalidDataException("Invalid VPP1 entry count.");
            var entries = new VppEntry[entryCount];
            for (var j = 0; j < entryCount; j++)
            {
                var relativePath = reader.ReadString();
                var kind = (PackageKind)reader.ReadByte();
                if (kind == PackageKind.Raw)
                {
                    var rawLen = reader.ReadInt32();
                    if (rawLen < 0)
                        throw new InvalidDataException("Invalid VPP1 raw entry length.");
                    var rawBytes = rawLen > 0 ? reader.ReadBytes(rawLen) : Array.Empty<byte>();
                    entries[j] = new VppEntry
                    {
                        RelativePath = relativePath,
                        Kind = kind,
                        RawBytes = rawBytes
                    };
                }
                else
                {
                    var swfVersion = reader.ReadByte();
                    var headerMidLen = reader.ReadInt32();
                    if (headerMidLen < 0)
                        throw new InvalidDataException("Invalid VPP1 SWF header length.");
                    var headerMid = headerMidLen > 0 ? reader.ReadBytes(headerMidLen) : Array.Empty<byte>();
                    var tagRefCount = reader.ReadInt32();
                    if (tagRefCount < 0)
                        throw new InvalidDataException("Invalid VPP1 tag reference count.");
                    var tagRefs = new int[tagRefCount];
                    for (var k = 0; k < tagRefCount; k++)
                        tagRefs[k] = reader.ReadInt32();

                    entries[j] = new VppEntry
                    {
                        RelativePath = relativePath,
                        Kind = kind,
                        SwfVersion = swfVersion,
                        HeaderMid = headerMid,
                        TagRefs = tagRefs
                    };
                }
            }

            return new VppArchiveData
            {
                TagPool = tagPool,
                Entries = entries
            };
        }

        public static byte[] MaterializeEntry(VppEntry entry, SwfTag[] tagPool)
        {
            if (entry == null)
                throw new ArgumentNullException(nameof(entry));
            if (entry.Kind == PackageKind.Raw)
                return entry.RawBytes ?? Array.Empty<byte>();

            var fws = BuildFws(entry.SwfVersion, entry.HeaderMid ?? Array.Empty<byte>(), entry.TagRefs ?? Array.Empty<int>(), tagPool);
            if (entry.Kind == PackageKind.SwfFws)
                return fws;

            var swf = fws;
            if (entry.Kind == PackageKind.SsfCws || entry.Kind == PackageKind.SwfCws)
            {
                var compressedBody = ZlibCompress(fws.AsSpan(8));
                swf = new byte[8 + compressedBody.Length];
                swf[0] = (byte)'C';
                swf[1] = (byte)'W';
                swf[2] = (byte)'S';
                swf[3] = fws[3];
                WriteLe(swf, 4, fws.Length);
                Buffer.BlockCopy(compressedBody, 0, swf, 8, compressedBody.Length);
                if (entry.Kind == PackageKind.SwfCws)
                    return swf;
            }

            var ssfInner = new byte[8 + swf.Length];
            WriteBe(ssfInner, 0, swf.Length);
            WriteBe(ssfInner, 4, 0);
            Buffer.BlockCopy(swf, 0, ssfInner, 8, swf.Length);
            return ZlibCompress(ssfInner);
        }

        public static void Write(Stream output, IReadOnlyList<SwfTag> tagPool, IReadOnlyList<VppEntry> entries)
        {
            output.Write(Magic, 0, Magic.Length);
            using var gz = new GZipStream(output, CompressionLevel.Optimal, leaveOpen: true);
            using var writer = new BinaryWriter(gz, Encoding.UTF8, leaveOpen: true);

            writer.Write(tagPool.Count);
            for (var i = 0; i < tagPool.Count; i++)
            {
                var tag = tagPool[i];
                writer.Write(tag.Type);
                writer.Write(tag.ForceLongHeader);
                writer.Write(tag.Payload.Length);
                if (tag.Payload.Length > 0)
                    writer.Write(tag.Payload);
            }

            writer.Write(entries.Count);
            for (var j = 0; j < entries.Count; j++)
            {
                var entry = entries[j];
                writer.Write(entry.RelativePath);
                writer.Write((byte)entry.Kind);
                if (entry.Kind == PackageKind.Raw)
                {
                    var raw = entry.RawBytes ?? Array.Empty<byte>();
                    writer.Write(raw.Length);
                    if (raw.Length > 0)
                        writer.Write(raw);
                }
                else
                {
                    var headerMid = entry.HeaderMid ?? Array.Empty<byte>();
                    var tagRefs = entry.TagRefs ?? Array.Empty<int>();
                    writer.Write(entry.SwfVersion);
                    writer.Write(headerMid.Length);
                    if (headerMid.Length > 0)
                        writer.Write(headerMid);
                    writer.Write(tagRefs.Length);
                    for (var k = 0; k < tagRefs.Length; k++)
                        writer.Write(tagRefs[k]);
                }
            }
        }

        private static byte[] BuildFws(byte swfVersion, byte[] headerMid, int[] tagRefs, SwfTag[] tagPool)
        {
            using var ms = new MemoryStream();
            ms.WriteByte((byte)'F');
            ms.WriteByte((byte)'W');
            ms.WriteByte((byte)'S');
            ms.WriteByte(swfVersion);
            ms.Write(new byte[4], 0, 4);
            if (headerMid.Length > 0)
                ms.Write(headerMid, 0, headerMid.Length);

            for (var i = 0; i < tagRefs.Length; i++)
            {
                var tag = tagPool[tagRefs[i]];
                var len = tag.Payload.Length;
                if (tag.ForceLongHeader || len >= 63)
                {
                    var codeAndLen = (tag.Type << 6) | 0x3F;
                    ms.WriteByte((byte)(codeAndLen & 0xFF));
                    ms.WriteByte((byte)((codeAndLen >> 8) & 0xFF));
                    ms.WriteByte((byte)(len & 0xFF));
                    ms.WriteByte((byte)((len >> 8) & 0xFF));
                    ms.WriteByte((byte)((len >> 16) & 0xFF));
                    ms.WriteByte((byte)((len >> 24) & 0xFF));
                }
                else
                {
                    var codeAndLen = (tag.Type << 6) | len;
                    ms.WriteByte((byte)(codeAndLen & 0xFF));
                    ms.WriteByte((byte)((codeAndLen >> 8) & 0xFF));
                }

                if (len > 0)
                    ms.Write(tag.Payload, 0, len);
            }

            ms.WriteByte(0);
            ms.WriteByte(0);

            var fws = ms.ToArray();
            WriteLe(fws, 4, fws.Length);
            return fws;
        }

        private static byte[] ZlibCompress(ReadOnlySpan<byte> data)
        {
            using var ms = new MemoryStream();
            using (var zlib = new ZLibStream(ms, CompressionLevel.Fastest, leaveOpen: true))
                zlib.Write(data);
            return ms.ToArray();
        }

        private static void ReadExactly(Stream stream, Span<byte> buffer)
        {
            var offset = 0;
            while (offset < buffer.Length)
            {
                var read = stream.Read(buffer[offset..]);
                if (read == 0)
                    throw new EndOfStreamException("Unexpected end of VPP1 stream.");
                offset += read;
            }
        }

        private static void WriteLe(byte[] buffer, int offset, int value)
        {
            buffer[offset] = (byte)value;
            buffer[offset + 1] = (byte)(value >> 8);
            buffer[offset + 2] = (byte)(value >> 16);
            buffer[offset + 3] = (byte)(value >> 24);
        }

        private static void WriteBe(byte[] buffer, int offset, int value)
        {
            buffer[offset] = (byte)(value >> 24);
            buffer[offset + 1] = (byte)(value >> 16);
            buffer[offset + 2] = (byte)(value >> 8);
            buffer[offset + 3] = (byte)value;
        }
    }
}

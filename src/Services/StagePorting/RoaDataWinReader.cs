using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Text;

namespace SSF2ModManager.Services.StagePorting
{
    /// <summary>
    /// Lightweight GameMaker Studio 2 <c>data.win</c> reader for extracting sprites,
    /// room layouts, sounds, and texture-atlas frames from a local Rivals of Aether install.
    /// </summary>
    public sealed class RoaDataWinReader : IDisposable
    {
        public sealed record TpagEntry(
            ushort SrcX, ushort SrcY, ushort SrcW, ushort SrcH,
            ushort TgtX, ushort TgtY, ushort TgtW, ushort TgtH,
            ushort BoundW, ushort BoundH, ushort TexId);

        public sealed record SpriteDef(
            int Index,
            string Name,
            int Width,
            int Height,
            int OriginX,
            int OriginY,
            uint[] TpagPtrs);

        public sealed record ObjDef(
            int Index,
            string Name,
            int SpriteIndex,
            int Depth);

        public sealed record RoomObjectInstance(
            int X,
            int Y,
            int ObjectIndex,
            string ObjectName,
            string SpriteName,
            int SpriteIndex,
            double ScaleX,
            double ScaleY,
            int Depth);

        public sealed record RoomDef(
            int Index,
            string Name,
            int Width,
            int Height,
            uint GameObjectsPtr);

        public sealed record SoundDef(
            int Index,
            string Name,
            uint Flags,
            string FileName,
            int AudioGroupId,
            int AudioId);

        private readonly FileStream _fs;
        private readonly BinaryReader _br;
        private readonly Dictionary<string, (long Offset, int Length)> _chunks = new(StringComparer.Ordinal);
        private readonly Dictionary<uint, string> _strCache = new();
        private readonly Dictionary<uint, TpagEntry> _tpagCache = new();
        private readonly Dictionary<int, (long PngOffset, int PngLength)> _txtrOffsets = new();
        private readonly Dictionary<int, Bitmap> _texCache = new();
        private readonly Dictionary<int, (long Offset, int Length)> _audoCache = new();
        private readonly Dictionary<int, Dictionary<int, (long Offset, int Length)>> _audioGroupCaches = new();
        private readonly string _roaDir;

        private Dictionary<string, SpriteDef>? _spritesByName;
        private List<SpriteDef>? _spritesByIndex;
        private List<ObjDef>? _objectsByIndex;
        private Dictionary<string, RoomDef>? _roomsByName;
        private Dictionary<string, SoundDef>? _soundsByName;

        public string InstallDirectory => _roaDir;

        public RoaDataWinReader(string dataWinPath)
        {
            if (!File.Exists(dataWinPath))
                throw new FileNotFoundException("Rivals of Aether data.win not found.", dataWinPath);
            _roaDir = Path.GetDirectoryName(dataWinPath) ?? "";
            _fs = new FileStream(dataWinPath, FileMode.Open, FileAccess.Read, FileShare.Read);
            _br = new BinaryReader(_fs, Encoding.UTF8, leaveOpen: true);
            ReadChunks();
        }

        public static string? FindRoaInstallDirectory(string? customWorkshopRoot = null)
        {
            var candidates = new List<string>();
            var ws = RoaWorkshopScanner.FindWorkshopRoot(customWorkshopRoot);
            if (!string.IsNullOrWhiteSpace(ws))
            {
                // .../steamapps/workshop/content/383980 -> .../steamapps/common/Rivals of Aether
                var contentDir = Path.GetDirectoryName(ws);
                var wsDir = contentDir != null ? Path.GetDirectoryName(contentDir) : null;
                var steamApps = wsDir != null ? Path.GetDirectoryName(wsDir) : null;
                if (!string.IsNullOrWhiteSpace(steamApps))
                    candidates.Add(Path.Combine(steamApps, "common", "Rivals of Aether"));
            }

            foreach (var root in new[]
            {
                @"C:\Program Files (x86)\Steam\steamapps\common\Rivals of Aether",
                @"C:\Program Files\Steam\steamapps\common\Rivals of Aether",
                @"D:\SteamLibrary\steamapps\common\Rivals of Aether",
                @"E:\SteamLibrary\steamapps\common\Rivals of Aether",
                @"F:\SteamLibrary\steamapps\common\Rivals of Aether"
            })
            {
                candidates.Add(root);
            }

            foreach (var dir in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
            {
                if (File.Exists(Path.Combine(dir, "data.win")))
                    return dir;
            }
            return null;
        }

        private void ReadChunks()
        {
            _fs.Position = 0;
            var magic = Encoding.ASCII.GetString(_br.ReadBytes(4));
            if (magic != "FORM")
                throw new InvalidDataException($"Invalid data.win FORM header: {magic}");
            var totalLen = _br.ReadUInt32();
            var end = Math.Min(_fs.Length, 8L + totalLen);
            while (_fs.Position + 8 <= end)
            {
                var name = Encoding.ASCII.GetString(_br.ReadBytes(4));
                var len = _br.ReadInt32();
                var off = _fs.Position;
                _chunks[name] = (off, len);
                _fs.Position = off + len;
            }
        }

        private string ReadGmString(uint ptr)
        {
            if (ptr == 0 || ptr >= _fs.Length)
                return "";
            if (_strCache.TryGetValue(ptr, out var cached))
                return cached;
            var save = _fs.Position;
            _fs.Position = ptr - 4;
            var slen = _br.ReadInt32();
            if (slen <= 0 || slen > 65536)
            {
                _fs.Position = save;
                return "";
            }
            var s = Encoding.UTF8.GetString(_br.ReadBytes(slen));
            _fs.Position = save;
            _strCache[ptr] = s;
            return s;
        }

        private uint[] ReadPointerTable(string chunkName)
        {
            if (!_chunks.TryGetValue(chunkName, out var c))
                return Array.Empty<uint>();
            _fs.Position = c.Offset;
            var count = _br.ReadInt32();
            if (count <= 0 || count > 200000)
                return Array.Empty<uint>();
            var ptrs = new uint[count];
            for (var i = 0; i < count; i++)
                ptrs[i] = _br.ReadUInt32();
            return ptrs;
        }

        private void EnsureSpritesLoaded()
        {
            if (_spritesByName != null)
                return;
            _spritesByName = new Dictionary<string, SpriteDef>(StringComparer.OrdinalIgnoreCase);
            _spritesByIndex = new List<SpriteDef>();
            var ptrs = ReadPointerTable("SPRT");
            for (var i = 0; i < ptrs.Length; i++)
            {
                _fs.Position = ptrs[i];
                var namePtr = _br.ReadUInt32();
                var w = _br.ReadInt32();
                var h = _br.ReadInt32();
                _fs.Position += 36; // left, right, bottom, top, trans, smooth, preload, bboxmode, sepMasks
                var ox = _br.ReadInt32();
                var oy = _br.ReadInt32();
                var marker = _br.ReadInt32();
                int tpagCount;
                if (marker == -1)
                {
                    _fs.Position += 16; // sprVer, sprType, playbackSpd, playbackType
                    tpagCount = _br.ReadInt32();
                }
                else
                {
                    tpagCount = marker;
                }
                if (tpagCount < 0 || tpagCount > 2048)
                    tpagCount = 0;
                var tpags = new uint[tpagCount];
                for (var t = 0; t < tpagCount; t++)
                    tpags[t] = _br.ReadUInt32();

                var name = ReadGmString(namePtr);
                var def = new SpriteDef(i, name, w, h, ox, oy, tpags);
                _spritesByIndex.Add(def);
                if (!string.IsNullOrEmpty(name))
                    _spritesByName.TryAdd(name, def);
            }
        }

        private void EnsureObjectsLoaded()
        {
            if (_objectsByIndex != null)
                return;
            _objectsByIndex = new List<ObjDef>();
            var ptrs = ReadPointerTable("OBJT");
            for (var i = 0; i < ptrs.Length; i++)
            {
                _fs.Position = ptrs[i];
                var namePtr = _br.ReadUInt32();
                var sprIdx = _br.ReadInt32();
                _fs.Position += 8; // visible, solid
                var depth = _br.ReadInt32();
                _objectsByIndex.Add(new ObjDef(i, ReadGmString(namePtr), sprIdx, depth));
            }
        }

        private void EnsureRoomsLoaded()
        {
            if (_roomsByName != null)
                return;
            _roomsByName = new Dictionary<string, RoomDef>(StringComparer.OrdinalIgnoreCase);
            var ptrs = ReadPointerTable("ROOM");
            for (var i = 0; i < ptrs.Length; i++)
            {
                _fs.Position = ptrs[i];
                var namePtr = _br.ReadUInt32();
                _br.ReadUInt32(); // caption
                var w = _br.ReadInt32();
                var h = _br.ReadInt32();
                _fs.Position += 32; // speed..views ptr (slots 4..11)
                var gameObjsPtr = _br.ReadUInt32(); // hdr[12]
                var name = ReadGmString(namePtr);
                if (!string.IsNullOrEmpty(name))
                    _roomsByName.TryAdd(name, new RoomDef(i, name, w, h, gameObjsPtr));
            }
        }

        private void EnsureTxtrOffsetsLoaded()
        {
            if (_txtrOffsets.Count > 0)
                return;
            var ptrs = ReadPointerTable("TXTR");
            for (var i = 0; i < ptrs.Length; i++)
            {
                _fs.Position = ptrs[i];
                _br.ReadUInt32(); // scaled
                var genFlag = _br.ReadUInt32();
                var dataPtr = genFlag > 1000 ? genFlag : _br.ReadUInt32();
                if (dataPtr == 0)
                {
                    var p3 = _br.ReadUInt32();
                    if (p3 > 1000) dataPtr = p3;
                }
                if (dataPtr > 0 && dataPtr < _fs.Length)
                    _txtrOffsets[i] = (dataPtr, (int)Math.Min(16 * 1024 * 1024, _fs.Length - dataPtr));
            }
        }

        private Bitmap GetTextureBitmap(int texId)
        {
            if (_texCache.TryGetValue(texId, out var existing))
                return existing;
            EnsureTxtrOffsetsLoaded();
            if (!_txtrOffsets.TryGetValue(texId, out var info))
                throw new KeyNotFoundException($"TXTR page {texId} not found in data.win.");

            _fs.Position = info.PngOffset;
            // Read PNG until IEND chunk so MemoryStream contains exact PNG
            using var ms = new MemoryStream();
            var hdr = _br.ReadBytes(8);
            ms.Write(hdr);
            while (_fs.Position + 8 <= _fs.Length)
            {
                var lenBytes = _br.ReadBytes(4);
                var typeBytes = _br.ReadBytes(4);
                var clen = (lenBytes[0] << 24) | (lenBytes[1] << 16) | (lenBytes[2] << 8) | lenBytes[3];
                ms.Write(lenBytes);
                ms.Write(typeBytes);
                if (clen > 0)
                    ms.Write(_br.ReadBytes(clen));
                ms.Write(_br.ReadBytes(4)); // CRC
                if (typeBytes[0] == 'I' && typeBytes[1] == 'E' && typeBytes[2] == 'N' && typeBytes[3] == 'D')
                    break;
            }
            ms.Position = 0;
            using var tmp = new Bitmap(ms);
            var bmp = new Bitmap(tmp.Width, tmp.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
                g.DrawImageUnscaled(tmp, 0, 0);
            _texCache[texId] = bmp;
            return bmp;
        }

        private TpagEntry ReadTpag(uint ptr)
        {
            if (_tpagCache.TryGetValue(ptr, out var cached))
                return cached;
            var save = _fs.Position;
            _fs.Position = ptr;
            var entry = new TpagEntry(
                _br.ReadUInt16(), _br.ReadUInt16(), _br.ReadUInt16(), _br.ReadUInt16(),
                _br.ReadUInt16(), _br.ReadUInt16(), _br.ReadUInt16(), _br.ReadUInt16(),
                _br.ReadUInt16(), _br.ReadUInt16(), _br.ReadUInt16());
            _fs.Position = save;
            _tpagCache[ptr] = entry;
            return entry;
        }

        public bool HasSprite(string spriteName)
        {
            EnsureSpritesLoaded();
            return _spritesByName!.ContainsKey(spriteName);
        }

        public SpriteDef? GetSpriteDef(string spriteName)
        {
            EnsureSpritesLoaded();
            return _spritesByName!.TryGetValue(spriteName, out var s) ? s : null;
        }

        public IEnumerable<string> FindSpritesByPrefix(string prefix)
        {
            EnsureSpritesLoaded();
            return _spritesByName!.Keys
                .Where(k => k.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                .OrderBy(k => k, StringComparer.OrdinalIgnoreCase);
        }

        public bool ExportSpriteStripPng(
            string spriteName,
            string outPngPath,
            out int frameCount,
            out int frameWidth,
            out int frameHeight,
            out int originX,
            out int originY,
            int maxFrames = 0)
        {
            frameCount = 0;
            frameWidth = 0;
            frameHeight = 0;
            originX = 0;
            originY = 0;
            var spr = GetSpriteDef(spriteName);
            if (spr == null || spr.TpagPtrs.Length == 0 || spr.Width <= 0 || spr.Height <= 0)
                return false;

            var count = maxFrames > 0 ? Math.Min(maxFrames, spr.TpagPtrs.Length) : spr.TpagPtrs.Length;
            frameCount = count;
            frameWidth = spr.Width;
            frameHeight = spr.Height;
            originX = spr.OriginX;
            originY = spr.OriginY;

            Directory.CreateDirectory(Path.GetDirectoryName(outPngPath)!);
            using var sheet = new Bitmap(spr.Width * count, spr.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(sheet))
            {
                g.Clear(Color.Transparent);
                for (var f = 0; f < count; f++)
                {
                    var tp = ReadTpag(spr.TpagPtrs[f]);
                    if (tp.SrcW == 0 || tp.SrcH == 0)
                        continue;
                    var tex = GetTextureBitmap(tp.TexId);
                    g.DrawImage(
                        tex,
                        new Rectangle(f * spr.Width + tp.TgtX, tp.TgtY, tp.TgtW, tp.TgtH),
                        new Rectangle(tp.SrcX, tp.SrcY, tp.SrcW, tp.SrcH),
                        GraphicsUnit.Pixel);
                }
            }
            sheet.Save(outPngPath, ImageFormat.Png);
            return true;
        }

        public bool ExportSpriteFramePng(string spriteName, int frameIndex, string outPngPath)
        {
            var spr = GetSpriteDef(spriteName);
            if (spr == null || frameIndex < 0 || frameIndex >= spr.TpagPtrs.Length)
                return false;
            var tp = ReadTpag(spr.TpagPtrs[frameIndex]);
            if (tp.SrcW == 0 || tp.SrcH == 0)
                return false;
            var tex = GetTextureBitmap(tp.TexId);
            Directory.CreateDirectory(Path.GetDirectoryName(outPngPath)!);
            using var frameBmp = new Bitmap(spr.Width, spr.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(frameBmp))
            {
                g.Clear(Color.Transparent);
                g.DrawImage(
                    tex,
                    new Rectangle(tp.TgtX, tp.TgtY, tp.TgtW, tp.TgtH),
                    new Rectangle(tp.SrcX, tp.SrcY, tp.SrcW, tp.SrcH),
                    GraphicsUnit.Pixel);
            }
            frameBmp.Save(outPngPath, ImageFormat.Png);
            return true;
        }

        public RoomDef? GetRoom(string roomName)
        {
            EnsureRoomsLoaded();
            return _roomsByName!.TryGetValue(roomName, out var r) ? r : null;
        }

        public List<RoomObjectInstance> ReadRoomObjects(string roomName)
        {
            var list = new List<RoomObjectInstance>();
            var room = GetRoom(roomName);
            if (room == null || room.GameObjectsPtr == 0)
                return list;
            EnsureObjectsLoaded();
            EnsureSpritesLoaded();

            _fs.Position = room.GameObjectsPtr;
            var cnt = _br.ReadInt32();
            if (cnt <= 0 || cnt > 4096)
                return list;
            var ptrs = new uint[cnt];
            for (var i = 0; i < cnt; i++)
                ptrs[i] = _br.ReadUInt32();

            foreach (var gp in ptrs)
            {
                _fs.Position = gp;
                var x = _br.ReadInt32();
                var y = _br.ReadInt32();
                var objIdx = _br.ReadInt32();
                _br.ReadInt32(); // instanceId
                _br.ReadInt32(); // creationCode
                var sx = _br.ReadSingle();
                var sy = _br.ReadSingle();
                var obj = objIdx >= 0 && objIdx < _objectsByIndex!.Count ? _objectsByIndex[objIdx] : null;
                var sprName = obj != null && obj.SpriteIndex >= 0 && obj.SpriteIndex < _spritesByIndex!.Count
                    ? _spritesByIndex[obj.SpriteIndex].Name
                    : "";
                list.Add(new RoomObjectInstance(
                    x, y, objIdx,
                    obj?.Name ?? "",
                    sprName,
                    obj?.SpriteIndex ?? -1,
                    sx, sy,
                    obj?.Depth ?? 0));
            }
            return list;
        }

        private void EnsureSoundsLoaded()
        {
            if (_soundsByName != null)
                return;
            _soundsByName = new Dictionary<string, SoundDef>(StringComparer.OrdinalIgnoreCase);
            var ptrs = ReadPointerTable("SOND");
            for (var i = 0; i < ptrs.Length; i++)
            {
                _fs.Position = ptrs[i];
                var namePtr = _br.ReadUInt32();
                var flags = _br.ReadUInt32();
                _br.ReadUInt32(); // typePtr
                var filePtr = _br.ReadUInt32();
                _fs.Position += 12; // effects, volume, pitch
                var groupId = _br.ReadInt32();
                var audioId = _br.ReadInt32();
                var name = ReadGmString(namePtr);
                if (!string.IsNullOrEmpty(name))
                    _soundsByName.TryAdd(name, new SoundDef(i, name, flags, ReadGmString(filePtr), groupId, audioId));
            }
        }

        public byte[]? ExtractSoundBytes(string soundName, out string extension)
        {
            extension = ".wav";
            EnsureSoundsLoaded();
            if (!_soundsByName!.TryGetValue(soundName, out var s))
                return null;

            // External file next to data.win
            if (s.AudioId < 0 && !string.IsNullOrWhiteSpace(s.FileName))
            {
                var extPath = Path.Combine(_roaDir, s.FileName);
                if (!File.Exists(extPath) && !Path.HasExtension(extPath))
                    extPath = Path.Combine(_roaDir, s.FileName + ".ogg");
                if (File.Exists(extPath))
                {
                    extension = Path.GetExtension(extPath);
                    return File.ReadAllBytes(extPath);
                }
                return null;
            }

            if (s.AudioGroupId == 0)
            {
                if (_audoCache.Count == 0)
                {
                    foreach (var (ap, idx) in ReadPointerTable("AUDO").Select((p, i) => (p, i)))
                    {
                        _fs.Position = ap;
                        var len = _br.ReadInt32();
                        _audoCache[idx] = (_fs.Position, len);
                    }
                }
                if (_audoCache.TryGetValue(s.AudioId, out var ainfo) && ainfo.Length > 4)
                {
                    _fs.Position = ainfo.Offset;
                    var bytes = _br.ReadBytes(ainfo.Length);
                    extension = bytes.Length >= 4 && bytes[0] == 'O' && bytes[1] == 'g' && bytes[2] == 'g' ? ".ogg" : ".wav";
                    return bytes;
                }
            }
            else if (s.AudioGroupId > 0)
            {
                var grpPath = Path.Combine(_roaDir, $"audiogroup{s.AudioGroupId}.dat");
                if (File.Exists(grpPath))
                {
                    if (!_audioGroupCaches.TryGetValue(s.AudioGroupId, out var map))
                    {
                        map = new Dictionary<int, (long Offset, int Length)>();
                        using var gfs = new FileStream(grpPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                        using var gbr = new BinaryReader(gfs);
                        if (Encoding.ASCII.GetString(gbr.ReadBytes(4)) == "FORM")
                        {
                            gbr.ReadUInt32();
                            if (Encoding.ASCII.GetString(gbr.ReadBytes(4)) == "AUDO")
                            {
                                gbr.ReadInt32();
                                var cnt = gbr.ReadInt32();
                                var ptrs = new uint[cnt];
                                for (var i = 0; i < cnt; i++) ptrs[i] = gbr.ReadUInt32();
                                for (var i = 0; i < cnt; i++)
                                {
                                    gfs.Position = ptrs[i];
                                    var len = gbr.ReadInt32();
                                    map[i] = (gfs.Position, len);
                                }
                            }
                        }
                        _audioGroupCaches[s.AudioGroupId] = map;
                    }
                    if (map.TryGetValue(s.AudioId, out var ginfo) && ginfo.Length > 4)
                    {
                        using var gfs = new FileStream(grpPath, FileMode.Open, FileAccess.Read, FileShare.Read);
                        gfs.Position = ginfo.Offset;
                        var bytes = new byte[ginfo.Length];
                        gfs.ReadExactly(bytes);
                        extension = bytes.Length >= 4 && bytes[0] == 'O' && bytes[1] == 'g' && bytes[2] == 'g' ? ".ogg" : ".wav";
                        return bytes;
                    }
                }
            }
            return null;
        }

        public void Dispose()
        {
            foreach (var bmp in _texCache.Values)
            {
                try { bmp.Dispose(); } catch { }
            }
            _texCache.Clear();
            _br.Dispose();
            _fs.Dispose();
        }
    }
}

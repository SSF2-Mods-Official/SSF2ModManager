using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services.StagePorting;

namespace SSF2ModManager.Services.CharacterPorting
{
    /// <summary>
    /// Pure C# native SSF2 character SWF tag builder modeled on Peptide's <c>media_write.rs</c>
    /// and <c>clip_write.rs</c>. Replaces <c>FrayReader</c> runtime emulation with real Flash
    /// timelines (<c>DefineSprite</c> + <c>FrameLabel</c>), crisp non-smoothed <c>DefineBitsLossless2</c>
    /// shapes, per-frame <c>hitBox</c>/<c>attackBox</c>/<c>grabBox</c> clips, and <c>DefineSound</c> SFX.
    /// </summary>
    public static class NativeSsf2CharacterSwfBuilder
    {
        private const int UnitBoxPx = 50; // Matches Sukapon.swf's (-25..25) 50x50 hitbox primitive

        private static readonly (string Ssf2State, string AnimKey)[] FighterStateMap =
        {
            ("stand", "stand"),
            ("entrance", "intro"),
            ("revival", "stand"),
            ("win", "emote"),
            ("lose", "stand"),
            ("walk", "walk_loop"),
            ("run", "run"),
            ("dash", "dash"),
            ("skid", "skid"),
            ("jump", "jump_in"),
            ("jump_midair", "jump_midair"),
            ("fall", "fall_loop"),
            ("falling", "fall_loop"),
            ("land", "land_light"),
            ("heavyland", "land_heavy"),
            ("crouch", "crouch_loop"),
            ("defend", "shield_loop"),
            ("roll", "roll"),
            ("dodgeroll", "roll"),
            ("sidestep", "spot_dodge"),
            ("airdodge", "airdash_forward"),
            ("helpless", "helpless"),
            ("hurt", "hurt"),
            ("grab", "grab"),
            ("throw_forward", "throw_forward"),
            ("throw_back", "throw_back"),
            ("throw_up", "throw_up"),
            ("throw_down", "throw_down"),
            ("a", "jab1"),
            ("a_forward", "dash_attack"),
            ("a_forward_tilt", "tilt_forward"),
            ("a_up_tilt", "tilt_up"),
            ("a_down", "tilt_down"),
            ("crouch_attack", "crouch_attack"),
            ("a_forwardsmash", "strong_forward_attack"),
            ("a_up", "strong_up_attack"),
            ("a_downsmash", "strong_down_attack"),
            ("a_air", "aerial_neutral"),
            ("a_air_forward", "aerial_forward"),
            ("a_air_backward", "aerial_back"),
            ("a_air_up", "aerial_up"),
            ("a_air_down", "aerial_down"),
            ("b", "special_neutral"),
            ("b_air", "special_neutral_air"),
            ("b_forward", "special_side"),
            ("b_forward_air", "special_side_air"),
            ("b_up", "special_up"),
            ("b_up_air", "special_up_air"),
            ("b_down", "special_down"),
            ("b_down_air", "special_down_air"),
            ("ledge_attack", "ledge_attack"),
            ("getup_attack", "crash_attack"),
            ("hang", "hang"),
            ("climbup", "climbup"),
            ("rollup", "rollup"),
            ("taunt", "emote"),
            ("crash", "hurt"),
            ("flying", "hurt"),
            ("stunned", "hurt"),
            ("dizzy", "hurt"),
            ("sleep", "hurt"),
            ("frozen", "hurt"),
            ("pitfall", "hurt"),
            ("egg", "hurt"),
            ("star", "hurt"),
            ("starko", "hurt"),
            ("screenko", "hurt"),
            ("tech_ground", "land_light"),
            ("tech_roll", "roll"),
            ("carry", "stand"),
            ("swim", "fall_loop"),
            ("ladder", "stand"),
            ("edgelean", "stand"),
            ("wallstick", "fall_loop"),
            ("special", "special_neutral"),
            ("toss", "jab1"),
            ("toss_air", "aerial_neutral"),
            ("item", "jab1"),
            ("item_jab", "jab1"),
            ("item_dash", "dash_attack"),
            ("item_tilt", "tilt_forward"),
            ("item_smash", "strong_forward_attack"),
            ("item_shoot", "special_neutral"),
            ("item_raise", "tilt_up"),
            ("item_float", "fall_loop")
        };

        /// <summary>
        /// Injects native SSF2 bitmaps, shapes, stance timelines, hitboxes, sounds, and fighter
        /// <c>SymbolClass</c> bindings into a decompressed template SWF (<c>FWS</c>), then returns
        /// a compressed <c>CWS</c> SWF ready for <c>expansions/character/&lt;name&gt;/&lt;name&gt;.swf</c>.
        /// </summary>
        public static byte[] Build(
            byte[] templateFws,
            PortedCharacterSpec spec,
            string linkageId,
            byte[] jsonPayloadBytes,
            byte[] jsonMarkerMagic,
            IReadOnlyDictionary<string, string> classRenames)
        {
            if (templateFws.Length < 12)
                throw new InvalidDataException("Invalid template SWF.");

            // Rename placeholder classes (ULEB128 ABC constant pool) and embed ZIP payload cleanly
            var stampedCws = ExternalStageCompiler.StampTemplateSwfWithRenames(templateFws, jsonPayloadBytes, jsonMarkerMagic, new Dictionary<string, string>(classRenames, StringComparer.Ordinal));
            var fws = SwfPackage.ToSwf(stampedCws);

            // Parse header
            var swfVer = fws[3];
            var nbits = fws[8] >> 3;
            var rectBytes = ((5 + nbits * 4) + 7) / 8;
            var hdrLen = 8 + rectBytes + 4;

            // Read existing tags up to End (tag 0), finding max characterId and existing SymbolClass
            var rawTags = new List<(ushort Code, byte[] Body)>();
            ushort maxId = 1;
            var symbolClassEntries = new List<(ushort Id, string Name)>();

            var p = hdrLen;
            while (p + 2 <= fws.Length)
            {
                var hdr = BitConverter.ToUInt16(fws, p);
                p += 2;
                var code = (ushort)(hdr >> 6);
                var len = hdr & 0x3F;
                if (len == 0x3F)
                {
                    len = BitConverter.ToInt32(fws, p);
                    p += 4;
                }
                if (p + len > fws.Length) break;
                var body = new byte[len];
                Buffer.BlockCopy(fws, p, body, 0, len);
                p += len;

                if (code == 0) break; // End tag

                if (code is 2 or 22 or 32 or 83 or 14 or 20 or 35 or 36 or 39 or 87 && body.Length >= 2)
                {
                    var cid = BitConverter.ToUInt16(body, 0);
                    if (cid > maxId) maxId = cid;
                }

                if (code == 76 && body.Length >= 2) // SymbolClass
                {
                    var cnt = BitConverter.ToUInt16(body, 0);
                    var q = 2;
                    for (var i = 0; i < cnt && q + 2 <= body.Length; i++)
                    {
                        var cid = BitConverter.ToUInt16(body, q);
                        q += 2;
                        var end = Array.IndexOf<byte>(body, 0, q);
                        if (end < 0) break;
                        var nm = Encoding.UTF8.GetString(body, q, end - q);
                        q = end + 1;
                        symbolClassEntries.Add((cid, nm));
                    }
                    continue; // We'll re-emit updated SymbolClass at the end
                }

                rawTags.Add((code, body));
            }

            ushort nextId = (ushort)(maxId + 1);
            ushort AllocId() => nextId++;

            var injectedTags = new List<(ushort Code, byte[] Body)>();

            // 1. Create unit 50x50 invisible box shape (DefineShape3 tag 32 with 0 alpha) + box sprites
            var boxShapeId = AllocId();
            injectedTags.Add((32, BuildInvisibleRectShape3(boxShapeId, -UnitBoxPx * 10, UnitBoxPx * 10, -UnitBoxPx * 10, UnitBoxPx * 10)));

            ushort MakeBoxSprite()
            {
                var sid = AllocId();
                using var ms = new MemoryStream();
                WriteU16(ms, sid);
                WriteU16(ms, 1); // 1 frame
                WriteTag(ms, 26, BuildPlaceObject2(1, boxShapeId, 0, 0, 1.0, 1.0, null));
                WriteTag(ms, 1, Array.Empty<byte>()); // ShowFrame
                WriteTag(ms, 0, Array.Empty<byte>()); // End
                injectedTags.Add((39, ms.ToArray()));
                return sid;
            }

            var hitBoxSpriteId = MakeBoxSprite();
            var atkBoxSpriteId = MakeBoxSprite();
            var grabBoxSpriteId = MakeBoxSprite();

            // 2. Write DefineBitsLossless2 + DefineShape (non-smoothed 0x43 fill) for each unique PNG
            var pngToShapeId = new Dictionary<string, (ushort ShapeId, int W, int H)>(StringComparer.OrdinalIgnoreCase);
            (ushort ShapeId, int W, int H) EnsurePngShape(string pngPath)
            {
                if (pngToShapeId.TryGetValue(pngPath, out var existing))
                    return existing;
                if (!File.Exists(pngPath))
                    return (boxShapeId, 1, 1);

                using var bmp = new Bitmap(pngPath);
                var w = bmp.Width;
                var h = bmp.Height;
                var bmpId = AllocId();
                var shapeId = AllocId();
                injectedTags.Add((36, BuildDefineBitsLossless2(bmpId, bmp)));
                injectedTags.Add((2, BuildBitmapShape(shapeId, bmpId, w, h)));
                var res = (shapeId, w, h);
                pngToShapeId[pngPath] = res;
                return res;
            }

            // 3. Build a stance DefineSprite for each unique animation
            var animToStanceId = new Dictionary<string, ushort>(StringComparer.Ordinal);
            foreach (var (animName, anim) in spec.Animations)
            {
                if (anim.Frames.Count == 0) continue;
                var stanceId = AllocId();
                animToStanceId[animName] = stanceId;

                var totalTicks = Math.Max(1, anim.Frames.Sum(f => Math.Max(1, f.Ticks)));
                using var ms = new MemoryStream();
                WriteU16(ms, stanceId);
                WriteU16(ms, (ushort)Math.Min(ushort.MaxValue, totalTicks));

                var hurtW = Math.Max(24.0, spec.Stats.Width);
                var hurtH = Math.Max(36.0, spec.Stats.Height);
                var defaultHurt = new PortedCharBox(0, totalTicks - 1, -hurtW * 0.5, -hurtH, hurtW, hurtH, 0, 0, 0, 0, 0);
                var prevArtPlaced = false;
                var prevHurtPlaced = false;
                var prevAtkPlaced = new bool[3];
                var prevGrabPlaced = false;

                var tick = 0;
                foreach (var fr in anim.Frames)
                {
                    var shape = EnsurePngShape(fr.PngPath);
                    var tx = (int)Math.Round(-fr.OriginX * spec.Scale * 20.0);
                    var ty = (int)Math.Round(-fr.OriginY * spec.Scale * 20.0);
                    WriteTag(ms, 26, BuildPlaceObject2(1, shape.ShapeId, tx, ty, spec.Scale, spec.Scale, null, replace: prevArtPlaced));
                    prevArtPlaced = true;

                    var frTicks = Math.Max(1, fr.Ticks);
                    for (var t = 0; t < frTicks; t++)
                    {
                        // Hurtbox (depth 4, "hitBox")
                        PlaceBoxOnDepth(ms, 4, hitBoxSpriteId, defaultHurt, "hitBox", ref prevHurtPlaced);

                        // Active attack hitboxes (depths 10..12, "attackBox", "attackBox2", "attackBox3")
                        var activeAtks = anim.Hitboxes.Where(b => tick >= b.StartTick && tick <= b.EndTick).Take(3).ToList();
                        for (var ai = 0; ai < 3; ai++)
                        {
                            var bName = ai == 0 ? "attackBox" : "attackBox" + (ai + 1);
                            if (ai < activeAtks.Count)
                                PlaceBoxOnDepth(ms, (ushort)(10 + ai), atkBoxSpriteId, activeAtks[ai], bName, ref prevAtkPlaced[ai]);
                            else if (prevAtkPlaced[ai])
                            {
                                WriteTag(ms, 28, BuildRemoveObject2((ushort)(10 + ai)));
                                prevAtkPlaced[ai] = false;
                            }
                        }

                        // Active grabbox (depth 14, "grabBox")
                        var gb = anim.Grabboxes.FirstOrDefault(b => tick >= b.StartTick && tick <= b.EndTick);
                        if (gb != null)
                            PlaceBoxOnDepth(ms, 14, grabBoxSpriteId, gb, "grabBox", ref prevGrabPlaced);
                        else if (prevGrabPlaced)
                        {
                            WriteTag(ms, 28, BuildRemoveObject2(14));
                            prevGrabPlaced = false;
                        }

                        WriteTag(ms, 1, Array.Empty<byte>()); // ShowFrame
                        tick++;
                    }
                }
                WriteTag(ms, 0, Array.Empty<byte>()); // End
                injectedTags.Add((39, ms.ToArray()));
            }

            // 4. Build root fighter DefineSprite (<linkageId>) with FrameLabels + "stance" child
            var standStanceId = animToStanceId.TryGetValue("stand", out var ss) ? ss : animToStanceId.Values.FirstOrDefault();
            var fighterSpriteId = AllocId();
            {
                using var ms = new MemoryStream();
                WriteU16(ms, fighterSpriteId);
                WriteU16(ms, (ushort)FighterStateMap.Length);

                for (var fi = 0; fi < FighterStateMap.Length; fi++)
                {
                    var (ssf2State, animKey) = FighterStateMap[fi];
                    var stanceId = animToStanceId.TryGetValue(animKey, out var sid) ? sid : standStanceId;
                    WriteTag(ms, 43, Encoding.UTF8.GetBytes(ssf2State + "\0")); // FrameLabel
                    if (fi > 0)
                        WriteTag(ms, 28, BuildRemoveObject2(3)); // Remove previous stance before placing new frame's stance
                    if (stanceId > 0)
                        WriteTag(ms, 26, BuildPlaceObject2(3, stanceId, 0, 0, 1.0, 1.0, "stance", replace: false));
                    WriteTag(ms, 1, Array.Empty<byte>()); // ShowFrame
                }
                WriteTag(ms, 0, Array.Empty<byte>()); // End
                injectedTags.Add((39, ms.ToArray()));
            }

            // 5. Build projectile DefineSprites
            var projSpriteIds = new Dictionary<string, ushort>(StringComparer.Ordinal);
            foreach (var proj in spec.Projectiles)
            {
                if (proj.Frames.Count == 0) continue;
                var pStanceId = AllocId();
                var pRootId = AllocId();
                projSpriteIds[proj.LinkageId] = pRootId;

                var totalTicks = Math.Max(1, proj.Frames.Sum(f => Math.Max(1, f.Ticks)));
                using (var ms = new MemoryStream())
                {
                    WriteU16(ms, pStanceId);
                    WriteU16(ms, (ushort)Math.Min(ushort.MaxValue, totalTicks));
                    var prevArt = false;
                    var prevBox = false;
                    var box = new PortedCharBox(0, totalTicks - 1, -proj.Width * 0.5, -proj.Height * 0.5, proj.Width, proj.Height, 0, 0, 0, 0, 0);
                    foreach (var fr in proj.Frames)
                    {
                        var sh = EnsurePngShape(fr.PngPath);
                        var tx = (int)Math.Round(-fr.OriginX * spec.Scale * 20.0);
                        var ty = (int)Math.Round(-fr.OriginY * spec.Scale * 20.0);
                        WriteTag(ms, 26, BuildPlaceObject2(1, sh.ShapeId, tx, ty, spec.Scale, spec.Scale, null, replace: prevArt));
                        prevArt = true;
                        PlaceBoxOnDepth(ms, 10, atkBoxSpriteId, box, "attackBox", ref prevBox);
                        for (var t = 0; t < Math.Max(1, fr.Ticks); t++)
                            WriteTag(ms, 1, Array.Empty<byte>());
                    }
                    WriteTag(ms, 0, Array.Empty<byte>());
                    injectedTags.Add((39, ms.ToArray()));
                }

                using (var ms = new MemoryStream())
                {
                    WriteU16(ms, pRootId);
                    WriteU16(ms, 1);
                    WriteTag(ms, 43, Encoding.UTF8.GetBytes("attack_idle\0"));
                    WriteTag(ms, 26, BuildPlaceObject2(3, pStanceId, 0, 0, 1.0, 1.0, "stance"));
                    WriteTag(ms, 1, Array.Empty<byte>());
                    WriteTag(ms, 0, Array.Empty<byte>());
                    injectedTags.Add((39, ms.ToArray()));
                }
            }

            // 6. Write DefineSound (tag 14) for bundled WAVs
            var sfxBindings = new List<(ushort Id, string Name)>();
            foreach (var (sfxName, wavPath) in spec.SfxWavPaths.Take(24))
            {
                if (!File.Exists(wavPath)) continue;
                var sndBody = TryBuildDefineSoundFromWav(AllocId(), wavPath);
                if (sndBody != null)
                {
                    var sndId = BitConverter.ToUInt16(sndBody, 0);
                    injectedTags.Add((14, sndBody));
                    sfxBindings.Add((sndId, $"{linkageId}_sfx_{SanitizeSym(sfxName)}"));
                }
            }

            // 7. Update SymbolClass bindings: replace <linkageId> and projectile classes with real timeline sprites
            var updatedSymbols = new List<(ushort Id, string Name)>();
            var replacedNames = new HashSet<string>(StringComparer.Ordinal);
            foreach (var (cid, nm) in symbolClassEntries)
            {
                if (nm == linkageId)
                {
                    updatedSymbols.Add((fighterSpriteId, nm));
                    replacedNames.Add(nm);
                }
                else if (projSpriteIds.TryGetValue(nm, out var psid))
                {
                    updatedSymbols.Add((psid, nm));
                    replacedNames.Add(nm);
                }
                else
                {
                    updatedSymbols.Add((cid, nm));
                }
            }
            if (!replacedNames.Contains(linkageId))
                updatedSymbols.Add((fighterSpriteId, linkageId));
            foreach (var (pName, psid) in projSpriteIds)
            {
                if (!replacedNames.Contains(pName))
                    updatedSymbols.Add((psid, pName));
            }
            updatedSymbols.AddRange(sfxBindings);

            // Reassemble FWS: header + original tags (before ShowFrame) + injectedTags + updated SymbolClass + ShowFrame + End
            using var outBody = new MemoryStream();
            outBody.Write(fws, 8, hdrLen - 8);
            foreach (var (code, body) in rawTags)
            {
                if (code == 1) continue; // Put final ShowFrame after SymbolClass
                WriteTag(outBody, code, body);
            }
            foreach (var (code, body) in injectedTags)
                WriteTag(outBody, code, body);
            WriteTag(outBody, 76, BuildSymbolClass(updatedSymbols));
            WriteTag(outBody, 1, Array.Empty<byte>()); // ShowFrame
            WriteTag(outBody, 0, Array.Empty<byte>()); // End

            var bodyBytes = outBody.ToArray();
            var fullLen = 8 + bodyBytes.Length;

            using var cws = new MemoryStream();
            cws.Write(Encoding.ASCII.GetBytes("CWS"));
            cws.WriteByte(swfVer);
            cws.Write(BitConverter.GetBytes(fullLen));
            using (var zs = new ZLibStream(cws, CompressionLevel.Optimal, leaveOpen: true))
                zs.Write(bodyBytes, 0, bodyBytes.Length);
            return cws.ToArray();
        }

        private static void PlaceBoxOnDepth(
            Stream ms,
            ushort depth,
            ushort boxSpriteId,
            PortedCharBox box,
            string instanceName,
            ref bool alreadyPlaced)
        {
            var cx = (int)Math.Round((box.X + box.W * 0.5) * 20.0);
            var cy = (int)Math.Round((box.Y + box.H * 0.5) * 20.0);
            var sx = Math.Max(0.05, box.W / UnitBoxPx);
            var sy = Math.Max(0.05, box.H / UnitBoxPx);
            WriteTag(ms, 26, BuildPlaceObject2(depth, boxSpriteId, cx, cy, sx, sy, alreadyPlaced ? null : instanceName, replace: alreadyPlaced));
            alreadyPlaced = true;
        }

        private static byte[] BuildDefineBitsLossless2(ushort bmpId, Bitmap src)
        {
            using var work = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(work))
                g.DrawImageUnscaled(src, 0, 0);

            var bd = work.LockBits(new Rectangle(0, 0, work.Width, work.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            byte[] raw;
            try
            {
                raw = new byte[work.Width * work.Height * 4];
                for (var y = 0; y < work.Height; y++)
                {
                    var rowStart = IntPtr.Add(bd.Scan0, y * bd.Stride);
                    for (var x = 0; x < work.Width; x++)
                    {
                        var b = Marshal.ReadByte(rowStart, x * 4 + 0);
                        var gCol = Marshal.ReadByte(rowStart, x * 4 + 1);
                        var r = Marshal.ReadByte(rowStart, x * 4 + 2);
                        var a = Marshal.ReadByte(rowStart, x * 4 + 3);
                        var dst = (y * work.Width + x) * 4;
                        raw[dst + 0] = a;
                        raw[dst + 1] = r;
                        raw[dst + 2] = gCol;
                        raw[dst + 3] = b;
                    }
                }
            }
            finally
            {
                work.UnlockBits(bd);
            }

            using var ms = new MemoryStream();
            WriteU16(ms, bmpId);
            ms.WriteByte(5); // Format 5 = 32-bit ARGB
            WriteU16(ms, (ushort)work.Width);
            WriteU16(ms, (ushort)work.Height);
            using (var zs = new ZLibStream(ms, CompressionLevel.Optimal, leaveOpen: true))
                zs.Write(raw, 0, raw.Length);
            return ms.ToArray();
        }

        private static byte[] BuildBitmapShape(ushort shapeId, ushort bmpId, int wPx, int hPx)
        {
            var xmax = wPx * 20;
            var ymax = hPx * 20;
            using var ms = new MemoryStream();
            WriteU16(ms, shapeId);
            WriteRect(ms, 0, xmax, 0, ymax);

            // FillStyleArray: 1 clipped non-smoothed bitmap fill (0x43)
            ms.WriteByte(1);
            ms.WriteByte(0x43); // Clipped, smoothed = false (crisp!)
            WriteU16(ms, bmpId);
            WriteMatrix(ms, 0, 0, 20.0, 20.0); // 1 bitmap px = 20 twips

            // LineStyleArray: 0
            ms.WriteByte(0);

            // SHAPEWITHSTYLE bitfields: NumFillBits=1, NumLineBits=0
            var bw = new BitWriter();
            bw.WriteBits(1, 4);
            bw.WriteBits(0, 4);

            // StyleChangeRecord: StateNewStyles=0, StateLineStyle=0, StateFillStyle1=0, StateFillStyle0=1, StateMoveTo=1
            bw.WriteBits(0, 1); // TypeFlag = 0 (non-edge)
            bw.WriteBits(0, 1); // StateNewStyles
            bw.WriteBits(0, 1); // StateLineStyle
            bw.WriteBits(0, 1); // StateFillStyle1
            bw.WriteBits(1, 1); // StateFillStyle0
            bw.WriteBits(1, 1); // StateMoveTo
            var mvBits = BitWriter.SignedBitsNeeded(xmax, ymax);
            bw.WriteBits((uint)mvBits, 5);
            bw.WriteSigned(0, mvBits);
            bw.WriteSigned(0, mvBits);
            bw.WriteBits(1, 1); // FillStyle0 = 1

            // 4 straight edges forming rectangle (0,0) -> (xmax,0) -> (xmax,ymax) -> (0,ymax) -> (0,0)
            WriteStraightEdge(bw, xmax, 0);
            WriteStraightEdge(bw, 0, ymax);
            WriteStraightEdge(bw, -xmax, 0);
            WriteStraightEdge(bw, 0, -ymax);

            // EndShapeRecord (6 zero bits)
            bw.WriteBits(0, 6);
            bw.Flush(ms);
            return ms.ToArray();
        }

        private static byte[] BuildInvisibleRectShape3(ushort shapeId, int xmin, int xmax, int ymin, int ymax)
        {
            using var ms = new MemoryStream();
            WriteU16(ms, shapeId);
            WriteRect(ms, xmin, xmax, ymin, ymax);
            ms.WriteByte(1); // 1 FillStyle
            ms.WriteByte(0x00); // Solid fill (DefineShape3 RGBA = 0,0,0,0 transparent)
            ms.WriteByte(0); ms.WriteByte(0); ms.WriteByte(0); ms.WriteByte(0);
            ms.WriteByte(0); // 0 LineStyles

            var bw = new BitWriter();
            bw.WriteBits(1, 4);
            bw.WriteBits(0, 4);
            bw.WriteBits(0, 1); bw.WriteBits(0, 1); bw.WriteBits(0, 1); bw.WriteBits(0, 1); bw.WriteBits(1, 1); bw.WriteBits(1, 1);
            var mvBits = BitWriter.SignedBitsNeeded(xmin, xmax, ymin, ymax);
            bw.WriteBits((uint)mvBits, 5);
            bw.WriteSigned(xmin, mvBits);
            bw.WriteSigned(ymin, mvBits);
            bw.WriteBits(1, 1);
            WriteStraightEdge(bw, xmax - xmin, 0);
            WriteStraightEdge(bw, 0, ymax - ymin);
            WriteStraightEdge(bw, xmin - xmax, 0);
            WriteStraightEdge(bw, 0, ymin - ymax);
            bw.WriteBits(0, 6);
            bw.Flush(ms);
            return ms.ToArray();
        }

        private static void WriteStraightEdge(BitWriter bw, int dx, int dy)
        {
            bw.WriteBits(1, 1); // TypeFlag = 1 (edge)
            bw.WriteBits(1, 1); // StraightFlag = 1
            var nb = Math.Max(2, BitWriter.SignedBitsNeeded(dx, dy));
            bw.WriteBits((uint)(nb - 2), 4);
            if (dx != 0 && dy == 0)
            {
                bw.WriteBits(0, 1); // GeneralLine = 0
                bw.WriteBits(0, 1); // VertLine = 0 (horizontal)
                bw.WriteSigned(dx, nb);
            }
            else if (dx == 0 && dy != 0)
            {
                bw.WriteBits(0, 1);
                bw.WriteBits(1, 1); // VertLine = 1
                bw.WriteSigned(dy, nb);
            }
            else
            {
                bw.WriteBits(1, 1); // GeneralLine = 1
                bw.WriteSigned(dx, nb);
                bw.WriteSigned(dy, nb);
            }
        }

        private static byte[] BuildPlaceObject2(
            ushort depth,
            ushort charId,
            int txTwips,
            int tyTwips,
            double scaleX,
            double scaleY,
            string? name,
            bool replace = false)
        {
            using var ms = new MemoryStream();
            byte flags = 0x02 | 0x04; // HasCharacter | HasMatrix
            if (replace) flags |= 0x01; // PlaceFlagMove
            if (!string.IsNullOrEmpty(name)) flags |= 0x20; // HasName
            ms.WriteByte(flags);
            WriteU16(ms, depth);
            WriteU16(ms, charId);
            WriteMatrix(ms, txTwips, tyTwips, scaleX, scaleY);
            if (!string.IsNullOrEmpty(name))
            {
                var nb = Encoding.UTF8.GetBytes(name);
                ms.Write(nb, 0, nb.Length);
                ms.WriteByte(0);
            }
            return ms.ToArray();
        }

        private static byte[] BuildRemoveObject2(ushort depth)
        {
            using var ms = new MemoryStream();
            WriteU16(ms, depth);
            return ms.ToArray();
        }

        private static byte[] BuildSymbolClass(IReadOnlyList<(ushort Id, string Name)> entries)
        {
            using var ms = new MemoryStream();
            WriteU16(ms, (ushort)entries.Count);
            foreach (var (id, name) in entries)
            {
                WriteU16(ms, id);
                var nb = Encoding.UTF8.GetBytes(name);
                ms.Write(nb, 0, nb.Length);
                ms.WriteByte(0);
            }
            return ms.ToArray();
        }

        private static byte[]? TryBuildDefineSoundFromWav(ushort soundId, string wavPath)
        {
            var wav = File.ReadAllBytes(wavPath);
            if (wav.Length < 44 || Encoding.ASCII.GetString(wav, 0, 4) != "RIFF" || Encoding.ASCII.GetString(wav, 8, 4) != "WAVE")
                return null;

            int channels = 1, sampleRate = 22050, bitsPerSample = 16;
            byte[]? pcm = null;
            var p = 12;
            while (p + 8 <= wav.Length)
            {
                var id = Encoding.ASCII.GetString(wav, p, 4);
                var sz = BitConverter.ToInt32(wav, p + 4);
                p += 8;
                if (p + sz > wav.Length) break;
                if (id == "fmt " && sz >= 16)
                {
                    channels = BitConverter.ToUInt16(wav, p + 2);
                    sampleRate = BitConverter.ToInt32(wav, p + 4);
                    bitsPerSample = BitConverter.ToUInt16(wav, p + 14);
                }
                else if (id == "data")
                {
                    pcm = new byte[sz];
                    Buffer.BlockCopy(wav, p, pcm, 0, sz);
                }
                p += sz + (sz & 1);
            }
            if (pcm == null || pcm.Length == 0 || bitsPerSample != 16)
                return null;

            byte rateCode = sampleRate switch
            {
                <= 6000 => 0,
                <= 12000 => 1,
                <= 24000 => 2,
                _ => 3
            };
            var sampleCount = (uint)(pcm.Length / Math.Max(1, channels * 2));
            using var ms = new MemoryStream();
            WriteU16(ms, soundId);
            byte flags = (byte)((3 << 4) | (rateCode << 2) | (1 << 1) | (channels > 1 ? 1 : 0)); // format 3 = PCM LE, 16-bit
            ms.WriteByte(flags);
            ms.Write(BitConverter.GetBytes(sampleCount), 0, 4);
            ms.Write(pcm, 0, pcm.Length);
            return ms.ToArray();
        }

        private static void WriteTag(Stream ms, ushort code, byte[] body)
        {
            if (body.Length < 0x3F)
            {
                WriteU16(ms, (ushort)((code << 6) | body.Length));
            }
            else
            {
                WriteU16(ms, (ushort)((code << 6) | 0x3F));
                ms.Write(BitConverter.GetBytes(body.Length), 0, 4);
            }
            if (body.Length > 0)
                ms.Write(body, 0, body.Length);
        }

        private static void WriteU16(Stream ms, ushort v)
        {
            ms.WriteByte((byte)(v & 0xFF));
            ms.WriteByte((byte)((v >> 8) & 0xFF));
        }

        private static void WriteRect(Stream ms, int xmin, int xmax, int ymin, int ymax)
        {
            var nb = Math.Max(1, BitWriter.SignedBitsNeeded(xmin, xmax, ymin, ymax));
            var bw = new BitWriter();
            bw.WriteBits((uint)nb, 5);
            bw.WriteSigned(xmin, nb);
            bw.WriteSigned(xmax, nb);
            bw.WriteSigned(ymin, nb);
            bw.WriteSigned(ymax, nb);
            bw.Flush(ms);
        }

        private static void WriteMatrix(Stream ms, int tx, int ty, double sx, double sy)
        {
            var bw = new BitWriter();
            var hasScale = Math.Abs(sx - 1.0) > 1e-4 || Math.Abs(sy - 1.0) > 1e-4;
            bw.WriteBits(hasScale ? 1u : 0u, 1);
            if (hasScale)
            {
                var fx = (int)Math.Round(sx * 65536.0);
                var fy = (int)Math.Round(sy * 65536.0);
                var sb = Math.Max(1, BitWriter.SignedBitsNeeded(fx, fy));
                bw.WriteBits((uint)sb, 5);
                bw.WriteSigned(fx, sb);
                bw.WriteSigned(fy, sb);
            }
            bw.WriteBits(0, 1); // HasRotate = 0
            var tb = tx == 0 && ty == 0 ? 0 : BitWriter.SignedBitsNeeded(tx, ty);
            bw.WriteBits((uint)tb, 5);
            if (tb > 0)
            {
                bw.WriteSigned(tx, tb);
                bw.WriteSigned(ty, tb);
            }
            bw.Flush(ms);
        }

        private static string SanitizeSym(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (var c in s)
                sb.Append(char.IsLetterOrDigit(c) || c == '_' ? c : '_');
            return sb.ToString();
        }

        private sealed class BitWriter
        {
            private readonly List<byte> _bytes = new();
            private byte _cur;
            private int _bitPos;

            public void WriteBits(uint val, int count)
            {
                for (var i = count - 1; i >= 0; i--)
                {
                    if (((val >> i) & 1u) != 0)
                        _cur |= (byte)(1 << (7 - _bitPos));
                    _bitPos++;
                    if (_bitPos == 8)
                    {
                        _bytes.Add(_cur);
                        _cur = 0;
                        _bitPos = 0;
                    }
                }
            }

            public void WriteSigned(int val, int count) => WriteBits((uint)val, count);

            public void Flush(Stream ms)
            {
                if (_bitPos > 0)
                {
                    _bytes.Add(_cur);
                    _cur = 0;
                    _bitPos = 0;
                }
                foreach (var b in _bytes) ms.WriteByte(b);
            }

            public static int SignedBitsNeeded(params int[] vals)
            {
                var maxBits = 1;
                foreach (var v in vals)
                {
                    if (v == 0) continue;
                    var needed = 2;
                    while (needed < 31)
                    {
                        var min = -(1 << (needed - 1));
                        var max = (1 << (needed - 1)) - 1;
                        if (v >= min && v <= max) break;
                        needed++;
                    }
                    if (needed > maxBits) maxBits = needed;
                }
                return maxBits;
            }
        }
    }
}

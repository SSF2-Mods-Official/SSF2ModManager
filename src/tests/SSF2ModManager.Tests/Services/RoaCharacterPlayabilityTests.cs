using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using SSF2ModManager.Services.CharacterPorting;
using SSF2ModManager.Services.StagePorting;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class RoaCharacterPlayabilityTests
    {
        private static readonly string ShellRoot = @"c:\Users\glwex\Documents\GitHub\SSF2 Shell Base\Build";
        private static readonly string FrayBodyPath = @"c:\Users\glwex\Documents\GitHub\SSF2 Shell Base\patches\added\com.mcleodgaming.ssf2.FrayReader.FrayBody.as";
        private static readonly string WorkshopSonicDir = @"C:\Program Files (x86)\Steam\steamapps\workshop\content\383980\3039831352";

        [Fact]
        public void FrayBody_MaintainsUprightScaleYAndAboveFloorBoxes()
        {
            if (!File.Exists(FrayBodyPath))
                return;

            var src = File.ReadAllText(FrayBodyPath);
            src.Should().Contain("this.m_art.scaleY = -1;",
                "InteractiveSprite.m_sprite has scaleY = -1 (Y-up), so FrayBody must keep m_art.scaleY = -1 for all characters including RoA");
            src.Should().NotContain("roaMeta ? 1 : -1",
                "setting m_art.scaleY = 1 for RoA characters flips them upside down");
            src.Should().Contain("y = -(param2.y + param2.h);",
                "hurtboxes and hitboxes must be flipped symmetrically with m_art.scaleY = -1 so they stay above the floor");
            src.Should().NotContain("roaMeta ? param2.y :",
                "unflipped param2.y pushes RoA hurtboxes and hitboxes underground");
        }

        [Fact]
        public void ParseAttackGml_ResolvesVariableIndexedWindowsAndHitboxes_AndSynthesizesFallback()
        {
            var dir = Path.Combine(Path.GetTempPath(), "roa-var-atk-" + Guid.NewGuid().ToString("N"));
            var sprites = Path.Combine(dir, "sprites");
            var attacks = Path.Combine(dir, "scripts", "attacks");
            var work = Path.Combine(dir, "work");
            Directory.CreateDirectory(sprites);
            Directory.CreateDirectory(attacks);

            try
            {
                File.WriteAllText(Path.Combine(dir, "config.ini"),
                    "[general]\nname=\"VarTester\"\nauthor=\"Tester\"\ntype=\"0\"\nurl=\"999002\"\n");
                File.WriteAllText(Path.Combine(dir, "scripts", "init.gml"),
                    "char_height = 48;\nwalk_speed = 3.5;\ndash_speed = 7.0;\njump_speed = 11;\n");
                File.WriteAllText(Path.Combine(dir, "scripts", "load.gml"),
                    "sprite_change_offset(\"idle\", 16, 32);\nsprite_change_offset(\"fair\", 16, 32);\nsprite_change_offset(\"utilt\", 16, 32);\n");

                // Mimic real Workshop GML using window_num++ and hbox_num++
                File.WriteAllText(Path.Combine(attacks, "fair.gml"),
                    "set_attack_value(AT_FAIR, AG_SPRITE, sprite_get(\"fair\"));\n" +
                    "var window_num = 1;\n" +
                    "set_window_value(AT_FAIR, window_num, AG_WINDOW_LENGTH, 6);\n" +
                    "set_window_value(AT_FAIR, window_num, AG_WINDOW_ANIM_FRAMES, 1);\n" +
                    "window_num++;\n" +
                    "set_window_value(AT_FAIR, window_num, AG_WINDOW_LENGTH, 8);\n" +
                    "set_window_value(AT_FAIR, window_num, AG_WINDOW_ANIM_FRAMES, 2);\n" +
                    "var hbox_num = 1;\n" +
                    "set_hitbox_value(AT_FAIR, hbox_num, HG_WINDOW, 2);\n" +
                    "set_hitbox_value(AT_FAIR, hbox_num, HG_DAMAGE, 11);\n" +
                    "set_hitbox_value(AT_FAIR, hbox_num, HG_HITBOX_X, 20);\n" +
                    "set_hitbox_value(AT_FAIR, hbox_num, HG_HITBOX_Y, -24);\n" +
                    "hbox_num++;\n" +
                    "set_hitbox_value(AT_FAIR, hbox_num, HG_WINDOW, 2);\n" +
                    "set_hitbox_value(AT_FAIR, hbox_num, HG_DAMAGE, 7);\n");

                // Attack with no explicit hitboxes -> should get a fallback melee hitbox
                File.WriteAllText(Path.Combine(attacks, "utilt.gml"),
                    "set_attack_value(AT_UTILT, AG_SPRITE, sprite_get(\"utilt\"));\n" +
                    "set_window_value(AT_UTILT, 1, AG_WINDOW_LENGTH, 6);\n");

                WriteStrip(Path.Combine(sprites, "idle_strip2.png"), 32, 32, 2, Color.CornflowerBlue);
                WriteStrip(Path.Combine(sprites, "fair_strip3.png"), 32, 32, 3, Color.Gold);
                WriteStrip(Path.Combine(sprites, "utilt_strip2.png"), 32, 32, 2, Color.Crimson);

                var spec = RoaCharacterParser.Parse(dir, work);
                spec.Animations["aerial_forward"].Hitboxes.Should().HaveCount(2);
                spec.Animations["aerial_forward"].Hitboxes[0].Damage.Should().BeApproximately(11, 0.01);
                spec.Animations["aerial_forward"].Hitboxes[1].Damage.Should().BeApproximately(7, 0.01);
                spec.Animations["tilt_up"].Hitboxes.Should().NotBeEmpty("attacks without explicit hitboxes get a fallback hitbox");
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public void ApplyRoaHsvRemap_HandlesPercentageSAndVTolerances()
        {
            var dir = Path.Combine(Path.GetTempPath(), "roa-hsv-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var png = Path.Combine(dir, "test.png");
                // Sonic's dark-shaded lime pixels (88,133,0) and (129,194,0) with range (h=21, s=49%, v=50%)
                using (var bmp = new Bitmap(2, 1, PixelFormat.Format32bppArgb))
                {
                    bmp.SetPixel(0, 0, Color.FromArgb(255, 88, 133, 0));
                    bmp.SetPixel(1, 0, Color.FromArgb(255, 129, 194, 0));
                    bmp.Save(png, ImageFormat.Png);
                }

                var remaps = new List<(Color Src, Color Dst, int HTol, int STol, int VTol)>
                {
                    (Color.FromArgb(173, 255, 0), Color.FromArgb(230, 30, 30), 21, 49, 50)
                };
                RoaCharacterParser.ApplyRoaHsvRemap(png, remaps);

                using var outBmp = new Bitmap(png);
                for (var x = 0; x < 2; x++)
                {
                    var px = outBmp.GetPixel(x, 0);
                    px.R.Should().BeGreaterThan(px.G, $"dark-shaded shader key pixel {x} must be recolored from lime-green to red");
                }
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public async Task WorkshopSonic_FullPlayabilityAnimationAudioAndShaderAudit()
        {
            if (!Directory.Exists(WorkshopSonicDir) || !Directory.Exists(Path.Combine(ShellRoot, "data", "character")))
                return;

            var work = Path.Combine(Path.GetTempPath(), "roa-sonic-play-" + Guid.NewGuid().ToString("N"));
            var fakeShell = Path.Combine(work, "shell");
            var outDir = Path.Combine(fakeShell, "expansions", "character", "Sonic_2_Test");
            Directory.CreateDirectory(outDir);
            var dataChar = Path.Combine(fakeShell, "data", "character");
            Directory.CreateDirectory(dataChar);
            var donor = Directory.EnumerateFiles(Path.Combine(ShellRoot, "data", "character"), "*.*").First();
            File.Copy(donor, Path.Combine(dataChar, Path.GetFileName(donor)), overwrite: true);

            try
            {
                var spec = RoaCharacterParser.Parse(WorkshopSonicDir, work, "Sonic 2");
                var destDir = await ExternalCharacterCompiler.CompileIntoExpansionAsync(
                    fakeShell, spec, "Sonic_2_Test", "Sonic_2");
                var swfPath = Path.Combine(destDir, "Sonic_2_Test.swf");

                File.Exists(swfPath).Should().BeTrue();
                var zipBytes = ExtractEmbeddedZip(swfPath);
                using var zms = new MemoryStream(zipBytes);
                using var zip = new ZipArchive(zms, ZipArchiveMode.Read);

                // 1. Complete moveset + hitboxes in roa_character.json
                var roaChar = JObject.Parse(ReadZipText(zip, "entities/roa_character.json"));
                var cData = roaChar["cData"] as JObject;
                cData.Should().NotBeNull();
                cData!["max_xSpeed"]!.Value<double>().Should().BeLessThanOrEqualTo(11.5, "run speed must be calibrated to SSF2 scale");
                var aData = roaChar["aData"] as JObject;
                aData.Should().NotBeNull();
                foreach (var state in new[]
                {
                    "a", "a_forward_tilt", "a_up_tilt", "a_down",
                    "a_forwardsmash", "a_up", "a_downsmash",
                    "a_air", "a_air_forward", "a_air_backward", "a_air_up", "a_air_down",
                    "b", "b_forward", "b_up", "b_down"
                })
                {
                    var st = aData![state] as JObject;
                    st.Should().NotBeNull($"attack state '{state}' must exist in aData");
                    var ab = st!["attackBoxes"]?["attackBox"] as JObject;
                    ab.Should().NotBeNull($"'{state}' must define attackBox");
                    ab!["damage"]!.Value<double>().Should().BeGreaterThan(0);
                    ab["effectSound"]!.Value<string>().Should().NotBeNullOrWhiteSpace();
                }

                // 2. Orientation, hurtboxes & hitboxes in character.entity
                var entity = JObject.Parse(ReadZipText(zip, "entities/character.entity"));
                var anims = ((JArray)entity["animations"]!).OfType<JObject>().ToDictionary(a => a["name"]!.ToString(), a => a);
                var layers = ((JArray)entity["layers"]!).OfType<JObject>().ToDictionary(l => l["$id"]!.ToString(), l => l);
                var keyframes = ((JArray)entity["keyframes"]!).OfType<JObject>().ToDictionary(k => k["$id"]!.ToString(), k => k);
                var symbols = ((JArray)entity["symbols"]!).OfType<JObject>().ToDictionary(s => s["$id"]!.ToString(), s => s);

                foreach (var reqAnim in new[]
                {
                    "stand", "walk_loop", "run", "jump_in", "fall_loop", "hurt",
                    "jab1", "aerial_neutral", "aerial_forward", "strong_forward_attack",
                    "special_neutral", "special_up", "emote", "crouch_loop"
                })
                {
                    anims.Should().ContainKey(reqAnim, $"required animation '{reqAnim}' must exist");
                }

                // Check stand sprite orientation (y < 0, feet near y = 0) and HURT_BOX above floor
                var standAnim = anims["stand"];
                var standLayerIds = ((JArray)standAnim["layers"]!).Select(x => x.ToString()).ToList();
                var hurtChecked = false;
                foreach (var lid in standLayerIds)
                {
                    var layer = layers[lid];
                    var lType = layer["type"]!.ToString();
                    var kfId = ((JArray)layer["keyframes"]!).First().ToString();
                    var sym = symbols[keyframes[kfId]["symbol"]!.ToString()];
                    if (lType == "IMAGE")
                    {
                        sym["y"]!.Value<double>().Should().BeLessThan(0, "stand sprite top-left y must be negative (above floor)");
                    }
                    else if (lType == "COLLISION_BOX")
                    {
                        var boxY = sym["y"]!.Value<double>();
                        var boxH = sym["scaleY"]!.Value<double>();
                        var shownY = -(boxY + boxH);
                        shownY.Should().BeGreaterThanOrEqualTo(-15);
                        (shownY + boxH).Should().BeGreaterThan(10, "hurtbox must extend above the floor");
                        boxH.Should().BeLessThanOrEqualTo(65, "hurtbox height must match RoA 2x world scale, not double-scaled");
                        hurtChecked = true;
                    }
                }
                hurtChecked.Should().BeTrue();

                // Check all attack hitbox sizes are reasonably proportioned (no 182px+ giant double-scaled boxes)
                foreach (var boxSym in symbols.Values.Where(s => s["type"]?.ToString() == "COLLISION_BOX"))
                {
                    boxSym["scaleX"]!.Value<double>().Should().BeLessThanOrEqualTo(125.0);
                    boxSym["scaleY"]!.Value<double>().Should().BeLessThanOrEqualTo(125.0);
                }

                // Check fair has active HIT_BOX
                var fairAnim = anims["aerial_forward"];
                var fairHasHitbox = ((JArray)fairAnim["layers"]!)
                    .Select(lid => layers[lid.ToString()])
                    .Any(l => l["type"]!.ToString() == "COLLISION_BOX"
                        && l["pluginMetadata"]?["com.fraymakers.FraymakersMetadata"]?["collisionBoxType"]?.ToString() == "HIT_BOX");
                fairHasHitbox.Should().BeTrue("aerial_forward must have an active HIT_BOX layer");

                // 3. Audio verification
                var wavEntries = zip.Entries.Where(e => e.FullName.StartsWith("audio/", StringComparison.OrdinalIgnoreCase) && e.FullName.EndsWith(".wav", StringComparison.OrdinalIgnoreCase)).ToList();
                wavEntries.Should().NotBeEmpty("ported character must bundle WAV SFX");
                foreach (var we in wavEntries.Take(8))
                {
                    using var ws = we.Open();
                    var hdr = new byte[12];
                    ws.Read(hdr, 0, 12).Should().Be(12);
                    Encoding.ASCII.GetString(hdr, 0, 4).Should().Be("RIFF");
                    Encoding.ASCII.GetString(hdr, 8, 4).Should().Be("WAVE");
                }
                var roaMeta = JObject.Parse(ReadZipText(zip, "entities/roa_meta.json"));
                var soundsMap = roaMeta["sounds"] as JObject;
                soundsMap.Should().NotBeNull();
                soundsMap!.Properties().Should().NotBeEmpty("roa_meta.json must map animation/action sounds");

                // 4. Palette shader pixel audit (no raw Sonic lime-green cuffs/shoes left)
                var standImgPath = zip.Entries.First(e => e.FullName.StartsWith("sprites/", StringComparison.OrdinalIgnoreCase) && e.FullName.EndsWith(".png", StringComparison.OrdinalIgnoreCase));
                using (var sStream = standImgPath.Open())
                using (var bmp = new Bitmap(sStream))
                {
                    var leftoverLime = CountLimeShaderPixels(bmp);
                    leftoverLime.Should().Be(0, "shader-key lime pixels must be fully recolored to base costume");
                }

                // 5. Native SWF tag verification (DefineBitsLossless2, FrameLabels, hitBox/attackBox, DefineSound)
                var swfBytes = SwfPackage.ToSwf(File.ReadAllBytes(swfPath));
                var swfStats = InspectNativeSwfTags(swfBytes);
                swfStats.DefineBitsLossless2Count.Should().BeGreaterThan(5, "native SWF must embed lossless crisp sprite bitmaps");
                swfStats.NonSmoothedShapeCount.Should().BeGreaterThan(5, "native SWF bitmap shapes must use non-smoothed 0x43 fill");
                swfStats.DefineShape3Count.Should().BeGreaterThan(0, "native SWF must embed DefineShape3 invisible hitbox primitive");
                swfStats.DefineSoundCount.Should().BeGreaterThan(0, "native SWF must embed DefineSound WAV SFX");
                swfStats.FrameLabels.Should().Contain(new[] { "stand", "walk", "run", "a", "a_air_forward", "b", "win", "lose", "crash", "flying", "stunned", "tech_ground", "tech_roll" });
                swfStats.PlacedInstanceNames.Should().Contain(new[] { "stance", "hitBox", "attackBox" });
                swfStats.DoAbcText.Should().Contain("Sonic_2");
                swfStats.DoAbcText.Should().Contain("Sonic_2_Ext");
                swfStats.DoAbcText.Should().NotContain("__ROACHAR_ID_PLACEHOLDER", "placeholder must be renamed in DoABC to prevent Error #1065");

                // 6. UI Asset checks
                var assetsDir = Path.Combine(outDir, "assets");
                AssertPngValid(Path.Combine(assetsDir, "select.png"), 74, 62);
                AssertPngValid(Path.Combine(assetsDir, "charselect.png"), 192, 192);
                AssertPngValid(Path.Combine(assetsDir, "stock.png"), 28, 28);
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { }
            }
        }

        private static int CountLimeShaderPixels(Bitmap bmp)
        {
            var hits = 0;
            for (var y = 0; y < bmp.Height; y++)
            {
                for (var x = 0; x < bmp.Width; x++)
                {
                    var p = bmp.GetPixel(x, y);
                    if (p.A < 32) continue;
                    if ((p.R == 88 && p.G == 133 && p.B == 0)
                        || (p.R == 129 && p.G == 194 && p.B == 0)
                        || (p.R == 173 && p.G == 255 && p.B == 0))
                    {
                        hits++;
                    }
                }
            }
            return hits;
        }

        private static void AssertPngValid(string path, int w, int h)
        {
            File.Exists(path).Should().BeTrue($"{Path.GetFileName(path)} must exist");
            using var bmp = new Bitmap(path);
            bmp.Width.Should().Be(w);
            bmp.Height.Should().Be(h);
            var nonEmpty = 0;
            for (var y = 0; y < bmp.Height; y++)
            {
                for (var x = 0; x < bmp.Width; x++)
                {
                    var p = bmp.GetPixel(x, y);
                    if (p.A > 20 && (p.R + p.G + p.B) > 15)
                        nonEmpty++;
                }
            }
            nonEmpty.Should().BeGreaterThan((w * h) / 20, $"{Path.GetFileName(path)} must not be blank or all-black");
        }

        private sealed record SwfTagStats(
            int DefineBitsLossless2Count,
            int NonSmoothedShapeCount,
            int DefineShape3Count,
            int DefineSoundCount,
            HashSet<string> FrameLabels,
            HashSet<string> PlacedInstanceNames,
            string DoAbcText);

        private static SwfTagStats InspectNativeSwfTags(byte[] fws)
        {
            var lossless2 = 0;
            var nonSmoothShapes = 0;
            var shape3 = 0;
            var sounds = 0;
            var labels = new HashSet<string>(StringComparer.Ordinal);
            var names = new HashSet<string>(StringComparer.Ordinal);
            var abcSb = new StringBuilder();

            void ScanTags(byte[] buf, int start, int end, bool inSprite)
            {
                var p = start;
                while (p + 2 <= end)
                {
                    var hdr = BitConverter.ToUInt16(buf, p);
                    p += 2;
                    var code = (ushort)(hdr >> 6);
                    var len = hdr & 0x3F;
                    if (len == 0x3F)
                    {
                        if (p + 4 > end) break;
                        len = BitConverter.ToInt32(buf, p);
                        p += 4;
                    }
                    if (p + len > end) break;
                    if (code == 0) break;

                    if (code == 36) lossless2++;
                    else if (code == 32) shape3++;
                    else if (code == 82) abcSb.Append(Encoding.UTF8.GetString(buf, p, len));
                    else if (code == 14) sounds++;
                    else if (code == 2)
                    {
                        // Check if FillStyle0 == 0x43 (non-smoothed clipped bitmap)
                        var span = buf.AsSpan(p, len);
                        if (span.IndexOf((byte)0x43) >= 0) nonSmoothShapes++;
                    }
                    else if (code == 43)
                    {
                        var z = Array.IndexOf<byte>(buf, 0, p, len);
                        var slen = z >= 0 ? z - p : len;
                        labels.Add(Encoding.UTF8.GetString(buf, p, slen));
                    }
                    else if (code == 26 && len >= 4)
                    {
                        var flags = buf[p];
                        if ((flags & 0x20) != 0)
                        {
                            var q = p + 3;
                            if ((flags & 0x02) != 0) q += 2; // HasCharacter
                            if ((flags & 0x04) != 0 && q < p + len) // HasMatrix
                            {
                                var bitPos = 0;
                                int ReadBits(int n)
                                {
                                    var v = 0;
                                    for (var bi = 0; bi < n; bi++)
                                    {
                                        var b = buf[q + (bitPos >> 3)];
                                        v = (v << 1) | ((b >> (7 - (bitPos & 7))) & 1);
                                        bitPos++;
                                    }
                                    return v;
                                }
                                if (ReadBits(1) == 1) { var nb = ReadBits(5); ReadBits(nb * 2); }
                                if (ReadBits(1) == 1) { var nb = ReadBits(5); ReadBits(nb * 2); }
                                var tb = ReadBits(5); ReadBits(tb * 2);
                                q += (bitPos + 7) / 8;
                            }
                            if ((flags & 0x10) != 0) q += 2; // HasRatio
                            if (q < p + len)
                            {
                                var z = Array.IndexOf<byte>(buf, 0, q, (p + len) - q);
                                var slen = z >= 0 ? z - q : (p + len) - q;
                                names.Add(Encoding.UTF8.GetString(buf, q, slen));
                            }
                        }
                    }
                    else if (!inSprite && code == 39 && len >= 4)
                    {
                        ScanTags(buf, p + 4, p + len, true);
                    }
                    p += len;
                }
            }

            var nbits = fws[8] >> 3;
            var rectBytes = ((5 + nbits * 4) + 7) / 8;
            ScanTags(fws, 8 + rectBytes + 4, fws.Length, false);
            return new SwfTagStats(lossless2, nonSmoothShapes, shape3, sounds, labels, names, abcSb.ToString());
        }

        private static byte[] ExtractEmbeddedZip(string swfPath)
        {
            var fws = SwfPackage.ToSwf(File.ReadAllBytes(swfPath));
            var nbits = fws[8] >> 3;
            var rectBytes = ((5 + nbits * 4) + 7) / 8;
            var p = 8 + rectBytes + 4;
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
                if (code == 87 && len >= 10 && fws[p + 6] == 0x50 && fws[p + 7] == 0x4B && fws[p + 8] == 0x03 && fws[p + 9] == 0x04)
                {
                    var zip = new byte[len - 6];
                    Buffer.BlockCopy(fws, p + 6, zip, 0, zip.Length);
                    return zip;
                }
                if (code == 0) break;
                p += len;
            }
            throw new InvalidOperationException("Embedded FrayZip PK\\x03\\x04 not found in DefineBinaryData of " + swfPath);
        }

        private static string ReadZipText(ZipArchive zip, string entryName)
        {
            var e = zip.GetEntry(entryName) ?? throw new FileNotFoundException(entryName);
            using var sr = new StreamReader(e.Open(), Encoding.UTF8);
            return sr.ReadToEnd();
        }

        private static void WriteStrip(string path, int frameW, int frameH, int count, Color color)
        {
            using var bmp = new Bitmap(frameW * count, frameH, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                using var br = new SolidBrush(color);
                for (var i = 0; i < count; i++)
                    g.FillRectangle(br, i * frameW + 4, 4, frameW - 8, frameH - 4);
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }
}

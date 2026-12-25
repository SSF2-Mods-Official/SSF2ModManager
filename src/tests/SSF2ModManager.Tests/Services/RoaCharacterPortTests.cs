using System;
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
    public class RoaCharacterPortTests
    {
        [Fact]
        public void RoaCharacterParser_ParsesSyntheticWorkshopCharacter_AndBuildsValidFrayZip()
        {
            var dir = Path.Combine(Path.GetTempPath(), "roa-char-synth-" + Guid.NewGuid().ToString("N"));
            var sprites = Path.Combine(dir, "sprites");
            var attacks = Path.Combine(dir, "scripts", "attacks");
            var work = Path.Combine(dir, "work");
            Directory.CreateDirectory(sprites);
            Directory.CreateDirectory(attacks);

            try
            {
                File.WriteAllText(Path.Combine(dir, "config.ini"),
                    "[general]\nname=\"Synth Fighter\"\nauthor=\"Tester\"\ntype=\"0\"\nurl=\"999001\"\n");
                File.WriteAllText(Path.Combine(dir, "scripts", "init.gml"),
                    "char_height = 50;\nwalk_speed = 3.5;\ndash_speed = 7.2;\njump_speed = 12;\n");
                File.WriteAllText(Path.Combine(dir, "scripts", "load.gml"),
                    "sprite_change_offset(\"idle\", 16, 32);\nsprite_change_offset(\"jab\", 16, 32);\nsprite_change_offset(\"nspecial\", 16, 32);\n");
                File.WriteAllText(Path.Combine(dir, "scripts", "colors.gml"),
                    "set_color_profile_slot(0, 0, 200, 50, 50);\nset_color_profile_slot(1, 0, 50, 120, 220);\n");
                File.WriteAllText(Path.Combine(attacks, "jab.gml"),
                    "set_attack_value(AT_JAB, AG_SPRITE, sprite_get(\"jab\"));\n" +
                    "set_window_value(AT_JAB, 1, AG_WINDOW_LENGTH, 4);\n" +
                    "set_window_value(AT_JAB, 2, AG_WINDOW_LENGTH, 6);\n" +
                    "set_hitbox_value(AT_JAB, 1, HG_WINDOW, 2);\n" +
                    "set_hitbox_value(AT_JAB, 1, HG_DAMAGE, 5);\n" +
                    "set_hitbox_value(AT_JAB, 1, HG_HITBOX_X, 24);\n" +
                    "set_hitbox_value(AT_JAB, 1, HG_HITBOX_Y, -20);\n");
                File.WriteAllText(Path.Combine(attacks, "nspecial.gml"),
                    "set_attack_value(AT_NSPECIAL, AG_SPRITE, sprite_get(\"nspecial\"));\n" +
                    "set_window_value(AT_NSPECIAL, 1, AG_WINDOW_LENGTH, 6);\n" +
                    "set_hitbox_value(AT_NSPECIAL, 1, HG_HITBOX_TYPE, 2);\n" +
                    "set_hitbox_value(AT_NSPECIAL, 1, HG_PROJECTILE_SPRITE, sprite_get(\"proj\"));\n" +
                    "set_hitbox_value(AT_NSPECIAL, 1, HG_PROJECTILE_HSPEED, 8);\n");

                WriteStrip(Path.Combine(sprites, "idle_strip4.png"), 32, 32, 4, Color.Red);
                WriteStrip(Path.Combine(sprites, "jab_strip3.png"), 32, 32, 3, Color.Orange);
                WriteStrip(Path.Combine(sprites, "nspecial_strip2.png"), 32, 32, 2, Color.Blue);
                WriteStrip(Path.Combine(sprites, "proj_strip2.png"), 16, 16, 2, Color.Cyan);

                var spec = RoaCharacterParser.Parse(dir, work);
                spec.DisplayName.Should().Be("Synth Fighter");
                spec.Animations.Should().ContainKeys("stand", "jab1", "special_neutral", "grab", "shield_loop", "hang", "ledge_attack");
                spec.Animations["jab1"].Hitboxes.Should().ContainSingle(h => Math.Abs(h.Damage - 5) < 0.01);
                spec.Projectiles.Should().ContainSingle(p => p.Slot == "nspec");
                spec.Costumes.Should().HaveCount(2);

                var zipBytes = ExternalCharacterCompiler.BuildFrayZipBytes(spec, "Synth_Fighter");
                // Verify FrayZip local header has PK\x03\x04 and non-zero compressed size
                BitConverter.ToUInt32(zipBytes, 0).Should().Be(0x04034B50u);
                BitConverter.ToUInt32(zipBytes, 18).Should().BeGreaterThan(0u);

                using var zms = new MemoryStream(zipBytes);
                using var zip = new ZipArchive(zms, ZipArchiveMode.Read);
                zip.GetEntry("entities/character.entity").Should().NotBeNull();
                zip.GetEntry("entities/roa_character.json").Should().NotBeNull();
                zip.GetEntry("entities/roa_meta.json").Should().NotBeNull();
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }

        [Fact]
        public async Task ExternalCharacterCompiler_StampsWorkshopAndVanilla_WhenLocalShellExists()
        {
            var shell = @"C:\Users\<you>\Documents\GitHub\SSF2 Shell Base\Build";
            if (!Directory.Exists(Path.Combine(shell, "data", "character")))
                return;

            var work = Path.Combine(Path.GetTempPath(), "roa-char-compile-" + Guid.NewGuid().ToString("N"));
            var fakeShell = Path.Combine(work, "shell");
            Directory.CreateDirectory(fakeShell);

            try
            {
                // Symlink/point data & expansions to work dir by copying/using real donor shell for compile
                var chars = RoaCharacterScanner.ScanCharacters(null);
                var wsChar = chars.FirstOrDefault(c => !c.IsVanilla);
                if (wsChar != null)
                {
                    var spec = RoaCharacterParser.Parse(wsChar.FolderPath, Path.Combine(work, "ws"));
                    var dest = await ExternalCharacterCompiler.CompileIntoExpansionAsync(shell, spec, "_test_ws_char", "test_ws_char");
                    try
                    {
                        var swf = Path.Combine(dest, "_test_ws_char.swf");
                        File.Exists(swf).Should().BeTrue();
                        new FileInfo(swf).Length.Should().BeGreaterThan(5000);
                        File.Exists(Path.Combine(dest, "assets", "charselect.png")).Should().BeTrue();
                        File.Exists(Path.Combine(dest, "assets", "select.png")).Should().BeTrue();
                        File.Exists(Path.Combine(dest, "costumes.json")).Should().BeTrue();
                    }
                    finally
                    {
                        try { Directory.Delete(dest, true); } catch { }
                    }
                }

                var vanChar = chars.FirstOrDefault(c => c.IsVanilla);
                if (vanChar != null)
                {
                    var spec = RoaVanillaCharacterExtractor.ExtractCharacter(vanChar.FolderPath, Path.Combine(work, "van"));
                    var dest = await ExternalCharacterCompiler.CompileIntoExpansionAsync(shell, spec, "_test_van_char", "test_van_char");
                    try
                    {
                        var swf = Path.Combine(dest, "_test_van_char.swf");
                        File.Exists(swf).Should().BeTrue();
                        new FileInfo(swf).Length.Should().BeGreaterThan(5000);
                        File.Exists(Path.Combine(dest, "assets", "charselect.png")).Should().BeTrue();
                    }
                    finally
                    {
                        try { Directory.Delete(dest, true); } catch { }
                    }
                }
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { }
            }
        }

        private static void WriteStrip(string path, int fw, int fh, int frames, Color col)
        {
            using var bmp = new Bitmap(fw * frames, fh, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                using var br = new SolidBrush(col);
                for (var i = 0; i < frames; i++)
                    g.FillRectangle(br, i * fw + 4, 4, fw - 8, fh - 4);
            }
            bmp.Save(path, ImageFormat.Png);
        }
    }
}

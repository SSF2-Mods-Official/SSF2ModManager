using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests
{
    public class CssIconEditorServiceTests
    {
        [Fact]
        public void LoadCharacterItem_PrefersSelectSrcOverCharselect()
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "ssf2mm_cssicon_" + Guid.NewGuid().ToString("N"));
            try
            {
                var assetsDir = Path.Combine(tempDir, "assets");
                Directory.CreateDirectory(assetsDir);
                File.WriteAllText(Path.Combine(tempDir, "info.json"), """{"id":"sonic","name":"Sonic"}""");
                WriteSolidPng(Path.Combine(assetsDir, "select_src.png"), 16, 16, Color.Red);
                WriteSolidPng(Path.Combine(assetsDir, "charselect.png"), 32, 32, Color.Blue);

                var item = CssIconEditorService.LoadCharacterItem(tempDir);

                item.Should().NotBeNull();
                item!.BustPath.Should().NotBeNull();
                Path.GetFileName(item.BustPath).Should().Be("select_src.png");
            }
            finally
            {
                try { Directory.Delete(tempDir, recursive: true); } catch { }
            }
        }

        [Fact]
        public void WriteSelectChip_PreservesSavedCssIconTransform()
        {
            var shellRoot = Path.Combine(Path.GetTempPath(), "ssf2mm_chip_" + Guid.NewGuid().ToString("N"));
            try
            {
                var templateDir = Path.Combine(shellRoot, "data", "ssf2mm", "templates");
                var charDir = Path.Combine(shellRoot, "expansions", "character", "sonic");
                var assetsDir = Path.Combine(charDir, "assets");
                Directory.CreateDirectory(templateDir);
                Directory.CreateDirectory(assetsDir);

                var donorPath = Path.Combine(templateDir, "select.png");
                WriteSolidPng(donorPath, 44, 44, Color.FromArgb(255, 20, 40, 80));

                var bustPath = Path.Combine(assetsDir, "select_src.png");
                using (var bustBmp = new Bitmap(64, 64, PixelFormat.Format32bppArgb))
                using (var g = Graphics.FromImage(bustBmp))
                {
                    g.Clear(Color.Red);
                    using var blue = new SolidBrush(Color.Blue);
                    g.FillRectangle(blue, 32, 0, 32, 64);
                    bustBmp.Save(bustPath, ImageFormat.Png);
                }

                var savedTransform = new CssIconTransform
                {
                    Zoom = 2.0,
                    OffsetX = 40.0,
                    OffsetY = 40.0,
                    FlipHorizontal = false
                };

                File.WriteAllText(Path.Combine(charDir, "info.json"), """
                {
                  "id": "sonic",
                  "name": "Sonic",
                  "cssIconTransform": {
                    "zoom": 2.0,
                    "offsetX": 40.0,
                    "offsetY": 40.0,
                    "flipHorizontal": false
                  }
                }
                """);

                CssSelectChipPng.WriteSelectChip(assetsDir, "Sonic");

                var outPath = Path.Combine(assetsDir, "select.png");
                File.Exists(outPath).Should().BeTrue();

                using var donor = CssIconEditorService.LoadBitmapUnlocked(donorPath);
                using var bust = CssIconEditorService.LoadBitmapUnlocked(bustPath);
                using var expected = CssIconEditorService.RenderChip(donor, bust, "SONIC", savedTransform);
                using var defaultChip = CssIconEditorService.RenderChip(donor, bust, "SONIC", transform: null);
                using var actual = CssIconEditorService.LoadBitmapUnlocked(outPath);

                BitmapsEqual(actual, expected).Should().BeTrue("saved cssIconTransform should be applied when rewriting select.png");
                BitmapsEqual(actual, defaultChip).Should().BeFalse("output should differ from default un-transformed render");
            }
            finally
            {
                try { Directory.Delete(shellRoot, recursive: true); } catch { }
            }
        }

        private static void WriteSolidPng(string path, int w, int h, Color color)
        {
            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
                g.Clear(color);
            bmp.Save(path, ImageFormat.Png);
        }

        private static bool BitmapsEqual(Bitmap a, Bitmap b)
        {
            if (a.Width != b.Width || a.Height != b.Height)
                return false;
            for (var y = 0; y < a.Height; y++)
            {
                for (var x = 0; x < a.Width; x++)
                {
                    if (a.GetPixel(x, y).ToArgb() != b.GetPixel(x, y).ToArgb())
                        return false;
                }
            }
            return true;
        }
    }
}

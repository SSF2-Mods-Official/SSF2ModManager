using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class CssIconEditorServiceTests
    {
        private static Bitmap CreateDonorTemplate()
        {
            // Mimics data/ssf2mm/templates/select.png (44x44):
            // 2px outer black border, dark navy name bar y=2..12, blue portrait plate (2,13,40,29).
            var bmp = new Bitmap(44, 44, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(255, 0, 0, 0));
                using (var barBrush = new SolidBrush(Color.FromArgb(255, 22, 34, 62)))
                    g.FillRectangle(barBrush, 2, 2, 40, 10);
                using (var plateBrush = new SolidBrush(Color.FromArgb(255, 64, 128, 220)))
                    g.FillRectangle(plateBrush, 2, 13, 40, 29);
            }
            return bmp;
        }

        private static Bitmap CreateSolidBust(int w, int h, Color color)
        {
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
                g.Clear(color);
            return bmp;
        }

        private static Bitmap CreateTwoToneBust(int w, int h, Color leftColor, Color rightColor)
        {
            var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                using var lb = new SolidBrush(leftColor);
                using var rb = new SolidBrush(rightColor);
                g.FillRectangle(lb, 0, 0, w / 2, h);
                g.FillRectangle(rb, w / 2, 0, w - w / 2, h);
            }
            return bmp;
        }

        [Fact]
        public void RenderChip_StrictlyMasksBustInsidePlate_EvenWhenZoomedAndPanned()
        {
            using var donor = CreateDonorTemplate();
            using var bust = CreateSolidBust(120, 120, Color.FromArgb(255, 255, 0, 200));

            using var chip = CssIconEditorService.RenderChip(
                donor,
                bust,
                "MARIO",
                new CssIconTransform { Zoom = 4.0, OffsetX = 120, OffsetY = -120 });

            Assert.Equal(CssIconEditorService.ChipSize, chip.Width);
            Assert.Equal(CssIconEditorService.ChipSize, chip.Height);

            // Outer black border (top-left, top-right, bottom-left, bottom-right) must remain black.
            Assert.Equal(Color.FromArgb(255, 0, 0, 0), chip.GetPixel(0, 0));
            Assert.Equal(Color.FromArgb(255, 0, 0, 0), chip.GetPixel(351, 0));
            Assert.Equal(Color.FromArgb(255, 0, 0, 0), chip.GetPixel(0, 351));
            Assert.Equal(Color.FromArgb(255, 0, 0, 0), chip.GetPixel(351, 351));
            // Left and right frame edges beside the plate (x=4 and x=348 at y=200) must stay black.
            Assert.Equal(Color.FromArgb(255, 0, 0, 0), chip.GetPixel(4, 200));
            Assert.Equal(Color.FromArgb(255, 0, 0, 0), chip.GetPixel(348, 200));
            // Name bar corner (x=20, y=20) must not have magenta bleed from the bust.
            var barPx = chip.GetPixel(20, 20);
            Assert.True(barPx.R < 80, $"Expected dark bar pixel at (20,20), got {barPx}");

            // Inside the plate (center), bust pixels must appear.
            var platePx = chip.GetPixel(200, 200);
            Assert.True(platePx.R > 220 && platePx.B > 170, $"Expected magenta bust pixel inside plate, got {platePx}");
        }

        [Fact]
        public void RenderChip_FlipHorizontal_MirrorsBustInsidePlate()
        {
            using var donor = CreateDonorTemplate();
            using var bust = CreateTwoToneBust(160, 120, Color.FromArgb(255, 220, 30, 30), Color.FromArgb(255, 30, 220, 30));

            using var normal = CssIconEditorService.RenderChip(donor, bust, "TEST", new CssIconTransform { FlipHorizontal = false });
            using var flipped = CssIconEditorService.RenderChip(donor, bust, "TEST", new CssIconTransform { FlipHorizontal = true });

            // Plate is (16, 104, 320, 232): x=96 is left half, x=256 is right half.
            var normalLeft = normal.GetPixel(96, 220);
            var normalRight = normal.GetPixel(256, 220);
            var flippedLeft = flipped.GetPixel(96, 220);
            var flippedRight = flipped.GetPixel(256, 220);

            Assert.True(normalLeft.R > 180 && normalLeft.G < 80);
            Assert.True(normalRight.G > 180 && normalRight.R < 80);
            Assert.True(flippedLeft.G > 180 && flippedLeft.R < 80);
            Assert.True(flippedRight.R > 180 && flippedRight.G < 80);
        }

        [Theory]
        [InlineData("MARIO")]
        [InlineData("BANDANA DEE")]
        [InlineData("CAPTAIN FALCON")]
        public void RenderChip_DrawsWhiteNameplatePixelsInTopBar(string label)
        {
            using var donor = CreateDonorTemplate();
            using var chip = CssIconEditorService.RenderChip(donor, null, label);

            var brightPixels = 0;
            for (var y = 16; y < 104; y++)
            {
                for (var x = 16; x < 336; x++)
                {
                    var px = chip.GetPixel(x, y);
                    if (px.R > 200 && px.G > 200 && px.B > 200)
                        brightPixels++;
                }
            }

            Assert.True(brightPixels > 50, $"Expected visible white nameplate text for '{label}', found only {brightPixels} bright pixels.");
        }

        [Fact]
        public void TransformClamp_AllowsUnboundedFiniteOffsets()
        {
            var t = new CssIconTransform { Zoom = 2.5, OffsetX = 1250.5, OffsetY = -1800.0 }.Clamp();
            Assert.Equal(1250.5, t.OffsetX);
            Assert.Equal(-1800.0, t.OffsetY);

            var bad = new CssIconTransform { OffsetX = double.NaN, OffsetY = double.PositiveInfinity }.Clamp();
            Assert.Equal(0.0, bad.OffsetX);
            Assert.Equal(0.0, bad.OffsetY);
        }

        [Fact]
        public void SplitNameplateLines_DoubleSpaceCreatesNewLine()
        {
            Assert.Equal(new[] { "DR.", "MARIO" }, CssIconEditorService.SplitNameplateLines("Dr.  Mario"));
            Assert.Equal(new[] { "MR.", "GAME & WATCH" }, CssIconEditorService.SplitNameplateLines("Mr.   Game & Watch"));
            Assert.Equal(new[] { "BANDANA DEE" }, CssIconEditorService.SplitNameplateLines("Bandana Dee"));
        }

        [Fact]
        public void RenderChip_DoubleSpaceForcesTwoDistinctRowsInNameplate()
        {
            using var donor = CreateDonorTemplate();
            // Short label "DR. MARIO" normally fits on one line; "DR.  MARIO" forces two stacked lines.
            using var oneLine = CssIconEditorService.RenderChip(donor, null, "DR. MARIO");
            using var twoLines = CssIconEditorService.RenderChip(donor, null, "DR.  MARIO");

            // Check that row near the vertical midpoint (y=58..61) has a dark gap between the two lines,
            // while both upper (y=26..48) and lower (y=70..92) bands contain white glyphs.
            int CountBrightInBand(Bitmap bmp, int yStart, int yEnd)
            {
                var count = 0;
                for (var y = yStart; y <= yEnd; y++)
                    for (var x = 16; x < 336; x++)
                    {
                        var px = bmp.GetPixel(x, y);
                        if (px.R > 200 && px.G > 200 && px.B > 200)
                            count++;
                    }
                return count;
            }

            Assert.True(CountBrightInBand(twoLines, 22, 50) > 40);
            Assert.True(CountBrightInBand(twoLines, 66, 96) > 40);
            // Midline of single-line text has lots of bright pixels; midline between two forced lines has fewer.
            var oneMid = CountBrightInBand(oneLine, 56, 62);
            var twoMid = CountBrightInBand(twoLines, 56, 62);
            Assert.True(twoMid < oneMid, $"Expected gap between two forced lines (twoMid={twoMid}, oneMid={oneMid})");
        }

        [Fact]
        public void ListExpansionCharacters_ReturnsSortedAndSkipsInternalFolders()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm_cssicon_list_" + Guid.NewGuid().ToString("N"));
            try
            {
                var charsDir = Path.Combine(root, "expansions", "character");
                Directory.CreateDirectory(Path.Combine(charsDir, "_ui_tpl_donor"));
                Directory.CreateDirectory(Path.Combine(charsDir, ".hidden"));

                var zeldaDir = Path.Combine(charsDir, "z_hero");
                Directory.CreateDirectory(Path.Combine(zeldaDir, "assets"));
                File.WriteAllText(Path.Combine(zeldaDir, "info.json"), "{\"name\":\"Zelda Prime\"}");

                var alphaDir = Path.Combine(charsDir, "alpha_char");
                Directory.CreateDirectory(Path.Combine(alphaDir, "assets"));
                File.WriteAllText(Path.Combine(alphaDir, "info.json"), "{\"name\":\"Alpha Hero\"}");
                using (var bust = CreateSolidBust(32, 32, Color.Red))
                    bust.Save(Path.Combine(alphaDir, "assets", "charselect.png"), ImageFormat.Png);

                var items = CssIconEditorService.ListExpansionCharacters(root);

                Assert.Equal(2, items.Count);
                Assert.Equal("alpha_char", items[0].Id);
                Assert.Equal("Alpha Hero", items[0].DisplayName);
                Assert.EndsWith("charselect.png", items[0].BustPath ?? "", StringComparison.OrdinalIgnoreCase);
                Assert.Equal("z_hero", items[1].Id);
                Assert.Null(items[1].BustPath);
            }
            finally
            {
                if (Directory.Exists(root))
                    Directory.Delete(root, recursive: true);
            }
        }

        [Fact]
        public void SaveCssIcon_RespectsReplaceCharselectAndUpdateDisplayNameFlags()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm_cssicon_save_" + Guid.NewGuid().ToString("N"));
            try
            {
                // Set up donor template.
                var tplPath = Path.Combine(root, "data", "ssf2mm", "templates", "select.png");
                Directory.CreateDirectory(Path.GetDirectoryName(tplPath)!);
                using (var donor = CreateDonorTemplate())
                    donor.Save(tplPath, ImageFormat.Png);

                // Set up character folder.
                var charDir = Path.Combine(root, "expansions", "character", "my_hero");
                var assetsDir = Path.Combine(charDir, "assets");
                Directory.CreateDirectory(assetsDir);
                File.WriteAllText(Path.Combine(charDir, "info.json"), "{\"name\":\"Old Name\",\"author\":\"Tester\"}");

                var origBustPath = Path.Combine(assetsDir, "charselect.png");
                using (var origBust = CreateSolidBust(64, 64, Color.FromArgb(255, 20, 40, 220)))
                    origBust.Save(origBustPath, ImageFormat.Png);

                // Stale sidecar cache should be cleared on save.
                var sidecarPath = Path.Combine(charDir, CharacterSelectPreviewService.PreviewFileName);
                File.WriteAllBytes(sidecarPath, new byte[] { 1, 2, 3 });

                // External replacement image.
                var customBustPath = Path.Combine(root, "custom_portrait.png");
                using (var customBust = CreateSolidBust(90, 90, Color.FromArgb(255, 240, 180, 20)))
                    customBust.Save(customBustPath, ImageFormat.Png);

                var item = CssIconEditorService.ListExpansionCharacters(root)[0];

                // 1) Save WITHOUT replacing charselect or info.json name.
                var selectOut = CssIconEditorService.SaveCssIcon(root, item, new CssIconSaveOptions
                {
                    DisplayLabel = "NEW LABEL",
                    CustomBustPath = customBustPath,
                    ReplaceCharselect = false,
                    UpdateInfoDisplayName = false,
                    Transform = new CssIconTransform { Zoom = 1.2, OffsetX = 10, OffsetY = -5 }
                });

                Assert.True(File.Exists(selectOut));
                Assert.False(File.Exists(sidecarPath));
                using (var savedSelect = CssIconEditorService.LoadBitmapUnlocked(selectOut))
                {
                    Assert.Equal(352, savedSelect.Width);
                    Assert.Equal(352, savedSelect.Height);
                }
                using (var stillOrig = CssIconEditorService.LoadBitmapUnlocked(origBustPath))
                {
                    Assert.Equal(64, stillOrig.Width);
                }
                var info1 = JObject.Parse(File.ReadAllText(Path.Combine(charDir, "info.json")));
                Assert.Equal("Old Name", info1["name"]?.ToString());
                Assert.Equal("Tester", info1["author"]?.ToString());
                Assert.Contains("id=my_hero", info1["selectFromHead"]?.ToString() ?? "");

                // 2) Save WITH replacing charselect and updating info.json display name (double-space line break collapses to single space in info.json).
                CssIconEditorService.SaveCssIcon(root, item, new CssIconSaveOptions
                {
                    DisplayLabel = "Renamed  Hero",
                    CustomBustPath = customBustPath,
                    ReplaceCharselect = true,
                    UpdateInfoDisplayName = true
                });

                using (var replacedBust = CssIconEditorService.LoadBitmapUnlocked(origBustPath))
                {
                    Assert.Equal(90, replacedBust.Width);
                    Assert.Equal(90, replacedBust.Height);
                }
                var info2 = JObject.Parse(File.ReadAllText(Path.Combine(charDir, "info.json")));
                Assert.Equal("Renamed Hero", info2["name"]?.ToString());
                Assert.Equal("Tester", info2["author"]?.ToString());
            }
            finally
            {
                if (Directory.Exists(root))
                    Directory.Delete(root, recursive: true);
            }
        }

        [Fact]
        public void ApplyBaseRecolor_RemapsPaletteSwapAndAdjustColor_AndSaveHonorsToggle()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm_cssicon_recolor_" + Guid.NewGuid().ToString("N"));
            try
            {
                var tplPath = Path.Combine(root, "data", "ssf2mm", "templates", "select.png");
                Directory.CreateDirectory(Path.GetDirectoryName(tplPath)!);
                using (var donor = CreateDonorTemplate())
                    donor.Save(tplPath, ImageFormat.Png);

                var charDir = Path.Combine(root, "expansions", "character", "beta_hero");
                var assetsDir = Path.Combine(charDir, "assets");
                Directory.CreateDirectory(assetsDir);
                File.WriteAllText(Path.Combine(charDir, "info.json"), "{\"name\":\"Beta Hero\",\"engine\":\"beta\",\"v09b\":false}");

                // Base costume swaps magenta (0xFFFF00FF) -> green (0xFF20E040) and adds +10 brightness.
                File.WriteAllText(Path.Combine(charDir, "costumes.json"),
                    "[{\"base\":true,\"brightness\":10,\"contrast\":0,\"saturation\":0,\"hue\":0,\"paletteSwap\":{\"colors\":[],\"replacements\":[]},\"paletteSwapPA\":{\"colors\":[4294902015],\"replacements\":[4280344640]}}]");

                using (var bust = CreateSolidBust(64, 64, Color.FromArgb(255, 255, 0, 255)))
                    bust.Save(Path.Combine(assetsDir, "charselect.png"), ImageFormat.Png);

                var item = CssIconEditorService.ListExpansionCharacters(root)[0];
                Assert.True(item.IsBeta);
                Assert.True(item.HasBaseRecolor);

                // Save WITH ApplyBaseRecolor = true -> plate pixels should be green (+10 brightness -> ~42,234,74).
                var outOn = CssIconEditorService.SaveCssIcon(root, item, new CssIconSaveOptions
                {
                    DisplayLabel = "BETA HERO",
                    ApplyBaseRecolor = true
                });
                using (var chipOn = CssIconEditorService.LoadBitmapUnlocked(outOn))
                {
                    var px = chipOn.GetPixel(176, 220);
                    Assert.True(px.G > 200 && px.R < 80, $"Expected recolored green pixel inside plate, got {px}");
                }

                // Save WITH ApplyBaseRecolor = false -> plate pixels stay raw magenta.
                var outOff = CssIconEditorService.SaveCssIcon(root, item, new CssIconSaveOptions
                {
                    DisplayLabel = "BETA HERO",
                    ApplyBaseRecolor = false
                });
                using (var chipOff = CssIconEditorService.LoadBitmapUnlocked(outOff))
                {
                    var px = chipOff.GetPixel(176, 220);
                    Assert.True(px.R > 220 && px.B > 220 && px.G < 40, $"Expected raw magenta pixel inside plate, got {px}");
                }
            }
            finally
            {
                if (Directory.Exists(root))
                    Directory.Delete(root, recursive: true);
            }
        }
    }
}

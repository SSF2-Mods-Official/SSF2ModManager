using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class CssSelectChipPngTests
    {
        [Fact]
        public void WriteSelectChip_LittleMac_UsesDonorSizeAndPlateColor()
        {
            var shell = Environment.GetEnvironmentVariable("SSF2_SHELL_BUILD");
            if (string.IsNullOrWhiteSpace(shell))
                return;
            var donor = CssSelectChipPng.ResolveDonorSelectBase(
                Path.Combine(shell, "expansions", "character", "littlemac", "assets"));
            if (donor == null || !File.Exists(donor))
                return;

            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-chip-" + Path.GetRandomFileName());
            var packAssets = Path.Combine(root, "littlemac", "assets");
            Directory.CreateDirectory(packAssets);
            // ResolveDonorSelectBase uses Build data/ssf2mm/templates/select.png when present.
            try
            {
                using (var src = new Bitmap(40, 50, PixelFormat.Format32bppArgb))
                {
                    using var g = Graphics.FromImage(src);
                    g.Clear(Color.FromArgb(255, 40, 180, 60));
                    src.Save(Path.Combine(packAssets, CssSelectChipPng.SelectSrcFileName), ImageFormat.Png);
                }
                File.WriteAllText(Path.Combine(packAssets, CssSelectChipPng.NameFileName), "Little Mac");

                var label = CssSelectChipPng.WriteSelectChip(packAssets);
                label.Should().Be("LITTLE MAC");

                var outPath = Path.Combine(packAssets, CssSelectChipPng.SelectFileName);
                using (var chip = new Bitmap(outPath))
                {
                    chip.Width.Should().Be(CssIconEditorService.ChipSize);
                    chip.Height.Should().Be(CssIconEditorService.ChipSize);
                    // Plate blue somewhere in body (PA may cover corners).
                    var blueHits = 0;
                    for (var y = 104; y < chip.Height; y++)
                    for (var x = 0; x < chip.Width; x++)
                    {
                        var c = chip.GetPixel(x, y);
                        if (c.B > 180 && c.R < 160) blueHits++;
                    }
                    blueHits.Should().BeGreaterThan(20);
                }

                CssSelectChipPng.CountNameBarWhitePixels(outPath).Should().BeGreaterThan(30);
            }
            finally
            {
                try { Directory.Delete(root, recursive: true); } catch { }
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using SSF2ModManager.Services.StagePorting;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class RoaStagePlayabilityTests
    {
        private static readonly string WorkshopHarbourtownDir = @"C:\Program Files (x86)\Steam\steamapps\workshop\content\383980\2326681041";
        private static readonly string WorkshopStoogeMacDir = @"C:\Program Files (x86)\Steam\steamapps\workshop\content\383980\3850429950";
        private static readonly string VanillaRoaDataWin = @"C:\Program Files (x86)\Steam\steamapps\common\Rivals of Aether\data.win";

        [Fact]
        public void WorkshopHarbourtown_HasExactSubTileLedges_ValidSpawnsAndCameraFraming()
        {
            if (!Directory.Exists(WorkshopHarbourtownDir))
                return;

            var work = Path.Combine(Path.GetTempPath(), "roa-harbour-play-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                var spec = RoaStageParser.Parse(WorkshopHarbourtownDir, work, "Harbourtown");
                spec.SolidTerrainMask.Should().NotBeNull();
                spec.Ledges.Should().HaveCountGreaterThanOrEqualTo(2, "Harbourtown must expose left and right ledges");
                spec.Ledges.Any(l => Math.Abs(l.X + 266) < 12).Should().BeTrue("left ledge should align with sub-tile art edge (~-266)");
                spec.Ledges.Any(l => Math.Abs(l.X - 266) < 12).Should().BeTrue("right ledge should align with sub-tile art edge (~+266)");

                AssertStagePlayabilityInvariants(spec);
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { }
            }
        }

        [Fact]
        public void WorkshopStoogeMacBank_HasUpwardCameraHeadroom_AndFullMacroHazardAst()
        {
            if (!Directory.Exists(WorkshopStoogeMacDir))
                return;

            var work = Path.Combine(Path.GetTempPath(), "roa-stooge-play-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                var spec = RoaStageParser.Parse(WorkshopStoogeMacDir, work, "Stooge Mac Bank");
                AssertStagePlayabilityInvariants(spec);
                spec.CameraBounds.Y.Should().BeLessThan(spec.CameraCenterY - 200, "camera must allow panning upward to show clouds/top");
                (spec.CameraBounds.Y + spec.CameraBounds.Height).Should().BeGreaterThanOrEqualTo(spec.CameraCenterY + spec.FixedCameraHeight * 0.5 + 15.0, "camera must allow downward peeking");

                if (spec.RoaGmlProgram != null)
                {
                    var art1 = spec.RoaGmlProgram["scripts"]?["article_1_update"] as JArray;
                    art1.Should().NotBeNull("Stooge Mac Bank article1_update.gml must compile into AST");
                    var sw = FindSwitchNode(art1!);
                    sw.Should().NotBeNull("Stooge Mac Bank article1_update.gml must contain switch(state)");
                    var cases = sw![2] as JArray;
                    cases.Should().NotBeNull();
                    cases!.Count.Should().BeGreaterThanOrEqualTo(2, "#macro expansion must not truncate switch(state) cases");
                }

                // Visual preview sanity check
                var previewPng = Path.Combine(work, "preview.png");
                StageImageProcessor.RenderStagePreviewPng(spec, previewPng);
                AssertPreviewImageRich(previewPng);
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { }
            }
        }

        [Fact]
        public void VanillaRoaStages_HaveValidScale_NonStrobeStaticLayers_AndPlayableBounds()
        {
            if (!File.Exists(VanillaRoaDataWin))
                return;

            var work = Path.Combine(Path.GetTempPath(), "roa-van-stage-play-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(work);
            try
            {
                var specs = RoaVanillaStageExtractor.Catalog.Take(4)
                    .Select(def => RoaVanillaStageExtractor.ExtractStage(def.Key, work))
                    .ToList();
                specs.Should().NotBeEmpty();
                foreach (var spec in specs)
                {
                    AssertStagePlayabilityInvariants(spec);
                    spec.CameraLayers.Concat(spec.WorldSprites.Cast<object>()).Should().NotBeEmpty($"{spec.DisplayName} must have visual layers");
                    foreach (var l in spec.CameraLayers)
                        l.ScaleX.Should().BeGreaterThan(0);
                    foreach (var w in spec.WorldSprites)
                        w.ScaleX.Should().BeGreaterThan(0);
                }
            }
            finally
            {
                try { Directory.Delete(work, true); } catch { }
            }
        }

        [Fact]
        public void StageSongStore_KeepsExistingFile_WhenMp3IsLockedByRunningGame()
        {
            var shell = Path.Combine(Path.GetTempPath(), "roa-song-lock-" + Guid.NewGuid().ToString("N"));
            var srcDir = Path.Combine(shell, "src");
            Directory.CreateDirectory(srcDir);
            try
            {
                var songsDir = Path.Combine(shell, "expansions", "songs", "Uploaded Songs");
                Directory.CreateDirectory(songsDir);
                var destMp3 = Path.Combine(songsDir, "bgm_test_stage_1.mp3");
                var dummy = new byte[512];
                Array.Fill(dummy, (byte)0x55);
                File.WriteAllBytes(destMp3, dummy);

                var srcMp3 = Path.Combine(srcDir, "new.mp3");
                File.WriteAllBytes(srcMp3, dummy);

                using (var lockStream = new FileStream(destMp3, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                {
                    var entries = new[]
                    {
                        new StageSongStore.BatchSongEntry("bgm_test_stage_1", "Test Track", srcMp3, 0, "stamp1")
                    };
                    var ids = StageSongStore.WriteMp3FilesBatch(shell, "TestStage", entries);
                    ids.Should().ContainSingle().Which.Should().Be("bgm_test_stage_1");
                }
            }
            finally
            {
                try { Directory.Delete(shell, true); } catch { }
            }
        }

        private static void AssertStagePlayabilityInvariants(PortedStageSpec spec)
        {
            spec.Spawns.Should().HaveCountGreaterThanOrEqualTo(4);
            spec.Respawns.Should().NotBeEmpty();
            spec.SolidTerrainMask.Should().NotBeNull();

            var cam = spec.CameraBounds;
            var death = spec.DeathBounds;
            foreach (var sp in spec.Spawns)
            {
                sp.X.Should().BeGreaterThan(cam.X);
                sp.X.Should().BeLessThan(cam.X + cam.Width);
                sp.Y.Should().BeGreaterThan(cam.Y);
                sp.Y.Should().BeLessThan(cam.Y + cam.Height);
            }

            foreach (var rp in spec.Respawns)
            {
                rp.X.Should().BeGreaterThan(cam.X);
                rp.X.Should().BeLessThan(cam.X + cam.Width);
                rp.Y.Should().BeGreaterThan(cam.Y);
                rp.Y.Should().BeLessThan(cam.Y + cam.Height);
            }

            death.X.Should().BeLessThan(cam.X);
            (death.X + death.Width).Should().BeGreaterThan(cam.X + cam.Width);
            death.Y.Should().BeLessThan(cam.Y);
            (death.Y + death.Height).Should().BeGreaterThan(cam.Y + cam.Height);
        }

        private static void AssertPreviewImageRich(string pngPath)
        {
            File.Exists(pngPath).Should().BeTrue();
            using var bmp = new Bitmap(pngPath);
            var opaque = 0;
            var colors = new HashSet<int>();
            for (var y = 0; y < bmp.Height; y += 2)
            {
                for (var x = 0; x < bmp.Width; x += 2)
                {
                    var p = bmp.GetPixel(x, y);
                    if (p.A > 20)
                    {
                        opaque++;
                        colors.Add((p.R >> 4) << 8 | (p.G >> 4) << 4 | (p.B >> 4));
                    }
                }
            }
            var sampled = (bmp.Width / 2) * (bmp.Height / 2);
            opaque.Should().BeGreaterThan((int)(sampled * 0.4));
            colors.Count.Should().BeGreaterThan(10);
        }

        private static JArray? FindSwitchNode(JToken? token)
        {
            if (token is JArray arr)
            {
                if (arr.Count >= 3 && string.Equals(arr[0]?.ToString(), "switch", StringComparison.OrdinalIgnoreCase))
                    return arr;
                foreach (var item in arr)
                {
                    var hit = FindSwitchNode(item);
                    if (hit != null) return hit;
                }
            }
            else if (token is JObject obj)
            {
                foreach (var prop in obj.Properties())
                {
                    var hit = FindSwitchNode(prop.Value);
                    if (hit != null) return hit;
                }
            }
            return null;
        }
    }
}

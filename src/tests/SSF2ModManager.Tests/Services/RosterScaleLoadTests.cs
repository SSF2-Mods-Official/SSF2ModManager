using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using SSF2ModManager.Services.RosterScale;
using Xunit;
using Xunit.Abstractions;

namespace SSF2ModManager.Tests.Services
{
    /// <summary>
    /// Proof fixtures for the proposed roster-scale loader.
    /// Does not wire into Play/CSS — design approval gate only.
    /// </summary>
    public class RosterScaleLoadTests
    {
        private readonly ITestOutputHelper _out;
        public RosterScaleLoadTests(ITestOutputHelper output) => _out = output;

        [Fact]
        public void Register_1000_UnderIndexBudget()
        {
            var probe = new RosterManifestIndex();
            var elapsed = probe.MeasureRegisterSynthetic(RosterScaleBudgets.RosterN, out var built);

            _out.WriteLine($"index_register n={built.Count} ms={elapsed.TotalMilliseconds:F2} budget={RosterScaleBudgets.IndexRegisterMs}");
            built.Count.Should().Be(RosterScaleBudgets.RosterN);
            elapsed.TotalMilliseconds.Should().BeLessThanOrEqualTo(RosterScaleBudgets.IndexRegisterMs);
            built.TryGet("pack0000", out var first).Should().BeTrue();
            first!.StampPresent.Should().BeTrue();
            built.TryGet("pack0999", out var last).Should().BeTrue();
            last!.Id.Should().Be("pack0999");
            // O(1) lookup smoke: 10k gets stay cheap
            var t0 = DateTime.UtcNow;
            for (var i = 0; i < 10_000; i++)
                built.TryGet($"pack{i % RosterScaleBudgets.RosterN:D4}", out _).Should().BeTrue();
            var lookupMs = (DateTime.UtcNow - t0).TotalMilliseconds;
            _out.WriteLine($"index_lookup_10k ms={lookupMs:F2}");
            lookupMs.Should().BeLessThan(50);
        }

        [Fact]
        public void Persist_1000_UnderDiskBudget()
        {
            var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-roster-scale-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var path = Path.Combine(dir, RosterManifestIndex.FileName);
                var built = RosterManifestIndex.BuildSynthetic(RosterScaleBudgets.RosterN);
                var t0 = DateTime.UtcNow;
                built.Save(path);
                var loaded = RosterManifestIndex.Load(path);
                var ms = (DateTime.UtcNow - t0).TotalMilliseconds;
                _out.WriteLine($"index_persist n={loaded.Count} ms={ms:F2} budget={RosterScaleBudgets.IndexPersistMs} bytes={new FileInfo(path).Length}");
                loaded.Count.Should().Be(RosterScaleBudgets.RosterN);
                ms.Should().BeLessThanOrEqualTo(RosterScaleBudgets.IndexPersistMs);
                loaded.Get("pack0500")!.SelectChipRelative.Should().Contain("select.png");
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { /* temp */ }
            }
        }

        [Fact]
        public void PaintChips_NeverOpensFighterSwf()
        {
            var index = RosterManifestIndex.BuildSynthetic(RosterScaleBudgets.RosterN);
            var catalog = new ChipCatalog(index);
            var elapsed = catalog.MeasurePaintAll(out var painted);

            _out.WriteLine($"paint_all n={painted.Count} hits={catalog.ChipHitCount} miss={catalog.MissingChipCount} fighters={catalog.FighterOpenCount} ms={elapsed.TotalMilliseconds:F2} budget={RosterScaleBudgets.PaintAllChipsMs}");
            painted.Count.Should().Be(RosterScaleBudgets.RosterN);
            painted.Should().OnlyContain(h => h != null && !h.OpenedFighter);
            catalog.ChipHitCount.Should().Be(RosterScaleBudgets.RosterN);
            catalog.MissingChipCount.Should().Be(0);
            catalog.FighterOpenCount.Should().Be(0);
            elapsed.TotalMilliseconds.Should().BeLessThanOrEqualTo(RosterScaleBudgets.PaintAllChipsMs);

            // Explicit hydrate is separate and counted — still not used by paint.
            catalog.RecordFighterHydrate("pack0001");
            catalog.FighterOpenCount.Should().Be(1);
        }

        [Fact]
        public void UiSlicePump_NeverExceedsBudget_For1000()
        {
            var pump = new UiSlicePump(RosterScaleBudgets.UiSliceBudgetMs);
            var result = pump.Run(
                RosterScaleBudgets.RosterN,
                RosterScaleBudgets.SimulatedChipCostMs,
                UiSlicePump.DefaultChipsPerSlice);

            _out.WriteLine(
                $"pump n={result.ItemsDone} slices={result.SliceCount} firstMs={result.FirstItemMs:F2} " +
                $"fullMs={result.TotalWallMs:F2} maxSlice={result.MaxSliceMs:F2} exceeded={result.BudgetExceeded} " +
                $"budget={RosterScaleBudgets.UiSliceBudgetMs}");

            result.ItemsDone.Should().Be(RosterScaleBudgets.RosterN);
            result.BudgetExceeded.Should().BeFalse();
            result.MaxSliceMs.Should().BeLessThanOrEqualTo(RosterScaleBudgets.UiSliceBudgetMs + 2.0);
            result.FirstItemMs.Should().BeLessThanOrEqualTo(RosterScaleBudgets.TimeToFirstChipMs);
            result.TotalWallMs.Should().BeLessThanOrEqualTo(RosterScaleBudgets.TimeToFullGridMs);
        }

        [Fact]
        public void ChipPaintPump_1000_UnderBudgets_NoFighters()
        {
            var index = RosterManifestIndex.BuildSynthetic(RosterScaleBudgets.RosterN);
            var catalog = new ChipCatalog(index);
            var pump = new UiSlicePump(RosterScaleBudgets.UiSliceBudgetMs);
            var result = pump.RunChipPaint(catalog, index.OrderedIds.ToList(), RosterScaleBudgets.SimulatedChipCostMs);

            _out.WriteLine(
                $"chip_pump n={result.ItemsDone} hits={catalog.ChipHitCount} fighters={catalog.FighterOpenCount} " +
                $"firstMs={result.FirstItemMs:F2} fullMs={result.TotalWallMs:F2} maxSlice={result.MaxSliceMs:F2} " +
                $"exceeded={result.BudgetExceeded}");

            result.ItemsDone.Should().Be(RosterScaleBudgets.RosterN);
            catalog.ChipHitCount.Should().Be(RosterScaleBudgets.RosterN);
            catalog.FighterOpenCount.Should().Be(0);
            result.BudgetExceeded.Should().BeFalse();
            result.FirstItemMs.Should().BeLessThanOrEqualTo(RosterScaleBudgets.TimeToFirstChipMs);
            result.TotalWallMs.Should().BeLessThanOrEqualTo(RosterScaleBudgets.TimeToFullGridMs);
            // Every registered character has a chip
            catalog.MissingChipCount.Should().Be(0);
        }

        [Fact]
        public void MigrateFromFolders_DoesNotRequireWipe()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-roster-mig-" + Guid.NewGuid().ToString("N"));
            try
            {
                for (var i = 0; i < 3; i++)
                {
                    var pack = Path.Combine(root, $"Hero {i}");
                    Directory.CreateDirectory(Path.Combine(pack, "assets"));
                    File.WriteAllBytes(Path.Combine(pack, "assets", "select.png"), new byte[] { 1, 2, 3, 4 });
                    File.WriteAllText(Path.Combine(pack, "select_from_head.ok"), "1");
                    File.WriteAllBytes(Path.Combine(pack, $"Hero_{i}.swf"), new byte[] { 0x46, 0x57, 0x53 }); // "FWS"
                }
                var index = RosterManifestIndex.BuildFromFolders(root);
                index.Count.Should().Be(3);
                index.OrderedIds.Should().OnlyContain(id => index.Get(id)!.StampPresent);
                index.OrderedIds.Should().OnlyContain(id => index.Get(id)!.SelectChipRelative.EndsWith("select.png"));
                // Fighter path recorded but chip resolve never opens it
                var catalog = new ChipCatalog(index);
                foreach (var id in index.OrderedIds)
                {
                    var chip = catalog.ResolveSelectChip(id);
                    chip.Should().NotBeNull();
                    chip!.OpenedFighter.Should().BeFalse();
                }
                catalog.FighterOpenCount.Should().Be(0);
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* temp */ }
            }
        }

        [Fact]
        public void RebuildFromFolders_SkipsAltsAndDisabled_AndEnsureIndexUpgradesStaleVersion()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-roster-alts-" + Guid.NewGuid().ToString("N"));
            try
            {
                var charDir = Path.Combine(root, "expansions", "character");
                var hero = Path.Combine(charDir, "Hero");
                Directory.CreateDirectory(Path.Combine(hero, "assets"));
                File.WriteAllText(Path.Combine(hero, "info.json"), """{"id":"hero","name":"Hero","enabled":true}""");
                File.WriteAllBytes(Path.Combine(hero, "assets", "select.png"), new byte[] { 1, 2, 3, 4 });
                File.WriteAllBytes(Path.Combine(hero, "hero.swf"), new byte[] { 0x46, 0x57, 0x53 });

                var alt = Path.Combine(charDir, "blackmage Vivi");
                Directory.CreateDirectory(alt);
                File.WriteAllText(Path.Combine(alt, "info.json"), """{"alts":"blackmage","name":"Vivi","enabled":true}""");
                File.WriteAllBytes(Path.Combine(alt, "blackmage.ssf"), new byte[] { 1, 2, 3 });

                var off = Path.Combine(charDir, "DisabledChar");
                Directory.CreateDirectory(off);
                File.WriteAllText(Path.Combine(off, "info.json"), """{"id":"disabled_c","name":"Disabled","enabled":false}""");
                File.WriteAllBytes(Path.Combine(off, "disabled_c.swf"), new byte[] { 0x46, 0x57, 0x53 });

                // Write a stale v1 index that mistakenly included the alt.
                var stateDir = Path.Combine(root, "expansions", "state");
                Directory.CreateDirectory(stateDir);
                File.WriteAllText(
                    Path.Combine(stateDir, RosterManifestIndex.FileName),
                    """{"Version":1,"Entries":[{"Id":"blackmage_Vivi","FolderRelative":"expansions/character/blackmage Vivi","FighterRelative":"expansions/character/blackmage Vivi/blackmage.ssf","StampPresent":false}]}""");

                var upgraded = RosterIndexService.EnsureIndex(root);
                upgraded.Version.Should().Be(RosterManifestIndex.CurrentVersion);
                upgraded.Count.Should().Be(1);
                upgraded.Get("hero").Should().NotBeNull();
                upgraded.Get("blackmage_Vivi").Should().BeNull();
                upgraded.Get("disabled_c").Should().BeNull();
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* temp */ }
            }
        }

        [Fact]
        public void RebuildFromFolders_DoesNotOverwriteStampedPackWithUnstampedDuplicate()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-roster-dup-" + Guid.NewGuid().ToString("N"));
            try
            {
                var charDir = Path.Combine(root, "expansions", "character");
                var stamped = Path.Combine(charDir, "Megaman Zero");
                Directory.CreateDirectory(Path.Combine(stamped, "assets"));
                File.WriteAllText(Path.Combine(stamped, "info.json"), """{"id":"mmzero","name":"Megaman Zero","enabled":true}""");
                File.WriteAllBytes(Path.Combine(stamped, "assets", "select.png"), new byte[] { 1, 2, 3, 4 });
                File.WriteAllBytes(Path.Combine(stamped, "Megaman Zero.swf"), new byte[] { 0x46, 0x57, 0x53 });

                var unstamped = Path.Combine(charDir, "mmzero");
                Directory.CreateDirectory(unstamped);
                File.WriteAllText(Path.Combine(unstamped, "info.json"), """{"id":"mmzero","name":"mmzero","enabled":true}""");
                File.WriteAllBytes(Path.Combine(unstamped, "mmzero.swf"), new byte[] { 0x46, 0x57, 0x53 });

                var rebuilt = RosterIndexService.RebuildFromFolders(root);
                rebuilt.Count.Should().Be(1);
                var entry = rebuilt.Get("mmzero");
                entry.Should().NotBeNull();
                entry!.StampPresent.Should().BeTrue();
                entry.FolderRelative.Should().Be("expansions/character/Megaman Zero");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* temp */ }
            }
        }
    }
}

using System.IO;
using System.IO.Compression;
using System.Xml.Linq;
using FlaStepWizard;
using FluentAssertions;
using Xunit;

namespace SSF2ModManager.Tests.Services;

public class NonAdjacentCollisionMergeTests
{
    private static XElement Box(string layer = "HitBox", string instance = "hitBox", int start = 0, int duration = 8)
    {
        var symbol = new XElement("DOMSymbolInstance", new XAttribute("name", instance),
            new XAttribute("libraryItemName", "collision"),
            new XElement("matrix", new XElement("Matrix", new XAttribute("tx", "3"), new XAttribute("a", "2"))));
        var frame = new XElement("DOMFrame", new XAttribute("index", start), new XAttribute("duration", duration),
            new XElement("elements", symbol));
        return new XElement("DOMLayer", new XAttribute("name", layer), new XElement("frames", frame));
    }
    private static XElement Art(string name = "art")
    {
        var frame = new XElement("DOMFrame", new XAttribute("index", 0), new XAttribute("duration", 12),
            new XElement("elements", new XElement("DOMBitmapInstance", new XAttribute("libraryItemName", "art.png"))));
        return new XElement("DOMLayer", new XAttribute("name", name), new XElement("frames", frame));
    }
    private static XElement Elements(XElement l) => l.Descendants("elements").First();
    private static XElement Key(XElement l) => l.Descendants("DOMFrame").First();
    private static void SameInventory(XElement before, XElement after)
    {
        var a = new FlaInventory.Report(); var b = new FlaInventory.Report();
        a.Clips["fixture"] = FlaInventory.FromLayers("fixture", before);
        b.Clips["fixture"] = FlaInventory.FromLayers("fixture", after);
                // Raw Libs counts explicit spans only; BoxPlacements/Names include implicit
        // held tails. A merge materializes those tails. Compare effective collision
        // placements (which include library identity), not that raw storage count.
        a.Clips["fixture"].Libs.Remove("collision");
        b.Clips["fixture"].Libs.Remove("collision");
                FlaInventory.Diff(a, b).Should().BeEmpty();
        // Independently compare every complete instance XML, in depth order, at
        // every frame. This covers all matrix/color/instance properties and duplicates.
        for (var at = 0; at < Math.Max(a.Clips["fixture"].MaxFrame, b.Clips["fixture"].MaxFrame); at++)
            foreach (var family in new[] { "hitBox", "hurtBox" })
                EffectiveInstances(before, at, family).Should().Equal(EffectiveInstances(after, at, family));
    }

    private static IEnumerable<string> EffectiveInstances(XElement layers, int at, string family)
    {
        foreach (var l in layers.Elements("DOMLayer").Reverse())
        {
            var keys = l.Descendants("DOMFrame").OrderBy(f => (int?)f.Attribute("index") ?? 0).ToList();
            var frame = keys.LastOrDefault(f => ((int?)f.Attribute("index") ?? 0) <= at);
            if (frame == null || (frame != keys.Last() && at >= ((int?)frame.Attribute("index") ?? 0) + ((int?)frame.Attribute("duration") ?? 1))) continue;
            foreach (var symbol in frame.Descendants("DOMSymbolInstance").Where(e =>
                         ((string?)e.Attribute("name") ?? "").StartsWith(family, StringComparison.OrdinalIgnoreCase)))
                yield return symbol.ToString(SaveOptions.DisableFormatting);
        }
    }
    [Fact]
    public void ProductionPolicy_MergesAcrossArt_PreservesInventoryAndArtworkOrder_AndIsIdempotent()
    {
        var art = Art(); var art2 = Art("art2");
        var layers = new XElement("layers", Box("Layer 1"), art, Box("Layer 3", "hitBox2", 3, 5), art2);
        var before = new XElement(layers); var originalArt = art.ToString();
        FlaCleanupSteps.MergeVerifiedBoxLayers(layers).Should().Be(1);
        layers.Elements().Select(e => (string?)e.Attribute("name")).Should().Equal("HitBox", "art", "art2");
        art.ToString().Should().Be(originalArt);
        SameInventory(before, layers);
        var once = layers.ToString();
        FlaCleanupSteps.MergeVerifiedBoxLayers(layers).Should().Be(0);
        layers.ToString().Should().Be(once);
    }

    [Fact]
    public void HitAndHurtRemainSeparate_AndInstancePropertiesAndMultiplicitySurvive()
    {
        var a = Box(); var b = Box();
        Elements(b).Element("DOMSymbolInstance")!.SetAttributeValue("cacheAsBitmap", "true");
        Elements(b).Element("DOMSymbolInstance")!.Add(new XElement("color", new XElement("Color", new XAttribute("alphaMultiplier", ".5"))));
        var layers = new XElement("layers", a, Box("HurtBox", "hurtBox"), Art(), b, Box("HurtBox 2", "hurtBox2"));
        var before = new XElement(layers);
        FlaCleanupSteps.MergeVerifiedBoxLayers(layers).Should().Be(2);
        layers.Elements().Select(e => (string?)e.Attribute("name")).Should().Equal("HitBox", "HurtBox", "art");
        layers.Elements().First().Descendants("DOMFrame").First().Descendants("DOMSymbolInstance").Should().HaveCount(2);
        layers.Descendants("Color").Should().NotBeEmpty();
        SameInventory(before, layers);
    }

    [Theory]
    [InlineData("bitmap")]
    [InlineData("group")]
    [InlineData("unknown")]
    [InlineData("wrongFamily")]
    [InlineData("noLibrary")]
    [InlineData("action")]
    [InlineData("label")]
    [InlineData("sound")]
    [InlineData("tween")]
    [InlineData("filter")]
    [InlineData("blend")]
    [InlineData("gap")]
    [InlineData("overlap")]
    public void UnsafeOrMixedCandidate_IsUntouched_AndIsABarrier(string kind)
    {
        var middle = Box("HitBox 2");
        switch (kind)
        {
            case "bitmap": Elements(middle).Add(new XElement("DOMBitmapInstance", new XAttribute("libraryItemName", "art.png"))); break;
            case "group": Elements(middle).Add(new XElement("DOMGroup", new XElement("members"))); break;
            case "unknown": Elements(middle).Add(new XElement("MysteryElement")); break;
            case "wrongFamily": Elements(middle).Add(new XElement("DOMSymbolInstance", new XAttribute("name", "body"), new XAttribute("libraryItemName", "body"))); break;
            case "noLibrary": middle.Descendants("DOMSymbolInstance").First().Attribute("libraryItemName")!.Remove(); break;
            case "action": Key(middle).Add(new XElement("Actionscript", new XElement("script", "stop();"))); break;
            case "label": Key(middle).SetAttributeValue("name", "attack"); break;
            case "sound": Key(middle).SetAttributeValue("soundName", "hit.wav"); break;
            case "tween": Key(middle).SetAttributeValue("tweenType", "motion"); break;
            case "filter": middle.Descendants("DOMSymbolInstance").First().Add(new XElement("filters")); break;
            case "blend": middle.Descendants("DOMSymbolInstance").First().SetAttributeValue("blendMode", "multiply"); break;
            case "gap": Key(middle).AddAfterSelf(new XElement("DOMFrame", new XAttribute("index", 10), new XElement("elements"))); break;
            case "overlap": Key(middle).AddAfterSelf(new XElement("DOMFrame", new XAttribute("index", 3), new XElement("elements"))); break;
        }
        var layers = new XElement("layers", Box(), middle, Art(), Box("HitBox 3"));
        var snapshot = layers.ToString();
        FlaCleanupSteps.MergeVerifiedBoxLayers(layers).Should().Be(0);
        layers.ToString().Should().Be(snapshot);
    }

    [Theory]
    [InlineData("mask")]
    [InlineData("masked")]
    [InlineData("guide")]
    [InlineData("guided")]
    [InlineData("folder")]
    public void StructuralBoundariesAreNotCrossed(string type)
    {
        var barrier = Art(); barrier.SetAttributeValue("layerType", type);
        var layers = new XElement("layers", Box(), barrier, Box("HitBox 2"));
        var before = layers.ToString();
        FlaCleanupSteps.MergeVerifiedBoxLayers(layers).Should().Be(0);
        layers.ToString().Should().Be(before);
    }

    [Fact]
    public void SameParentOnly_UpdatesRemainingParentIndicesWithoutMovingArtwork()
    {
        var folder = new XElement("DOMLayer", new XAttribute("name", "Ground"), new XAttribute("layerType", "folder"));
        var a = Box(); var b = Box("HitBox 2"); var art = Art();
        foreach (var l in new[] { a, b, art }) l.SetAttributeValue("parentLayerIndex", "0");
        var folder2 = new XElement("DOMLayer", new XAttribute("name", "Other"), new XAttribute("layerType", "folder"));
        var c = Box("HitBox 3"); c.SetAttributeValue("parentLayerIndex", "4");
        var layers = new XElement("layers", folder, a, art, b, folder2, c);
        FlaCleanupSteps.MergeVerifiedBoxLayers(layers).Should().Be(1);
        c.Attribute("parentLayerIndex")!.Value.Should().Be("3");
        layers.Elements().Should().Contain(c);
    }

    [Fact]
    public void ExplicitBlankKeysAndHeldTails_KeepExactPerFrameCollisionInventory()
    {
        var a = Box(start: 2, duration: 3);
        Key(a).AddAfterSelf(new XElement("DOMFrame", new XAttribute("index", 5), new XAttribute("duration", 2), new XElement("elements")));
        var b = Box("HitBox 2", "hitBox2", 4, 2);
        var layers = new XElement("layers", a, Art(), b); var before = new XElement(layers);
        FlaCleanupSteps.MergeVerifiedBoxLayers(layers).Should().Be(1);
        SameInventory(before, layers);
        var firstKey = layers.Elements().First().Descendants("DOMFrame").First();
        firstKey.Attribute("index")!.Value.Should().Be("0");
        firstKey.Descendants("DOMSymbolInstance").Should().BeEmpty();
    }

    [Fact]
    public void OtherFamiliesKeepAdjacentOnlyPolicy()
    {
        var layers = new XElement("layers", Box("AttackBox", "attackBox"), Art(), Box("AttackBox 2", "attackBox2"));
        FlaCleanupSteps.MergeVerifiedBoxLayers(layers).Should().Be(0);
        layers.Elements().Should().HaveCount(3);
    }

    [Fact]
    public void AdjacentOtherFamilyStillMerges_AndHitHurtAdjacentUsesStrictPolicy()
    {
        var layers = new XElement("layers", Box(), Box("HitBox 2", "hitBox2"),
            Box("Item", "itemBox"), Box("Item 2", "itemBox2"));
        FlaCleanupSteps.MergeVerifiedBoxLayers(layers).Should().Be(2);
        layers.Elements().Select(e => (string?)e.Attribute("name")).Should().Equal("HitBox", "Item");
    }

    [Fact]
    public void NestedTimelinesStayIndependent()
    {
        var outer = new XElement("layers", Box(), Art());
        var inner = new XElement("layers", Box(), Art(), Box("HitBox 2", "hitBox2"));
        var document = new XDocument(new XElement("DOMSymbolItem", new XElement("timeline", outer), new XElement("nested", inner)));
        var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-collision-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "copy.fla"); WriteFla(path, document.ToString());
            FlaCleanupSteps.Merge(path, "unused").Ok.Should().BeTrue();
            using var zip = ZipFile.OpenRead(path); using var reader = new StreamReader(zip.GetEntry("LIBRARY/test.xml")!.Open());
            var output = XDocument.Parse(reader.ReadToEnd());
            output.Descendants("layers").First().Elements().Should().HaveCount(2);
            output.Descendants("layers").Last().Elements().Should().HaveCount(2);
            Directory.GetFiles(dir, "*.tmp").Should().BeEmpty();
        }
        finally { Directory.Delete(dir, true); }
    }

    private static void WriteFla(string path, string xml)
    {
        using var zip = ZipFile.Open(path, ZipArchiveMode.Create);
        using (var writer = new StreamWriter(zip.CreateEntry("LIBRARY/test.xml").Open())) writer.Write(xml);
                using (var writer = new StreamWriter(zip.CreateEntry("bin/sentinel.dat").Open())) writer.Write("unique binary sidecar");
        using (var writer = new StreamWriter(zip.CreateEntry("LIBRARY/collision.xml").Open()))
            writer.Write("<DOMSymbolItem name='collision'><timeline><DOMTimeline><layers><DOMLayer><frames><DOMFrame index='0'><elements><DOMShape><edges><Edge edges='!0 0|20 0|20 20|0 20|0 0'/></edges></DOMShape></elements></DOMFrame></frames></DOMLayer></layers></DOMTimeline></timeline></DOMSymbolItem>");
    }

    [Fact]
    public void ProductionFilePath_MergesNonadjacent_PreservesSidecarsAndFreshBackup_EvenIfOldBackupExists()
    {
        var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-collision-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "copy.fla");
            WriteFla(path, new XElement("DOMSymbolItem", new XElement("timeline", new XElement("layers", Box(), Art(), Box("HitBox 2", "hitBox2")))).ToString());
            var original = File.ReadAllBytes(path); File.WriteAllText(path + ".bak", "old backup");
            FlaCleanupSteps.Merge(path).Ok.Should().BeTrue();
            File.ReadAllText(path + ".bak").Should().Be("old backup");
            var fresh = Directory.GetFiles(dir, "copy.fla.*.bak").Single(); File.ReadAllBytes(fresh).Should().Equal(original);
            using var zip = ZipFile.OpenRead(path);
            using (var r = new StreamReader(zip.GetEntry("bin/sentinel.dat")!.Open())) r.ReadToEnd().Should().Be("unique binary sidecar");
            using var reader = new StreamReader(zip.GetEntry("LIBRARY/test.xml")!.Open());
            XDocument.Parse(reader.ReadToEnd()).Descendants("DOMLayer").Should().HaveCount(2);
        }
        finally { Directory.Delete(dir, true); }
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("animated")]
    [InlineData("scripted")]
    [InlineData("nested")]
    [InlineData("linked")]
    public void ProductionZipPolicy_RejectsUnknownOrNonstaticLibrarySymbols(string kind)
    {
        var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-collision-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "copy.fla");
            WriteFla(path, new XElement("DOMSymbolItem", new XElement("timeline", new XElement("layers", Box(), Art(), Box("HitBox 2", "hitBox2")))).ToString());
            using (var z = ZipFile.Open(path, ZipArchiveMode.Update))
            {
                var entry = z.GetEntry("LIBRARY/collision.xml")!;
                XDocument symbol; using (var r = new StreamReader(entry.Open())) symbol = XDocument.Parse(r.ReadToEnd());
                entry.Delete();
                if (kind != "missing")
                {
                    if (kind == "animated") symbol.Descendants("DOMFrame").First().SetAttributeValue("duration", "2");
                    if (kind == "scripted") symbol.Descendants("DOMFrame").First().Add(new XElement("Actionscript", new XElement("script", "stop();")));
                    if (kind == "nested") symbol.Descendants("elements").First().Add(new XElement("DOMSymbolInstance", new XAttribute("libraryItemName", "nested")));
                    if (kind == "linked") symbol.Root!.SetAttributeValue("linkageClassName", "CollisionWithBehavior");
                    using var w = new StreamWriter(z.CreateEntry("LIBRARY/collision.xml").Open()); w.Write(symbol.ToString());
                }
            }
            var original = File.ReadAllBytes(path);
            FlaCleanupSteps.Merge(path, "unused").Ok.Should().BeFalse();
            File.ReadAllBytes(path).Should().Equal(original);
        }
        finally { Directory.Delete(dir, true); }
    }
    [Theory]
    [InlineData("this.visible = false;", true)]
    [InlineData(" \r\n this . visible = false;\n", true)]
    [InlineData("this.visible = false; stop();", false)]
    [InlineData("this.visible = true;", false)]
    [InlineData("this.visible = false; this.x = 5;", false)]
    public void GokuExport_TwoLayerCollisionSymbol_AllowsOnlyVisibilityInitializer(string script, bool eligible)
    {
        var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-goku-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "copy.fla");
            var first = Box(); var second = Box("HitBox", "hitBox5");
            foreach (var layer in new[] { first, second })
            {
                layer.SetAttributeValue("outline", "true"); layer.SetAttributeValue("useOutlineView", "true");
                layer.Descendants("DOMSymbolInstance").First().SetAttributeValue("centerPoint3DX", "79.0");
                layer.Descendants("DOMSymbolInstance").First().SetAttributeValue("centerPoint3DY", "126.5");
                layer.Descendants("DOMSymbolInstance").First().Add(new XElement("transformationPoint", new XElement("Point")));
            }
            WriteFla(path, new XElement("DOMSymbolItem", new XElement("timeline", new XElement("layers", first, Art(), second))).ToString());
            using (var z = ZipFile.Open(path, ZipArchiveMode.Update))
            {
                var e = z.GetEntry("LIBRARY/collision.xml")!;
                XDocument doc; using (var reader = new StreamReader(e.Open())) doc = XDocument.Parse(reader.ReadToEnd());
                var layers = doc.Descendants("layers").Single();
                layers.AddFirst(new XElement("DOMLayer", new XAttribute("name", "Actions"), new XAttribute("locked", "true"),
                    new XElement("frames", new XElement("DOMFrame", new XAttribute("index", 0), new XAttribute("keyMode", "9728"),
                        new XElement("Actionscript", new XElement("script", new XCData(script))), new XElement("elements")))));
                // Real exported files use the Adobe namespace on every element.
                XNamespace ns = "http://ns.adobe.com/xfl/2008/";
                foreach (var element in doc.Descendants()) element.Name = ns + element.Name.LocalName;
                e.Delete(); using var writer = new StreamWriter(z.CreateEntry("LIBRARY/collision.xml").Open()); writer.Write(doc.ToString());
            }
            FlaCleanupSteps.Merge(path, "FLAGoku").Ok.Should().Be(eligible);
            using var zip = ZipFile.OpenRead(path); using var r = new StreamReader(zip.GetEntry("LIBRARY/test.xml")!.Open());
            var result = XDocument.Parse(r.ReadToEnd()).Descendants("layers").Single();
            result.Elements("DOMLayer").Count(l => (string?)l.Attribute("name") == "HitBox").Should().Be(eligible ? 1 : 2);
            if (eligible) SameInventory(new XElement("layers", first, Art(), second), result);
        }
        finally { Directory.Delete(dir, true); }
    }
    [Fact]
    public void GokuMixedHitAttackLayer_RemainsUntouched_AndPreservesGlobalCollisionDepthOrder()
    {
        var mixed = Box("HitBox", "hitBox4");
        Key(mixed).AddAfterSelf(new XElement("DOMFrame", new XAttribute("index", 8), new XAttribute("duration", 4),
            new XElement("elements", new XElement("DOMSymbolInstance", new XAttribute("name", "attackBox"), new XAttribute("libraryItemName", "collision")))));
        var layers = new XElement("layers", Box(), mixed, Art(), Box("HitBox", "hitBox5"));
        var before = new XElement(layers);
        FlaCleanupSteps.MergeVerifiedBoxLayers(layers).Should().Be(0);
        layers.ToString().Should().Be(before.ToString());
        SameInventory(before, layers);
    }
    [Fact]
    public void InvalidFlaFailure_DoesNotRestoreStaleBackupOverInput()
    {
        var dir = Path.Combine(Path.GetTempPath(), "ssf2mm-collision-" + Guid.NewGuid().ToString("N")); Directory.CreateDirectory(dir);
        try
        {
            var path = Path.Combine(dir, "invalid.fla"); File.WriteAllText(path, "not a zip"); File.WriteAllText(path + ".bak", "stale");
            FlaCleanupSteps.Merge(path).Ok.Should().BeFalse();
            File.ReadAllText(path).Should().Be("not a zip"); File.ReadAllText(path + ".bak").Should().Be("stale");
        }
        finally { Directory.Delete(dir, true); }
    }
}
using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace MergeFlaLayers;

internal static class FlaBoxLayerMerge
{
    public sealed class Result
    {
        public bool Ok { get; init; }
        public string Message { get; init; } = "";
        public int XmlFilesChanged { get; init; }
        public int TimelinesMerged { get; init; }
        public int LayersRemoved { get; init; }
        public string? BackupPath { get; init; }
    }

    public static Result Run(string flaPath) => Run(flaPath, writeBackup: true);

    public static Result Run(string flaPath, bool writeBackup, bool verifiedHitHurt = false)
    {
        if (string.IsNullOrWhiteSpace(flaPath) || !File.Exists(flaPath))
            return new Result { Ok = false, Message = "FLA not found: " + flaPath };

        string? bak = null;
        try
        {
            if (writeBackup)
            {
                bak = flaPath + ".bak";
                if (File.Exists(bak)) bak = flaPath + "." + Guid.NewGuid().ToString("N") + ".bak";
                File.Copy(flaPath, bak, overwrite: false);
            }

            var entries = ReadZip(flaPath);
            var staticCollisionSymbols = verifiedHitHurt ? FindStaticCollisionSymbols(entries) : null;
            var files = 0;
            var timelines = 0;
            var removed = 0;
            foreach (var key in entries.Keys.ToList())
            {
                if (!key.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))
                    continue;
                var xml = Encoding.UTF8.GetString(entries[key]);
                if (xml.IndexOf("DOMLayer", StringComparison.Ordinal) < 0)
                    continue;
                var next = MergeXml(xml, out var t, out var r, verifiedHitHurt, staticCollisionSymbols);
                if (t > 0 || r > 0 || !string.Equals(next, xml, StringComparison.Ordinal))
                {
                    entries[key] = Encoding.UTF8.GetBytes(next);
                    files++;
                }
                timelines += t;
                removed += r;
            }

            if (files == 0)
                return new Result
                {
                    Ok = true,
                    Message = "Nothing eligible to merge (unsafe/mixed HitBox/HurtBox layers are left untouched).",
                    BackupPath = bak
                };

            WriteZipAtomic(flaPath, entries);
            using (var zip = ZipFile.OpenRead(flaPath))
            {
                if (zip.Entries.Count == 0)
                    throw new InvalidOperationException("Wrote an empty zip.");
            }

            return new Result
            {
                Ok = true,
                Message = "Merged box layers in " + files + " XML file(s): "
                    + timelines + " timeline(s), removed " + removed + " layer(s).",
                XmlFilesChanged = files,
                TimelinesMerged = timelines,
                LayersRemoved = removed,
                BackupPath = bak
            };
        }
        catch (Exception ex)
        {
            // The validated temporary ZIP is atomically replaced; never restore a stale backup.
            return new Result { Ok = false, Message = ex.Message, BackupPath = bak };
        }
    }

    public static string MergeXml(string xml, out int timelinesMerged, out int layersRemoved, bool verifiedHitHurt = false, HashSet<string>? staticSymbols = null)
    {
        timelinesMerged = 0;
        layersRemoved = 0;
        if (string.IsNullOrWhiteSpace(xml))
            return xml;
        XDocument doc;
        try { doc = XDocument.Parse(xml, LoadOptions.PreserveWhitespace); }
        catch { return xml; }

        var changed = false;
        foreach (var layers in doc.Descendants().Where(e => e.Name.LocalName == "layers").ToList())
        {
            var n = verifiedHitHurt ? FlaAllHitHurtLayerMerge.Merge(layers, staticSymbols, out var mutated) : MergeLayers(layers, out mutated);
            if (verifiedHitHurt && EnsureLeadingEmptyOnBoxLayers(layers))
                mutated = true;
            if (n <= 0 && !mutated)
                continue;
            timelinesMerged++;
            layersRemoved += n;
            changed = true;
        }
        if (!changed)
            return xml;
        return doc.Declaration == null
            ? doc.ToString(SaveOptions.DisableFormatting)
            : doc.Declaration + Environment.NewLine + doc.ToString(SaveOptions.DisableFormatting);
    }

    // Production mode: protect ALL Hit/Hurt-bearing layers from the legacy name-based
    // splitter/padder, including unsafe mixed layers. Other families keep their old policy.
    internal static int MergeVerifiedLayers(XElement layers, out bool mutated, HashSet<string>? staticSymbols = null)
    {
        var n = FlaHitHurtLayerMerge.Merge(layers, staticSymbols);
        var protectedLayers = layers.Elements().Where(l =>
            l.Name.LocalName == "DOMLayer" &&
            (MapFamily((string?)l.Attribute("name")) is "HitBox" or "HurtBox" ||
             l.Descendants().Any(e => e.Name.LocalName == "DOMSymbolInstance" &&
                 MapFamily((string?)e.Attribute("name")) is "HitBox" or "HurtBox"))).ToList();
        foreach (var layer in protectedLayers) layer.AddAnnotation(new ProtectedCollision());
        try
        {
            var legacy = MergeLayers(layers, out var legacyChanged);
            mutated = n > 0 || legacyChanged;
            return n + legacy;
        }
        finally { foreach (var layer in protectedLayers) layer.RemoveAnnotations<ProtectedCollision>(); }
    }

    private sealed class ProtectedCollision { }

    public static int MergeLayers(XElement layers) => MergeLayers(layers, out _);

    public static int MergeLayers(XElement layers, out bool mutated)
    {
        SplitNonFamilyContent(layers);
        var n = MergeFamilies(layers);
        var padded = PadBoxLayers(layers);
        var outlined = OutlineBoxFamilies(layers);
        mutated = n > 0 || padded || outlined > 0;
        return n;
    }

    /// <summary>
    /// Animate holds a layer's last key to the clip end, and a hole with no
    /// DOMFrame is not an empty key — publish then keeps one PlaceObject across
    /// later bursts. Empty lead-in, interior gaps, and tail matching the clip
    /// length force Place → Remove → Place.
    /// </summary>
    private static bool PadBoxLayers(XElement layers)
    {
        var list = layers.Elements().Where(e => e.Name.LocalName == "DOMLayer").ToList();
        var end = 0;
        foreach (var layer in list)
        {
            var type = (string?)layer.Attribute("layerType") ?? "";
            if (type.Equals("folder", StringComparison.OrdinalIgnoreCase))
                continue;
            end = Math.Max(end, LayerEnd(layer));
        }
        if (end <= 0)
            return false;
        var changed = false;
        foreach (var layer in list)
        {
            if (FamilyOf(layer) == null)
                continue;
            var start = LayerEnd(layer);
            var first = FirstIndex(layer);
            EnsureLeadingEmpty(layer);
            if (FillInteriorGaps(layer))
                changed = true;
            StretchLayer(layer, end);
            if (first > 0 || LayerEnd(layer) != start)
                changed = true;
        }
        return changed;
    }

    /// <summary>
    /// Leftover family layers created at merge (AttackBox peeled off HitBox)
    /// never went through step-2 outline. Item stays filled.
    /// </summary>
    private static int OutlineBoxFamilies(XElement layers)
    {
        var n = 0;
        foreach (var layer in layers.Elements().Where(e => e.Name.LocalName == "DOMLayer"))
        {
            var type = (string?)layer.Attribute("layerType") ?? "";
            if (type.Equals("folder", StringComparison.OrdinalIgnoreCase))
                continue;
            var fam = FamilyOf(layer);
            if (fam == null || fam.Equals("Item", StringComparison.OrdinalIgnoreCase))
                continue;
            var already = (string?)layer.Attribute("outline") == "true" &&
                         (string?)layer.Attribute("useOutlineView") == "true" &&
                         (string?)layer.Attribute("locked") == "true";
            if (already)
                continue;
            layer.SetAttributeValue("outline", "true");
            layer.SetAttributeValue("useOutlineView", "true");
            layer.SetAttributeValue("locked", "true");
            n++;
        }
        return n;
    }

    private static bool EnsureLeadingEmptyOnBoxLayers(XElement layers)
    {
        var changed = false;
        foreach (var layer in layers.Elements().Where(e => e.Name.LocalName == "DOMLayer"))
        {
            var type = (string?)layer.Attribute("layerType") ?? "";
            if (type.Equals("folder", StringComparison.OrdinalIgnoreCase))
                continue;
            if (FamilyOf(layer) == null)
                continue;
            if (FirstIndex(layer) > 0)
            {
                EnsureLeadingEmpty(layer);
                changed = true;
            }
        }
        return changed;
    }

    private static void EnsureLeadingEmpty(XElement layer)
    {
        var frames = layer.Elements().FirstOrDefault(e => e.Name.LocalName == "frames");
        if (frames == null)
            return;
        var first = frames.Elements().Where(e => e.Name.LocalName == "DOMFrame")
            .OrderBy(FrameIndex).FirstOrDefault();
        if (first == null)
            return;
        var i = FrameIndex(first);
        if (i <= 0)
            return;
        var ns = layer.Name.Namespace;
        var empty = new XElement(ns + "DOMFrame",
            new XAttribute("index", "0"),
            new XElement(ns + "elements"));
        if (i > 1)
            empty.SetAttributeValue("duration", i.ToString(CultureInfo.InvariantCulture));
        InsertFrameSorted(frames, empty);
    }

    /// <summary>
    /// A missing DOMFrame between filled keys is not an empty keyframe. Insert
    /// (or extend) an empty span so publish emits RemoveObject before the next Place.
    /// </summary>
    private static bool FillInteriorGaps(XElement layer)
    {
        var frames = layer.Elements().FirstOrDefault(e => e.Name.LocalName == "frames");
        if (frames == null)
            return false;
        var keys = frames.Elements().Where(e => e.Name.LocalName == "DOMFrame")
            .OrderBy(FrameIndex).ToList();
        var changed = false;
        var ns = layer.Name.Namespace;
        for (var i = 0; i < keys.Count - 1; i++)
        {
            var prev = keys[i];
            var next = keys[i + 1];
            var hole = FrameIndex(prev) + FrameDuration(prev);
            var nextStart = FrameIndex(next);
            if (nextStart <= hole)
                continue;
            var gap = nextStart - hole;
            if (!FrameDrawable(prev))
            {
                prev.SetAttributeValue("duration", (nextStart - FrameIndex(prev)).ToString(CultureInfo.InvariantCulture));
                changed = true;
                continue;
            }
            var empty = new XElement(ns + "DOMFrame",
                new XAttribute("index", hole.ToString(CultureInfo.InvariantCulture)),
                new XElement(ns + "elements"));
            if (gap > 1)
                empty.SetAttributeValue("duration", gap.ToString(CultureInfo.InvariantCulture));
            InsertFrameSorted(frames, empty);
            changed = true;
        }
        return changed;
    }

    private static int MergeFamilies(XElement layers)
    {
        var removed = 0;
        var guard = 0;
        while (guard++ < 500)
        {
            var list = layers.Elements().Where(e => e.Name.LocalName == "DOMLayer").ToList();
            var merged = false;
            for (var i = 0; i < list.Count; )
            {
                var fam = FamilyOf(list[i]);
                if (fam == null)
                {
                    i++;
                    continue;
                }
                var run = new List<XElement> { list[i] };
                var j = i + 1;
                while (j < list.Count &&
                       string.Equals(FamilyOf(list[j]), fam, StringComparison.OrdinalIgnoreCase))
                {
                    run.Add(list[j]);
                    j++;
                }
                if (run.Count > 1)
                {
                    removed += MergeFamilyRun(layers, fam, run);
                    merged = true;
                    break;
                }
                i = j;
            }
            if (!merged)
                break;
        }
        return removed;
    }

    private static int MergeFamilyRun(XElement layers, string family, List<XElement> run)
    {
        var dest = run
            .OrderBy(FirstIndex)
            .ThenByDescending(LayerEnd)
            .ThenBy(el => el.Descendants().Count(e => e.Name.LocalName == "DOMFrame"))
            .ThenBy(el => run.IndexOf(el))
            .First();
        if (HasTween(dest))
            dest = run.FirstOrDefault(l => !HasTween(l)) ?? dest;
        if (HasTween(dest))
            return 0;
        dest.SetAttributeValue("name", family);
        if (!family.Equals("Item", StringComparison.OrdinalIgnoreCase))
        {
            dest.SetAttributeValue("outline", "true");
            dest.SetAttributeValue("useOutlineView", "true");
        }
        var removed = 0;
        foreach (var src in run.Where(l => !ReferenceEquals(l, dest)).Reverse().ToList())
        {
            if (HasTween(src))
                continue;
            var srcIndex = layers.Elements().Where(e => e.Name.LocalName == "DOMLayer").ToList().IndexOf(src);
            if (HasDrawable(src))
                OverlayFrames(dest, src, family);
            StretchLayer(dest, LayerEnd(src));
            if (HasNonFamily(src, family))
            {
                var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                foreach (var l in layers.Elements().Where(e => e.Name.LocalName == "DOMLayer"))
                    used.Add((string?)l.Attribute("name") ?? "");
                src.SetAttributeValue("name", UniqueName(used, "FX"));
                continue;
            }
            src.Remove();
            if (srcIndex >= 0)
                AdjustParentIndex(layers, srcIndex);
            removed++;
        }
        SortFrames(dest);
        return removed;
    }

    private static string? FamilyOf(XElement layer)
    {
        if (layer.Annotation<ProtectedCollision>() != null) return null;
        var type = (string?)layer.Attribute("layerType") ?? "";
        if (type.Equals("folder", StringComparison.OrdinalIgnoreCase) ||
            type.Equals("mask", StringComparison.OrdinalIgnoreCase) ||
            type.Equals("guide", StringComparison.OrdinalIgnoreCase) ||
            type.Equals("guided", StringComparison.OrdinalIgnoreCase))
            return null;
        var name = (string?)layer.Attribute("name") ?? "";
        if (name.StartsWith("Effects ", StringComparison.Ordinal))
            return null;
        if (name is "ItemBox Front" or "ItemBox Back") return null; // semantic depth layers are never legacy-peeled/recombined
        // Name only. First-instance guessing treats art (body as itemBox) as Item.
        return MapFamily(name);
    }

    private static void SplitNonFamilyContent(XElement layers)
    {
        var ns = layers.Name.Namespace;
        var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var layer in layers.Elements().Where(e => e.Name.LocalName == "DOMLayer"))
            used.Add((string?)layer.Attribute("name") ?? "");
        var leftovers = new Dictionary<string, XElement>(StringComparer.OrdinalIgnoreCase);
        XElement? insertAfter = null;
        foreach (var layer in layers.Elements().Where(e => e.Name.LocalName == "DOMLayer").ToList())
        {
            var fam = FamilyOf(layer);
            if (fam == null || !HasNonFamily(layer, fam))
                continue;
            insertAfter = layer;
            foreach (var frame in layer.Descendants().Where(e => e.Name.LocalName == "DOMFrame").ToList())
            {
                var els = frame.Elements().FirstOrDefault(e => e.Name.LocalName == "elements");
                if (els == null)
                    continue;
                var groups = els.Elements().Where(e => IsNonFamily(e, fam))
                    .GroupBy(e => LeftoverBucket(e))
                    .ToList();
                foreach (var g in groups)
                {
                    if (g.Key == "Layer")
                    {
                        var keep = g.Where(el =>
                        {
                            var lib = (string?)el.Attribute("libraryItemName") ?? "";
                            if (!string.IsNullOrEmpty(lib) &&
                                OtherLayerHasSamePlacement(layers, layer, FrameIndex(frame), FrameDuration(frame), el))
                            {
                                el.Remove();
                                return false;
                            }
                            return true;
                        }).ToList();
                        if (keep.Count == 0)
                            continue;
                        if (!leftovers.TryGetValue("FX", out var fxLayer))
                        {
                            fxLayer = new XElement(ns + "DOMLayer",
                                new XAttribute("name", UniqueName(used, "FX")),
                                new XElement(ns + "frames"));
                            insertAfter.AddAfterSelf(fxLayer);
                            leftovers["FX"] = fxLayer;
                            insertAfter = fxLayer;
                        }
                        MoveInstances(frame, fxLayer, keep, ns);
                        continue;
                    }
                    if (!leftovers.TryGetValue(g.Key, out var leftover))
                    {
                        leftover = new XElement(ns + "DOMLayer",
                            new XAttribute("name", UniqueName(used, g.Key)),
                            new XElement(ns + "frames"));
                        insertAfter.AddAfterSelf(leftover);
                        leftovers[g.Key] = leftover;
                        insertAfter = leftover;
                    }
                    MoveInstances(frame, leftover, g.ToList(), ns);
                }
            }
        }
    }

    private static string LeftoverBucket(XElement el)
    {
        if (el.Name.LocalName != "DOMSymbolInstance")
            return "Layer";
        var fam = MapFamily((string?)el.Attribute("name"));
        return string.IsNullOrEmpty(fam) ? "Layer" : fam;
    }

    private static string UniqueName(HashSet<string> used, string wanted)
    {
        var baseName = string.IsNullOrWhiteSpace(wanted) ? "Layer" : wanted.Trim();
        if (used.Add(baseName))
            return baseName;
        for (var n = 2; n < 1000; n++)
        {
            var c = baseName + " " + n;
            if (used.Add(c))
                return c;
        }
        return baseName;
    }

    private static bool HasNonFamily(XElement layer, string family) =>
        layer.Descendants().Any(e => IsNonFamily(e, family));

    private static bool IsNonFamily(XElement el, string family)
    {
        var n = el.Name.LocalName;
        if (n is "DOMBitmapInstance" or "DOMStaticText" or "DOMDynamicText" or "Edge" or "DOMShape")
            return true;
        if (n != "DOMSymbolInstance")
            return false;
        var fam = MapFamily((string?)el.Attribute("name"));
        return !string.Equals(fam, family, StringComparison.OrdinalIgnoreCase);
    }

    private static void DropDuplicateUnnamed(XElement layers, XElement srcLayer, XElement srcFrame,
        List<XElement> moved)
    {
        var start = FrameIndex(srcFrame);
        var dur = FrameDuration(srcFrame);
        foreach (var el in moved)
        {
            if (OtherLayerHasSamePlacement(layers, srcLayer, start, dur, el))
                el.Remove();
        }
    }

    private static bool OtherLayerHasSamePlacement(XElement layers, XElement self, int start, int dur, XElement inst)
    {
        var end = start + Math.Max(1, dur);
        foreach (var layer in layers.Elements().Where(e => e.Name.LocalName == "DOMLayer"))
        {
            if (ReferenceEquals(layer, self))
                continue;
            var name = (string?)layer.Attribute("name") ?? "";
            var type = (string?)layer.Attribute("layerType") ?? "";
            if (type.Equals("folder", StringComparison.OrdinalIgnoreCase))
                continue;
            if (name.Equals("Actions", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Labels Layer", StringComparison.OrdinalIgnoreCase))
                continue;
            if (FamilyOf(layer) != null)
                continue;
            foreach (var f in layer.Descendants().Where(e => e.Name.LocalName == "DOMFrame"))
            {
                var i = FrameIndex(f);
                var frameEnd = i + FrameDuration(f);
                if (i >= end || start >= frameEnd)
                    continue;
                var els = f.Elements().FirstOrDefault(e => e.Name.LocalName == "elements");
                if (els?.Elements().Any(x => SameGraphic(x, inst)) == true)
                    return true;
            }
        }
        return false;
    }

    private static void MoveInstances(XElement srcFrame, XElement destLayer, List<XElement> moved, XNamespace ns)
    {
        if (moved.Count == 0)
            return;
        var destFrames = destLayer.Elements().First(e => e.Name.LocalName == "frames");
        OverlayInstances(destFrames, ns, FrameIndex(srcFrame), FrameDuration(srcFrame), moved);
        foreach (var el in moved)
            el.Remove();
    }

    internal static string? MapFamily(string? instanceName)
    {
        var n = Regex.Replace(instanceName ?? "", @"[\s*_]+", "", RegexOptions.CultureInvariant).ToLowerInvariant();
        n = Regex.Replace(n, @"\d+$", "");
        if (n.Length == 0)
            return null;
        if (n is "itemboxfront" or "itemfront") return "ItemBox Front";
        if (n is "itemboxback" or "itemback") return "ItemBox Back";
        if (n.Contains("itembox", StringComparison.Ordinal) || n == "item")
            return "Item";
        if (n.Contains("hitbox", StringComparison.Ordinal) || n == "hit")
            return "HitBox";
        if (n.Contains("attackbox", StringComparison.Ordinal) || n.Contains("atkbox", StringComparison.Ordinal))
            return "AttackBox";
        if (n.Contains("hurtbox", StringComparison.Ordinal))
            return "HurtBox";
        if (n.Contains("grabbox", StringComparison.Ordinal))
            return "GrabBox";
        if (n.Contains("handbox", StringComparison.Ordinal) || n == "hand")
            return "HandBox";
        if (n.EndsWith("box", StringComparison.Ordinal) && n.Length > 3)
            return char.ToUpperInvariant(n[0]) + n[1..^3] + "Box";
        return null;
    }

    private static bool HasTween(XElement layer)
    {
        foreach (var f in layer.Descendants().Where(e => e.Name.LocalName == "DOMFrame"))
        {
            var tw = (string?)f.Attribute("tweenType");
            if (!string.IsNullOrEmpty(tw) && !tw.Equals("None", StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static bool HasDrawable(XElement layer) =>
        layer.Descendants().Any(e => e.Name.LocalName == "DOMFrame" && FrameDrawable(e));

    private static bool FrameDrawable(XElement frame)
    {
        foreach (var el in frame.Descendants())
        {
            var n = el.Name.LocalName;
            if (n is "DOMSymbolInstance" or "DOMBitmapInstance" or "DOMStaticText" or "DOMDynamicText")
                return true;
            if (n == "Edge")
                return true;
        }
        return false;
    }

    private static void OverlayFrames(XElement dest, XElement src, string family)
    {
        var destFrames = dest.Elements().FirstOrDefault(e => e.Name.LocalName == "frames");
        var srcFrames = src.Elements().FirstOrDefault(e => e.Name.LocalName == "frames");
        if (srcFrames == null)
            return;
        if (destFrames == null)
        {
            dest.Add(new XElement(srcFrames));
            return;
        }
        var ns = dest.Name.Namespace;
        foreach (var sf in srcFrames.Elements().Where(e => e.Name.LocalName == "DOMFrame").ToList())
        {
            var idx = FrameIndex(sf);
            var srcDur = FrameDuration(sf);
            var srcEls = sf.Elements().FirstOrDefault(e => e.Name.LocalName == "elements");
            if (srcEls == null)
                continue;
            var moved = srcEls.Elements().Where(e => !IsNonFamily(e, family)).ToList();
            if (moved.Count == 0)
                continue;
            OverlayInstances(destFrames, ns, idx, srcDur, moved);
        }
    }

    internal static bool SamePlacement(XElement a, XElement b)
    {
        if (!string.Equals((string?)a.Attribute("name") ?? "", (string?)b.Attribute("name") ?? "", StringComparison.Ordinal))
            return false;
        return SameGraphic(a, b);
    }

    internal static bool SameGraphic(XElement a, XElement b)
    {
        if (!string.Equals((string?)a.Attribute("libraryItemName") ?? "", (string?)b.Attribute("libraryItemName") ?? "", StringComparison.OrdinalIgnoreCase))
            return false;
        return PlacementKey(a) == PlacementKey(b);
    }

    internal static string PlacementKey(XElement el)
    {
        var m = el.Descendants().FirstOrDefault(e => e.Name.LocalName == "Matrix");
        if (m == null)
            return "";
        return string.Join(",",
            (string?)m.Attribute("tx") ?? "",
            (string?)m.Attribute("ty") ?? "",
            (string?)m.Attribute("a") ?? "",
            (string?)m.Attribute("b") ?? "",
            (string?)m.Attribute("c") ?? "",
            (string?)m.Attribute("d") ?? "");
    }

    private static bool HasSameInstance(XElement destEls, XElement src) =>
        destEls.Elements().Any(e => SamePlacement(e, src));

    private static void OverlayInstances(XElement destFrames, XNamespace ns, int idx, int srcDur, List<XElement> moved)
    {
        var end = idx + srcDur;
        var f = idx;
        while (f < end)
        {
            var df = EnsureKeyframe(destFrames, ns, f);
            var destDur = FrameDuration(df);
            var take = Math.Min(destDur, end - f);
            if (destDur > take)
                EnsureKeyframe(destFrames, ns, f + take);
            var destEls = df.Elements().FirstOrDefault(e => e.Name.LocalName == "elements")
                ?? new XElement(ns + "elements");
            if (destEls.Parent == null)
                df.AddFirst(destEls);
            foreach (var child in moved.AsEnumerable().Reverse())
            {
                if (HasSameInstance(destEls, child))
                    continue;
                destEls.AddFirst(new XElement(child));
            }
            f += take;
        }
    }

    private static void StretchLayer(XElement layer, int end)
    {
        if (end <= LayerEnd(layer))
            return;
        var frames = layer.Elements().FirstOrDefault(e => e.Name.LocalName == "frames");
        if (frames == null)
            return;
        var last = frames.Elements().Where(e => e.Name.LocalName == "DOMFrame")
            .OrderBy(FrameIndex).LastOrDefault();
        if (last == null)
            return;
        var lastEnd = FrameIndex(last) + FrameDuration(last);
        if (end <= lastEnd)
            return;
        if (!FrameDrawable(last))
        {
            last.SetAttributeValue("duration", (end - FrameIndex(last)).ToString(CultureInfo.InvariantCulture));
            return;
        }
        var ns = layer.Name.Namespace;
        var empty = new XElement(ns + "DOMFrame",
            new XAttribute("index", lastEnd.ToString(CultureInfo.InvariantCulture)),
            new XAttribute("duration", (end - lastEnd).ToString(CultureInfo.InvariantCulture)),
            new XElement(ns + "elements"));
        InsertFrameSorted(frames, empty);
    }

    private static int FirstIndex(XElement layer) =>
        layer.Descendants().Where(e => e.Name.LocalName == "DOMFrame")
            .Select(FrameIndex).DefaultIfEmpty(int.MaxValue).Min();

    private static int LayerEnd(XElement layer) =>
        layer.Descendants().Where(e => e.Name.LocalName == "DOMFrame")
            .Select(f => FrameIndex(f) + FrameDuration(f)).DefaultIfEmpty(0).Max();

    private static void SortFrames(XElement layer)
    {
        var frames = layer.Elements().FirstOrDefault(e => e.Name.LocalName == "frames");
        if (frames == null)
            return;
        var list = frames.Elements().Where(e => e.Name.LocalName == "DOMFrame")
            .OrderBy(FrameIndex).ToList();
        foreach (var f in list)
            f.Remove();
        foreach (var f in list)
            frames.Add(f);
    }

    private static void InsertFrameSorted(XElement frames, XElement neu)
    {
        var idx = FrameIndex(neu);
        XElement? after = null;
        foreach (var f in frames.Elements().Where(e => e.Name.LocalName == "DOMFrame"))
        {
            if (FrameIndex(f) < idx)
                after = f;
            else
                break;
        }
        if (after == null)
            frames.AddFirst(neu);
        else
            after.AddAfterSelf(neu);
    }

    private static XElement EnsureKeyframe(XElement frames, XNamespace ns, int index)
    {
        var exact = frames.Elements().FirstOrDefault(e =>
            e.Name.LocalName == "DOMFrame" && FrameIndex(e) == index);
        if (exact != null)
            return exact;
        XElement? cover = null;
        foreach (var f in frames.Elements().Where(e => e.Name.LocalName == "DOMFrame"))
        {
            var idx = FrameIndex(f);
            if (index >= idx && index < idx + FrameDuration(f))
            {
                cover = f;
                break;
            }
        }
        if (cover == null)
        {
            var created = new XElement(ns + "DOMFrame",
                new XAttribute("index", index.ToString(CultureInfo.InvariantCulture)),
                new XElement(ns + "elements"));
            InsertFrameSorted(frames, created);
            return created;
        }
        var start = FrameIndex(cover);
        var dur = FrameDuration(cover);
        var headLen = index - start;
        var tailLen = start + dur - index;
        cover.SetAttributeValue("duration", headLen);
        if (headLen <= 1)
            cover.Attribute("duration")?.Remove();
        var tail = new XElement(cover);
        tail.SetAttributeValue("index", index.ToString(CultureInfo.InvariantCulture));
        if (tailLen > 1)
            tail.SetAttributeValue("duration", tailLen.ToString(CultureInfo.InvariantCulture));
        else
            tail.Attribute("duration")?.Remove();
        cover.AddAfterSelf(tail);
        return tail;
    }

    private static int FrameIndex(XElement frame)
    {
        int.TryParse((string?)frame.Attribute("index") ?? "0", NumberStyles.Integer, CultureInfo.InvariantCulture, out var idx);
        return idx;
    }

    private static int FrameDuration(XElement frame)
    {
        if (!int.TryParse((string?)frame.Attribute("duration") ?? "1", NumberStyles.Integer, CultureInfo.InvariantCulture, out var dur) || dur < 1)
            return 1;
        return dur;
    }

    private static void AdjustParentIndex(XElement layers, int removedIndex)
    {
        foreach (var layer in layers.Elements().Where(e => e.Name.LocalName == "DOMLayer"))
        {
            var parent = (string?)layer.Attribute("parentLayerIndex");
            if (string.IsNullOrEmpty(parent))
                continue;
            if (!int.TryParse(parent, NumberStyles.Integer, CultureInfo.InvariantCulture, out var p))
                continue;
            if (p == removedIndex)
                layer.Attribute("parentLayerIndex")?.Remove();
            else if (p > removedIndex)
                layer.SetAttributeValue("parentLayerIndex", p - 1);
        }
    }

    // Adobe Flash/FFDec emits linkageExportForAS="true" + linkageClassName="<doc>_fla.<Symbol>_<N>"
    // for any MovieClip with a frame script (such as `this.visible = false;` on SSF2 collision boxes).
    // Allow that compiler-generated *_fla timeline class while still rejecting custom AS3 classes.
    private static bool HasAllowedCollisionLinkage(XElement root)
    {
        var linkageAttrs = root.Attributes()
            .Where(a => a.Name.LocalName.StartsWith("linkage", StringComparison.OrdinalIgnoreCase) &&
                        a.Value != "false" && a.Value != "")
            .ToList();
        if (linkageAttrs.Count == 0)
            return true;
        var className = (string?)root.Attribute("linkageClassName") ?? "";
        if (!Regex.IsMatch(className, @"\A[A-Za-z0-9_]+_fla\.[A-Za-z0-9_]+\z", RegexOptions.CultureInvariant))
            return false;
        foreach (var attr in linkageAttrs)
        {
            if (attr.Name.LocalName.Equals("linkageClassName", StringComparison.OrdinalIgnoreCase) ||
                attr.Name.LocalName.Equals("linkageExportForAS", StringComparison.OrdinalIgnoreCase) ||
                attr.Name.LocalName.Equals("linkageExportInFirstFrame", StringComparison.OrdinalIgnoreCase))
                continue;
            if (attr.Name.LocalName.Equals("linkageBaseClass", StringComparison.OrdinalIgnoreCase) &&
                attr.Value.Equals("flash.display.MovieClip", StringComparison.Ordinal))
                continue;
            return false;
        }
        return true;
    }

    // Splitting held keys is safe only for static collision graphics, not animated or
    // scripted symbols whose playheads could restart at the newly introduced keys.
    private static HashSet<string> FindStaticCollisionSymbols(Dictionary<string, byte[]> entries)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        var duplicateNames = new HashSet<string>(StringComparer.Ordinal);
        var seenNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in entries.Where(kv => kv.Key.StartsWith("LIBRARY/", StringComparison.OrdinalIgnoreCase) &&
                                                  kv.Key.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)))
        {
            XElement? root;
            try { root = XDocument.Parse(Encoding.UTF8.GetString(entry.Value)).Root; } catch { continue; }
            if (root?.Name.LocalName != "DOMSymbolItem") continue;
            var name = (string?)root.Attribute("name");
            if (string.IsNullOrEmpty(name)) continue;
            if (!seenNames.Add(name)) { duplicateNames.Add(name); continue; }
            if (!HasAllowedCollisionLinkage(root)) continue;
            var timelines = root.Descendants().Where(e => e.Name.LocalName == "DOMTimeline").ToList();
            var layers = root.Descendants().Where(e => e.Name.LocalName == "DOMLayer").ToList();
            var frames = root.Descendants().Where(e => e.Name.LocalName == "DOMFrame").ToList();
            // Actual JPEXS SSF2 collision symbols (e.g. Goku Symbol 353) have a
            // one-frame Actions layer containing only `this.visible = false;`
            // plus a one-frame static vector layer. That initializer is idempotent,
            // not animation/behavior: restarting it cannot change collision timing.
            // Accept this exact structure, not arbitrary scripted movieclips.
            if (timelines.Count != 1 || layers.Count == 0 || frames.Count != layers.Count ||
                layers.Any(l => ((string?)l.Attribute("layerType") ?? "normal") != "normal" ||
                                l.Attribute("parentLayerIndex") != null ||
                                l.Elements().Where(e => e.Name.LocalName == "frames").Elements().Count(e => e.Name.LocalName == "DOMFrame") != 1)) continue;
            var valid = true;
            var shapes = 0;
            foreach (var frame in frames)
            {
                if (((string?)frame.Attribute("index") ?? "0") != "0" ||
                    ((string?)frame.Attribute("duration") ?? "1") != "1" ||
                    frame.Attributes().Any(a => a.Name.LocalName is not ("index" or "duration" or "keyMode")) ||
                    frame.Elements().Any(e => e.Name.LocalName is not ("elements" or "Actionscript")))
                { valid = false; break; }
                foreach (var action in frame.Elements().Where(e => e.Name.LocalName == "Actionscript"))
                {
                    var script = action.Elements().ToList();
                    if (script.Count != 1 || script[0].Name.LocalName != "script" ||
                        script[0].HasElements || !Regex.IsMatch(script[0].Value,
                            @"\A\s*(?:this\s*\.\s*)?visible\s*=\s*false\s*;\s*\z", RegexOptions.CultureInvariant))
                    { valid = false; break; }
                }
                var containers = frame.Elements().Where(e => e.Name.LocalName == "elements").ToList();
                if (!valid || containers.Count != 1 ||
                    containers[0].Elements().Any(e => e.Name.LocalName != "DOMShape"))
                { valid = false; break; }
                shapes += containers[0].Elements().Count();
            }
            if (!valid || shapes == 0 ||
                root.Descendants().Any(e => e.Name.LocalName is "DOMSymbolInstance" or "filters" ||
                    (e.Name.LocalName == "Actionscript" && e.Parent?.Name.LocalName != "DOMFrame") ||
                    (e.Name.LocalName == "script" && e.Parent?.Name.LocalName != "Actionscript"))) continue;
            result.Add(name);
        }
        result.ExceptWith(duplicateNames);
        return result;
    }

    private static Dictionary<string, byte[]> ReadZip(string flaPath)
    {
        var map = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
        using var zip = ZipFile.OpenRead(flaPath);
        foreach (var entry in zip.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name))
                continue;
            using var stream = entry.Open();
            using var ms = new MemoryStream();
            stream.CopyTo(ms);
            map[entry.FullName.Replace('\\', '/')] = ms.ToArray();
        }
        return map;
    }

    private static void WriteZipAtomic(string flaPath, Dictionary<string, byte[]> entries)
    {
        var tmp = flaPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var zip = ZipFile.Open(tmp, ZipArchiveMode.Create))
            {
                foreach (var kv in entries)
                {
                    var created = zip.CreateEntry(kv.Key.Replace('\\', '/'), CompressionLevel.Fastest);
                    using var stream = created.Open();
                    stream.Write(kv.Value, 0, kv.Value.Length);
                }
            }
            var check = ReadZip(tmp);
            if (check.Count != entries.Count || entries.Any(kv =>
                !check.TryGetValue(kv.Key, out var bytes) || !bytes.SequenceEqual(kv.Value)))
                throw new InvalidDataException("Temporary FLA verification failed.");
            File.Replace(tmp, flaPath, null);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
}


/// <summary>
/// Consolidates only structurally plain, same-parent HitBox/HurtBox layers.
/// SSF2 collision role is the symbol INSTANCE name, not a library/layer label.
/// No artwork extraction, property-based deduplication or cross-timeline movement.
/// </summary>
internal static class FlaHitHurtLayerMerge
{
    private static string? InstanceFamily(XElement e)
    {
        if (e.Name.LocalName != "DOMSymbolInstance" ||
            string.IsNullOrWhiteSpace((string?)e.Attribute("libraryItemName"))) return null;
        var m = Regex.Match((string?)e.Attribute("name") ?? "",
            @"^(hitBox|hurtBox)\d*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return !m.Success ? null : m.Groups[1].Value.StartsWith("hurt", StringComparison.OrdinalIgnoreCase)
            ? "HurtBox" : "HitBox";
    }

    private static int Index(XElement f) => int.Parse((string?)f.Attribute("index") ?? "0", CultureInfo.InvariantCulture);
    private static int Duration(XElement f) => int.Parse((string?)f.Attribute("duration") ?? "1", CultureInfo.InvariantCulture);
    private static List<XElement> Frames(XElement l) => l.Elements().Where(e => e.Name.LocalName == "frames")
        .Elements().Where(e => e.Name.LocalName == "DOMFrame").OrderBy(Index).ToList();
    private static bool Plain(XElement l) =>
        new[] { "", "normal" }.Contains((string?)l.Attribute("layerType") ?? "") &&
        !l.DescendantsAndSelf().Any(e => e.Name.LocalName is "filters" or "Actionscript" or "script" ||
            e.Attributes().Any(a => a.Name.LocalName == "blendMode" && a.Value != "normal"));

    private static string? Candidate(XElement l, HashSet<string>? staticSymbols)
    {
        if (!Plain(l) || l.Elements().Any(e => e.Name.LocalName != "frames")) return null;
        if (l.Attributes().Any(a => a.Name.LocalName is not
            ("name" or "layerType" or "parentLayerIndex" or "color" or "outline" or
             "useOutlineView" or "locked" or "visible" or "current" or "isSelected" or "autoNamed"))) return null;
        string? family = null;
        var previousEnd = -1;
        List<XElement> frames;
        try { frames = Frames(l); } catch { return null; }
        foreach (var f in frames)
        {
            if (!int.TryParse((string?)f.Attribute("index") ?? "0", NumberStyles.Integer, CultureInfo.InvariantCulture, out var i) ||
                !int.TryParse((string?)f.Attribute("duration") ?? "1", NumberStyles.Integer, CultureInfo.InvariantCulture, out var d)) return null;
            // Gaps/overlaps have ambiguous XFL hold semantics: leave them untouched.
            if (i < 0 || d < 1 || (long)i + d > 100000 || (previousEnd >= 0 && i != previousEnd)) return null;
            previousEnd = i + d;
            if (f.Attributes().Any(a => a.Name.LocalName is not ("index" or "duration" or "keyMode"))) return null;
            if (f.Elements().Any(e => e.Name.LocalName != "elements") ||
                f.Elements().Count(e => e.Name.LocalName == "elements") != 1) return null;
            foreach (var e in f.Elements().Single().Elements())
            {
                var fam = InstanceFamily(e);
                if (staticSymbols != null && !staticSymbols.Contains((string?)e.Attribute("libraryItemName") ?? "")) return null;
                if (e.Attribute("symbolType") is { } st && st.Value != "movie clip") return null;
                if (fam == null || (family != null && fam != family)) return null;
                // Nested groups/timelines/actions and compositing are not safe to move.
                if (e.Descendants().Any(c => c.Name.LocalName is not
                    ("matrix" or "Matrix" or "transformationPoint" or "Point" or "color" or "Color"))) return null;
                family = fam;
            }
        }
        return family;
    }

    internal static int Merge(XElement layers, HashSet<string>? staticSymbols)
    {
        var list = layers.Elements().Where(e => e.Name.LocalName == "DOMLayer").ToList();
        var clipEnd = 0;
        try
        {
            foreach (var l in list.Where(l => (string?)l.Attribute("layerType") != "folder"))
                foreach (var f in Frames(l)) clipEnd = Math.Max(clipEnd, checked(Index(f) + Duration(f)));
        }
        catch { return 0; }
        if (clipEnd <= 0 || clipEnd > 100000) return 0;
        var removed = 0;
        // Snapshot parent OBJECTS before deleting indices. Never cross folder/mask boundaries.
        var parents = new Dictionary<XElement, XElement?>();
        foreach (var l in list)
        {
            var p = (string?)l.Attribute("parentLayerIndex");
            if (p == null) parents[l] = null;
            else if (int.TryParse(p, out var n) && n >= 0 && n < list.Count && n < list.IndexOf(l) &&
                     (string?)list[n].Attribute("layerType") == "folder") parents[l] = list[n];
            else return 0;
        }
        foreach (var family in new[] { "HitBox", "HurtBox" })
        {
            XElement? dest = null;
            var run = new List<XElement>();
            void Flush()
            {
                if (run.Count > 1) { Combine(run, clipEnd, family); removed += run.Count - 1; }
                run.Clear(); dest = null;
            }
            foreach (var l in list.Where(l => l.Parent != null))
            {
                if (!Plain(l) || (dest != null && parents[l] != parents[dest])) { Flush(); continue; }
                var candidate = Candidate(l, staticSymbols);
                if (candidate == null && (FlaBoxLayerMerge.MapFamily((string?)l.Attribute("name")) is "HitBox" or "HurtBox" ||
                    l.Descendants().Any(e => e.Name.LocalName == "DOMSymbolInstance" &&
                        FlaBoxLayerMerge.MapFamily((string?)e.Attribute("name")) is "HitBox" or "HurtBox")))
                { Flush(); continue; }
                if (candidate != family) continue;
                if (dest != null && ((string?)l.Attribute("visible") != (string?)dest.Attribute("visible") ||
                                     (string?)l.Attribute("outline") != (string?)dest.Attribute("outline"))) Flush();
                dest ??= l; run.Add(l);
            }
            Flush();
        }
        if (removed > 0)
        {
            var remaining = layers.Elements().Where(e => e.Name.LocalName == "DOMLayer").ToList();
            foreach (var l in remaining)
                if (parents[l] is { } p) l.SetAttributeValue("parentLayerIndex", remaining.IndexOf(p));
        }
        return removed;
    }

    private static void Combine(List<XElement> run, int end, string family)
    {
        var keys = run.ToDictionary(l => l, Frames);
        var boundaries = new SortedSet<int> { 0, end };
        foreach (var fs in keys.Values) foreach (var f in fs) { boundaries.Add(Index(f)); boundaries.Add(Index(f) + Duration(f)); }
        var points = boundaries.ToArray();
        var ns = run[0].Name.Namespace;
        var frames = new XElement(ns + "frames");
        for (var i = 0; i < points.Length - 1; i++)
        {
            var at = points[i];
            var elements = new XElement(ns + "elements");
            // Bottom layer first: XFL element order is back-to-front. Preserve all duplicates.
            foreach (var l in run.AsEnumerable().Reverse())
            {
                var fs = keys[l];
                var frame = fs.LastOrDefault(f => Index(f) <= at);
                if (frame == null) continue;
                // XFL holds a last key through clip end, including a last empty key.
                if (at >= Index(frame) + Duration(frame) && frame != fs.Last()) continue;
                foreach (var e in frame.Elements().Single().Elements()) elements.Add(new XElement(e));
            }
            var key = new XElement(ns + "DOMFrame", new XAttribute("index", at),
                new XAttribute("duration", points[i + 1] - at), elements);
            frames.Add(key);
        }
        run[0].Elements().Single(e => e.Name.LocalName == "frames").ReplaceWith(frames);
        run[0].SetAttributeValue("name", family);
        foreach (var l in run.Skip(1)) l.Remove();
    }
}

/// <summary>One layer per collision family. Depth changes are intentional; instances are never deduplicated.</summary>
internal static class FlaAllHitHurtLayerMerge
{
    private static string? Role(XElement e)
    {
        if (e.Name.LocalName != "DOMSymbolInstance") return null;
        var m = Regex.Match((string?)e.Attribute("name") ?? "", @"\A(hitBox|hurtBox|attackBox|atkBox)\d*\z", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
        return !m.Success ? null : m.Groups[1].Value.StartsWith("hurt", StringComparison.OrdinalIgnoreCase) ? "HurtBox" : m.Groups[1].Value.StartsWith("hit", StringComparison.OrdinalIgnoreCase) ? "HitBox" : "AttackBox";
    }
    private static int Index(XElement f) => int.Parse((string?)f.Attribute("index") ?? "0", CultureInfo.InvariantCulture);
    private static int Duration(XElement f) => int.Parse((string?)f.Attribute("duration") ?? "1", CultureInfo.InvariantCulture);
    private static List<XElement> Frames(XElement l) => l.Elements().Where(e => e.Name.LocalName == "frames").Elements()
        .Where(e => e.Name.LocalName == "DOMFrame").OrderBy(Index).ToList();
    private static IEnumerable<XElement> Elements(XElement f) => f.Elements().Where(e => e.Name.LocalName == "elements").Elements();
    private static bool HasRemainder(XElement layer) => Frames(layer).Any(f => Elements(f).Any() ||
        f.Elements().Any(e => e.Name.LocalName != "elements") ||
        f.Attributes().Any(a => a.Name.LocalName is not ("index" or "duration" or "keyMode")));
    private static bool Pure(XElement layer, string family) => Frames(layer).All(f =>
        Elements(f).All(e => Role(e) == family) &&
        f.Elements().All(e => e.Name.LocalName == "elements") &&
        f.Attributes().All(a => a.Name.LocalName is "index" or "duration" or "keyMode"));
    private static bool Contiguous(XElement layer, int end)
    {
        var fs = Frames(layer);
        if (fs.Count == 0) return false;
        var expected = 0;
        foreach (var f in fs)
        {
            if (Index(f) != expected) return false;
            expected = checked(expected + Duration(f));
        }
        return expected == end;
    }

    internal static int Merge(XElement container, HashSet<string>? staticSymbols, out bool changed)
    {
        changed = false;
        var layers = container.Elements().Where(e => e.Name.LocalName == "DOMLayer").ToList();
        var originalCount = layers.Count;
        var sources = new Dictionary<string, List<XElement>>();
        foreach (var family in new[] { "HitBox", "HurtBox", "AttackBox" })
            sources[family] = layers.Where(l => l.Descendants().Any(e => Role(e) == family)).ToList();
        if (sources.Values.All(s => s.Count == 0)) return 0;
        var parents = new Dictionary<XElement, XElement?>();
        foreach (var l in layers)
        {
            var value = (string?)l.Attribute("parentLayerIndex");
            if (value == null) parents[l] = null;
            else if (int.TryParse(value, out var n) && n >= 0 && n < layers.IndexOf(l)) parents[l] = layers[n];
            else throw new InvalidDataException("Invalid parentLayerIndex in collision timeline.");
        }
        var affected = sources.Values.SelectMany(s => s).Distinct().ToList();
        foreach (var l in affected)
        {
            var type = (string?)l.Attribute("layerType") ?? "normal";
            if (type != "normal" && type != "") throw new InvalidDataException("Cannot consolidate collision from " + type + " layer without changing mask/guide semantics.");
            for (var parent = parents[l]; parent != null; parent = parents[parent])
                if ((string?)parent.Attribute("layerType") != "folder") throw new InvalidDataException("Collision has a mask/guide parent; cannot silently discard its semantics.");
            var previousEnd = -1;
            foreach (var f in Frames(l))
            {
                if (Index(f) < 0 || Duration(f) < 1 || Index(f) < previousEnd) throw new InvalidDataException("Invalid/overlapping source key spans.");
                previousEnd = checked(Index(f) + Duration(f));
                var tween = (string?)f.Attribute("tweenType");
                if (!string.IsNullOrEmpty(tween) && !tween.Equals("none", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("Collision tween requires baking before consolidation.");
                var direct = Elements(f).ToList();
                if (f.Descendants().Any(e => Role(e) != null && !direct.Contains(e)))
                    throw new InvalidDataException("Grouped collision requires transform baking; no instances were dropped.");
                foreach (var e in direct.Where(e => Role(e) != null))
                    if (string.IsNullOrWhiteSpace((string?)e.Attribute("libraryItemName")) ||
                        (staticSymbols != null && !staticSymbols.Contains((string)e.Attribute("libraryItemName")!)))
                        throw new InvalidDataException("Unverified animated/scripted collision symbol: " + (string?)e.Attribute("libraryItemName"));
            }
        }
        var end = layers.SelectMany(Frames).Select(f => checked(Index(f) + Duration(f))).DefaultIfEmpty(0).Max();
        if (end <= 0 || end > 100000) throw new InvalidDataException("Invalid collision timeline length.");
        var plans = new Dictionary<string, XElement>();
        foreach (var family in new[] { "HitBox", "HurtBox", "AttackBox" })
        {
            var list = sources[family];
            if (list.Count == 0) continue;
            if (list.Count == 1 && (string?)list[0].Attribute("name") == family && parents[list[0]] == null && Pure(list[0], family) && Contiguous(list[0], end)) continue;
            var keys = list.ToDictionary(l => l, Frames);
            var cuts = new SortedSet<int> { 0, end };
            foreach (var fs in keys.Values) foreach (var f in fs) { cuts.Add(Index(f)); cuts.Add(Index(f) + Duration(f)); }
            var points = cuts.ToArray(); var ns = list[0].Name.Namespace;
            var frames = new XElement(ns + "frames");
            for (var i = 0; i < points.Length - 1; i++)
            {
                var elements = new XElement(ns + "elements");
                foreach (var l in list.AsEnumerable().Reverse())
                {
                    var fs = keys[l]; var at = points[i]; var key = fs.LastOrDefault(f => Index(f) <= at);
                    if (key == null || (key != fs.Last() && at >= Index(key) + Duration(key))) continue;
                    foreach (var e in Elements(key).Where(e => Role(e) == family)) elements.Add(new XElement(e));
                }
                frames.Add(new XElement(ns + "DOMFrame", new XAttribute("index", points[i]),
                    new XAttribute("duration", points[i + 1] - points[i]), new XAttribute("keyMode", "9728"), elements));
            }
            var dest = new XElement(list[0].Name, list[0].Attributes().Select(a => new XAttribute(a)), frames);
            dest.SetAttributeValue("name", family); dest.Attribute("parentLayerIndex")?.Remove();
            plans[family] = dest;
        }
        if (plans.Count == 0) return 0;
        foreach (var plan in plans) sources[plan.Key][0].AddBeforeSelf(plan.Value);
        foreach (var l in affected)
        {
            foreach (var f in Frames(l))
                foreach (var e in Elements(f).Where(e => Role(e) is { } family && plans.ContainsKey(family)).ToList()) e.Remove();
            if (!HasRemainder(l)) { l.Remove(); continue; }
            // Keep other collision families/art/actions in their original frames and depth.
            // A leftover is no longer a HitBox/HurtBox layer merely because it had that label.
            if (FlaBoxLayerMerge.MapFamily((string?)l.Attribute("name")) is "HitBox" or "HurtBox" or "AttackBox")
            {
                var remaining = Frames(l).SelectMany(Elements).ToList();
                var other = remaining.Where(e => e.Name.LocalName == "DOMSymbolInstance")
                    .Select(e => FlaBoxLayerMerge.MapFamily((string?)e.Attribute("name"))).Distinct().ToList();
                var name = remaining.Count > 0 && remaining.All(e => e.Name.LocalName == "DOMSymbolInstance") && other.Count == 1 && other[0] != null
                    ? other[0]! : remaining.Count > 0 ? "Other content" : "Timeline metadata";
                l.SetAttributeValue("name", name);
            }
        }
        var now = container.Elements().Where(e => e.Name.LocalName == "DOMLayer").ToList();
        foreach (var l in layers.Where(l => l.Parent != null)) if (parents[l] is { } parent)
            l.SetAttributeValue("parentLayerIndex", now.IndexOf(parent));
        foreach (var family in new[] { "HitBox", "HurtBox", "AttackBox" })
            if (now.Count(l => l.Descendants().Any(e => Role(e) == family)) > 1) throw new InvalidDataException("Collision consolidation postcondition failed: " + family);
        changed = true;
        return originalCount - now.Count;
    }
}
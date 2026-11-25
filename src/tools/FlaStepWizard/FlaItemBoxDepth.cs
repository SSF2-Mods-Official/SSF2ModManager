using System.Globalization;
using System.Xml.Linq;
using System.Text.RegularExpressions;

namespace FlaStepWizard;

/// <summary>Extracts Item attachments without erasing their per-frame artwork depth.
/// FFDec reuses display-depth slots for bitmaps, effects and attachments. Layer names
/// and the first instance in a slot therefore cannot determine front/back.</summary>
public static class FlaItemBoxDepth
{
    private sealed record Placement(XElement Element, int Layer, int Order);
    public static bool IsItem(XElement e) => e.Name.LocalName == "DOMSymbolInstance" &&
        Regex.IsMatch((string?)e.Attribute("name") ?? "", @"\AitemBox\d*\z", RegexOptions.IgnoreCase);
    public static bool IsDepthLayer(string? name) => name is "ItemBox Front" or "ItemBox Back";
    private static bool Collision(XElement e) => e.Name.LocalName == "DOMSymbolInstance" &&
        Regex.IsMatch((string?)e.Attribute("name") ?? "", @"\A(?:hitBox|hurtBox|attackBox|atkBox)\d*\z", RegexOptions.IgnoreCase);
    private static int Start(XElement f) => (int?)f.Attribute("index") ?? 0;
    private static int End(XElement f) => Start(f) + ((int?)f.Attribute("duration") ?? 1);
    private static List<XElement> Layers(XElement e) => e.Elements().Where(x => x.Name.LocalName == "DOMLayer").ToList();
    private static List<XElement> Frames(XElement e) => e.Elements().Where(x => x.Name.LocalName == "frames").Elements().Where(x => x.Name.LocalName == "DOMFrame").OrderBy(Start).ToList();
    private static List<Placement> At(List<XElement> layers, int at)
    {
        var result = new List<Placement>();
        for (int i = 0; i < layers.Count; i++) {
            var fs = Frames(layers[i]); var f = fs.LastOrDefault(x => Start(x) <= at);
            if (f == null || (f != fs.Last() && at >= End(f))) continue;
            var es = f.Elements().Where(x => x.Name.LocalName == "elements").Elements().ToList();
            // XFL elements paint in ascending element order; layers paint bottom-to-top.
            for (int j = es.Count - 1; j >= 0; j--) result.Add(new(es[j], i, j));
        }
        return result;
    }
    private static bool Above(Placement a, Placement b) => a.Layer < b.Layer || (a.Layer == b.Layer && a.Order > b.Order);
    public static int Length(XElement layers) => Layers(layers).SelectMany(Frames).Select(End).DefaultIfEmpty().Max();
    public static string Identity(XElement e)
    {
        var c = new XElement(e); c.Attribute("libraryItemName")?.Remove();
        return c.ToString(SaveOptions.DisableFormatting);
    }
    public static string ItemSignature(XElement layers) => string.Join("\n", Enumerable.Range(0, Length(layers)).Select(i =>
        string.Join("|", At(Layers(layers), i).Where(x => IsItem(x.Element)).Select(x => Identity(x.Element)).Order(StringComparer.Ordinal))));

    /// <summary>Reference defaults to the untouched current timeline. A repair may supply
    /// a proven matching raw export plus an asset-aware identity function. Never changes
    /// the input on an uncertain/unsupported timeline; reason explains the skip.</summary>
    public static bool TrySplit(XElement layers, out string reason, XElement? reference = null,
        Func<XElement, string>? identity = null)
    {
        reason = "no Item instances";
        var ls = Layers(layers);
        if (!ls.Any(l => l.Descendants().Any(IsItem))) return false;
        if (reference == null && ls.Where(l => l.Descendants().Any(IsItem)).All(l => IsDepthLayer((string?)l.Attribute("name")))) {
            reason = "already split"; return false;
        }
        reference ??= layers;
        identity ??= e => e.ToString(SaveOptions.DisableFormatting);
        var sourceItemLayers = ls.Where(l => l.Descendants().Any(IsItem)).ToHashSet();
        var rs = Layers(reference); int length = Length(layers);
        if (length != Length(reference)) { reason = "reference duration differs"; return false; }
        // Crossing a mask, guide or folder scope requires a different representation.
        if (ls.Concat(rs).Any(l => l.Attribute("parentLayerIndex") != null ||
            ((string?)l.Attribute("layerType") is "mask" or "masked" or "guide" or "guided" or "folder"))) {
            reason = "mask/guide/folder scope requires manual depth validation"; return false;
        }
        foreach (var l in ls.Concat(rs)) foreach (var f in Frames(l)) if (f.Descendants().Any(IsItem)) {
            if (f.Descendants().Any(e => e.Name.LocalName is "DOMGroup" or "MotionObjectXML" or "MorphShape") ||
                f.Attributes().Any(a => a.Name.LocalName.Contains("tween", StringComparison.OrdinalIgnoreCase) && a.Value is not ("none" or "0" or "false"))) {
                reason = "grouped/tweened Item placement"; return false;
            }
        }
        var contents = new Dictionary<string, List<XElement>[]>(StringComparer.Ordinal) {
            ["ItemBox Front"] = Enumerable.Range(0, length).Select(_ => new List<XElement>()).ToArray(),
            ["ItemBox Back"] = Enumerable.Range(0, length).Select(_ => new List<XElement>()).ToArray()
        };
        var bounds = new Dictionary<string, (int Low, int High)> {
            ["ItemBox Front"] = (0, ls.Count), ["ItemBox Back"] = (0, ls.Count)
        };
        for (int at = 0; at < length; at++) {
            var source = At(ls, at); var expected = At(rs, at);
            var items = source.Where(p => IsItem(p.Element)).ToList();
            var originalItems = expected.Where(p => IsItem(p.Element)).ToList();
            if (!items.Select(p => identity(p.Element)).Order().SequenceEqual(originalItems.Select(p => identity(p.Element)).Order())) {
                reason = $"reference Item instances differ at frame {at}"; return false;
            }
            var other = source.Where(p => !IsItem(p.Element) && !Collision(p.Element)).ToList();
            var originalOther = expected.Where(p => !IsItem(p.Element) && !Collision(p.Element)).ToList();
            if (!other.Select(p => identity(p.Element)).SequenceEqual(originalOther.Select(p => identity(p.Element)))) {
                reason = $"reference artwork/effect sequence differs at frame {at}"; return false;
            }
            var available = originalItems.GroupBy(p => identity(p.Element)).ToDictionary(g => g.Key, g => new Queue<Placement>(g));
            var bitmaps = originalOther.Where(p => p.Element.Name.LocalName == "DOMBitmapInstance").ToList();
            foreach (var p in items) {
                var original = available[identity(p.Element)].Dequeue();
                string side;
                var explicitName = (string?)rs[original.Layer].Attribute("name");
                if (bitmaps.Count > 0 && bitmaps.All(b => Above(original, b))) side = "ItemBox Front";
                else if (bitmaps.Count > 0 && bitmaps.All(b => Above(b, original))) side = "ItemBox Back";
                else if (bitmaps.Count == 0 && explicitName is "Item Front" or "ItemBox Front") side = "ItemBox Front";
                else if (bitmaps.Count == 0 && explicitName is "Item Back" or "ItemBox Back") side = "ItemBox Back";
                else { reason = $"no unambiguous bitmap artwork side at frame {at}"; return false; }
                contents[side][at].Add(new XElement(p.Element)); // no deduplication, even identical overlaps
                var (low, high) = bounds[side];
                for (int j = 0; j < other.Count; j++) {
                    if (Above(originalOther[j], original)) low = Math.Max(low, other[j].Layer + 1);
                    else high = Math.Min(high, other[j].Layer);
                }
                if (low > high) { reason = $"{side} needs incompatible effect/art depth slots at frame {at}"; return false; }
                bounds[side] = (low, high);
            }
        }
        var boundaries = ls.Concat(rs).SelectMany(Frames).SelectMany(f => new[] { Start(f), End(f) })
            .Append(0).Append(length).Where(i => i >= 0 && i <= length).Distinct().Order().ToList();
        var ns = layers.Name.Namespace;
        var outputs = new List<(string Side, XElement Layer, int Slot)>();
        foreach (var side in new[] { "ItemBox Front", "ItemBox Back" }) {
            if (!contents[side].Any(x => x.Count > 0)) continue;
            var frames = new XElement(ns + "frames");
            for (int i = 0; i < boundaries.Count - 1; i++) {
                int start = boundaries[i], end = boundaries[i + 1];
                // Preserve original key boundaries and exact gaps/held tails.
                frames.Add(new XElement(ns + "DOMFrame", new XAttribute("index", start),
                    new XAttribute("duration", end - start), new XAttribute("keyMode", "9728"),
                    new XElement(ns + "elements", contents[side][start].AsEnumerable().Reverse().Select(e => new XElement(e)))));
            }
            outputs.Add((side, new XElement(ns + "DOMLayer", new XAttribute("name", side), frames), bounds[side].Low));
        }
        // All validation/planning above is read-only. Commit extraction only after it succeeds.
        foreach (var l in ls) foreach (var f in Frames(l))
            foreach (var e in f.Elements().Where(x => x.Name.LocalName == "elements").Elements().Where(IsItem).ToList()) e.Remove();
        foreach (var output in outputs.OrderBy(x => x.Slot).ThenBy(x => x.Side == "ItemBox Front" ? 0 : 1)) {
            if (output.Slot == ls.Count) layers.Add(output.Layer);
            else ls[output.Slot].AddBeforeSelf(output.Layer);
        }
        foreach (var l in ls) {
            // Retain actions, labels, sound, layer settings and every non-Item element.
            if (l.Descendants().Any(e => e.Name.LocalName == "elements" && e.HasElements) ||
                Frames(l).Any(f => f.Elements().Any(e => e.Name.LocalName != "elements") ||
                    f.Attributes().Any(a => a.Name.LocalName is not ("index" or "duration" or "keyMode")))) continue;
            if (!rs.Contains(l) || ReferenceEquals(reference, layers)) {
                // Only former Item sources, never unrelated blank/guide/label layers.
                if (sourceItemLayers.Contains(l)) l.Remove();
            }
        }
        reason = string.Join(", ", outputs.Select(x => x.Side)) + " (all per-frame instances retained)";
        return true;
    }
}

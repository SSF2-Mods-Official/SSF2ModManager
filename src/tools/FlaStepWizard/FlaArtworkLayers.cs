using System.IO.Compression;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using MergeFlaLayers;

namespace FlaStepWizard;

/// <summary>Lossless visual organization; layer labels never identify content.
/// Whole bitmap-backed symbols/groups remain intact (no nested animation flattening).
/// Non-bitmap visual content is an effect, except the existing box instance contracts.</summary>
public static class FlaArtworkLayers
{
    public const string BitmapLayer = "Bitmaps", Front = "Effect Front", Back = "Effect Back";
    public static bool IsSemanticLayer(string? name) => name is BitmapLayer or Front or Back;
    public static bool IsBox(XElement e) => e.Name.LocalName == "DOMSymbolInstance" &&
        FlaBoxLayerMerge.MapFamily((string?)e.Attribute("name")) != null;
    private static bool InvisibleCollision(XElement e) => e.Name.LocalName == "DOMSymbolInstance" &&
        Regex.IsMatch((string?)e.Attribute("name") ?? "", @"\A(?:hitBox|hurtBox|attackBox|atkBox)\d*\z", RegexOptions.IgnoreCase);
    private static int Start(XElement f) => (int?)f.Attribute("index") ?? 0;
    private static int End(XElement f) => Start(f) + ((int?)f.Attribute("duration") ?? 1);
    private static List<XElement> Frames(XElement l) => l.Elements().Where(e => e.Name.LocalName == "frames").Elements().Where(e => e.Name.LocalName == "DOMFrame").OrderBy(Start).ToList();
    public sealed class Catalog
    {
        private readonly HashSet<string> bitmap = new(StringComparer.Ordinal), sensitive = new(StringComparer.Ordinal), known = new(StringComparer.Ordinal);
        private readonly HashSet<string> boxes = new(StringComparer.Ordinal);
        public Catalog(IEnumerable<XElement>? roots = null)
        {
            var symbols = (roots ?? Array.Empty<XElement>()).Where(r => r.Name.LocalName == "DOMSymbolItem" && r.Attribute("name") != null).GroupBy(r => (string)r.Attribute("name")!).ToDictionary(g => g.Key, g => g.First());
            foreach (var (name, root) in symbols) {
                known.Add(name);
                if (root.Descendants().Any(e => e.Name.LocalName == "DOMBitmapInstance")) bitmap.Add(name);
                if (root.Descendants().Where(e => e.Name.LocalName == "DOMFrame").Any(f => End(f) > 1) || root.Descendants().Any(e => e.Name.LocalName == "script" && !string.IsNullOrWhiteSpace(e.Value))) sensitive.Add(name);
                foreach (var e in root.Descendants().Where(IsBox)) if ((string?)e.Attribute("libraryItemName") is {} library) boxes.Add(library);
            }
            // Fixed point handles recursive symbols without pretending a cycle is vector-only.
            bool changed;
            do { changed = false; foreach (var (name, root) in symbols) foreach (var e in root.Descendants().Where(e => e.Name.LocalName == "DOMSymbolInstance" && !IsBox(e))) {
                var dep = (string?)e.Attribute("libraryItemName") ?? "";
                if (bitmap.Contains(dep)) changed |= bitmap.Add(name);
                if (sensitive.Contains(dep)) changed |= sensitive.Add(name);
            }} while (changed);
        }
        public static Catalog Read(string path)
        {
            using var zip = ZipFile.OpenRead(path); var roots = new List<XElement>();
            foreach (var entry in zip.Entries.Where(e => e.FullName.EndsWith(".xml", StringComparison.OrdinalIgnoreCase))) {
                using var reader = new StreamReader(entry.Open());
                try { if (XDocument.Parse(reader.ReadToEnd()).Root is {} root) roots.Add(root); } catch (System.Xml.XmlException) { }
            }
            return new Catalog(roots);
        }
        public bool IsBoxDefinition(string? name) => name != null && boxes.Contains(name);
        public bool HasBitmap(string? name) => name != null && bitmap.Contains(name);
        public bool TimingSensitive(XElement e) => e.DescendantsAndSelf().Any(x => x.Name.LocalName == "DOMSymbolInstance" &&
            (!string.IsNullOrEmpty((string?)x.Attribute("name")) || (string?)x.Attribute("libraryItemName") is not {} n || !known.Contains(n) || sensitive.Contains(n)));
        public int Kind(XElement e)
        {
            if (IsBox(e)) return 0;
            if (e.Name.LocalName == "DOMBitmapInstance") return 1;
            if (e.Name.LocalName == "DOMSymbolInstance") return HasBitmap((string?)e.Attribute("libraryItemName")) ? 1 : 2;
            if (e.Name.LocalName == "DOMShape" && e.Descendants().Any(x => x.Name.LocalName == "BitmapFill"))
                return 1; // keep an entire bitmap-backed shape, including its vector outline
            if (e.Name.LocalName == "DOMGroup") {
                if (e.Descendants().Any(IsBox)) return 3; // never scoop grouped collision/attachment contracts
                int flags = 0; foreach (var m in e.Elements().Where(x => x.Name.LocalName == "members").Elements()) flags |= Kind(m);
                return (flags & 1) != 0 ? 1 : 2; // preserve bitmap-backed groups intact
            }
            return 2; // residual visual elements, including unnamed shapes/text/groups
        }
    }
    private sealed record P(XElement Element, XElement Frame, int Layer, int Order, int Kind);
    private sealed record Segment(int Start, int End, List<P> Bitmap, List<P> Front, List<P> Back, List<(P Element, int Low, int High)> Unrouted);
    private static bool Above(P a, P b) => a.Layer < b.Layer || a.Layer == b.Layer && a.Order > b.Order;
    private static List<P> At(List<XElement> layers, int at, Catalog catalog)
    {
        var result = new List<P>();
        for (int i = 0; i < layers.Count; i++) {
            var fs = Frames(layers[i]); var f = fs.LastOrDefault(f => Start(f) <= at);
            if (f == null || f != fs.Last() && at >= End(f)) continue;
            var es = f.Elements().Where(e => e.Name.LocalName == "elements").Elements().ToList();
            for (int j = es.Count - 1; j >= 0; j--) result.Add(new(es[j], f, i, j, catalog.Kind(es[j])));
        }
        return result;
    }
    public static bool TryOrganize(XElement layers, Catalog catalog, out string reason)
    {
        reason = "no visual artwork";
        var ls = layers.Elements().Where(e => e.Name.LocalName == "DOMLayer").ToList();
        var selectedLayers = ls.Where(l => Frames(l).Any(f => f.Elements().Where(e => e.Name.LocalName == "elements").Elements().Any(e => catalog.Kind(e) != 0))).ToHashSet();
        if (selectedLayers.Count == 0) return false;
        if (ls.Any(l => ((string?)l.Attribute("layerType")) is "mask" or "masked" or "guide" or "guided")) { reason = "mask/guide scope cannot be flattened safely"; return false; }
        foreach (var l in selectedLayers) {
            if ((string?)l.Attribute("layerType") is {} type && type != "normal") { reason = "visual content on a non-normal layer requires its original scope"; return false; }
            if (l.Attributes().Any(a => a.Name.LocalName is "blendMode" or "transparency" or "filters" && a.Value is not ("normal" or "100" or ""))) { reason = "layer-level compositing must stay on its original layer"; return false; }
            if ((string?)l.Attribute("visible") == "false" || (string?)l.Attribute("hidden") == "true") { reason = "hidden artwork needs its original visibility track"; return false; }
            foreach (var f in Frames(l)) if (f.Elements().Where(e => e.Name.LocalName == "elements").Elements().Any(e => catalog.Kind(e) != 0) &&
                (f.Attributes().Any(a => a.Name.LocalName.Contains("tween", StringComparison.OrdinalIgnoreCase) && a.Value is not ("none" or "None" or "0" or "false")) || f.Descendants().Any(e => e.Name.LocalName is "MotionObjectXML" or "MorphShape"))) {
                reason = "tweened artwork requires its original animation track"; return false;
            }
        }
        int length = ls.SelectMany(Frames).Select(End).DefaultIfEmpty().Max();
        var points = ls.SelectMany(Frames).SelectMany(f => new[] { Start(f), End(f) }).Append(0).Append(length).Where(i => i >= 0 && i <= length).Distinct().Order().ToList();
        var segments = new List<Segment>();
        int leading = ls.FindIndex(selectedLayers.Contains); // retain leading Actions/Labels/collision rows
        var bounds = new Dictionary<string, (int Low, int High)> { [BitmapLayer] = (leading, ls.Count), [Front] = (leading, ls.Count), [Back] = (leading, ls.Count) };
        (int Low,int High) Interval(P p,List<P> other) { int low=0, high=ls.Count; foreach(var o in other) { if(Above(o,p))low=Math.Max(low,o.Layer+1);else high=Math.Min(high,o.Layer); }return(low,high); }
        for(int i=0;i<points.Count-1;i++) {
            var all=At(ls,points[i],catalog);
            if(all.Any(p=>p.Kind==3)) { reason=$"group containing box contracts and other artwork at frame {points[i]} cannot be separated without changing its transform/compositing";return false; }
            var bitmaps=all.Where(p=>p.Kind==1).ToList();var fx=all.Where(p=>p.Kind==2).ToList();
            var other=all.Where(p=>p.Kind==0&&!InvisibleCollision(p.Element)).ToList();
            var front=new List<P>();var back=new List<P>();var unrouted=new List<(P,int,int)>();
            foreach(var p in bitmaps.Concat(fx)) {
                string? family=null;
                if(p.Kind==1)family=BitmapLayer;
                else if(bitmaps.Count>0) {
                    if(bitmaps.All(b=>Above(p,b)))family=Front;
                    else if(bitmaps.All(b=>Above(b,p)))family=Back;
                    else {reason=$"effect interleaves simultaneous bitmap artwork at frame {points[i]} (layer {p.Layer}); two-sided rendering would change painting order";return false;}
                }
                else {
                    var oldName=(string?)ls[p.Layer].Attribute("name");
                    if(oldName is Front or Back)family=oldName;
                }
                var interval=Interval(p,other);
                if(family==null) {unrouted.Add((p,interval.Low,interval.High));continue;}
                var old=bounds[family];bounds[family]=(Math.Max(old.Low,interval.Low),Math.Min(old.High,interval.High));
                if(family==Front)front.Add(p);else if(family==Back)back.Add(p);
            }
            segments.Add(new(points[i],points[i+1],bitmaps,front,back,unrouted));
        }
        foreach(var kv in bounds)if(kv.Value.Low>kv.Value.High){reason=$"{kv.Key} interleaves a preserved box/Item track across frames";return false;}
        int frontSlot=-1,backSlot=-1,bitmapSlot=-1;
        // During a bitmap-blank interval, front/back has no visual distinction. Choose
        // a prefix/suffix partition only if it preserves every other visible placement.
        for(int f=bounds[Front].Low;f<=bounds[Front].High&&frontSlot<0;f++)for(int b=Math.Max(f,bounds[Back].Low);b<=bounds[Back].High;b++) {
            int bitmap=Math.Max(f,bounds[BitmapLayer].Low);if(bitmap>Math.Min(b,bounds[BitmapLayer].High))continue;
            bool valid=true;
            foreach(var segment in segments) {
                var es=segment.Unrouted;bool found=false;
                for(int split=0;split<=es.Count;split++)if(es.Take(split).All(e=>f>=e.Low&&f<=e.High)&&es.Skip(split).All(e=>b>=e.Low&&b<=e.High)){found=true;break;}
                if(!found){valid=false;break;}
            }
            if(valid){frontSlot=f;backSlot=b;bitmapSlot=bitmap;break;}
        }
        if(frontSlot<0){reason="effect/artwork order around preserved Item/box tracks has no lossless three-layer arrangement";return false;}
        foreach(var segment in segments)if(segment.Unrouted.Count>0){var es=segment.Unrouted;int split=Enumerable.Range(0,es.Count+1).First(s=>es.Take(s).All(e=>frontSlot>=e.Low&&frontSlot<=e.High)&&es.Skip(s).All(e=>backSlot>=e.Low&&backSlot<=e.High));segment.Front.AddRange(es.Take(split).Select(x=>x.Element));segment.Back.AddRange(es.Skip(split).Select(x=>x.Element));}
        foreach (var segment in segments) { segment.Front.Sort((a,b) => a.Layer != b.Layer ? a.Layer.CompareTo(b.Layer) : b.Order.CompareTo(a.Order)); segment.Back.Sort((a,b) => a.Layer != b.Layer ? a.Layer.CompareTo(b.Layer) : b.Order.CompareTo(a.Order)); }
        bool already=selectedLayers.All(l=>IsSemanticLayer((string?)l.Attribute("name")))&&selectedLayers.GroupBy(l=>(string?)l.Attribute("name")).All(g=>g.Count()==1)&&segments.All(s=>s.Bitmap.All(p=>(string?)ls[p.Layer].Attribute("name")==BitmapLayer)&&s.Front.All(p=>(string?)ls[p.Layer].Attribute("name")==Front)&&s.Back.All(p=>(string?)ls[p.Layer].Attribute("name")==Back));
        if(already){reason="already organized";return false;}
        var ns=layers.Name.Namespace;var outputs=new List<(string Family,XElement Layer,int Slot)>();
        foreach(var family in new[]{Front,BitmapLayer,Back}) {
            var runs=new List<(int Start,int End,List<P> Elements)>();
            foreach(var segment in segments) {
                var es=family==Front?segment.Front:family==Back?segment.Back:segment.Bitmap;
                if(runs.Count>0&&runs[^1].Elements.Select(p=>p.Element).SequenceEqual(es.Select(p=>p.Element))) {var old=runs[^1];runs[^1]=(old.Start,segment.End,old.Elements);}else runs.Add((segment.Start,segment.End,es));
            }
            if(!runs.Any(r=>r.Elements.Count>0))continue;
            foreach(var run in runs)foreach(var p in run.Elements)if(run.Start>Start(p.Frame)&&catalog.TimingSensitive(p.Element)) {
                reason=$"animated/scripted symbol would acquire a new key or switch effect sides mid-hold at frame {run.Start}; original playback state cannot be proven";return false;
            }
            var frames=new XElement(ns+"frames",runs.Select(r=>new XElement(ns+"DOMFrame",new XAttribute("index",r.Start),new XAttribute("duration",r.End-r.Start),new XAttribute("keyMode","9728"),new XElement(ns+"elements",r.Elements.AsEnumerable().Reverse().Select(p=>new XElement(p.Element))))));
            outputs.Add((family,new XElement(ns+"DOMLayer",new XAttribute("name",family),frames),family==Front?frontSlot:family==Back?backSlot:bitmapSlot));
        }
        var parents=ls.Where(l=>l.Attribute("parentLayerIndex")!=null).ToDictionary(l=>l,l=>ls[(int)l.Attribute("parentLayerIndex")!]);
        // No mutation until planning and playback-state checks have all passed.
        foreach(var l in ls)foreach(var f in Frames(l))foreach(var e in f.Elements().Where(e=>e.Name.LocalName=="elements").Elements().Where(e=>catalog.Kind(e)!=0).ToList())e.Remove();
        foreach(var output in outputs.OrderBy(x=>x.Slot).ThenBy(x=>x.Family==Front?0:x.Family==BitmapLayer?1:2)) {
            if(output.Slot==ls.Count)layers.Add(output.Layer);else ls[output.Slot].AddBeforeSelf(output.Layer);
        }
        foreach(var l in selectedLayers)if(!l.Descendants().Any(e=>e.Name.LocalName=="elements"&&e.HasElements)&&!Frames(l).Any(f=>f.Elements().Any(e=>e.Name.LocalName!="elements")||f.Attributes().Any(a=>a.Name.LocalName is not("index" or "duration" or "keyMode"))))l.Remove();
        var final=layers.Elements().Where(e=>e.Name.LocalName=="DOMLayer").ToList();foreach(var pair in parents)if(final.Contains(pair.Key))pair.Key.SetAttributeValue("parentLayerIndex",final.IndexOf(pair.Value));
        reason=string.Join(", ",outputs.Select(x=>x.Family))+"; all visual placements and painting order retained";return true;
    }
}

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services.StagePorting;

namespace SSF2ModManager.Services.CharacterPorting
{
    public enum ExternalCharacterSourceKind
    {
        RivalsOfAether,
        RivalsOfAetherVanilla
    }

    public sealed class RoaWorkshopCharacterInfo
    {
        public string WorkshopId { get; init; } = "";
        public string FolderPath { get; init; } = "";
        public string Name { get; init; } = "";
        public string Author { get; init; } = "";
        public string Description { get; init; } = "";
        public string? PreviewPath { get; init; }
        public bool IsVanilla { get; init; }
        public bool IsAlreadyInstalled { get; set; }

        public string SuggestedId => CrusadeStageParser.SanitizeId(Name);
    }

    public sealed class PortedCharStats
    {
        public double Width { get; set; } = 32;
        public double Height { get; set; } = 74;
        public int Weight { get; set; } = 100;
        public double Gravity { get; set; } = 0.85;
        public double JumpSpeed { get; set; } = 15.0;
        public double JumpSpeedMidair { get; set; } = 14.5;
        public double ShortHopSpeed { get; set; } = 9.0;
        public int MaxJump { get; set; } = 1;
        public double FastFallSpeed { get; set; } = 14.0;
        public double MaxYSpeed { get; set; } = 10.5;
        public double NormXSpeed { get; set; } = 3.2;
        public double MaxXSpeed { get; set; } = 7.8;
        public double AccelStart { get; set; } = 1.0;
        public double AccelStartDash { get; set; } = 6.8;
        public double AccelRate { get; set; } = 0.45;
        public double AccelRateAir { get; set; } = 0.45;
        public double DecelRate { get; set; } = -1.05;
        public double DecelRateAir { get; set; } = -0.22;
        public double DodgeSpeed { get; set; } = 9.5;
        public double RollSpeed { get; set; } = 9.5;
        public bool WallJump { get; set; } = true;
    }

    public sealed record PortedCharFrame(
        string PngPath,
        double OriginX,
        double OriginY,
        int Ticks);

    public sealed record PortedCharBox(
        int StartTick,
        int EndTick,
        double X,
        double Y,
        double W,
        double H,
        double Damage,
        double Angle,
        double BaseKb,
        double KbScale,
        int Hitpause,
        string EffectSound = "brawl_kick_m");

    public sealed record PortedCharImpulse(
        int Tick,
        double? Vx,
        double? Vy);

    public sealed class PortedCharAnim
    {
        public string Name { get; init; } = "";
        public List<PortedCharFrame> Frames { get; } = new();
        public List<PortedCharBox> Hitboxes { get; } = new();
        public List<PortedCharBox> Grabboxes { get; } = new();
        public PortedCharImpulse? Impulse { get; set; }
        public string? SfxName { get; set; }
        public string? FireProjectileSlot { get; set; }
        public int FireProjectileTick { get; set; }
    }

    public sealed class PortedCharProjectile
    {
        public string Slot { get; init; } = "nspec";
        public string LinkageId { get; init; } = "NeutralSpecialProjectile";
        public string AnimName { get; init; } = "proj_nspec";
        public List<PortedCharFrame> Frames { get; } = new();
        public double Width { get; set; } = 24;
        public double Height { get; set; } = 24;
        public double XSpeed { get; set; } = 9.0;
        public double YSpeed { get; set; } = 0.0;
        public double Gravity { get; set; } = 0.0;
        public int Lifetime { get; set; } = 90;
        public double XOffset { get; set; } = 32;
        public double YOffset { get; set; } = -40;
        public double Damage { get; set; } = 6;
        public double Angle { get; set; } = 45;
        public double BaseKb { get; set; } = 45;
        public double KbScale { get; set; } = 40;
    }

    public sealed class PortedCharCostume
    {
        public int Hue { get; init; }
        public int Saturation { get; init; }
        public int Brightness { get; init; }
        public int Contrast { get; init; }
        public List<int> SrcColors { get; } = new();
        public List<int> DstColors { get; } = new();
    }

    public sealed class PortedCharacterSpec
    {
        public string SourceId { get; init; } = "";
        public string DisplayName { get; init; } = "";
        public string Author { get; init; } = "";
        public string Description { get; init; } = "";
        public string? RoaWorkshopId { get; init; }
        public bool IsVanilla { get; init; }
        public double Scale { get; set; } = 1.75;
        public PortedCharStats Stats { get; } = new();
        public Dictionary<string, PortedCharAnim> Animations { get; } = new(StringComparer.OrdinalIgnoreCase);
        public List<PortedCharProjectile> Projectiles { get; } = new();
        public List<PortedCharCostume> Costumes { get; } = new();
        public Dictionary<string, string> SfxWavPaths { get; } = new(StringComparer.OrdinalIgnoreCase);
        public string? CharSelectPngPath { get; set; }
        public string? SelectPngPath { get; set; }
        public string? StockPngPath { get; set; }
        public string? SeriesIconPngPath { get; set; }
    }

    public static class RoaCharacterScanner
    {
        public const string SteamWorkshopCharactersUrl = "https://steamcommunity.com/workshop/browse/?appid=383980&requiredtags[]=Characters";

        public static List<RoaWorkshopCharacterInfo> ScanCharacters(
            string? shellRoot = null,
            IEnumerable<string>? overrideWorkshopRoots = null,
            bool includeVanilla = true)
        {
            var scanRoots = new List<string>();
            if (overrideWorkshopRoots != null)
            {
                scanRoots.AddRange(overrideWorkshopRoots.Where(d => !string.IsNullOrWhiteSpace(d) && Directory.Exists(d)));
            }
            else
            {
                foreach (var lib in RoaWorkshopScanner.FindSteamLibraryRoots())
                {
                    var ws = Path.Combine(lib, "steamapps", "workshop", "content", RoaWorkshopScanner.RoaAppId.ToString());
                    if (Directory.Exists(ws))
                        scanRoots.Add(ws);
                }
            }

            var installedIds = LoadInstalledRoaCharacterIds(shellRoot);
            var results = new List<RoaWorkshopCharacterInfo>();
            var seenDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var root in scanRoots)
            {
                foreach (var dir in Directory.EnumerateDirectories(root))
                {
                    if (!seenDirs.Add(Path.GetFullPath(dir)))
                        continue;

                    var cfg = Path.Combine(dir, "config.ini");
                    if (!File.Exists(cfg))
                        continue;

                    var ini = RoaStageParser.ParseIni(File.ReadAllText(cfg));
                    if (!ini.TryGetValue("general", out var gen))
                        continue;
                    if (!gen.TryGetValue("type", out var itemType) || itemType.Trim() != "0")
                        continue;

                    var folderId = Path.GetFileName(dir);
                    var workshopId = gen.TryGetValue("url", out var urlId) && !string.IsNullOrWhiteSpace(urlId)
                        ? urlId.Trim()
                        : folderId;
                    var name = gen.TryGetValue("name", out var n) && !string.IsNullOrWhiteSpace(n)
                        ? n.Trim()
                        : folderId;
                    var author = gen.TryGetValue("author", out var a) ? a.Trim() : "";
                    var desc = gen.TryGetValue("description", out var d) ? d.Trim() : "";

                    results.Add(new RoaWorkshopCharacterInfo
                    {
                        WorkshopId = workshopId,
                        FolderPath = dir,
                        Name = name,
                        Author = author,
                        Description = desc,
                        PreviewPath = FindCharPreview(dir),
                        IsVanilla = false,
                        IsAlreadyInstalled = installedIds.Contains(workshopId) || installedIds.Contains(name)
                    });
                }
            }

            return results
                .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static string? FindCharPreview(string dir)
        {
            foreach (var name in new[] { "preview.png", "thumb.png", "sprites/charselect.png", "sprites/portrait.png" })
            {
                var p = Path.Combine(dir, name);
                if (File.Exists(p)) return p;
            }
            var spritesDir = Path.Combine(dir, "sprites");
            if (Directory.Exists(spritesDir))
            {
                var idle = Directory.GetFiles(spritesDir, "idle*.png").FirstOrDefault();
                if (idle != null) return idle;
            }
            return null;
        }

        internal static HashSet<string> LoadInstalledRoaCharacterIds(string? shellRoot)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrWhiteSpace(shellRoot))
                return set;
            var charsDir = ShellWorkspaceService.CharacterExpansionsDirectory(shellRoot);
            if (!Directory.Exists(charsDir))
                return set;
            foreach (var dir in Directory.GetDirectories(charsDir))
            {
                var infoPath = Path.Combine(dir, "info.json");
                if (!File.Exists(infoPath))
                    continue;
                try
                {
                    var obj = JObject.Parse(File.ReadAllText(infoPath));
                    var wsId = obj["roaWorkshopId"]?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(wsId))
                        set.Add(wsId);
                    var name = obj["name"]?.ToString()?.Trim();
                    if (!string.IsNullOrWhiteSpace(name) && obj["portedFrom"]?.ToString()?.StartsWith("RivalsOfAether", StringComparison.OrdinalIgnoreCase) == true)
                        set.Add(name);
                }
                catch { }
            }
            return set;
        }
    }
}

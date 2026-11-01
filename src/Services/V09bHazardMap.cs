using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Stock 0.9b stage id → StageHazard constructors (from GameController.addHazard).
    /// Class bodies are extracted at import; this map is ids and ctor args only.
    /// </summary>
    public static class V09bHazardMap
    {
        public sealed class HazardCtor
        {
            public string ClassName { get; init; } = "";
            /// <summary>First StageHazard ctor arg (interval frames).</summary>
            public uint Interval { get; init; }
            /// <summary>Third ctor arg when set; omit for the default (-1).</summary>
            public int? RunCount { get; init; }
        }

        private static readonly Regex TrailingDigits = new(@"\d+$", RegexOptions.Compiled);

        private static readonly Dictionary<string, HazardCtor[]> ByBaseId =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["dreamland"] = new[] { H("Whispy", 1) },
                ["mushroomkingdom2"] = new[] { H("BirdoHazard", 30 * 15) },
                ["galaxytours"] = new[] { H("GalaxyTours", 0, 1) },
                ["castlewily"] = new[] { H("CastleWilyHazard", 1) },
                ["towerofsalvation"] = new[] { H("YggdrasilHazard", 1, 1) },
                ["saturnvalley"] = new[] { H("MrSaturnHazard", 30 * 20) },
                ["planetnamek"] = new[] { H("NamekWater", 1) },
                ["chaosshrine"] = new[] { H("ChaosShrineHazard", 1) },
                ["shadowmosesisland"] = new[] { H("SMISnow", 1) },
                ["crateria"] = new[] { H("CrateriaRain", 1) },
                ["clocktown"] = new[] { H("ClockTownRain", 1), H("ClockTownHazards", 1) },
                ["gangplankgalleon"] = new[] { H("GangplankGalleonHazard", 1), H("GangplankWater", 1) },
                ["bowserscastle"] = new[]
                {
                    H("BowsersCastleEmbers", 1),
                    H("ThwompHazard", 1),
                    H("BowsersCastleLavaHazard", 1, 1),
                },
                ["rainbowroute"] = new[] { H("RainbowRouteHazard", 1) },
                ["centralhighway"] = new[] { H("CentralHighwayHazard", 1, 1) },
                ["warioware"] = new[] { H("WarioWareHazard", 1, 1) },
                ["nintendo3ds"] = new[] { H("Nintendo3DSHazard", 1) },
                ["emeraldcave"] = new[] { H("EmeraldCaveHazard", 1) },
                ["phase8"] = new[] { H("Phase8Hazard", 1) },
                ["bombfactory"] = new[] { H("BombFactoryHazard", 45) },
                ["yoshisisland"] = new[] { H("YoshisIslandHazard", 1) },
                ["yoshisstory"] = new[] { H("YoshisStoryHazard", 30 * 30) },
                ["fourside"] = new[] { H("FoursideHazard", 30 * 60) },
                ["sectorz"] = new[] { H("SectorZHazard", 1) },
                ["castlesiege"] = new[] { H("CastleSiegeHazard", 0, 1) },
                ["distantplanet"] = new[] { H("DistantPlanetHazard", 1) },
                ["greenhillzone"] = new[] { H("GreenHillZoneHazard", 1) },
                ["mushroomkingdom3"] = new[] { H("MK3Hazard", 30 * 30) },
                ["smashville"] = new[] { H("SmashvilleHazard", 30 * 20) },
                ["peachscastle"] = new[] { H("PeachsCastleHazard", 30 * 25) },
                ["lunarcore"] = new[] { H("LunarCoreHazard", 30 * 32) },
                ["twilighttown"] = new[] { H("TwilightTownHazard", 1) },
            };

        /// <summary>Named MovingPlatform subclasses required by stock hazards / stages.</summary>
        public static IReadOnlyList<string> PlatformClassNames { get; } = new[]
        {
            "GooniePlatform",
            "SkySanctuaryFallPlatform",
            "PuzzlePlankFallPlatform",
        };

        public static IReadOnlyList<string> AllHazardClassNames { get; } =
            ByBaseId.Values.SelectMany(list => list.Select(h => h.ClassName))
                .Append("StageHazard")
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();

        public static string BaseStageId(string? stageId)
        {
            if (string.IsNullOrWhiteSpace(stageId))
                return "";
            var id = stageId.Trim();
            return TrailingDigits.Replace(id, "");
        }

        public static IReadOnlyList<HazardCtor> HazardsFor(string? stageId)
        {
            var baseId = BaseStageId(stageId);
            if (baseId.Length == 0)
                return Array.Empty<HazardCtor>();
            return ByBaseId.TryGetValue(baseId, out var list) ? list : Array.Empty<HazardCtor>();
        }

        public static bool HasHazards(string? stageId) => HazardsFor(stageId).Count > 0;

        public static string HazardPackage => "com.mcleodgaming.ssf2.hazards";
        public static string PlatformPackage => "com.mcleodgaming.ssf2.platforms";

        public static IEnumerable<string> ExportClassFullNames()
        {
            foreach (var name in AllHazardClassNames)
                yield return HazardPackage + "." + name;
            foreach (var name in PlatformClassNames)
                yield return PlatformPackage + "." + name;
        }

        private static HazardCtor H(string className, uint interval, int? runCount = null) =>
            new() { ClassName = className, Interval = interval, RunCount = runCount };
    }
}

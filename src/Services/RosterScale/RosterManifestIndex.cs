using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace SSF2ModManager.Services.RosterScale
{
    /// <summary>
    /// Proposed O(1) roster index for up to ~1000 packs.
    /// Not wired into Play/CSS — fixtures only until George approves.
    /// </summary>
    public sealed class RosterManifestIndex
    {
        public const string FileName = "roster-index.json";
        public const int CurrentVersion = 3;
        public const int TargetCapacity = 1000;

        private readonly Dictionary<string, RosterEntry> _byId =
            new(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> _order = new();

        public int Version { get; private set; } = CurrentVersion;
        public int Count => _byId.Count;
        public IReadOnlyList<string> OrderedIds => _order;

        public void Clear()
        {
            _byId.Clear();
            _order.Clear();
        }

        public bool TryGet(string id, out RosterEntry? entry) =>
            _byId.TryGetValue(id, out entry);

        public RosterEntry? Get(string id) =>
            _byId.TryGetValue(id, out var e) ? e : null;

        public void Register(RosterEntry entry, bool overwrite = false)
        {
            if (string.IsNullOrWhiteSpace(entry.Id))
                throw new ArgumentException("Roster entry needs an Id.", nameof(entry));
            if (_byId.TryGetValue(entry.Id, out var existing))
            {
                if (overwrite || (!existing.StampPresent && entry.StampPresent))
                    _byId[entry.Id] = entry;
                return;
            }
            _byId[entry.Id] = entry;
            _order.Add(entry.Id);
        }

        /// <summary>
        /// Build N synthetic packs (fixture). Each has a stamp + select chip path; fighter path is present but unused for paint.
        /// </summary>
        public static RosterManifestIndex BuildSynthetic(int n, string rootRelative = "expansions/character")
        {
            if (n < 0) throw new ArgumentOutOfRangeException(nameof(n));
            var index = new RosterManifestIndex();
            for (var i = 0; i < n; i++)
            {
                var id = $"pack{i:D4}";
                var folder = $"{rootRelative}/{id}";
                index.Register(new RosterEntry
                {
                    Id = id,
                    DisplayName = $"Pack {i}",
                    FolderRelative = folder,
                    SelectChipRelative = $"{folder}/assets/select.png",
                    CharselectChipRelative = $"{folder}/assets/charselect.png",
                    FighterRelative = $"{folder}/{id}.swf",
                    StampPresent = true,
                    ChipBytes = 4096
                });
            }
            return index;
        }

        /// <summary>
        /// Scan existing expansion folders once (migration helper). Does not open fighter SWFs.
        /// </summary>
        public static RosterManifestIndex BuildFromFolders(string expansionsCharacterRoot)
        {
            var index = new RosterManifestIndex();
            if (!Directory.Exists(expansionsCharacterRoot))
                return index;
            foreach (var dir in Directory.EnumerateDirectories(expansionsCharacterRoot))
            {
                var name = Path.GetFileName(dir);
                if (string.IsNullOrEmpty(name) || name.StartsWith('_'))
                    continue;
                var id = SanitizeId(name);
                var select = Path.Combine(dir, "assets", "select.png");
                var charselect = Path.Combine(dir, "assets", "charselect.png");
                var stamp = Path.Combine(dir, "select_from_head.ok");
                var fighter = Directory.EnumerateFiles(dir, "*.swf")
                    .Concat(Directory.EnumerateFiles(dir, "*.ssf"))
                    .FirstOrDefault() ?? "";
                index.Register(new RosterEntry
                {
                    Id = id,
                    DisplayName = name,
                    FolderRelative = dir,
                    SelectChipRelative = File.Exists(select) ? select : "",
                    CharselectChipRelative = File.Exists(charselect) ? charselect : "",
                    FighterRelative = fighter,
                    StampPresent = File.Exists(stamp) || File.Exists(select),
                    ChipBytes = File.Exists(select) ? new FileInfo(select).Length : 0
                });
            }
            return index;
        }

        public void Save(string path)
        {
            var dto = new ManifestDto
            {
                Version = CurrentVersion,
                UpdatedAtUtc = DateTime.UtcNow,
                Entries = _order.Select(id => _byId[id]).ToList()
            };
            var json = JsonSerializer.Serialize(dto, new JsonSerializerOptions { WriteIndented = false });
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);
            File.WriteAllText(path, json);
        }

        public static RosterManifestIndex Load(string path)
        {
            var index = new RosterManifestIndex();
            if (!File.Exists(path))
                return index;
            var dto = JsonSerializer.Deserialize<ManifestDto>(File.ReadAllText(path));
            if (dto?.Entries == null)
                return index;
            index.Version = dto.Version;
            foreach (var e in dto.Entries)
                index.Register(e);
            return index;
        }

        public TimeSpan MeasureRegisterSynthetic(int n, out RosterManifestIndex built)
        {
            var sw = Stopwatch.StartNew();
            built = BuildSynthetic(n);
            sw.Stop();
            return sw.Elapsed;
        }

        public static string SanitizeId(string name)
        {
            var chars = name.Select(c => char.IsLetterOrDigit(c) || c == '_' ? c : '_').ToArray();
            return new string(chars);
        }

        private sealed class ManifestDto
        {
            public int Version { get; set; }
            public DateTime UpdatedAtUtc { get; set; }
            public List<RosterEntry> Entries { get; set; } = new();
        }
    }
}

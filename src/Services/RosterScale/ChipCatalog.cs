using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace SSF2ModManager.Services.RosterScale
{
    /// <summary>
    /// CSS chip resolver: stamps / prebaked bitmaps only. Opening a fighter SWF is a hard fail.
    /// </summary>
    public sealed class ChipCatalog
    {
        private readonly RosterManifestIndex _index;
        private readonly HashSet<string> _fighterOpens = new(StringComparer.OrdinalIgnoreCase);
        private int _chipQueries;
        private int _chipHits;
        private int _missingChips;

        public ChipCatalog(RosterManifestIndex index) =>
            _index = index ?? throw new ArgumentNullException(nameof(index));

        public int FighterOpenCount => _fighterOpens.Count;
        public int ChipQueryCount => _chipQueries;
        public int ChipHitCount => _chipHits;
        public int MissingChipCount => _missingChips;

        /// <summary>
        /// Resolve a select chip without touching the fighter SWF.
        /// Returns null when stamp/chip is missing (caller shows blank/template — never opens SWF).
        /// </summary>
        public ChipHandle? ResolveSelectChip(string id)
        {
            _chipQueries++;
            if (!_index.TryGet(id, out var entry) || entry == null)
            {
                _missingChips++;
                return null;
            }
            if (string.IsNullOrEmpty(entry.SelectChipRelative) || !entry.StampPresent)
            {
                _missingChips++;
                return null;
            }
            _chipHits++;
            return new ChipHandle(entry.Id, entry.SelectChipRelative, entry.ChipBytes, OpenedFighter: false);
        }

        /// <summary>Explicit deferred hydrate path — only call on pick/match/Add needing SWF.</summary>
        public void RecordFighterHydrate(string id)
        {
            if (_index.TryGet(id, out var entry) && entry != null && !string.IsNullOrEmpty(entry.FighterRelative))
                _fighterOpens.Add(entry.FighterRelative);
        }

        /// <summary>
        /// Paint/query all ordered chips. Never opens fighters. Returns handles (nulls count as missing).
        /// </summary>
        public IReadOnlyList<ChipHandle?> PaintAllSelectChips()
        {
            var list = new List<ChipHandle?>(_index.Count);
            foreach (var id in _index.OrderedIds)
                list.Add(ResolveSelectChip(id));
            return list;
        }

        public TimeSpan MeasurePaintAll(out IReadOnlyList<ChipHandle?> painted)
        {
            var sw = Stopwatch.StartNew();
            painted = PaintAllSelectChips();
            sw.Stop();
            return sw.Elapsed;
        }
    }

    public sealed record ChipHandle(string Id, string ChipRelative, long Bytes, bool OpenedFighter);
}

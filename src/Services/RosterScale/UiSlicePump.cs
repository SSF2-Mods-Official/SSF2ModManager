using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace SSF2ModManager.Services.RosterScale
{
    /// <summary>
    /// Simulated per-frame UI budget pump. Work is chunked so a slice never exceeds BudgetMs.
    /// Mirrors the AIR idle pump the design requires — fixtures prove the budget; Windows
    /// Process.Responding remains a later manual gate.
    /// </summary>
    public sealed class UiSlicePump
    {
        /// <summary>Hard per-slice wall budget (ms). Half a 60fps frame.</summary>
        public const double DefaultBudgetMs = 8.0;

        /// <summary>Default chips attempted per slice when work is uniform.</summary>
        public const int DefaultChipsPerSlice = 32;

        private readonly double _budgetMs;
        private readonly List<double> _sliceMs = new();
        private int _itemsDone;
        private int _slices;
        private bool _budgetExceeded;

        public UiSlicePump(double budgetMs = DefaultBudgetMs)
        {
            if (budgetMs <= 0) throw new ArgumentOutOfRangeException(nameof(budgetMs));
            _budgetMs = budgetMs;
        }

        public double BudgetMs => _budgetMs;
        public int ItemsDone => _itemsDone;
        public int SliceCount => _slices;
        public bool BudgetExceeded => _budgetExceeded;
        public IReadOnlyList<double> SliceDurationsMs => _sliceMs;
        public double MaxSliceMs => _sliceMs.Count == 0 ? 0 : Max(_sliceMs);

        /// <summary>
        /// Process <paramref name="total"/> unit items. Each item costs <paramref name="itemCostMs"/>
        /// of simulated work (plus tiny real Stopwatch overhead). Returns first-item latency and total wall.
        /// </summary>
        public PumpResult Run(
            int total,
            double itemCostMs,
            int maxItemsPerSlice = DefaultChipsPerSlice,
            Action<string>? onFirstItem = null)
        {
            if (total < 0) throw new ArgumentOutOfRangeException(nameof(total));
            if (itemCostMs < 0) throw new ArgumentOutOfRangeException(nameof(itemCostMs));
            if (maxItemsPerSlice < 1) throw new ArgumentOutOfRangeException(nameof(maxItemsPerSlice));

            _itemsDone = 0;
            _slices = 0;
            _budgetExceeded = false;
            _sliceMs.Clear();

            var wall = Stopwatch.StartNew();
            TimeSpan? firstItemAt = null;
            var i = 0;
            while (i < total)
            {
                var sliceSw = Stopwatch.StartNew();
                var inSlice = 0;
                var simulatedMs = 0.0;
                while (i < total && inSlice < maxItemsPerSlice)
                {
                    // Cap by remaining budget before accepting the next item.
                    if (inSlice > 0 && simulatedMs + itemCostMs > _budgetMs)
                        break;
                    if (firstItemAt == null)
                    {
                        firstItemAt = wall.Elapsed;
                        onFirstItem?.Invoke($"item-{i}");
                    }
                    SimulatedSpin(itemCostMs);
                    simulatedMs += itemCostMs;
                    i++;
                    inSlice++;
                    _itemsDone++;
                }
                sliceSw.Stop();
                var realMs = sliceSw.Elapsed.TotalMilliseconds;
                // Fail if real wall for the slice exceeds budget by more than 2ms slack
                // (timer granularity) OR simulated work alone exceeded budget.
                var reportMs = Math.Max(realMs, simulatedMs);
                _sliceMs.Add(reportMs);
                _slices++;
                if (simulatedMs > _budgetMs + 0.01 || realMs > _budgetMs + 2.0)
                    _budgetExceeded = true;
            }
            wall.Stop();
            return new PumpResult(
                TotalItems: total,
                ItemsDone: _itemsDone,
                SliceCount: _slices,
                FirstItemMs: firstItemAt?.TotalMilliseconds ?? 0,
                TotalWallMs: wall.Elapsed.TotalMilliseconds,
                MaxSliceMs: MaxSliceMs,
                BudgetExceeded: _budgetExceeded);
        }

        /// <summary>
        /// Pump chip resolves through <see cref="ChipCatalog"/> under the budget.
        /// </summary>
        public PumpResult RunChipPaint(ChipCatalog catalog, IReadOnlyList<string> ids, double itemCostMs = 0.15)
        {
            if (catalog.FighterOpenCount != 0)
                throw new InvalidOperationException("Catalog already opened fighters before paint pump.");

            _itemsDone = 0;
            _slices = 0;
            _budgetExceeded = false;
            _sliceMs.Clear();

            var wall = Stopwatch.StartNew();
            TimeSpan? firstItemAt = null;
            var i = 0;
            while (i < ids.Count)
            {
                var sliceSw = Stopwatch.StartNew();
                var inSlice = 0;
                var simulatedMs = 0.0;
                while (i < ids.Count && inSlice < DefaultChipsPerSlice)
                {
                    if (inSlice > 0 && simulatedMs + itemCostMs > _budgetMs)
                        break;
                    var handle = catalog.ResolveSelectChip(ids[i]);
                    if (handle != null && handle.OpenedFighter)
                        throw new InvalidOperationException($"Chip paint opened fighter for {ids[i]}.");
                    if (firstItemAt == null)
                        firstItemAt = wall.Elapsed;
                    SimulatedSpin(itemCostMs);
                    simulatedMs += itemCostMs;
                    i++;
                    inSlice++;
                    _itemsDone++;
                }
                sliceSw.Stop();
                var realMs = sliceSw.Elapsed.TotalMilliseconds;
                var reportMs = Math.Max(realMs, simulatedMs);
                _sliceMs.Add(reportMs);
                _slices++;
                if (simulatedMs > _budgetMs + 0.01 || realMs > _budgetMs + 2.0)
                    _budgetExceeded = true;
            }
            wall.Stop();
            if (catalog.FighterOpenCount != 0)
                throw new InvalidOperationException("Chip paint pump opened fighter SWFs.");
            return new PumpResult(
                TotalItems: ids.Count,
                ItemsDone: _itemsDone,
                SliceCount: _slices,
                FirstItemMs: firstItemAt?.TotalMilliseconds ?? 0,
                TotalWallMs: wall.Elapsed.TotalMilliseconds,
                MaxSliceMs: MaxSliceMs,
                BudgetExceeded: _budgetExceeded);
        }

        private static void SimulatedSpin(double ms)
        {
            if (ms <= 0) return;
            var sw = Stopwatch.StartNew();
            while (sw.Elapsed.TotalMilliseconds < ms)
            {
                // Busy-wait approximates decode/attach cost without I/O.
            }
        }

        private static double Max(List<double> values)
        {
            var m = 0.0;
            foreach (var v in values)
                if (v > m) m = v;
            return m;
        }
    }

    public sealed record PumpResult(
        int TotalItems,
        int ItemsDone,
        int SliceCount,
        double FirstItemMs,
        double TotalWallMs,
        double MaxSliceMs,
        bool BudgetExceeded);
}

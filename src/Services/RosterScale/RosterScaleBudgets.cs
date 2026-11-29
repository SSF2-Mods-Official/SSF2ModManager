namespace SSF2ModManager.Services.RosterScale
{
    /// <summary>
    /// Concrete scale targets for N=1000. Fixtures fail when these miss.
    /// Windows Process.Responding is a separate manual gate (see design doc).
    /// </summary>
    public static class RosterScaleBudgets
    {
        public const int RosterN = 1000;

        /// <summary>In-memory register of 1000 synthetic entries.</summary>
        public const double IndexRegisterMs = 250;

        /// <summary>Save+reload JSON index for 1000 entries.</summary>
        public const double IndexPersistMs = 1500;

        /// <summary>Paint/query all 1000 chips (metadata resolve, no SWF, no disk decode).</summary>
        public const double PaintAllChipsMs = 100;

        /// <summary>Hard per-slice UI budget (ms).</summary>
        public const double UiSliceBudgetMs = UiSlicePump.DefaultBudgetMs;

        /// <summary>Time-to-first-chip under the pump (ms).</summary>
        public const double TimeToFirstChipMs = 16;

        /// <summary>Time-to-full-grid wall for 1000 chips under the pump (ms).</summary>
        public const double TimeToFullGridMs = 2500;

        /// <summary>Simulated per-chip attach cost used by the pump fixture (ms).</summary>
        public const double SimulatedChipCostMs = 0.15;
    }
}

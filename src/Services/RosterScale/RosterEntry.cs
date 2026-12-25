namespace SSF2ModManager.Services.RosterScale
{
    /// <summary>
    /// One roster pack in the proposed scale index. Chips are prebaked paths;
    /// fighter SWF is deferred hydration only.
    /// </summary>
    public sealed class RosterEntry
    {
        public string Id { get; init; } = "";
        public string DisplayName { get; init; } = "";
        public string FolderRelative { get; init; } = "";
        /// <summary>Relative path to select.png (or empty if missing).</summary>
        public string SelectChipRelative { get; init; } = "";
        /// <summary>Relative path to charselect.png (or empty).</summary>
        public string CharselectChipRelative { get; init; } = "";
        /// <summary>Relative path to fighter SWF/SSF — never opened for CSS paint.</summary>
        public string FighterRelative { get; init; } = "";
        public bool StampPresent { get; init; }
        public bool IsEcho { get; init; }
        public bool IsV9b { get; init; }
        public bool HighColor { get; init; }
        public long ChipBytes { get; init; }
    }
}

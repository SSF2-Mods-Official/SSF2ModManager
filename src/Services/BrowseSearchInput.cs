using System;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Download Mods search filters the list already on screen.
    /// See Dev Wiki browse-mods.
    /// </summary>
    public static class BrowseSearchInput
    {
        public const int DebounceMs = 180;

        /// <summary>Keystrokes never start a GameBanana fetch.</summary>
        public static bool RefetchOnKeystroke => false;
    }
}

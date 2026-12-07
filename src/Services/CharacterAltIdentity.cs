namespace SSF2ModManager.Services
{
    /// <summary>
    /// An alt is the whole character SWF under a character the game already has.
    /// It matches when the linkage id matches and the display name is unchanged.
    /// Costumes and PA stay on that original character. There is no voice-only kind.
    /// Manage Mods can call <see cref="CharacterAltsService.MarkAsAlt"/> to set the parent later.
    /// </summary>
    public static class CharacterAltIdentity
    {
        public sealed class Decision
        {
            public bool IsAlt { get; init; }
            /// <summary>Always <c>full</c>. A voice-only request still installs the whole SWF.</summary>
            public string Kind { get; init; } = CharacterAltsService.AltKindFull;
            public string? CostumeOwner { get; init; }
            public string? PaOwner { get; init; }
        }

        public static Decision Decide(
            string? linkage,
            string? displayName,
            string? existingLinkage,
            string? existingDisplayName,
            string existingCharacterId,
            bool requestedVoiceOnly = false)
        {
            _ = requestedVoiceOnly;
            var sameLinkage = !string.IsNullOrWhiteSpace(linkage)
                && !string.IsNullOrWhiteSpace(existingLinkage)
                && linkage.Trim().Equals(existingLinkage.Trim(), StringComparison.OrdinalIgnoreCase);
            var sameName = Shown(displayName, linkage)
                .Equals(Shown(existingDisplayName, existingLinkage), StringComparison.OrdinalIgnoreCase);
            var match = sameLinkage && sameName && !string.IsNullOrWhiteSpace(existingCharacterId);
            return new Decision
            {
                IsAlt = match,
                Kind = CharacterAltsService.AltKindFull,
                CostumeOwner = match ? existingCharacterId : null,
                PaOwner = match ? existingCharacterId : null
            };
        }

        private static string Shown(string? displayName, string? linkage)
        {
            if (!string.IsNullOrWhiteSpace(displayName))
                return displayName.Trim();
            return (linkage ?? "").Trim();
        }
    }
}

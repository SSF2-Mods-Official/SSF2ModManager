using System.IO;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// One-shot legacy expansion layout fixes (pack path, css_meta, displayName).
    /// Individual migrators remain in their original types; this orchestrates counts for prepare/install.
    /// </summary>
    public static class LegacyExpansionMigrators
    {
        public static void RunForInstall(string installRoot)
        {
            if (string.IsNullOrWhiteSpace(installRoot) || !Directory.Exists(installRoot))
                return;

            var packs = ContentPackService.MigrateLegacyPacks(installRoot);
            var cssMeta = 0;
            var displayName = 0;

            var expansions = ShellWorkspaceService.ExpansionsRoot(installRoot);
            if (Directory.Exists(expansions))
            {
                foreach (var dir in Directory.GetDirectories(expansions))
                {
                    if (CharacterFolderNormalize.MigrateCssMetaOnly(dir))
                        cssMeta++;
                    if (CharacterFolderNormalize.MigrateDisplayNameOnly(dir))
                        displayName++;
                }
            }

            if (packs > 0 || cssMeta > 0 || displayName > 0)
                DebugLogger.Log($"[migrate] packs={packs} css_meta={cssMeta} displayName={displayName}");
        }
    }
}
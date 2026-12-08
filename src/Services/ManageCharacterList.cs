using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Manage Mods character row: open the folder, and place an alt under its parent.
    /// See Dev Wiki character-alts and manage-mods.
    /// </summary>
    public static class ManageCharacterList
    {
        public static Func<ProcessStartInfo, Process?> StartProcess { get; set; } =
            static psi => Process.Start(psi);

        public static List<ExpansionModEntry> OrderUnderParents(List<ExpansionModEntry> characters)
        {
            var parents = characters
                .Where(c => string.IsNullOrWhiteSpace(c.AltOf))
                .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
            var alts = characters.Where(c => !string.IsNullOrWhiteSpace(c.AltOf)).ToList();
            var used = new HashSet<ExpansionModEntry>();
            var ordered = new List<ExpansionModEntry>();
            foreach (var parent in parents)
            {
                ordered.Add(parent);
                var key = string.IsNullOrWhiteSpace(parent.CharacterKey) ? parent.FolderName : parent.CharacterKey;
                foreach (var alt in alts
                             .Where(a => !used.Contains(a)
                                         && string.Equals(a.AltOf, key, StringComparison.OrdinalIgnoreCase))
                             .OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase))
                {
                    used.Add(alt);
                    ordered.Add(alt);
                }
            }
            foreach (var alt in alts.Where(a => !used.Contains(a))
                         .OrderBy(a => a.Name, StringComparer.OrdinalIgnoreCase))
                ordered.Add(alt);
            return ordered;
        }

        public static List<string> ParentChoices(IEnumerable<ExpansionModEntry> characters, string selfFolder)
        {
            return characters
                .Where(c => string.IsNullOrWhiteSpace(c.AltOf))
                .Where(c => !string.Equals(c.FolderPath, selfFolder, StringComparison.OrdinalIgnoreCase))
                .Select(c => string.IsNullOrWhiteSpace(c.CharacterKey) ? c.FolderName : c.CharacterKey)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .OrderBy(id => id, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        public static void OpenFolder(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                throw new DirectoryNotFoundException(folder);
            DebugLogger.Log("[manage_mods] open folder=" + folder);
            StartProcess(new ProcessStartInfo("explorer.exe", "\"" + folder + "\"")
            {
                UseShellExecute = true
            });
        }
    }
}

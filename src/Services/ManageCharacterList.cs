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

        public sealed class AltParentChoice
        {
            public string Id { get; init; } = "";
            public string Name { get; init; } = "";
            public override string ToString() => Name;
        }

        public static bool HasEchoes(IEnumerable<ExpansionModEntry> rows, ExpansionModEntry candidate)
        {
            var key = string.IsNullOrWhiteSpace(candidate.CharacterKey) ? candidate.FolderName : candidate.CharacterKey;
            if (string.IsNullOrWhiteSpace(key))
                return false;
            return rows.Any(r =>
                !string.Equals(r.FolderPath, candidate.FolderPath, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(r.AltOf)
                && string.Equals(r.AltOf, key, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Parents for the Echo dropdown. Name is the display name. Id is what <c>MarkAsAlt</c> stores.
        /// Vanilla fighters come from mappings plus <c>data/character</c>. Installed characters use their pack name.
        /// Echoes themselves are excluded so there can never be an Echo of an Echo.
        /// </summary>
        public static List<AltParentChoice> ParentChoices(
            string shellRoot, IEnumerable<ExpansionModEntry> characters, string selfFolder)
        {
            var rows = characters as IList<ExpansionModEntry> ?? characters.ToList();
            var self = rows.FirstOrDefault(c =>
                string.Equals(c.FolderPath, selfFolder, StringComparison.OrdinalIgnoreCase));
            var selfId = self == null
                ? ""
                : (string.IsNullOrWhiteSpace(self.CharacterKey) ? self.FolderName : self.CharacterKey);
            var echoIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var r in rows)
            {
                if (string.IsNullOrWhiteSpace(r.AltOf))
                    continue;
                if (!string.IsNullOrWhiteSpace(r.CharacterKey))
                    echoIds.Add(r.CharacterKey);
                if (!string.IsNullOrWhiteSpace(r.FolderName))
                    echoIds.Add(r.FolderName);
            }
            var byId = new Dictionary<string, AltParentChoice>(StringComparer.OrdinalIgnoreCase);

            var mappings = TryLoadMappings(shellRoot);
            if (mappings != null)
            {
                foreach (var fighter in ShellCharacterCloneService.ListPlayableCharacters(shellRoot, mappings))
                {
                    if (string.IsNullOrWhiteSpace(fighter.Id))
                        continue;
                    if (string.Equals(fighter.Id, selfId, StringComparison.OrdinalIgnoreCase) || echoIds.Contains(fighter.Id))
                        continue;
                    var name = string.IsNullOrWhiteSpace(fighter.DisplayName) ? fighter.Id : fighter.DisplayName;
                    byId[fighter.Id] = new AltParentChoice { Id = fighter.Id, Name = name };
                }
            }

            foreach (var row in rows)
            {
                if (!string.IsNullOrWhiteSpace(row.AltOf))
                    continue;
                if (string.Equals(row.FolderPath, selfFolder, StringComparison.OrdinalIgnoreCase))
                    continue;
                var id = string.IsNullOrWhiteSpace(row.CharacterKey) ? row.FolderName : row.CharacterKey;
                if (string.IsNullOrWhiteSpace(id)
                    || string.Equals(id, selfId, StringComparison.OrdinalIgnoreCase)
                    || echoIds.Contains(id))
                    continue;
                var name = string.IsNullOrWhiteSpace(row.Name) ? id : row.Name.Trim();
                if (!byId.TryGetValue(id, out var existing) || existing.Name.Equals(existing.Id, StringComparison.OrdinalIgnoreCase))
                    byId[id] = new AltParentChoice { Id = id, Name = name };
            }

            return byId.Values
                .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(c => c.Id, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static Newtonsoft.Json.Linq.JObject? TryLoadMappings(string shellRoot)
        {
            if (string.IsNullOrWhiteSpace(shellRoot))
                return null;
            var path = Path.Combine(shellRoot, MappingsEditService.PlaintextRelativePath);
            if (!File.Exists(path))
                return null;
            try
            {
                return Newtonsoft.Json.Linq.JObject.Parse(File.ReadAllText(path));
            }
            catch
            {
                return null;
            }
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

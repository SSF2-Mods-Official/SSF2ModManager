using System;
using System.Collections.Generic;
using System.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Search, type-filter, and sort helpers for Manage Mods (Characters &amp; Stages).
    /// </summary>
    public static class ManageModsFilter
    {
        public static readonly string[] SortOptions = { "A-Z", "Z-A", "Newest", "Oldest" };

        public static string[] TypeOptionsFor(string? section)
        {
            if (string.Equals(section, "Stages", StringComparison.OrdinalIgnoreCase))
                return new[] { "All types", "SSF2", "Rivals of Aether", "Crusade", "MUGEN", "Disabled" };
            if (string.Equals(section, "Characters", StringComparison.OrdinalIgnoreCase))
                return new[] { "All types", "Characters", "Echoes", "Disabled" };
            return new[] { "All types", "Disabled" };
        }

        public static List<ExpansionModEntry> FilterAndSort(
            IReadOnlyList<ExpansionModEntry> rows,
            string? section,
            string? search,
            string? typeFilter,
            string? sortMode)
        {
            if (rows == null || rows.Count == 0)
                return new List<ExpansionModEntry>();

            var query = (search ?? "").Trim();
            var filter = string.IsNullOrWhiteSpace(typeFilter) ? "All types" : typeFilter.Trim();
            var sort = string.IsNullOrWhiteSpace(sortMode) ? "A-Z" : sortMode.Trim();
            var isStages = string.Equals(section, "Stages", StringComparison.OrdinalIgnoreCase);
            var isChars = string.Equals(section, "Characters", StringComparison.OrdinalIgnoreCase);

            IEnumerable<ExpansionModEntry> seq = rows;

            if (query.Length > 0)
            {
                seq = seq.Where(m =>
                    Contains(m.Name, query)
                    || Contains(m.Creator, query)
                    || Contains(m.FolderName, query)
                    || Contains(m.CharacterKey, query)
                    || Contains(m.PortedFrom, query)
                    || Contains(m.AltOf, query));
            }

            if (!filter.Equals("All types", StringComparison.OrdinalIgnoreCase))
            {
                if (filter.Equals("Disabled", StringComparison.OrdinalIgnoreCase))
                {
                    seq = seq.Where(m => !m.Enabled);
                }
                else if (isStages)
                {
                    if (filter.Equals("SSF2", StringComparison.OrdinalIgnoreCase))
                        seq = seq.Where(m => string.IsNullOrWhiteSpace(m.PortedFrom));
                    else if (filter.Equals("Rivals of Aether", StringComparison.OrdinalIgnoreCase))
                        seq = seq.Where(m => m.PortedFrom.Contains("Rivals", StringComparison.OrdinalIgnoreCase));
                    else if (filter.Equals("Crusade", StringComparison.OrdinalIgnoreCase))
                        seq = seq.Where(m => m.PortedFrom.Equals("Crusade", StringComparison.OrdinalIgnoreCase));
                    else if (filter.Equals("MUGEN", StringComparison.OrdinalIgnoreCase))
                        seq = seq.Where(m => m.PortedFrom.Equals("Mugen", StringComparison.OrdinalIgnoreCase));
                }
                else if (isChars)
                {
                    if (filter.Equals("Characters", StringComparison.OrdinalIgnoreCase))
                        seq = seq.Where(m => string.IsNullOrWhiteSpace(m.AltOf));
                    else if (filter.Equals("Echoes", StringComparison.OrdinalIgnoreCase)
                        || filter.Equals("Alts", StringComparison.OrdinalIgnoreCase))
                        seq = seq.Where(m => !string.IsNullOrWhiteSpace(m.AltOf));
                }
            }

            var list = seq.ToList();

            if (sort.Equals("Z-A", StringComparison.OrdinalIgnoreCase))
                return list.OrderByDescending(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList();

            if (sort.Equals("Newest", StringComparison.OrdinalIgnoreCase))
                return list.OrderByDescending(GetInstalledUtc).ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList();

            if (sort.Equals("Oldest", StringComparison.OrdinalIgnoreCase))
                return list.OrderBy(GetInstalledUtc).ThenBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList();

            // Default: A-Z (preserve alt parent grouping for Characters when unfiltered)
            if (isChars && query.Length == 0 && filter.Equals("All types", StringComparison.OrdinalIgnoreCase))
                return ManageCharacterList.OrderUnderParents(list);

            return list.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }

        private static DateTime GetInstalledUtc(ExpansionModEntry m)
        {
            if (m.InstalledUtc != DateTime.MinValue)
                return m.InstalledUtc;
            try
            {
                if (!string.IsNullOrWhiteSpace(m.FolderPath) && System.IO.Directory.Exists(m.FolderPath))
                {
                    m.InstalledUtc = System.IO.Directory.GetCreationTimeUtc(m.FolderPath);
                    return m.InstalledUtc;
                }
            }
            catch { }
            return DateTime.MinValue;
        }

        private static bool Contains(string? haystack, string needle) =>
            !string.IsNullOrEmpty(haystack) && haystack.Contains(needle, StringComparison.OrdinalIgnoreCase);
    }
}

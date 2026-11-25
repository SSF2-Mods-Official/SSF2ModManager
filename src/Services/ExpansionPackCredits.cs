using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace SSF2ModManager.Services
{
    /// <summary>
    /// Pack-level art credits on info.json + credits.txt. See Dev Wiki expansion-credits.
    /// </summary>
    public static class ExpansionPackCredits
    {
        public const string FileName = "credits.txt";

        public sealed class Entry
        {
            public string Name { get; set; } = "";
            public string Role { get; set; } = "";
            public string Url { get; set; } = "";
        }

        public sealed class Block
        {
            public bool OwnArt { get; set; }
            public List<Entry> Entries { get; set; } = new();
        }

        public static string PathFor(string folder) => Path.Combine(folder, FileName);

        public static Block? Read(string folder)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                return null;
            var info = ExpansionInfo.Load(folder);
            var token = info["credits"];
            if (token is not JObject obj)
            {
                if (File.Exists(PathFor(folder)))
                    return new Block { OwnArt = false };
                return null;
            }
            var block = new Block
            {
                OwnArt = obj["ownArt"]?.Value<bool>() ?? false
            };
            if (obj["entries"] is JArray arr)
            {
                foreach (var item in arr)
                {
                    if (item is not JObject row)
                        continue;
                    var name = row["name"]?.ToString()?.Trim() ?? "";
                    if (name.Length == 0)
                        continue;
                    block.Entries.Add(new Entry
                    {
                        Name = name,
                        Role = row["role"]?.ToString()?.Trim() ?? "",
                        Url = row["url"]?.ToString()?.Trim() ?? ""
                    });
                }
            }
            return block;
        }

        public static bool HasCredits(string folder)
        {
            var block = Read(folder);
            if (block == null)
                return false;
            if (block.OwnArt)
                return true;
            return block.Entries.Count > 0 || File.Exists(PathFor(folder));
        }

        public static bool HasCredits(JObject info)
        {
            var token = info["credits"];
            if (token is not JObject obj)
                return false;
            if (obj["ownArt"]?.Value<bool>() == true)
                return true;
            return obj["entries"] is JArray arr && arr.Count > 0;
        }

        public static void Apply(string folder, Block block, string? packAuthor = null)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
                throw new DirectoryNotFoundException("Pack folder was not found.");
            block ??= new Block();
            var info = ExpansionInfo.Load(folder);
            var credits = new JObject { ["ownArt"] = block.OwnArt };
            var entries = new JArray();
            foreach (var e in block.Entries)
            {
                if (string.IsNullOrWhiteSpace(e.Name))
                    continue;
                var row = new JObject { ["name"] = e.Name.Trim() };
                if (!string.IsNullOrWhiteSpace(e.Role))
                    row["role"] = e.Role.Trim();
                if (!string.IsNullOrWhiteSpace(e.Url))
                    row["url"] = e.Url.Trim();
                entries.Add(row);
            }
            credits["entries"] = entries;
            info["credits"] = credits;
            ExpansionInfo.Save(folder, info);
            var author = packAuthor;
            if (string.IsNullOrWhiteSpace(author))
                author = info["creator"]?.ToString();
            if (string.IsNullOrWhiteSpace(author))
                author = info["name"]?.ToString();
            File.WriteAllText(PathFor(folder), FormatPaste(block, author), Encoding.UTF8);
            DebugLogger.Log($"[packcredits] write id={Path.GetFileName(folder)} own={(block.OwnArt ? 1 : 0)} n={entries.Count}");
        }

        public static string FormatPaste(Block block, string? packAuthor = null)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Credits");
            if (block.OwnArt)
            {
                var who = string.IsNullOrWhiteSpace(packAuthor) ? "the pack author" : packAuthor.Trim();
                sb.AppendLine("All art by " + who + " (original).");
            }
            foreach (var e in block.Entries)
            {
                if (string.IsNullOrWhiteSpace(e.Name))
                    continue;
                var line = string.IsNullOrWhiteSpace(e.Role)
                    ? e.Name.Trim()
                    : e.Role.Trim() + " by " + e.Name.Trim();
                if (!string.IsNullOrWhiteSpace(e.Url))
                    line += " — " + e.Url.Trim();
                sb.AppendLine(line);
            }
            if (!block.OwnArt && block.Entries.Count == 0)
                sb.AppendLine("(No credit lines yet.)");
            return sb.ToString().TrimEnd() + Environment.NewLine;
        }

        public static string FormatPasteFromFolder(string folder)
        {
            var block = Read(folder) ?? new Block();
            var info = ExpansionInfo.Load(folder);
            var author = info["creator"]?.ToString() ?? info["name"]?.ToString();
            if (File.Exists(PathFor(folder)) && block.Entries.Count == 0 && !block.OwnArt)
            {
                try { return File.ReadAllText(PathFor(folder)); }
                catch { /* fall through */ }
            }
            return FormatPaste(block, author);
        }
    }
}

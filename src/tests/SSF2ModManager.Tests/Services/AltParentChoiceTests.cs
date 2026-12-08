using System.IO;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class AltParentChoiceTests
    {
        [Fact]
        public void Parents_use_display_names_and_include_vanilla()
        {
            var root = Path.Combine(Path.GetTempPath(), "ssf2mm-alt-names-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path.Combine(root, "data", "character"));
            Directory.CreateDirectory(Path.Combine(root, "data", "misc"));
            File.WriteAllText(Path.Combine(root, "data", "character", "mario.swf"), "swf");
            File.WriteAllText(
                Path.Combine(root, MappingsEditService.PlaintextRelativePath),
                new JObject
                {
                    ["character"] = new JObject
                    {
                        ["mario"] = new JObject { ["file"] = "mario.swf", ["name"] = "Mario" }
                    }
                }.ToString());
            var ice = new ExpansionModEntry
            {
                Section = "character",
                FolderPath = Path.Combine(root, "expansions", "character", "ice"),
                FolderName = "ice",
                Name = "Ice Cube",
                CharacterKey = "ice"
            };
            var self = new ExpansionModEntry
            {
                Section = "character",
                FolderPath = Path.Combine(root, "expansions", "character", "shadow"),
                FolderName = "shadow",
                Name = "Shadow",
                CharacterKey = "shadow"
            };
            try
            {
                var choices = ManageCharacterList.ParentChoices(root, new[] { ice, self }, self.FolderPath);
                Assert.Contains(choices, c => c.Id == "mario" && c.Name == "Mario");
                Assert.Contains(choices, c => c.Id == "ice" && c.Name == "Ice Cube");
                Assert.DoesNotContain(choices, c => c.Id == "shadow");
                Assert.Contains(choices, c => !string.Equals(c.Name, c.Id, StringComparison.OrdinalIgnoreCase));
                Assert.DoesNotContain(choices, c => c.Name == "mario");
            }
            finally
            {
                try { Directory.Delete(root, true); } catch { /* ignore */ }
            }
        }
    }
}

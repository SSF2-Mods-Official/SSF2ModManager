using System.IO;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services;

public class FrayStageExportServiceTests
{
        [Fact]
        public void LocatePrefersSrcProjectOverTheExpansionFolder()
        {
            var root = Path.Combine(Path.GetTempPath(), "fray-stage-locate-" + Guid.NewGuid().ToString("N"));
            var expansion = Path.Combine(root, "Tiny Stage");
            var src = Path.Combine(expansion, "src");
            Directory.CreateDirectory(Path.Combine(expansion, "library"));
            Directory.CreateDirectory(Path.Combine(src, "library"));
            Directory.CreateDirectory(Path.Combine(src, "scripts"));
            Directory.CreateDirectory(Path.Combine(expansion, "src", "scripts"));
            try
            {
                File.WriteAllText(Path.Combine(expansion, "info.json"), "{\"id\":\"Tiny\"}");
                File.WriteAllText(Path.Combine(expansion, "library", "manifest.json"), "{}");
                File.WriteAllText(Path.Combine(expansion, "src", "scripts", "Main.as"), "package { public class Main {} }");
                File.WriteAllText(Path.Combine(src, "library", "manifest.json"), "{}");
                File.WriteAllText(Path.Combine(src, "scripts", "Main.as"), "package { public class Main {} }");

                var project = FrayStageExportService.Locate(expansion);
                project.Should().NotBeNull();
                project!.ProjectFolder.Should().Be(src);
                project.Main.Should().Be(Path.Combine(src, "scripts", "Main.as"));
            }
            finally
            {
                Directory.Delete(root, true);
            }
        }

        [Fact]
        public void PulledLibraryDropsTemplateClassesAndEmbedContainers()
    {
        var root = Path.Combine(Path.GetTempPath(), "fray-stage-filter-" + Guid.NewGuid().ToString("N"));
        var template = Path.Combine(root, "src", "scripts");
        var pulled = Path.Combine(root, "pulled", "scripts");
        Directory.CreateDirectory(template);
        Directory.CreateDirectory(pulled);
        try
        {
            File.WriteAllText(Path.Combine(template, "Main.as"), "package { public class Main extends SSF2Asset {} }");
            File.WriteAllText(Path.Combine(template, "FrankiesTinyStage.as"), "package { public class FrankiesTinyStage extends SSF2Stage {} }");
            File.WriteAllText(Path.Combine(pulled, "Main.as"), "package { public class Main {} }");
            File.WriteAllText(Path.Combine(pulled, "FrankiesTinyStage.as"), "package { public class FrankiesTinyStage {} }");
            File.WriteAllText(Path.Combine(pulled, "Main_pack.as"), "package { public class Main_pack {} }");
            File.WriteAllText(Path.Combine(pulled, "SSF2API.as"), "package { public class SSF2API {} }");
            File.WriteAllText(Path.Combine(pulled, "SSF2Stage.as"), "package { public class SSF2Stage {} }");
            File.WriteAllText(Path.Combine(pulled, "PState.as"), "package { public class PState {} }");
            Directory.CreateDirectory(Path.Combine(pulled, "mx", "core"));
            File.WriteAllText(Path.Combine(pulled, "mx", "core", "ByteArrayAsset.as"), "package mx.core { public class ByteArrayAsset {} }");

            FrayStageExportService.DropTemplateAndEmbedClasses(
                Path.Combine(root, "pulled"),
                FrayStageExportService.TemplateClassNames(template));

            File.Exists(Path.Combine(pulled, "SSF2API.as")).Should().BeTrue();
            File.Exists(Path.Combine(pulled, "SSF2Stage.as")).Should().BeTrue();
            File.Exists(Path.Combine(pulled, "PState.as")).Should().BeTrue();
            File.Exists(Path.Combine(pulled, "Main.as")).Should().BeFalse();
            File.Exists(Path.Combine(pulled, "FrankiesTinyStage.as")).Should().BeFalse();
            File.Exists(Path.Combine(pulled, "Main_pack.as")).Should().BeFalse();
            File.Exists(Path.Combine(pulled, "mx", "core", "ByteArrayAsset.as")).Should().BeFalse();
            File.Exists(Path.Combine(template, "Main.as")).Should().BeTrue();
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }
}

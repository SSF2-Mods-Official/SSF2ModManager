using System;
using System.IO;
using FluentAssertions;
using Newtonsoft.Json.Linq;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    [Collection("BuildTrustStore")]
    public class PerformanceCachesTests : IDisposable
    {
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "ssf2mm-perf-" + Guid.NewGuid().ToString("N"));
        private readonly string? _oldPath = BuildTrustStore.FilePath;

        public PerformanceCachesTests()
        {
            Directory.CreateDirectory(_dir);
            BuildTrustStore.FilePath = Path.Combine(_dir, "trust.json");
        }

        public void Dispose()
        {
            BuildTrustStore.FilePath = _oldPath;
            try { Directory.Delete(_dir, true); } catch { /* ignore */ }
        }

        [Fact]
        public void RememberMany_writes_every_entry_in_one_file_and_reads_back()
        {
            var root = Path.Combine(_dir, "build");
            BuildTrustStore.RememberMany(new (string, string, string, long, long, string?)[]
            {
                (root, "expansions/a.swf", "aa", 10, 100, "rules1"),
                (root, "expansions/b.swf", "bb", 20, 200, "rules1"),
            });

            BuildTrustStore.TryGet(root, "expansions/a.swf", out var a).Should().BeTrue();
            BuildTrustStore.TryGet(root, "expansions/b.swf", out var b).Should().BeTrue();
            a.Sha256.Should().Be("aa");
            b.Length.Should().Be(20);
            b.Rules.Should().Be("rules1");
            File.Exists(BuildTrustStore.FilePath + ".tmp").Should().BeFalse();
        }

        [Fact]
        public void Store_cache_notices_an_external_edit()
        {
            var root = Path.Combine(_dir, "build");
            BuildTrustStore.Remember(root, "x.swf", "one", 1, 1, "r");
            BuildTrustStore.TryGet(root, "x.swf", out var first).Should().BeTrue();
            first.Sha256.Should().Be("one");

            var json = JObject.Parse(File.ReadAllText(BuildTrustStore.FilePath!));
            ((JObject)json["files"]!).RemoveAll();
            File.WriteAllText(BuildTrustStore.FilePath!, json.ToString());
            File.SetLastWriteTimeUtc(BuildTrustStore.FilePath!, DateTime.UtcNow.AddMinutes(1));

            BuildTrustStore.TryGet(root, "x.swf", out _).Should().BeFalse();
        }

        [Fact]
        public void Trust_check_still_hashes_changed_files()
        {
            var root = Path.Combine(_dir, "build");
            var swf = Path.Combine(_dir, "mod.swf");
            File.WriteAllBytes(swf, new byte[] { 1, 2, 3 });
            var hash = BuildTrustStore.Sha256(swf);
            BuildTrustStore.Remember(root, "mod.swf", hash, 3, BuildTrustStore.UnixSeconds(swf), "r");

            File.WriteAllBytes(swf, new byte[] { 9, 9, 9 });
            var changed = BuildTrustStore.Sha256(swf);

            changed.Should().NotBe(hash);
            BuildTrustStore.TryGet(root, "mod.swf", out var entry).Should().BeTrue();
            entry.Sha256.Should().NotBe(changed);
        }
    }

    [CollectionDefinition("BuildTrustStore", DisableParallelization = true)]
    public class BuildTrustStoreCollection { }
}

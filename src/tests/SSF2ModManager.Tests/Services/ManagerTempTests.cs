using System.IO;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class ManagerTempTests
    {
        [Fact]
        public void NewJob_LivesUnderTempDir()
        {
            var job = ManagerTemp.NewJob("oneclick");
            try
            {
                job.Should().StartWith(ManagerTemp.Root);
                Directory.Exists(job).Should().BeTrue();
                Path.GetFileName(job).Should().StartWith("oneclick-");
            }
            finally
            {
                try { Directory.Delete(job, true); } catch { }
            }
        }

        [Fact]
        public void Sweep_ClearsRootJobs()
        {
            var job = ManagerTemp.NewJob("sweep-test");
            File.WriteAllText(Path.Combine(job, "keep-me-not.txt"), "x");
            var (rootRemoved, _) = ManagerTemp.Sweep();
            rootRemoved.Should().BeGreaterThan(0);
            Directory.Exists(job).Should().BeFalse();
        }

        [Fact]
        public void TempNote_NamesManagerTempRoot()
        {
            OneClickReceive.TempNote(true).Should().Contain(ManagerTemp.Root);
        }
    }
}

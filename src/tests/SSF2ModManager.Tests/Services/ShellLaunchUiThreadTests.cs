using System.Diagnostics;
using System.Threading;
using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class ShellLaunchUiThreadTests
    {
        [Fact]
        public void StartOffUi_DoesNotWaitOnTheCallingThread()
        {
            var previous = ShellDirectLaunchService.StartProcess;
            var entered = new ManualResetEventSlim(false);
            var release = new ManualResetEventSlim(false);
            var startThread = 0;
            try
            {
                ShellDirectLaunchService.StartProcess = _ =>
                {
                    startThread = Thread.CurrentThread.ManagedThreadId;
                    entered.Set();
                    release.Wait(TimeSpan.FromSeconds(5));
                    return null;
                };

                var caller = new Thread(() =>
                    ShellDirectLaunchService.StartOffUi(new ProcessStartInfo("SSF2.exe")));
                caller.Start();
                var returned = caller.Join(TimeSpan.FromMilliseconds(400));
                entered.Wait(TimeSpan.FromSeconds(2)).Should().BeTrue();
                startThread.Should().NotBe(caller.ManagedThreadId);
                returned.Should().BeTrue("the launch must not wait on the process on the calling thread");
            }
            finally
            {
                release.Set();
                ShellDirectLaunchService.StartProcess = previous;
            }
        }
    }
}

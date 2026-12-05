using FluentAssertions;
using SSF2ModManager.Services;
using Xunit;

namespace SSF2ModManager.Tests.Services
{
    public class SwfSiteLockStripTests
    {
        private const string LockedInitApi = """
            package
            {
               import flash.display.*;
               import flash.net.LocalConnection;
               
               public class SSF2Asset extends MovieClip
               {
                  public function initAPI(param1:*) : Class
                  {
                     var domainName:String = null;
                     try
                     {
                        domainName = new LocalConnection().domain;
                     }
                     catch(e:*)
                     {
                        domainName = "unknown";
                     }
                     if(domainName != "app#com.mcleodgaming.ssf2.air")
                     {
                        var menu:* = new SSF2CustomMenu();
                        menu.graphics.beginFill(0);
                        menu.graphics.drawRect(0,0,640,360);
                        menu.message.htmlText = ["Woah there!","","Looks like you\'re trying to play SSF2 on an unofficial website..."].join("<br>");
                        stage.addChild(menu);
                        return null;
                     }
                     return SSF2API.init(param1);
                  }
                  
                  public function deinitAPI() : void
                  {
                     SSF2API.deinit();
                  }
               }
            }
            """;

        [Fact]
        public void PatchSource_Replaces_Locked_InitApi()
        {
            var (next, changed) = SwfSiteLockStrip.PatchSource(LockedInitApi);
            changed.Should().BeTrue();
            next.Should().Contain("return SSF2API.init(param1);");
            next.Should().NotContain(SwfSiteLockStrip.Marker);
            next.Should().NotContain("LocalConnection().domain");
            next.Should().Contain("function deinitAPI");
        }

        [Fact]
        public void PatchSource_Is_Idempotent_After_Clean()
        {
            var (once, _) = SwfSiteLockStrip.PatchSource(LockedInitApi);
            var (twice, changed) = SwfSiteLockStrip.PatchSource(once);
            changed.Should().BeFalse();
            twice.Should().Be(once);
        }

        [Fact]
        public void PatchSource_Leaves_Clean_InitApi_Alone()
        {
            const string clean = """
                public function initAPI(param1:*) : Class
                {
                   return SSF2API.init(param1);
                }
                """;
            var (next, changed) = SwfSiteLockStrip.PatchSource(clean);
            changed.Should().BeFalse();
            next.Should().Be(clean);
        }
    }
}

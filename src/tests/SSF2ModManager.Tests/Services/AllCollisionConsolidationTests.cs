using System.Xml.Linq;
using FlaStepWizard;
using FluentAssertions;
using Xunit;
namespace SSF2ModManager.Tests.Services;
public class AllCollisionConsolidationTests
{
    static XElement Frame(int i,int d,params XElement[] es)=>new("DOMFrame",new XAttribute("index",i),new XAttribute("duration",d),new XElement("elements",es));
    static XElement Symbol(string name,string lib="collision")=>new("DOMSymbolInstance",new XAttribute("name",name),new XAttribute("libraryItemName",lib),new XElement("matrix",new XElement("Matrix",new XAttribute("tx","5"))));
    static XElement Layer(string name,params XElement[] fs)=>new("DOMLayer",new XAttribute("name",name),new XElement("frames",fs));
    static IEnumerable<string> At(XElement ls,int at,bool target){foreach(var l in ls.Elements().Reverse()){var fs=l.Descendants("DOMFrame").OrderBy(f=>(int)f.Attribute("index")!).ToList();var f=fs.LastOrDefault(f=>(int)f.Attribute("index")!<=at);if(f==null||(f!=fs.Last()&&at>=(int)f.Attribute("index")!+(int)f.Attribute("duration")!))continue;foreach(var e in f.Elements("elements").Elements()){bool box=e.Name.LocalName=="DOMSymbolInstance"&&System.Text.RegularExpressions.Regex.IsMatch((string?)e.Attribute("name")??"",@"^(hitBox|hurtBox|attackBox|atkBox)\d*$",System.Text.RegularExpressions.RegexOptions.IgnoreCase);if(box==target)yield return e.ToString(SaveOptions.DisableFormatting);}}}
    static void Equivalent(XElement a,XElement b){for(int at=0;at<16;at++){At(a,at,true).Order().Should().Equal(At(b,at,true).Order());At(a,at,false).Should().Equal(At(b,at,false));}}
    [Fact] public void ActualSixRowPattern_BecomesOneHitBox_WithoutLosingAttackOrOverlaps(){
        var art=Layer("art",Frame(0,16,new XElement("DOMBitmapInstance",new XAttribute("libraryItemName","body"))));
        var ls=new XElement("layers",Layer("HitBox",Frame(0,16,Symbol("hitBox"))),Layer("HitBox",Frame(0,8,Symbol("hitBox4")),Frame(8,8,Symbol("attackBox"))),Layer("HitBox",Frame(0,16,Symbol("hitBox2"))),art,Layer("HitBox",Frame(0,6,Symbol("hitBox3")),Frame(6,10,Symbol("attackBox2"))),Layer("HitBox",Frame(0,4,Symbol("hitBox5")),Frame(4,12,Symbol("attackBox3"))),Layer("HitBox",Frame(0,16,Symbol("hitBox6"))));
        var before=new XElement(ls);FlaCleanupSteps.MergeAllBoxLayers(ls);
        ls.Elements().Count(l=>(string?)l.Attribute("name")=="HitBox").Should().Be(1);
        ls.Elements().Count(l=>(string?)l.Attribute("name")=="AttackBox").Should().Be(1);
        Equivalent(before,ls);var once=ls.ToString();FlaCleanupSteps.MergeAllBoxLayers(ls).Should().Be(0);ls.ToString().Should().Be(once);
    }
    [Fact] public void SamePlacementSimultaneousDuplicatesAreNeverDeduplicated(){var box=Symbol("hitBox");var ls=new XElement("layers",Layer("HitBox",Frame(0,16,box)),Layer("HitBox",Frame(0,16,new XElement(box))));var before=new XElement(ls);FlaCleanupSteps.MergeAllBoxLayers(ls);ls.Elements().Should().HaveCount(1);ls.Descendants("DOMFrame").First().Descendants("DOMSymbolInstance").Should().HaveCount(2);Equivalent(before,ls);}
    [Fact] public void MixedArtActionsLabelsAndAudioAreRetainedWhileBothFamiliesAreSeparated(){var first=Frame(0,8,Symbol("hitBox"),Symbol("hurtBox"),Symbol("attackBox"),new XElement("DOMBitmapInstance",new XAttribute("libraryItemName","body")));first.Add(new XElement("Actionscript",new XElement("script","stop();")));first.SetAttributeValue("name","label");first.SetAttributeValue("soundName","hit.wav");var ls=new XElement("layers",Layer("HitBox",first,Frame(8,8)),Layer("HurtBox",Frame(0,16,Symbol("hurtBox2"))),Layer("HitBox",Frame(0,16,Symbol("hitBox2"))));var before=new XElement(ls);FlaCleanupSteps.MergeAllBoxLayers(ls);foreach(var name in new[]{"HitBox","HurtBox"})ls.Elements().Count(l=>(string?)l.Attribute("name")==name).Should().Be(1);ls.Descendants("script").Single().Value.Should().Be("stop();");ls.Descendants("DOMFrame").Single(f=>f.Attribute("soundName")!=null).Attribute("name")!.Value.Should().Be("label");Equivalent(before,ls);}
    [Fact] public void GapsBlankKeysAndHeldTailsPreserveEffectiveTiming(){var ls=new XElement("layers",Layer("HitBox",Frame(2,2,Symbol("hitBox")),Frame(7,1,Symbol("hitBox2")),Frame(8,8)),Layer("HitBox",Frame(0,3),Frame(3,2,Symbol("hitBox3"))),Layer("art",Frame(0,16,new XElement("DOMShape"))));var before=new XElement(ls);FlaCleanupSteps.MergeAllBoxLayers(ls);Equivalent(before,ls);}
    [Fact] public void FolderGroupsDoNotPreventOneLayerAndArtworkParentStillPointsToSameFolder(){var folder=new XElement("DOMLayer",new XAttribute("name","Ground"),new XAttribute("layerType","folder"));var a=Layer("HitBox",Frame(0,16,Symbol("hitBox")));var art=Layer("art",Frame(0,16,new XElement("DOMShape")));a.SetAttributeValue("parentLayerIndex","0");art.SetAttributeValue("parentLayerIndex","0");var ls=new XElement("layers",folder,a,art,Layer("HitBox",Frame(0,16,Symbol("hitBox2"))));FlaCleanupSteps.MergeAllBoxLayers(ls);ls.Elements().Count(l=>(string?)l.Attribute("name")=="HitBox").Should().Be(1);ls.Elements().ElementAt((int)art.Attribute("parentLayerIndex")!).Should().BeSameAs(folder);}
    [Fact] public void NonadjacentAttackBoxes_WithOverlapAndMixedArtwork_ConsolidateWithoutDroppingAnyInstance(){
        var dup=Symbol("attackBox");dup.SetAttributeValue("cacheAsBitmap","true");
        var ls=new XElement("layers",Layer("AttackBox",Frame(0,16,dup)),Layer("HitBox",Frame(0,16,Symbol("hitBox"))),Layer("AttackBox",Frame(0,8,new XElement(dup),Symbol("hurtBox"),new XElement("DOMBitmapInstance",new XAttribute("libraryItemName","body"))),Frame(8,8,Symbol("attackBox2"),Symbol("reverseBox"))),Layer("AttackBox",Frame(0,16,Symbol("attackBox3"))));
        var before=new XElement(ls);FlaCleanupSteps.MergeAllBoxLayers(ls);
        foreach(var family in new[]{"HitBox","HurtBox","AttackBox"})ls.Elements().Count(l=>(string?)l.Attribute("name")==family).Should().Be(1);
        Equivalent(before,ls);
        At(ls,0,true).Count(x=>x.Contains("name=\"attackBox\"")).Should().Be(2);
        var once=ls.ToString();FlaCleanupSteps.MergeAllBoxLayers(ls).Should().Be(0);ls.ToString().Should().Be(once);
    }
    [Fact] public void SingleAttackBoxLayerWithLeadingGap_InsertsLeadingEmptyFrameAndPreservesTiming(){
        var ls=new XElement("layers",
            Layer("Labels Layer",Frame(0,81),Frame(81,15),Frame(96,20)),
            Layer("AttackBox",Frame(81,15,Symbol("attackBox")),Frame(96,1,Symbol("attackBox"))));
        FlaCleanupSteps.MergeAllBoxLayers(ls).Should().Be(0);
        var atk=ls.Elements().Single(l=>(string?)l.Attribute("name")=="AttackBox");
        var fs=atk.Descendants("DOMFrame").ToList();
        ((int)fs[0].Attribute("index")!).Should().Be(0);
        ((int)fs[0].Attribute("duration")!).Should().Be(81);
        fs[0].Descendants("DOMSymbolInstance").Should().BeEmpty();
        ((int)fs[1].Attribute("index")!).Should().Be(81);
        ((int)fs[1].Attribute("duration")!).Should().Be(15);
        fs[1].Descendants("DOMSymbolInstance").Should().ContainSingle(e=>(string?)e.Attribute("name")=="attackBox");
        var once=ls.ToString();FlaCleanupSteps.MergeAllBoxLayers(ls).Should().Be(0);ls.ToString().Should().Be(once);
    }}
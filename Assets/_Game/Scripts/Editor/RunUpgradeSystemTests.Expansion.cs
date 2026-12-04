using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

public sealed partial class RunUpgradeSystemTests
{
    private const BindingFlags CardFlags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private static object Effects(RunUpgradeRuntime runtime) => runtime.GetType().GetProperty("CardEffects", CardFlags).GetValue(runtime);
    private static object Notify(object cards, string method, params object[] args) =>
        cards.GetType().GetMethod(method, CardFlags).Invoke(cards,args);

    [TestCase("Players/Player_Skeleton", "skeleton")]
    [TestCase("Players/Player_Bardley", "bardley")]
    [TestCase("Players/Player_DungeonAttender", "dungeon_attender")]
    [TestCase("Players/Player_KoboldGunner", "kobold_gunner")]
    public void AllExpansionCardsUseUniqueSingleCopyHooksAndOnlyOfferToTheRightCharacter(string path, string playerId)
    {
        var f = CreateFixture(path, 419);
        var cards = f.Runtime.Catalog.Upgrades;
        Assert.That(cards.Count, Is.EqualTo(108));
        var extra = cards.Where(c => c.IsWorkshopCard).ToArray();
        Assert.That(extra.Length, Is.EqualTo(64));
        Assert.That(extra.Select(c => c.WorkshopMechanic).Distinct().Count(), Is.EqualTo(64));
        Assert.That(extra.All(c => c.MaxStacks == 1 && c.Artwork != null && c.Weight > 0), Is.True);
        Assert.That(extra.Count(c => c.RequiredPlayerId == playerId), Is.EqualTo(8));
        foreach (var card in extra.Where(c => !string.IsNullOrEmpty(c.RequiredPlayerId)))
            Assert.That(f.Runtime.IsEligible(card,f.Player,1), Is.EqualTo(card.RequiredPlayerId == playerId), card.UpgradeId);
        foreach (var card in extra.Where(c => c.RequiredPlayerId == playerId))
        {
            Assert.That(f.Runtime.TryApply(card,1), Is.True);
            Assert.That(f.Runtime.TryApply(card,1), Is.False);
        }
    }

    [Test]
    public void WorkshopChargesAndHazardHistoryRoundTripWithoutReplayingAReward()
    {
        var f = CreateFixture("Players/Player_Skeleton", 42);
        var cards = Effects(f.Runtime);
        var thaw = FindUpgrade(f.Runtime.Catalog, "silver-thaw");
        Assert.That(f.Runtime.IsEligible(thaw,f.Player,1),Is.False);
        Notify(cards,"Seen",RunUpgradeMechanic.SilverThaw);
        Assert.That(f.Runtime.TryApply(thaw,1),Is.True);
        var unavailable = FindUpgrade(f.Runtime.Catalog,"mirror-buckler");
        using (GemMasterySettings.UseTemporaryLoadout(GemMasteryLoadout.Default))
            Assert.That(f.Runtime.TryApply(unavailable,1),Is.False,"default mastery equips Color Crystal");
        Assert.That(f.Runtime.TryApply(FindUpgrade(f.Runtime.Catalog,"spare-wick"),1),Is.True);
        var saved = new RunCombatSnapshot();
        f.Runtime.CaptureContinuation(saved);
        saved.cardEffects.wick = true;
        int hp = f.Player.CurrentHealth;
        f.Runtime.RestoreContinuation(JsonUtility.FromJson<RunCombatSnapshot>(JsonUtility.ToJson(saved)));
        Assert.That(f.Player.CurrentHealth,Is.EqualTo(hp));
        f.Player.TryTakeDamage(25);
        hp = f.Player.CurrentHealth;
        Notify(Effects(f.Runtime),"CastAccepted");
        Assert.That(f.Player.CurrentHealth,Is.EqualTo(hp+5));
        Notify(Effects(f.Runtime),"CastAccepted");
        Assert.That(f.Player.CurrentHealth,Is.EqualTo(hp+5));
        var old = new RunCombatSnapshot { baseHealth = saved.baseHealth, cards = saved.cards };
        f.Runtime.RestoreContinuation(old);
        Assert.That(f.Runtime.GetStackCount(thaw),Is.EqualTo(1));
        Assert.That(RunCardEffectsSnapshot.Supports(null),Is.True);
        Assert.That(RunCardEffectsSnapshot.Supports(new RunCardEffectsSnapshot { fuseIds = new List<int> { 7 } }),Is.False);
    }

    [Test]
    public void HealingBankAndCrossfireRequireRealHealingAndBothLines()
    {
        var f = CreateFixture("Players/Player_Skeleton", 2);
        var effects = Effects(f.Runtime);
        Notify(effects,"Grant",RunUpgradeMechanic.BottleBank);
        Notify(effects,"Grant",RunUpgradeMechanic.CrossfireSeal);
        Notify(effects,"HealingBomb",0);
        Notify(effects,"HealingBomb",5);
        Notify(effects,"Chain",true,false);
        Assert.That(f.Player.CurrentShield, Is.Zero);
        Notify(effects,"HealingBomb",10);
        Assert.That(f.Player.CurrentShield, Is.EqualTo(5));
        f.Player.TryTakeDamage(5);
        f.Player.TryTakeDamage(20);
        int hp = f.Player.CurrentHealth;
        Notify(effects,"Chain",true,true);
        Assert.That(f.Player.CurrentShield,Is.EqualTo(10));
        Assert.That(f.Player.CurrentHealth,Is.EqualTo(hp+5));
    }

    [Test]
    public void CenterAndDuetBonusesCountTheOrderedCentersOnce()
    {
        var f = CreateFixture("Players/Player_Bardley", 17);
        var effects = Effects(f.Runtime);
        foreach (var id in new[]{"downbeat","echo-chamber","duet-pin"})
            Assert.That(f.Runtime.TryApply(FindUpgrade(f.Runtime.Catalog,id),1), Is.True);
        Notify(effects,"StartCenters",4);
        int[] expected = {26,30,32,20};
        var colors = new[]{ GemType.Ruby, GemType.Emerald, GemType.Ruby, GemType.Ruby };
        for (int i=0; i<colors.Length; i++)
        {
            Assert.That(Notify(effects,"CenterDamage",colors[i],20,i==0),Is.EqualTo(expected[i]));
            Notify(effects,"EndCenter");
        }
        Notify(effects,"EndCenters",true);
    }

    private Gem TestGem(int x, int y, GemType color)
    {
        var obj = new GameObject("Card test gem");
        createdObjects.Add(obj);
        var gem = obj.AddComponent<Gem>();
        gem.SetGridPosition(x,y);
        gem.SetType(color,null);
        return gem;
    }

    [Test]
    public void RepeatedBraidColorRetainsTheValidTwoMoveSuffixAcrossSave()
    {
        var f = CreateFixture("Players/Player_Skeleton", 443);
        var effects = Effects(f.Runtime);
        Assert.That(f.Runtime.TryApply(FindUpgrade(f.Runtime.Catalog,"three-color-braid"),1),Is.True);
        foreach (var color in new[]{GemType.Ruby,GemType.Amber,GemType.Ruby,GemType.Topaz})
        {
            var group = new List<Gem> {TestGem(0,1,color),TestGem(1,1,color),TestGem(2,1,color)};
            Notify(effects,"BeginMove");
            Notify(effects,"ReadGroups",new List<List<Gem>>{group},true,0);
            Notify(effects,"EndMove");
            var saved = new RunCombatSnapshot();
            f.Runtime.CaptureContinuation(saved);
            if (color == GemType.Topaz) Assert.That(saved.cardEffects.braidColors,Is.Zero,"third distinct move pays and consumes the streak");
            f.Runtime.RestoreContinuation(saved);
        }
    }

    [Test]
    public void EdgeBombBonusesExcludeMiddleAndCountOverlappingLinesOnce()
    {
        var f = CreateFixture("Players/Player_Skeleton",3);
        var effects = Effects(f.Runtime);
        Notify(effects,"Grant",RunUpgradeMechanic.FarFuse);
        Notify(effects,"Grant",RunUpgradeMechanic.PlumbDrop);
        var row = TestGem(0,1,GemType.Amber); row.SetSpecialType(GemSpecialType.RowBomb);
        var col = TestGem(4,0,GemType.Ruby); col.SetSpecialType(GemSpecialType.ColumnBomb);
        var lines = new List<Gem> {row,row,col};
        int Bonus(int x,int y) => (int)Notify(effects,"LineBonus",lines,TestGem(x,y,GemType.Topaz),5,5,1,false);
        Assert.That(Bonus(2,1),Is.Zero);
        Assert.That(Bonus(3,1),Is.EqualTo(4));
        Assert.That(Bonus(4,1),Is.EqualTo(7));
        Assert.That(Bonus(4,3),Is.EqualTo(3));
    }

    [Test]
    public void OneCornerChargeAffectsOnlyItsOwnGroupAndResetsNextEncounter()
    {
        var f = CreateFixture("Players/Player_Skeleton",18);
        var fx = Effects(f.Runtime);
        foreach (var id in new[]{"cornerstone","split-decision","gemwrights-loupe"})
            Assert.That(f.Runtime.TryApply(FindUpgrade(f.Runtime.Catalog,id),1),Is.True);
        var top = new List<Gem>();
        var lower = new List<Gem>();
        for (int x=0; x<4; x++) top.Add(TestGem(x,0,GemType.Ruby));
        for (int x=1; x<4; x++) lower.Add(TestGem(x,2,GemType.Emerald));
        Notify(fx,"Wave",1);
        Notify(fx,"BeginMove");
        Notify(fx,"ReadGroups",new List<List<Gem>>{top,lower},true,0);
        Notify(fx,"BeginGroup",top,5,5);
        Assert.That(Notify(fx,"GroupDamage",100,4),Is.EqualTo(168));
        Notify(fx,"EndGroup",true);
        Notify(fx,"BeginGroup",lower,5,5);
        Assert.That(Notify(fx,"GroupDamage",100,3),Is.EqualTo(125));
        Notify(fx,"EndGroup",true);
        Assert.That(Notify(fx,"GroupDamage",100,3),Is.EqualTo(100));
        Notify(fx,"Wave",2);
        Notify(fx,"BeginGroup",top,5,5);
        Assert.That(Notify(fx,"GroupDamage",100,4),Is.EqualTo(168));
    }

    [Test]
    public void TimeFuseKeepsPhysicalIdentityAndRequiresTwoFullInterveningMoves()
    {
        var f = CreateFixture("Players/Player_Skeleton",17);
        var effects = Effects(f.Runtime);
        var obj = new GameObject("Time fuse gem");
        createdObjects.Add(obj);
        var gem = obj.AddComponent<Gem>();
        gem.SetSpecialType(GemSpecialType.RowBomb);
        Notify(effects,"Grant",RunUpgradeMechanic.TimeFuse);
        Notify(effects,"Created",gem,false,5);
        Assert.That(Notify(effects,"Aged",gem,6),Is.False);
        Assert.That(Notify(effects,"Aged",gem,7),Is.True);
        Notify(effects,"ForgetBomb",gem.BoardIdentity);
        Assert.That(Notify(effects,"Aged",gem,8),Is.False);
    }
}

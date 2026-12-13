using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class BalanceV1Tests
{
    private string path;
    private IDisposable profile, mastery;
    private readonly List<GameObject> objects = new List<GameObject>();
    private AccountProgression Account => AccountProgression.Current;
    private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

    [SetUp] public void SetUp()
    {
        path = Path.GetFullPath(".utmp/BalanceTests/" + Guid.NewGuid().ToString("N") + ".json");
        profile = AccountProgression.UseDisposableProfile(path);
        mastery = GemMasterySettings.UseTemporaryLoadout(GemMasteryLoadout.Default);
    }
    [TearDown] public void TearDown()
    {
        for (int i = objects.Count - 1; i >= 0; i--) if (objects[i] != null) UnityEngine.Object.DestroyImmediate(objects[i]);
        objects.Clear(); mastery?.Dispose(); profile?.Dispose();
    }
    private void Seed(int gold=10000, int bardley=1, int skeleton=1, int potions=0, int bombs=0)
    {
        profile.Dispose();
        var save = new AccountSave { gold=gold, potions=potions, bombs=bombs };
        save.characters.Add(new CharacterProgress { id="bardley", level=bardley });
        save.characters.Add(new CharacterProgress { id="skeleton", level=skeleton });
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, JsonUtility.ToJson(save));
        profile = AccountProgression.UseDisposableProfile(path);
    }
    private PlayerActor Player(string id)
    {
        var go = new GameObject("Balance test player"); objects.Add(go);
        var player = go.AddComponent<PlayerActor>();
        player.Initialize(Resources.Load<PlayerDefinition>("Players/Player_" + (id=="bardley"?"Bardley":"Skeleton")));
        return player;
    }
    private RunUpgradeRuntime Runtime(PlayerActor player)
    {
        var go = new GameObject("Balance test upgrades"); objects.Add(go);
        var waves=go.AddComponent<WaveController>();
        var runtime=go.AddComponent<RunUpgradeRuntime>();
        runtime.Configure(Resources.Load<RunUpgradeCatalog>("RunUpgrades/PrototypeRunUpgradeCatalog"),player,waves);
        return runtime;
    }
    private static RunUpgradeDefinition Card(string name) => Resources.Load<RunUpgradeDefinition>("RunUpgrades/"+name);
    private static T Data<T>(string path) where T:UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>("Assets/_Game/"+path+".asset");

    [Test] public void FreshProfileHasDirectionalBombsAndCrystalButMasteryBombsStayLocked()
    {
        Assert.That(Account.Gold,Is.Zero);
        foreach(GemSpecialType type in Enum.GetValues(typeof(GemSpecialType)))
            Assert.That(Account.IsUnlocked(type),Is.EqualTo(type==GemSpecialType.ColorCrystal||type==GemSpecialType.RowBomb||type==GemSpecialType.ColumnBomb),type.ToString());
        foreach(GemMasteryShape shape in Enum.GetValues(typeof(GemMasteryShape)))
        {
            Assert.That(GemMasterySettings.GetReward(shape),Is.EqualTo(GemMasteryReward.ColorCrystal));
            Assert.That(GemMasterySettings.SetReward(shape,GemMasteryReward.PoisonBomb),Is.False);
        }
    }
    [Test] public void CharacterLevelsAreIndependentAndSharedUnlocksUseHighestLevel()
    {
        Seed(); int initial=Account.Gold;
        Assert.That(Account.TryLevelUp("bardley"),Is.True);
        Assert.That(Account.Gold,Is.EqualTo(initial-25));
        Assert.That(Account.Level("bardley"),Is.EqualTo(2));
        Assert.That(Account.Level("skeleton"),Is.EqualTo(1));
        Assert.That(Account.IsUnlocked(GemSpecialType.RowBomb),Is.True);
        Assert.That(Account.TryLevelUp("skeleton"),Is.True);
        Assert.That(Account.IsUnlocked(GemSpecialType.PoisonBomb),Is.False,"levels must not sum");
        Assert.True(Account.RememberLesson(DungeonTutorial.LessonId));
        for(int level=2;level<15;level++)Assert.That(Account.TryLevelUp("bardley"),Is.True);
        foreach(var type in new[]{GemSpecialType.PoisonBomb,GemSpecialType.HealingBomb,GemSpecialType.ShieldBomb})Assert.That(Account.IsUnlocked(type),Is.True);
        var loaded=new AccountProgression(path);
        Assert.That(loaded.Level("bardley"),Is.EqualTo(15)); Assert.That(loaded.Level("skeleton"),Is.EqualTo(2));
        Assert.That(loaded.IsUnlocked(GemSpecialType.ShieldBomb),Is.True);
        Assert.That(loaded.Gold,Is.EqualTo(Account.Gold));
    }
    [TestCase("bardley", "skeleton")]
    [TestCase("skeleton", "bardley")]
    public void TutorialAndEitherCharacterUnlockMasteryForTheOtherAtSevenAndFifteen(string upgraded,string other)
    {
        Seed();
        var notifications=new List<GemSpecialType>();Account.Unlocked+=notifications.Add;
        using(CharacterSelectionSettings.UseTemporarySelection(other))
        {
            Assert.True(Account.RememberLesson(DungeonTutorial.LessonId));
            Assert.True(Account.RememberLesson(DungeonTutorial.LessonId), "idempotent");
            for(int level=1;level<=15;level++)
            {
                if(level>1)Assert.That(Account.TryLevelUp(upgraded),Is.True);
                Assert.That(Account.Level(other),Is.EqualTo(1));
                foreach(var pair in new[]{(GemMasteryReward.PoisonBomb,7),(GemMasteryReward.HealBomb,1),(GemMasteryReward.ShieldBomb,15)})
                {
                    Assert.That(Account.IsUnlocked(pair.Item1),Is.EqualTo(level>=pair.Item2),$"{pair.Item1} at level {level}");
                    GemMasterySettings.SetReward(GemMasteryShape.LShape,GemMasteryReward.ColorCrystal);
                    Assert.That(GemMasterySettings.SetReward(GemMasteryShape.LShape,pair.Item1),Is.EqualTo(level>=pair.Item2));
                }
            }
        }
        CollectionAssert.AreEqual(new[]{GemSpecialType.HealingBomb,GemSpecialType.PoisonBomb,GemSpecialType.ShieldBomb},notifications);
    }
    [TestCase(0)]
    [TestCase(6)]
    [TestCase(29)]
    [TestCase(500)]
    public void FirstVisitFillsOnlyTheShortfallOnceAndUsesOrdinaryPrices(int startingGold)
    {
        Seed(startingGold);
        int cost = BalanceV1.Current.UpgradeCost(1);
        int price = SupplyCatalog.Price(ConsumableKind.HealthPotion);
        var owner = Account;
        Assert.False(owner.OfferFirstPotion());
        Assert.True(owner.CompleteDungeonLesson());
        Assert.True(owner.CompleteDungeonLesson());
        Assert.AreEqual(Math.Max(0, cost - startingGold), owner.FirstUpgradeGift);
        Assert.AreEqual(Math.Max(cost, startingGold), owner.Gold);
        Assert.IsTrue(owner.IsUnlocked(GemSpecialType.HealingBomb));
        Assert.IsNull(owner.LastReward);
        Assert.IsNull(owner.ActiveRun);
        owner = new AccountProgression(path);
        Assert.Zero(owner.FirstUpgradeGift, "Cold loads never animate an old award");
        Assert.AreEqual(FirstVisitStep.LevelUp, owner.FirstVisit);
        Assert.False(owner.TryLevelUp("bardley"));
        Assert.False(owner.OfferFirstPotion());
        Assert.False(owner.TryPurchase(ConsumableKind.HealthPotion));
        Assert.True(owner.TryLevelUp("skeleton"));
        Assert.False(owner.TryLevelUp("skeleton"), "Two fingers cannot buy the next level");
        Assert.False(owner.TryResetLevel("skeleton"));
        int afterTraining = Math.Max(0, startingGold - cost);
        Assert.AreEqual(afterTraining, owner.Gold);
        owner = new AccountProgression(path);
        Assert.AreEqual(FirstVisitStep.Collection, owner.FirstVisit);
        Assert.AreEqual(2, owner.Level("skeleton"));
        Assert.IsTrue(owner.CompleteDungeonLesson());
        Assert.AreEqual(afterTraining, owner.Gold);
        Assert.True(owner.OfferFirstPotion());
        owner = new AccountProgression(path);
        Assert.AreEqual(FirstVisitStep.BuyPotion, owner.FirstVisit);
        Assert.AreEqual(Math.Max(afterTraining, price), owner.Gold);
        Assert.False(owner.OfferFirstPotion());
        Assert.False(owner.TryPurchase(ConsumableKind.Bomb));
        Assert.True(owner.TryPurchase(ConsumableKind.HealthPotion));
        Assert.False(owner.TryPurchase(ConsumableKind.HealthPotion));
        owner = new AccountProgression(path);
        Assert.AreEqual(FirstVisitStep.Farewell, owner.FirstVisit);
        Assert.AreEqual(1, owner.Owned(ConsumableKind.HealthPotion));
        Assert.True(owner.Equipped(ConsumableKind.HealthPotion));
        Assert.True(owner.RememberLesson(AccountProgression.ShopLessonId));
        owner = new AccountProgression(path);
        Assert.AreEqual(FirstVisitStep.None, owner.FirstVisit);
        Assert.False(owner.OfferFirstPotion());
        Assert.True(owner.TryResetLevel("skeleton"));
        Assert.True(owner.CompleteDungeonLesson());
        Assert.AreEqual(Math.Max(0, afterTraining - price), owner.Gold);
        Assert.AreEqual(FirstVisitStep.None, owner.FirstVisit);
        if (startingGold == 500) Assert.True(owner.TryPurchase(ConsumableKind.Bomb));
    }

    [Test] public void FirstVisitDoesNotDisplaceExistingSuppliesOrChargeTrainedDefenders()
    {
        Seed(gold:0, skeleton:3, potions:2, bombs:1);
        var save = JsonUtility.FromJson<AccountSave>(File.ReadAllText(path));
        save.potionKind = ConsumableKind.ShieldPotion;
        save.shieldPotions = 1;
        save.equipPotions = save.equipBombs = true;
        File.WriteAllText(path,JsonUtility.ToJson(save));
        var owner = new AccountProgression(path);
        Assert.True(owner.CompleteDungeonLesson());
        Assert.AreEqual(FirstVisitStep.Collection,owner.FirstVisit);
        Assert.Zero(owner.Gold);
        Assert.True(owner.OfferFirstPotion());
        Assert.True(owner.TryPurchase(ConsumableKind.HealthPotion));
        Assert.AreEqual(3,owner.Owned(ConsumableKind.HealthPotion));
        Assert.True(owner.Equipped(ConsumableKind.ShieldPotion));
        Assert.True(owner.Equipped(ConsumableKind.Bomb));
        Assert.AreEqual(3,owner.Level("skeleton"));
        Assert.Zero(owner.Gold);
    }

    [Test] public void FullPotionStockSkipsTheGiftAndThePurchase()
    {
        Seed(gold:0, potions:9999);
        Assert.True(Account.CompleteDungeonLesson());
        Assert.True(Account.TryLevelUp("skeleton"));
        Assert.True(Account.OfferFirstPotion());
        Assert.AreEqual(FirstVisitStep.Farewell,Account.FirstVisit);
        Assert.Zero(Account.Gold);
        Assert.False(Account.TryPurchase(ConsumableKind.HealthPotion));
        Assert.AreEqual(9999,Account.Owned(ConsumableKind.HealthPotion));
    }

    [Test] public void LegacyReceiptsAndRunsCannotStartFundedLessons()
    {
        Seed(0);
        Assert.IsNotEmpty(Account.BeginRun("bardley"));
        Assert.False(Account.CompleteDungeonLesson());
        Assert.False(Account.OfferFirstPotion());
        Assert.AreEqual(FirstVisitStep.None,Account.FirstVisit);
        Assert.Zero(Account.Gold);
        Seed(0);
        Assert.True(Account.RememberLesson(DungeonTutorial.LessonId));
        Assert.True(Account.CompleteDungeonLesson());
        Assert.AreEqual(FirstVisitStep.None,Account.FirstVisit);
        Assert.False(Account.OfferFirstPotion());
        Assert.Zero(Account.Gold);
    }

    [Test] public void FailedFirstVisitWritesAreRetryableWithoutDoubleCreditsOrItems()
    {
        Seed(0);
        void Reject(Func<bool> action)
        {
            string snapshot = File.ReadAllText(path);
            using (var locked = new FileStream(path + ".tmp",FileMode.Create,FileAccess.ReadWrite,FileShare.None))
            {
                LogAssert.Expect(LogType.Error,new System.Text.RegularExpressions.Regex("Could not save account"));
                Assert.False(action());
            }
            Assert.AreEqual(snapshot, File.ReadAllText(path));
            var persisted = new AccountProgression(path);
            Assert.AreEqual(persisted.FirstVisit,Account.FirstVisit);
            Assert.AreEqual(persisted.Gold,Account.Gold);
            Assert.AreEqual(persisted.Level("skeleton"),Account.Level("skeleton"));
            Assert.AreEqual(persisted.Owned(ConsumableKind.HealthPotion),Account.Owned(ConsumableKind.HealthPotion));
            Assert.AreEqual(persisted.Equipped(ConsumableKind.HealthPotion),Account.Equipped(ConsumableKind.HealthPotion));
        }

        Reject(Account.CompleteDungeonLesson);
        Assert.Zero(Account.FirstUpgradeGift);
        Assert.IsFalse(Account.IsUnlocked(GemSpecialType.HealingBomb));
        Assert.True(Account.CompleteDungeonLesson());
        Reject(() => Account.TryLevelUp("skeleton"));
        Assert.True(Account.TryLevelUp("skeleton"));
        Reject(Account.OfferFirstPotion);
        Assert.True(Account.OfferFirstPotion());
        Reject(() => Account.TryPurchase(ConsumableKind.HealthPotion));
        Assert.True(Account.TryPurchase(ConsumableKind.HealthPotion));
        Reject(() => Account.RememberLesson(AccountProgression.ShopLessonId));
        Assert.True(Account.RememberLesson(AccountProgression.ShopLessonId));
        Assert.AreEqual(1,Account.Owned(ConsumableKind.HealthPotion));
        Assert.Zero(Account.Gold);
    }

    [Test] public void LessonAndHealingUnlockCommitOnceEvenAfterFailedWrite()
    {
        Seed();
        int unlocks=0;
        Account.Unlocked+=type=>unlocks++;
        using(var locked=new FileStream(path+".tmp",FileMode.Create,FileAccess.ReadWrite,FileShare.None))
        {
            LogAssert.Expect(LogType.Error,new System.Text.RegularExpressions.Regex("Could not save account"));
            Assert.False(Account.RememberLesson(DungeonTutorial.LessonId));
        }
        Assert.True(Account.NeedsDungeonLesson);
        Assert.False(Account.HasShopLesson);
        Assert.False(Account.IsUnlocked(GemSpecialType.HealingBomb));
        Assert.Zero(unlocks);
        Assert.True(Account.RememberLesson(DungeonTutorial.LessonId));
        Assert.True(Account.RememberLesson(DungeonTutorial.LessonId));
        Assert.AreEqual(1,unlocks);
        var loaded = new AccountProgression(path);
        Assert.True(loaded.HasShopLesson && loaded.ShowHealingNotice);
        Assert.True(loaded.IsUnlocked(GemSpecialType.HealingBomb));
        Assert.False(loaded.IsUnlocked(GemSpecialType.PoisonBomb));
    }

    [Test] public void OlderAccountsThatBypassFirstPlayCanStillUseHealing()
    {
        Seed();
        var old = JsonUtility.FromJson<AccountSave>(File.ReadAllText(path));
        old.bestWave=1;
        File.WriteAllText(path,JsonUtility.ToJson(old));
        var loaded=new AccountProgression(path);
        Assert.False(loaded.NeedsDungeonLesson);
        Assert.False(loaded.HasShopLesson);
        Assert.True(loaded.IsUnlocked(GemSpecialType.HealingBomb));
        Assert.False(loaded.IsUnlocked(GemSpecialType.PoisonBomb));
    }
    [TestCase("bardley", "skeleton")]
    [TestCase("skeleton", "bardley")]
    public void ResetPersistsOnlySelectedLevelAndKeepsEarnedUnlocksAndInventory(string reset,string other)
    {
        Seed(bardley:15,skeleton:15,potions:4,bombs:6);
        Assert.True(Account.RememberLesson(DungeonTutorial.LessonId));
        Assert.That(Account.SetEquipped(ConsumableKind.Bomb,true),Is.True);
        GemMasterySettings.SetReward(GemMasteryShape.CrossShape,GemMasteryReward.ShieldBomb);
        int notifications=0;Account.Unlocked+=_=>notifications++;
        Assert.That(Account.TryResetLevel(reset),Is.True);
        Assert.That(Account.Level(reset),Is.EqualTo(1));Assert.That(Account.Level(other),Is.EqualTo(15));
        Assert.That(Account.TryResetLevel(other),Is.True);
        var loaded=new AccountProgression(path);
        Assert.That(loaded.HighestLevel,Is.EqualTo(1));Assert.That(loaded.Gold,Is.EqualTo(10000),"no refund or fee");
        Assert.That(loaded.Owned(ConsumableKind.HealthPotion),Is.EqualTo(4));Assert.That(loaded.Owned(ConsumableKind.Bomb),Is.EqualTo(6));
        Assert.That(loaded.Equipped(ConsumableKind.Bomb),Is.True);
        foreach(var type in new[]{GemSpecialType.PoisonBomb,GemSpecialType.HealingBomb,GemSpecialType.ShieldBomb})Assert.That(loaded.IsUnlocked(type),Is.True);
        Assert.That(GemMasterySettings.GetReward(GemMasteryShape.CrossShape),Is.EqualTo(GemMasteryReward.ShieldBomb));
        Assert.That(Player(reset).MaximumHealth,Is.EqualTo(reset=="bardley"?80:100));
        for(int level=1;level<15;level++)Assert.That(Account.TryLevelUp(reset),Is.True);
        Assert.That(notifications,Is.Zero,"reset/relevel must not issue already earned unlocks again");
    }
    [Test] public void ResetRejectsInvalidCharactersLevelOneAndActiveRuns()
    {
        Seed(bardley:7);
        Assert.That(Account.TryResetLevel(null),Is.False);Assert.That(Account.TryResetLevel("unknown"),Is.False);
        Assert.That(Account.TryResetLevel("skeleton"),Is.False);
        string run=Account.BeginRun("bardley");string before=File.ReadAllText(path);
        Assert.That(Account.TryResetLevel("bardley"),Is.False);
        Assert.That(Account.Level("bardley"),Is.EqualTo(7));Assert.That(Account.ActiveRun.id,Is.EqualTo(run));
        Assert.That(File.ReadAllText(path),Is.EqualTo(before));
    }
    [Test] public void FailedResetDoesNotPublishOrChangeDiskOrMemory()
    {
        Seed(bardley:7);string before=File.ReadAllText(path);int changed=0;Account.Changed+=()=>changed++;
        using(var locked=new FileStream(path+".tmp",FileMode.Create,FileAccess.ReadWrite,FileShare.None))
        {
            LogAssert.Expect(LogType.Error,new System.Text.RegularExpressions.Regex("Could not save account"));
            Assert.That(Account.TryResetLevel("bardley"),Is.False);
        }
        Assert.That(changed,Is.Zero);Assert.That(Account.Level("bardley"),Is.EqualTo(7));
        Assert.That(File.ReadAllText(path),Is.EqualTo(before));
        Assert.That(Account.TryResetLevel("bardley"),Is.True);Assert.That(changed,Is.EqualTo(1));
    }
    [Test] public void PreviouslyEarnedLowerThresholdUnlocksRemainOwnedOnLoad()
    {
        Seed(bardley:5);
        var save=JsonUtility.FromJson<AccountSave>(File.ReadAllText(path));
        save.unlocked.Add(GemSpecialType.HealingBomb);save.unlocked.Add(GemSpecialType.ShieldBomb);
        File.WriteAllText(path,JsonUtility.ToJson(save));
        var loaded=new AccountProgression(path);
        Assert.That(loaded.IsUnlocked(GemSpecialType.HealingBomb),Is.True);
        Assert.That(loaded.IsUnlocked(GemSpecialType.ShieldBomb),Is.True);
    }
    [TestCase("bardley",1,80,10f,40)]
    [TestCase("bardley",5,110,12.6f,50)]
    [TestCase("bardley",20,230,22.35f,95)]
    [TestCase("skeleton",1,100,11f,45)]
    [TestCase("skeleton",5,140,13.2f,55)]
    [TestCase("skeleton",20,290,21.45f,100)]
    public void PermanentStatsRecalculateFromUnmodifiedAssets(string id,int level,int hp,float damage,int shield)
    {
        Seed(bardley:level,skeleton:level);var player=Player(id);var def=player.Definition;
        int immutableHp=def.BaseMaxHealth;
        Assert.That(player.MaximumHealth,Is.EqualTo(hp)); Assert.That(player.GemDamage,Is.EqualTo(damage).Within(.001f));
        Assert.That(player.MaximumShield,Is.EqualTo(shield)); Assert.That(player.AbilityDamageMultiplier,Is.EqualTo(def.AbilityMultiplierAtLevel(level)));
        player.Initialize(def);Assert.That(player.MaximumHealth,Is.EqualTo(hp));Assert.That(def.BaseMaxHealth,Is.EqualTo(immutableHp));
        Assert.That(Resources.Load<PlayerDefinition>("Players/Player_Bardley").ActiveAbility.EnergyCost,Is.EqualTo(80),"production cost; testing override retired");
    }
    [Test] public void PurchasesEquipmentAndTenOwnedThreeUsesAreAtomicAndIndependent()
    {
        Seed(potions:10,bombs:10);int gold=Account.Gold;
        Assert.That(Account.TryPurchase(ConsumableKind.HealthPotion),Is.True);
        Assert.That(Account.Gold,Is.EqualTo(gold-BalanceV1.Current.potionPrice));
        Assert.That(Account.Owned(ConsumableKind.HealthPotion),Is.EqualTo(11));
        Assert.That(Account.SetEquipped(ConsumableKind.HealthPotion,true),Is.True);
        Assert.That(Account.SetEquipped(ConsumableKind.Bomb,true),Is.True);
        string run=Account.BeginRun("skeleton");
        Assert.That(Account.Charges(run,ConsumableKind.HealthPotion),Is.EqualTo(3));
        for(int i=0;i<3;i++)Assert.That(Account.TrySpendCharge(run,ConsumableKind.Bomb),Is.True);
        Assert.That(Account.Owned(ConsumableKind.Bomb),Is.EqualTo(7));
        Assert.That(Account.Charges(run,ConsumableKind.HealthPotion),Is.EqualTo(3));
        Assert.That(Account.TrySpendCharge(run,ConsumableKind.Bomb),Is.False);
        Assert.That(Account.TrySpendCharge("wrong run",ConsumableKind.HealthPotion),Is.False);
        Assert.That(Account.SetEquipped(ConsumableKind.Bomb,false),Is.False);
        Assert.That(Account.TryPurchase(ConsumableKind.Bomb),Is.False);
        Assert.That(Account.FinalizeRun(run,"Quit"),Is.True);
        run=Account.BeginRun("skeleton");Assert.That(Account.Charges(run,ConsumableKind.Bomb),Is.EqualTo(3));
    }
    [TestCase("Defeat")][TestCase("Retry")][TestCase("Quit to Menu")][TestCase("Victory")]
    public void RewardsCreditExactlyOnceAndPartialWavesNeverCount(string reason)
    {
        string run=Account.BeginRun("bardley");
        for(int wave=1;wave<=10;wave++)Assert.That(Account.RecordWave(run,wave,wave==7,false),Is.True);
        Assert.That(Account.RecordWave(run,10,false,false),Is.False);
        Assert.That(Account.RecordWave(run,12,false,false),Is.False);
        Assert.That(Account.Gold,Is.Zero,"preview must not credit the wallet");
        var preview=Account.PreviewReward(reason);
        Assert.That(preview.progressGold,Is.EqualTo(62));Assert.That(preview.milestoneGold,Is.EqualTo(12));Assert.That(preview.bestGold,Is.EqualTo(20));
        Assert.That(Account.FinalizeRun(run,reason),Is.True);
        Assert.That(Account.Gold,Is.EqualTo(94)); Assert.That(Account.FinalizeRun(run,reason),Is.False);
        Assert.That(new AccountProgression(path).Gold,Is.EqualTo(94));
    }
    [Test] public void InterruptedRunSurvivesUntilExplicitSettlementAndKingFirstClearCannotRepeat()
    {
        string run=Account.BeginRun("skeleton");
        for(int wave=1;wave<=30;wave++)Assert.That(Account.RecordWave(run,wave,new[]{7,12,18,24}.Contains(wave),wave==30),Is.True);
        var preview=Account.PreviewReward("interrupted");
        var reloaded=new AccountProgression(path);Assert.That(reloaded.Gold,Is.Zero);
        Assert.That(reloaded.ActiveRun.id,Is.EqualTo(run));
        Assert.That(reloaded.FinalizeRun(run,"Victory"),Is.True);
        Assert.That(new AccountProgression(path).Gold,Is.EqualTo(preview.Total));
        Assert.That(reloaded.ActiveRun,Is.Null);
        run=reloaded.BeginRun("skeleton");
        for(int wave=1;wave<=30;wave++)Assert.That(reloaded.RecordWave(run,wave,false,wave==30),Is.True);
        Assert.That(reloaded.PreviewReward("repeat").firstClearGold,Is.Zero);
        Assert.That(reloaded.PreviewReward("repeat").bestGold,Is.Zero);
    }
    [Test] public void FailedDiskWriteDoesNotSpendWalletOrInventory()
    {
        Seed(potions:10);Assert.That(Account.SetEquipped(ConsumableKind.HealthPotion,true),Is.True);
        string run=Account.BeginRun("bardley");
        using(var locked=new FileStream(path+".tmp",FileMode.Create,FileAccess.ReadWrite,FileShare.None))
        {
            LogAssert.Expect(LogType.Error,new System.Text.RegularExpressions.Regex("Could not save account"));
            Assert.That(Account.TrySpendCharge(run,ConsumableKind.HealthPotion),Is.False);
        }
        Assert.That(Account.Owned(ConsumableKind.HealthPotion),Is.EqualTo(10));
        Assert.That(Account.Charges(run,ConsumableKind.HealthPotion),Is.EqualTo(3));
        Assert.That(Account.TrySpendCharge(run,ConsumableKind.HealthPotion),Is.True);
    }
    [Test] public void BriefSaveReplacementLockStillSettlesRewardExactlyOnce()
    {
        string run=Account.BeginRun("bardley");
        Assert.That(Account.RecordWave(run,1,false,false),Is.True);
        int reward=Account.PreviewReward("Retry").Total;
        using(var held=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite))
        {
            var unlock=new System.Threading.Thread(()=>{System.Threading.Thread.Sleep(35);held.Dispose();}){IsBackground=true};
            unlock.Start();
            try { Assert.That(Account.FinalizeRun(run,"Retry"),Is.True,Account.LastError); }
            finally { unlock.Join(); }
        }
        Assert.That(Account.Gold,Is.EqualTo(reward));
        Assert.That(Account.FinalizeRun(run,"Retry"),Is.False);
        Assert.That(new AccountProgression(path).Gold,Is.EqualTo(reward));
    }

    [Test, Explicit("Write-through stress test for the desktop editor save path.")]
    public void RepeatedReplaySavesKeepLatestAndPreviousFrames()
    {
        var id = Account.BeginRun("skeleton");
        var checkpoint = new RunCombatSnapshot { plan = new string('x', 100000) };
        int changes = 0;
        Account.Changed += () => changes++;
        for (int turn = 0; turn < 32; turn++)
        {
            var tape = new RunReplayTape();
            checkpoint.sequence++;
            Assert.True(Account.StoreCheckpoint(id, checkpoint), Account.LastError);
            for (int i = 0; i < 16; i++)
            {
                for (int f = 0; f < 12; f++) tape.frames.Add(new RunReplayFrame { delta = 1f / 60f });
                Assert.True(Account.StoreReplayTape(id, tape), $"Turn {turn}, save {i}, {Account.LastError}");
            }
            var latest = JsonUtility.FromJson<AccountSave>(File.ReadAllText(path)).run;
            var previous = JsonUtility.FromJson<AccountSave>(File.ReadAllText(path + ".bak")).run;
            Assert.AreEqual(tape.frames.Count, latest.tape.frames.Count);
            Assert.AreEqual(tape.frames.Count - 12, previous.tape.frames.Count);
            Assert.AreEqual(turn + 1, previous.checkpoint.sequence);
        }
        Assert.AreEqual(32 * 17, changes);
    }

    [Test] public void DeleteSharingReadersCanFinishReadingBothPreviousSaveGenerations()
    {
        if (Application.platform != RuntimePlatform.WindowsEditor)
            Assert.Ignore("Requires Windows delete-sharing semantics.");
        Assert.True(Account.RememberLesson("first-receipt"));
        Assert.True(Account.RememberLesson("second-receipt"));
        string prior = File.ReadAllText(path + ".bak");
        string latest = File.ReadAllText(path);
        int grants = 0;
        Account.Unlocked += _ => grants++;
        const FileShare readers = FileShare.Read | FileShare.Delete;
        using (var a = new StreamReader(new FileStream(path + ".bak", FileMode.Open, FileAccess.Read, readers)))
        using (var b = new StreamReader(new FileStream(path, FileMode.Open, FileAccess.Read, readers)))
        {
            Assert.True(Account.RememberLesson(DungeonTutorial.LessonId), Account.LastError);
            Assert.AreEqual(prior, a.ReadToEnd());
            Assert.AreEqual(latest, b.ReadToEnd());
            Assert.AreEqual(latest, File.ReadAllText(path + ".bak"));
            Assert.True(new AccountProgression(path).HasShopLesson);
        }
        Assert.AreEqual(1, grants);
        Assert.True(Account.IsUnlocked(GemSpecialType.HealingBomb));
    }

    [Test] public void BriefBackupReaderDoesNotDropTheSavedCheckpoint()
    {
        if (Application.platform != RuntimePlatform.WindowsEditor)
            Assert.Ignore("Requires Windows delete-sharing semantics.");
        string run = Account.BeginRun("skeleton");
        Assert.True(Account.RecordWave(run, 1, false, false));
        string before = File.ReadAllText(path);
        int changes = 0;
        Account.Changed += () => changes++;
        using (var reader = new FileStream(path + ".bak", FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            var release = new System.Threading.Thread(() => { System.Threading.Thread.Sleep(65); reader.Dispose(); }) { IsBackground = true };
            release.Start();
            try { Assert.True(Account.RecordWave(run, 2, false, false), Account.LastError); }
            finally { release.Join(); }
        }
        Assert.AreEqual(1, changes);
        Assert.AreEqual(2, new AccountProgression(path).ActiveRun.completedWaves);
        Assert.AreEqual(before, File.ReadAllText(path + ".bak"));
    }

    [Test] public void PersistentBackupLockProtectsBothGenerationsAndDoesNotPublishAnUnlock()
    {
        if (Application.platform != RuntimePlatform.WindowsEditor)
            Assert.Ignore("Requires Windows delete-sharing semantics.");
        Assert.True(Account.RememberLesson("seen-one"));
        Assert.True(Account.RememberLesson("seen-two"));
        string primary = File.ReadAllText(path);
        string prior = File.ReadAllText(path + ".bak");
        int announcements = 0;
        Account.Unlocked += _ => announcements++;
        using (var reader = new FileStream(path + ".bak", FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Could not save account"));
            Assert.False(Account.RememberLesson(DungeonTutorial.LessonId));
            Assert.IsFalse(Account.IsUnlocked(GemSpecialType.HealingBomb));
            Assert.IsFalse(Account.HasShopLesson);
            Assert.AreEqual(0, announcements);
            Assert.AreEqual(primary, File.ReadAllText(path));
            Assert.AreEqual(prior, File.ReadAllText(path + ".bak"));
        }
        Assert.True(Account.RememberLesson(DungeonTutorial.LessonId), Account.LastError);
        Assert.AreEqual(1, announcements);
        Assert.True(new AccountProgression(path).HasShopLesson);
        Assert.AreEqual(primary, File.ReadAllText(path + ".bak"));
    }

    [Test] public void PersistentSaveReplacementLockPreservesWalletAndJournal()
    {
        if(Application.platform!=RuntimePlatform.WindowsEditor && Application.platform!=RuntimePlatform.WindowsPlayer)
            Assert.Ignore("Requires Windows delete-sharing semantics.");
        string run=Account.BeginRun("bardley");
        Assert.That(Account.RecordWave(run,1,false,false),Is.True);
        int reward=Account.PreviewReward("Retry").Total;
        string durable=File.ReadAllText(path);
        using(var held=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite))
        {
            LogAssert.Expect(LogType.Error,new System.Text.RegularExpressions.Regex("Could not save account"));
            Assert.That(Account.FinalizeRun(run,"Retry"),Is.False);
            Assert.That(Account.Gold,Is.Zero);
            Assert.That(Account.ActiveRun.id,Is.EqualTo(run));
            Assert.That(File.ReadAllText(path),Is.EqualTo(durable));
        }
        Assert.That(Account.FinalizeRun(run,"Retry"),Is.True);
        Assert.That(Account.Gold,Is.EqualTo(reward));
        Assert.That(new AccountProgression(path).Gold,Is.EqualTo(reward));
    }

    [Test] public void ShieldGateAndAegisCapDeliverUsefulValueAndReset()
    {
        Seed(bardley:5,skeleton:15);Assert.True(GemMasterySettings.SetReward(GemMasteryShape.CrossShape,GemMasteryReward.ShieldBomb));
        var player=Player("bardley");var runtime=Runtime(player);
        Assert.That(runtime.TryApply(Card("RunUpgrade_AegisReservoir"),5),Is.True);
        Assert.That(player.MaximumShield,Is.EqualTo(70));
        Assert.That(RunUpgradeResolver.ResolveShieldBombShield(33,runtime),Is.EqualTo(43));
        player.GrantShield(999);Assert.That(player.CurrentShield,Is.EqualTo(70));
        int hp=player.CurrentHealth;player.TryTakeDamage(100);
        Assert.That(player.CurrentShield,Is.Zero);Assert.That(player.CurrentHealth,Is.EqualTo(hp),"The shield break gates the whole hit");
        runtime.ResetRun();Assert.That(player.MaximumShield,Is.EqualTo(50));Assert.That(player.MaximumHealth,Is.EqualTo(110));
    }
    [Test] public void CardTradeoffsStackCapsAndEligibilityRespectActualMechanics()
    {
        Seed(bardley:5,skeleton:7);var player=Player("bardley");var runtime=Runtime(player);
        Assert.That(runtime.IsEligible(Card("RunUpgrade_CorrosiveFormula"),player,5),Is.False,"unlocked but unequipped");
        Assert.True(GemMasterySettings.SetReward(GemMasteryShape.LShape,GemMasteryReward.PoisonBomb));
        Assert.That(runtime.IsEligible(Card("RunUpgrade_CorrosiveFormula"),player,5),Is.True);
        Assert.That(runtime.IsEligible(Card("Prototype_ManaSpark"),player,5),Is.True,"production cost supports energy builds");
        var glass=Card("RunUpgrade_GlassCannon");
        Assert.That(runtime.TryApply(glass,5),Is.True);Assert.That(player.MaximumHealth,Is.EqualTo(95));
        Assert.That(runtime.TryApply(glass,5),Is.False);runtime.ResetRun();Assert.That(player.MaximumHealth,Is.EqualTo(110));
    }
    [Test] public void EveryRecipeHasValidMembersAndFitsBudgetAndSlots()
    {
        var spawn=Data<WaveSpawnProfile>("Data/Balance/WaveSpawnProfile_Standard");
        var db=Data<EnemyDatabase>("Data/Enemies/EnemyDatabase_Main");
        Assert.That(spawn.Recipes.Count,Is.GreaterThanOrEqualTo(16));
        foreach(var recipe in spawn.Recipes)
        {
            int eligible=0;
            for(int wave=recipe.minimumWave;wave<=recipe.maximumWave;wave++)
                if(recipe.TryBuild(wave,3,db,new HashSet<EnemyDefinition>(),out var members))
                {
                    eligible++;Assert.That(members.Sum(e=>e.ThreatCost),Is.LessThanOrEqualTo(spawn.ThreatBudget(wave)),recipe.id+" wave "+wave);
                    Assert.That(members.Count,Is.InRange(1,3));
                }
            Assert.That(eligible,Is.GreaterThan(0),recipe.id);
            Assert.That(recipe.TryBuild(recipe.minimumWave-1,3,db,new HashSet<EnemyDefinition>(),out _),Is.False);
        }
    }
    [Test] public void ConstrainedRandomFormationsAndUniqueEscortedMilestonesStayInBudget()
    {
        var spawn=Data<WaveSpawnProfile>("Data/Balance/WaveSpawnProfile_Standard");
        var db=Data<EnemyDatabase>("Data/Enemies/EnemyDatabase_Main");
        var go=new GameObject("Encounter tests");go.SetActive(false);objects.Add(go);var controller=go.AddComponent<WaveController>();
        Set(controller,"waveSpawnProfile",spawn);Set(controller,"enemyDatabase",db);
        for(int seed=1;seed<=100;seed++)
        {
            var seen=new HashSet<EnemyDefinition>();var rng=new System.Random(seed);Set(controller,"encounterRandom",rng);
            for(int wave=1;wave<=30;wave++)
            {
                var plan=spawn.CreatePlan(wave,rng);var leader=spawn.SelectMilestone(wave,rng,seen,out int count);
                if(leader!=null)
                {
                    Assert.That(seen.Add(leader),Is.True);Assert.That(count,Is.InRange(2,3));
                    var categories=new List<EnemyCategory>{leader.Category};while(categories.Count<count)categories.Add(EnemyCategory.Normal);
                    plan=new WaveSpawnPlan(wave,"test milestone",categories);
                }
                Set(controller,"currentWave",wave);Set(controller,"selectedMilestoneLeader",leader);
                typeof(WaveController).GetProperty("CurrentPlan").SetValue(controller,plan);
                var formation=(List<EnemyDefinition>)typeof(WaveController).GetMethod("BuildEncounter",Flags).Invoke(controller,new object[]{plan.EnemyCount});
                var actual=formation.Where(e=>e!=null).ToList();
                Assert.That(actual.Count,Is.InRange(leader!=null?2:1,3),"seed "+seed+" wave "+wave);
                Assert.That(actual.Sum(e=>e.ThreatCost),Is.LessThanOrEqualTo(spawn.ThreatBudget(wave)));
                Assert.That(actual.Count(e=>e.IsBoardDisruptor),Is.LessThanOrEqualTo(2));
                Assert.That(actual.Count(e=>e.IsSupport),Is.LessThanOrEqualTo(1));
                if(leader!=null)Assert.That(actual,Does.Contain(leader));
            }
            Assert.That(seen.Count,Is.EqualTo(5));
        }
    }
    [Test] public void LegacySelectionsMigrateWithoutWritingOrSummingProgress()
    {
        var legacy=new Dictionary<string,int>
        {
            {"DungeonMatcher.GemMastery.v1.LShape",(int)GemMasteryReward.PoisonBomb},
            {"DungeonMatcher.GemMastery.v1.CrossShape",(int)GemMasteryReward.ShieldBomb},
            {"DungeonMatcher.GemMastery.v1.TShape",999}
        };
        var save=new AccountSave();
        typeof(AccountProgression).GetMethod("MigrateLegacySelections",BindingFlags.Static|BindingFlags.NonPublic)
            .Invoke(null,new object[]{save,(Func<string,bool>)legacy.ContainsKey,(Func<string,int>)(key=>legacy[key])});
        Directory.CreateDirectory(Path.GetDirectoryName(path));File.WriteAllText(path,JsonUtility.ToJson(save));
        var migrated=new AccountProgression(path);
        Assert.That(migrated.Level("bardley"),Is.EqualTo(1));Assert.That(migrated.Level("skeleton"),Is.EqualTo(1));
        Assert.That(migrated.IsUnlocked(GemSpecialType.PoisonBomb),Is.True);Assert.That(migrated.IsUnlocked(GemSpecialType.ShieldBomb),Is.True);
        Assert.That(migrated.IsUnlocked(GemSpecialType.HealingBomb),Is.False);Assert.That(migrated.IsUnlocked(GemSpecialType.RowBomb),Is.True);
        Assert.That(legacy.Count,Is.EqualTo(3));Assert.That(legacy["DungeonMatcher.GemMastery.v1.TShape"],Is.EqualTo(999));
    }
    [Test] public void BackupRecoveryPreservesWholeTransactionsAndCorruptOriginals()
    {
        Seed();Assert.That(Account.TryPurchase(ConsumableKind.Bomb),Is.True);
        File.WriteAllText(path,"invalid primary");var recovered=new AccountProgression(path);
        Assert.That(recovered.Gold,Is.EqualTo(10000));Assert.That(recovered.Owned(ConsumableKind.Bomb),Is.Zero);
        File.WriteAllText(path+".bak","invalid backup");Assert.Throws<IOException>(()=>new AccountProgression(path));
        Assert.That(File.ReadAllText(path),Is.EqualTo("invalid primary"));Assert.That(File.ReadAllText(path+".bak"),Is.EqualTo("invalid backup"));
    }
    [Test] public void FailedPurchaseAndLevelUpLeaveWalletAndStatsUnchanged()
    {
        Seed();using(var locked=new FileStream(path+".tmp",FileMode.Create,FileAccess.ReadWrite,FileShare.None))
        {
            LogAssert.Expect(LogType.Error,new System.Text.RegularExpressions.Regex("Could not save account"));
            Assert.That(Account.TryPurchase(ConsumableKind.Bomb),Is.False);
            LogAssert.Expect(LogType.Error,new System.Text.RegularExpressions.Regex("Could not save account"));
            Assert.That(Account.TryLevelUp("bardley"),Is.False);
        }
        Assert.That(Account.Gold,Is.EqualTo(10000));Assert.That(Account.Owned(ConsumableKind.Bomb),Is.Zero);Assert.That(Account.Level("bardley"),Is.EqualTo(1));
    }
    [Test] public void ExistingRoyalDataAndMechanicAssertionsMatchBalanceV1()=>RoyalMilestoneValidation.Run();
    private static void Set(object target,string name,object value)=>target.GetType().GetField(name,Flags).SetValue(target,value);
}

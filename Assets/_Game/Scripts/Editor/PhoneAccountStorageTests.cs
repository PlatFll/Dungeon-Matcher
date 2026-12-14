using System;
using System.IO;
using System.Security.Cryptography;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public sealed class PhoneAccountStorageTests
{
    private string root, legacy, primary;
    private byte[] key;

    [SetUp]
    public void SetUp()
    {
        root = Path.GetFullPath(Path.Combine(".utmp", "PhoneSaveTests", Guid.NewGuid().ToString("N")));
        Directory.CreateDirectory(root);
        legacy = Path.Combine(root, "legacy.json");
        primary = Path.Combine(root, "account-store", "account.dat");
        using var hmac = new HMACSHA256();
        key = hmac.Key;
    }

    private byte[] Sign(byte[] digest, bool create)
    {
        using var hmac = new HMACSHA256(key);
        return hmac.ComputeHash(digest);
    }

    private AccountProgression Open() => AccountProgression.OpenPhoneFixture(root, legacy, Sign);
    private void Seed(int gold) => File.WriteAllText(legacy, JsonUtility.ToJson(new AccountSave { gold = gold }));
    private static AccountSave Live(AccountProgression account) => (AccountSave)typeof(AccountProgression)
        .GetField("state", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(account);

    [TestCase(true)]
    [TestCase(false)]
    public void UpdatedGameStartsFreshOnceAndKeepsThePreviousRun(bool phone)
    {
        // Simulate an upgrade in place, with both old JSON and a signed phone store.
        legacy = Path.Combine(root, "account-v1.json");
        var past = new AccountSave { gold = 600, bestWave = 12, potions = 3, equipPotions = true };
        past.characters.Add(new CharacterProgress { id = "bardley", level = 15 });
        past.seenLessons.Add(DungeonTutorial.LessonId);
        past.seenLessons.Add(AccountProgression.ShopLessonId);
        past.discoveredCards = new System.Collections.Generic.List<string> { "prototype_gem_grinder" };
        File.WriteAllText(legacy, JsonUtility.ToJson(past));
        string desktopRun = new AccountProgression(legacy).BeginRun("bardley");
        Assert.IsNotEmpty(desktopRun);
        Assert.AreEqual(desktopRun, Open().ActiveRun.id);
        string[] original = { legacy, legacy + ".bak", primary, primary + ".bak" };
        var bytes = Array.ConvertAll(original, File.ReadAllBytes);

        AccountProgression Updated() => phone ? AccountProgression.OpenCurrentSlotFixture(root, Sign)
            : AccountProgression.OpenCurrentSlotFixture(root);
        var fresh = Updated();
        Assert.IsTrue(fresh.NeedsDungeonLesson);
        Assert.IsNull(fresh.ActiveRun);
        Assert.IsNull(fresh.LastReward);
        Assert.Zero(fresh.Gold);
        Assert.Zero(fresh.BestWave);
        Assert.AreEqual(1, fresh.HighestLevel);
        Assert.Zero(fresh.Owned(ConsumableKind.HealthPotion));
        Assert.False(fresh.HasDiscoveredCard("prototype_gem_grinder"));
        Assert.False(fresh.IsUnlocked(GemSpecialType.HealingBomb));
        Assert.False(fresh.IsUnlocked(GemSpecialType.PoisonBomb));
        Assert.True(Updated().NeedsDungeonLesson, "An interruption before completion still offers the tutorial");
        Assert.True(fresh.CompleteDungeonLesson());
        var training = Updated();
        Assert.False(training.NeedsDungeonLesson);
        Assert.AreEqual(FirstVisitStep.LevelUp, training.FirstVisit);
        Assert.AreEqual(BalanceV1.Current.UpgradeCost(1), training.Gold);
        Assert.True(training.TryLevelUp("skeleton"));
        Assert.True(Updated().OfferFirstPotion());
        Assert.True(Updated().TryPurchase(ConsumableKind.HealthPotion));
        Assert.True(Updated().RememberLesson(AccountProgression.ShopLessonId));
        string run = Updated().BeginRun("skeleton");
        Assert.IsNotEmpty(run);
        var resumed = Updated();
        Assert.AreEqual(run, resumed.ActiveRun.id);
        Assert.AreEqual(2, resumed.ActiveRun.level);
        Assert.AreEqual(1, resumed.ActiveRun.potionCharges);
        Assert.Zero(resumed.Gold);
        Assert.IsFalse(resumed.NeedsDungeonLesson);
        Assert.AreEqual(FirstVisitStep.None, resumed.FirstVisit);
        for (int i = 0; i < original.Length; i++)
            CollectionAssert.AreEqual(bytes[i], File.ReadAllBytes(original[i]), original[i]);
        Assert.AreEqual(desktopRun, Open().ActiveRun.id);
    }

    [Test] public void NewPhoneSlotNeverFallsBackToThePreviousStore()
    {
        Seed(500);
        Assert.AreEqual(500, Open().Gold);
        Assert.Throws<IOException>(() => AccountProgression.OpenCurrentSlotFixture(root, (_, _) => null));
        var fresh = AccountProgression.OpenCurrentSlotFixture(root, Sign);
        Assert.True(fresh.NeedsDungeonLesson);
        Assert.Zero(fresh.Gold);
        Assert.True(fresh.CompleteDungeonLesson());
        key = new byte[32];
        Assert.Throws<IOException>(() => AccountProgression.OpenCurrentSlotFixture(root, Sign));
        Assert.AreEqual(500, new AccountProgression(legacy).Gold);
    }

    [Test] public void FirstVisitBalancesAndReceiptsSurviveProtectedReloads()
    {
        Seed(0);
        Assert.True(Open().CompleteDungeonLesson());
        var account = Open();
        Assert.AreEqual(FirstVisitStep.LevelUp,account.FirstVisit);
        Assert.AreEqual(BalanceV1.Current.UpgradeCost(1),account.Gold);
        Assert.True(account.TryLevelUp("skeleton"));
        account = Open();
        Assert.Zero(account.Gold);
        Assert.AreEqual(2,account.Level("skeleton"));
        Assert.IsTrue(account.OfferFirstPotion());
        account = Open();
        Assert.AreEqual(SupplyCatalog.Price(ConsumableKind.HealthPotion),account.Gold);
        Assert.False(account.OfferFirstPotion());
        Assert.True(account.TryPurchase(ConsumableKind.HealthPotion));
        account = Open();
        Assert.AreEqual(FirstVisitStep.Farewell,account.FirstVisit);
        Assert.True(account.RememberLesson(AccountProgression.ShopLessonId));
        account = Open();
        Assert.AreEqual(FirstVisitStep.None,account.FirstVisit);
        Assert.True(account.IsUnlocked(GemSpecialType.HealingBomb));
        Assert.AreEqual(1,account.Owned(ConsumableKind.HealthPotion));
        Assert.True(account.Equipped(ConsumableKind.HealthPotion));
        Assert.Zero(account.Gold);
        Assert.IsNotEmpty(account.BeginRun("skeleton"));
        Assert.AreEqual(1,Open().ActiveRun.potionCharges);
    }

    [Test] public void OutOfBandWalletChangeCannotAuthorizeOrSignAPurchase()
    {
        Seed(900);
        var account = Open();
        Assert.That(account.TryPurchase(ConsumableKind.Bomb), Is.True);
        int legitimate = account.Gold;
        var original = File.ReadAllBytes(primary);
        Live(account).gold = legitimate + 200;
        Assert.That(account.TryPurchase(ConsumableKind.HealthPotion), Is.False);
        Assert.That(account.Gold, Is.EqualTo(legitimate));
        Assert.That(account.Owned(ConsumableKind.HealthPotion), Is.Zero);
        CollectionAssert.AreEqual(original, File.ReadAllBytes(primary));
        Assert.That(account.TryPurchase(ConsumableKind.HealthPotion), Is.True);
        Assert.That(Open().Gold, Is.EqualTo(legitimate - SupplyCatalog.Price(ConsumableKind.HealthPotion)));
    }

    [Test] public void UnexpectedRewardsAndUnlocksCannotBecomePermanentThroughSettlement()
    {
        var account = Open();
        string id = account.BeginRun("bardley");
        Assert.That(account.RecordWave(id, 1, false, false), Is.True);
        var original = File.ReadAllBytes(primary);
        Live(account).run.kingCleared = true;
        Live(account).run.completedWaves = int.MaxValue;
        Assert.That(account.FinalizeRun(id, "End run"), Is.False);
        CollectionAssert.AreEqual(original, File.ReadAllBytes(primary));
        Assert.That(account.FinalizeRun(id, "End run"), Is.True);
        Assert.That(account.FinalizeRun(id, "End run"), Is.False);
        Assert.That(Open().BestWave, Is.EqualTo(1));
        Assert.That(account.HasClearedKing, Is.False);
    }

    [Test] public void EachRecordedSupplyRequiresExactlyOneDebitIncludingAfterRestart()
    {
        File.WriteAllText(legacy, JsonUtility.ToJson(new AccountSave { bombs=2, equipBombs=true }));
        var account = Open();
        string id = account.BeginRun("bardley");
        var capture = new RunCombatSnapshot { bombCharges=99, kingCleared=true };
        Assert.That(account.StoreCheckpoint(id, capture), Is.True);
        capture.completedWaves = 88;
        Assert.That(account.ActiveRun.checkpoint.bombCharges, Is.EqualTo(2));
        Assert.That(account.ActiveRun.checkpoint.kingCleared, Is.False);
        Assert.That(account.ActiveRun.checkpoint.completedWaves, Is.Zero);
        var tape = new RunReplayTape();
        var frame = new RunReplayFrame();
        tape.frames.Add(frame);
        frame.actions.Add(new RunRecordedAction { kind=RunActionKind.Bomb });
        Assert.That(account.AcceptRecordedAction(id, tape, null), Is.False);
        Assert.That(account.StoreReplayTape(id, tape), Is.False);
        Assert.That(account.AcceptRecordedAction(id, tape, ConsumableKind.Bomb), Is.True);
        Assert.That(account.AcceptRecordedAction(id, tape, ConsumableKind.Bomb), Is.False);
        Assert.That(account.StoreReplayTape(id, new RunReplayTape()), Is.False);
        account = Open();
        var original = File.ReadAllBytes(primary);
        account.BeginContinuationReplay();
        Assert.That(account.EndContinuationReplay(true), Is.False);
        CollectionAssert.AreEqual(original, File.ReadAllBytes(primary));
        account.BeginContinuationReplay();
        Assert.That(account.TrySpendCharge(id, ConsumableKind.Bomb), Is.True);
        Assert.That(account.EndContinuationReplay(true), Is.True);
        Assert.That(Open().Owned(ConsumableKind.Bomb), Is.EqualTo(1));
    }

    [Test] public void ChangedReplayStateCannotReplaceTheVerifiedAccount()
    {
        Seed(900);
        var account = Open();
        string id = account.BeginRun("bardley");
        Assert.That(account.StoreCheckpoint(id, new RunCombatSnapshot()), Is.True);
        var original = File.ReadAllBytes(primary);
        account.BeginContinuationReplay();
        Live(account).characters.Add(new CharacterProgress { id="bardley", level=99 });
        Assert.That(account.EndContinuationReplay(true), Is.False);
        Assert.That(account.Level("bardley"), Is.EqualTo(1));
        CollectionAssert.AreEqual(original, File.ReadAllBytes(primary));
    }

    [Test] public void FrameSavesPreserveAcceptedInputsAndAllowARejectedCastToBeWithdrawn()
    {
        var account = Open();
        string id = account.BeginRun("bardley");
        Assert.That(account.StoreCheckpoint(id, new RunCombatSnapshot()), Is.True);
        var tape = new RunReplayTape { boardFeelVersion=1 };
        var frame = new RunReplayFrame { delta=0.016667f };
        tape.frames.Add(frame);
        var swap = new RunRecordedAction { kind=RunActionKind.Swap, x=1, targetX=2 };
        frame.actions.Add(swap);
        Assert.That(account.StoreReplayTape(id, tape), Is.False);
        Assert.That(account.AcceptRecordedAction(id, tape, null), Is.True);
        Assert.That(account.AcceptRecordedAction(id, tape, null), Is.False);
        swap.targetX = 3;
        Assert.That(account.StoreReplayTape(id, tape), Is.False);
        swap.targetX = 2;
        var castFrame = new RunReplayFrame();
        tape.frames.Add(castFrame);
        castFrame.actions.Add(new RunRecordedAction { kind=RunActionKind.Ability });
        Assert.That(account.AcceptRecordedAction(id, tape, null), Is.True);
        castFrame.actions.Clear();
        Assert.That(account.StoreReplayTape(id, tape), Is.False);
        Assert.That(account.StoreReplayTape(id, tape, true), Is.True);
        Assert.That(account.StoreReplayTape(id, tape), Is.True);
        Assert.That(Open().ActiveRun.tape.frames[0].actions[0].targetX, Is.EqualTo(2));
    }

    [Test] public void MigrationPreservesWalletAndImportsOnlyOnce()
    {
        Seed(900);
        byte[] original = File.ReadAllBytes(legacy);
        var account = Open();
        CollectionAssert.AreEqual(original, File.ReadAllBytes(legacy));
        CollectionAssert.AreEqual(File.ReadAllBytes(primary), File.ReadAllBytes(primary + ".bak"));
        Assert.That(account.TryPurchase(ConsumableKind.HealthPotion), Is.True);
        Seed(0);
        var next = Open();
        Assert.That(next.Gold, Is.EqualTo(900 - SupplyCatalog.Price(ConsumableKind.HealthPotion)));
        Assert.That(next.Owned(ConsumableKind.HealthPotion), Is.EqualTo(1));
    }

    [Test] public void DamagedSignedPrimaryRecoversLastCompleteTransaction()
    {
        Seed(900);
        var account = Open();
        Assert.That(account.TryPurchase(ConsumableKind.HealthPotion), Is.True);
        byte[] backup = File.ReadAllBytes(primary + ".bak");
        var damaged = File.ReadAllBytes(primary);
        damaged[damaged.Length - 3] ^= 1;
        File.WriteAllBytes(primary, damaged);
        var recovered = Open();
        Assert.That(recovered.Gold, Is.EqualTo(900));
        Assert.That(recovered.Owned(ConsumableKind.HealthPotion), Is.Zero);
        Assert.That(recovered.TryPurchase(ConsumableKind.Bomb), Is.True);
        CollectionAssert.AreEqual(backup, File.ReadAllBytes(primary + ".bak"));
        Assert.That(Open().Owned(ConsumableKind.Bomb), Is.EqualTo(1));
    }

    [TestCase(true)]
    [TestCase(false)]
    public void EnrolledAccountCannotReimportLegacyWhenProtectedCopiesAreUnavailable(bool missing)
    {
        Seed(900); Open();
        foreach (string path in new[] { primary, primary + ".bak" })
        {
            if (missing) File.Delete(path);
            else File.WriteAllText(path, File.ReadAllText(legacy));
        }
        Assert.Throws<IOException>(() => Open());
        if (!missing) Assert.That(File.ReadAllText(primary), Is.EqualTo(File.ReadAllText(legacy)));
    }

    [Test] public void AnotherSigningKeyCannotOpenEitherCopy()
    {
        Open();
        var saved = File.ReadAllBytes(primary);
        key[0] ^= 1;
        Assert.Throws<IOException>(() => Open());
        CollectionAssert.AreEqual(saved, File.ReadAllBytes(primary));
    }

    [Test] public void InterruptedEnrollmentCanRetryFromTheOriginalBackup()
    {
        Seed(260); File.Move(legacy, legacy + ".bak");
        File.WriteAllText(legacy, "unreadable");
        Assert.Throws<IOException>(() => AccountProgression.OpenPhoneFixture(root, legacy,
            (digest, create) => throw new IOException("test key temporarily unavailable")));
        Assert.That(Directory.Exists(Path.GetDirectoryName(primary)), Is.False);
        Assert.That(Open().Gold, Is.EqualTo(260));
        Assert.That(File.ReadAllText(legacy), Is.EqualTo("unreadable"));
    }

    [Test] public void SigningFailureCannotSpendStockOrPublishANewWallet()
    {
        Seed(900);
        bool available = true;
        var account = AccountProgression.OpenPhoneFixture(root, legacy,
            (digest, create) => available ? Sign(digest, create) : throw new IOException("test key unavailable"));
        byte[] previous = File.ReadAllBytes(primary);
        available = false;
        LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Could not save account"));
        Assert.That(account.TryPurchase(ConsumableKind.HealthPotion), Is.False);
        Assert.That(account.Gold, Is.EqualTo(900));
        Assert.That(account.Owned(ConsumableKind.HealthPotion), Is.Zero);
        CollectionAssert.AreEqual(previous, File.ReadAllBytes(primary));
        available = true;
        Assert.That(account.TryPurchase(ConsumableKind.HealthPotion), Is.True);
        Assert.That(Open().Owned(ConsumableKind.HealthPotion), Is.EqualTo(1));
    }
}

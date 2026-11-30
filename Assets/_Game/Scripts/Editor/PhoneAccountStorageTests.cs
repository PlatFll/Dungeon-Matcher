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

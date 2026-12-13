using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

// A completed directory rename is the enrollment receipt for this save slot.
internal sealed class PhoneAccountStorage
{
    internal const int MaxFileBytes = 64 * 1024 * 1024;
    private static readonly byte[] Magic = Encoding.ASCII.GetBytes("DMSAVE01");
    private const int TagBytes = 32;
    private readonly string directory;
    private readonly Func<byte[], bool, byte[]> signDigest;
    internal string Primary => Path.Combine(directory, "account.dat");

    internal bool Enrolled
    {
        get
        {
            try { File.GetAttributes(directory); return true; }
            catch (DirectoryNotFoundException) { return false; }
            catch (FileNotFoundException) { return false; }
        }
    }

    internal PhoneAccountStorage(string root, Func<byte[], bool, byte[]> signer)
    {
        directory = Path.Combine(root, "account-store");
        signDigest = signer;
    }

    internal static PhoneAccountStorage ForCurrentSlot(string root, Func<byte[], bool, byte[]> signer) =>
        new PhoneAccountStorage(Path.Combine(root, AccountProgression.SaveSlot), signer);

    internal void Enroll(string json)
    {
        // An interruption before publication can retry from the untouched old files.
        // After publication even two missing/unreadable copies must never re-import a wallet.
        string staging = directory + ".pending";
        Directory.CreateDirectory(staging);
        string primary = Path.Combine(staging, "account.dat");
        Write(primary, json, true);
        using (var input = File.OpenRead(primary))
        using (var backup = new FileStream(primary + ".bak", FileMode.Create, FileAccess.Write, FileShare.None))
        {
            input.CopyTo(backup);
            backup.Flush(true);
        }
        // A scanner can briefly hold one of the newly flushed files. Retry only
        // the rename while the complete staging directory is still unpublished.
        for (int attempt = 0; ; attempt++)
        {
            try { Directory.Move(staging, directory); return; }
            catch (IOException) when (attempt < 3 && Directory.Exists(staging) && !Enrolled)
            { System.Threading.Thread.Sleep(25 << attempt); }
        }
    }

    internal void Write(string path, string json, bool enrolling)
    {
        byte[] payload = Encoding.UTF8.GetBytes(json);
        if (payload.Length > MaxFileBytes - Magic.Length - TagBytes) throw new IOException("Account exceeds the local save limit.");
        byte[] tag = Tag(payload, enrolling);
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.None);
        stream.Write(Magic, 0, Magic.Length);
        stream.Write(tag, 0, tag.Length);
        stream.Write(payload, 0, payload.Length);
        stream.Flush(true);
    }

    internal string Read(FileStream stream)
    {
        if (stream.Length <= Magic.Length + TagBytes || stream.Length > MaxFileBytes) return null;
        using var reader = new BinaryReader(stream, Encoding.UTF8, true);
        foreach (byte expected in Magic)
            if (reader.ReadByte() != expected) return null;
        var stored = reader.ReadBytes(TagBytes);
        int length = (int)(stream.Length - stream.Position);
        var payload = reader.ReadBytes(length);
        if (stored.Length != TagBytes || payload.Length != length) return null;
        var calculated = Tag(payload, false);
        return CryptographicOperations.FixedTimeEquals(stored, calculated) ? Encoding.UTF8.GetString(payload) : null;
    }

    private byte[] Tag(byte[] payload, bool createKey)
    {
        // Send a fixed-size digest across the native boundary even for a long combat journal.
        using var sha = SHA256.Create();
        byte[] result = signDigest(sha.ComputeHash(payload), createKey);
        if (result == null || result.Length != TagBytes) throw new IOException("Device save key is unavailable.");
        return result;
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    internal static PhoneAccountStorage ForDevice()
    {
        try
        {
            using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            using var activity = unity.GetStatic<AndroidJavaObject>("currentActivity");
            using var folder = activity.Call<AndroidJavaObject>("getNoBackupFilesDir");
            return ForCurrentSlot(folder.Call<string>("getAbsolutePath"), AndroidTag);
        }
        catch (AndroidJavaException error) { throw new IOException("Private Android storage unavailable.", error); }
    }

    private static byte[] AndroidTag(byte[] digest, bool createKey)
    {
        try
        {
            using var signer = new AndroidJavaClass("com.dungeonmatcher.storage.AccountSigner");
            return Convert.FromBase64String(signer.CallStatic<string>("sign", Convert.ToBase64String(digest), createKey));
        }
        catch (AndroidJavaException error) { throw new IOException("Android save key unavailable.", error); }
    }
#elif UNITY_IOS && !UNITY_EDITOR
    [System.Runtime.InteropServices.DllImport("__Internal")]
    private static extern int DMAccountTag(byte[] digest, int createKey, [System.Runtime.InteropServices.Out] byte[] tag);

    internal static PhoneAccountStorage ForDevice()
    {
        string root = Path.GetFullPath(Path.Combine(Application.persistentDataPath, "..", "Library", "Application Support", "DungeonMatcherLocal"));
        Directory.CreateDirectory(root);
        UnityEngine.iOS.Device.SetNoBackupFlag(root);
        return ForCurrentSlot(root, (digest, createKey) =>
        {
            byte[] tag = new byte[TagBytes];
            if (DMAccountTag(digest, createKey ? 1 : 0, tag) != 0) throw new IOException("iOS save key unavailable.");
            return tag;
        });
    }
#endif
}

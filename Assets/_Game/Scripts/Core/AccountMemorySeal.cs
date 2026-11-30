using System;
using System.Security.Cryptography;
using System.Text;

// A per-session witness for phone account transactions. The device key stays
// reserved for disk writes. Checks run at account and reward boundaries.
internal sealed class AccountMemorySeal : IDisposable
{
    private readonly HMACSHA256 mac = new HMACSHA256();
    private string accepted;
    private byte[] tag;

    internal AccountMemorySeal(string json) => Accept(json);

    internal void Accept(string json)
    {
        tag = mac.ComputeHash(Encoding.UTF8.GetBytes(json));
        accepted = json;
    }

    internal bool Matches(string json) =>
        json != null && tag != null &&
        CryptographicOperations.FixedTimeEquals(tag, mac.ComputeHash(Encoding.UTF8.GetBytes(json)));

    internal string VerifiedCopy() => Matches(accepted) ? accepted : null;
    public void Dispose() => mac.Dispose();
}

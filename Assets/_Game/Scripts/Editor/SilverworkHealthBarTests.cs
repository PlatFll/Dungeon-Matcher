using NUnit.Framework;
using UnityEngine;

public sealed class SilverworkHealthBarTests
{
    [TestCase("Player", null)]
    [TestCase("Normal", EnemyCategory.Normal)]
    [TestCase("Special", EnemyCategory.Special)]
    [TestCase("Miniboss", EnemyCategory.Miniboss)]
    [TestCase("Boss", EnemyCategory.Boss)]
    public void ZoneStylesKeepTheRankArtAtBothSizes(string rank, EnemyCategory? category)
    {
        var baseline = Resources.Load<ModularHealthBarStyle>("UI/Finalized/Health/" + rank);
        Assert.IsNotNull(baseline, rank);
        var zones = Resources.LoadAll<ZoneDefinition>("Zones");
        Assert.IsNotEmpty(zones);
        foreach (var zone in zones)
        {
            var standard = zone.theme?.HealthStyle(category) ?? baseline;
            var compact = standard.CompactVariant;
            Assert.IsNotNull(compact, zone.name + " / " + rank);
            Assert.AreSame(baseline.Badge, standard.Badge);
            Assert.AreSame(standard.Badge, compact.Badge);
            Assert.AreSame(standard.FillStrip, compact.FillStrip);
            Assert.AreSame(standard.EmptyTrack, compact.EmptyTrack);
            VerifyFrame(standard, rank, "Standard", 29);
            VerifyFrame(compact, rank, "Compact", 14);
        }
    }

    private static void VerifyFrame(ModularHealthBarStyle style, string rank, string size, int capWidth)
    {
        string prefix = $"Silverwork-{size}-{rank}-";
        Assert.AreEqual(prefix + "Start", style.StartPiece.name);
        Assert.AreEqual(prefix + "Middle", style.MiddlePiece.name);
        Assert.AreEqual(prefix + "End", style.EndPiece.name);
        Assert.AreEqual(new Vector2(capWidth, 24), style.StartPiece.rect.size);
        Assert.AreEqual(style.StartPiece.rect.size, style.EndPiece.rect.size);
        Assert.AreEqual(new Vector2(1, 24), style.MiddlePiece.rect.size);
        Assert.AreEqual(FilterMode.Point, style.StartPiece.texture.filterMode);
    }
}

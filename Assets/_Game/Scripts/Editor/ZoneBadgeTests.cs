using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

public sealed partial class ForestFoundationPlayTests
{
    [UnityTest] public IEnumerator ZoneBadgesDungeon() => CheckZoneBadges("dungeon");
    [UnityTest] public IEnumerator ZoneBadgesForest() => CheckZoneBadges("magical-forest");
    [UnityTest] public IEnumerator ZoneBadgesMine() => CheckZoneBadges("ironvein-excavation");
    [UnityTest] public IEnumerator ZoneBadgesFrost() => CheckZoneBadges("frostwake-peaks");
    [UnityTest] public IEnumerator ZoneBadgesCourt() => CheckZoneBadges("drowned-court");

    private IEnumerator CheckZoneBadges(string zoneId)
    {
        RunLaunchOptions.StartingZone = zoneId;
        SceneManager.LoadScene("Game");
        yield return Until(() => Run?.Zone?.Definition?.zoneId == zoneId && Object.FindFirstObjectByType<ZoneTitleCard>()?.GetComponent<CanvasGroup>().alpha > .3f, "zone title");
        var zone = Run.Zone.Definition;
        Assert.AreEqual(zoneId, zone.zoneId);
        Assert.AreEqual(zone.displayName, GameObject.Find("Location").GetComponent<TMP_Text>().text);
        Assert.IsEmpty(Run.Waves.ActiveEnemies, "title precedes the first spawn");
        var arrivals = new List<int>();
        Run.Waves.EnemySpawned += enemy => arrivals.Add(Run.Waves.ContinuationSlot(enemy));
        yield return Stable();
        CollectionAssert.AreEqual(WaveController.EntranceOrder(Run.Waves.EncounterSeed, Run.Waves.CurrentWave, arrivals.Count), arrivals);
        Assert.That(Run.Waves.ActiveEnemies.Select(enemy => enemy.PersistentId), Is.Ordered.Ascending);
        CollectionAssert.AreEqual(Run.Waves.OriginalEncounterDefinitions, Run.Waves.ActiveEnemies.Select(actor => actor.Definition));

        yield return Until(() => Run.Waves.ActiveEnemies.All(e => e.GetComponent<EnemyLifecycleVFX>()?.IsSpawning != true), "visible formation");
        var plaque = Object.FindFirstObjectByType<WaveTrackerUI>().GetComponent<RectTransform>();
        var gem = plaque.Find("ZoneBadges/EmpoweredGem").GetComponent<Button>();
        var effect = plaque.Find("ZoneBadges/ZoneEffect").GetComponent<Button>();
        Assert.IsFalse(GameplayPixelLayoutController.ScreenRect(gem.GetComponent<RectTransform>()).Overlaps(
            GameplayPixelLayoutController.ScreenRect(effect.GetComponent<RectTransform>())));
        var plaqueBounds = GameplayPixelLayoutController.ScreenRect(plaque);
        var skullBottom = plaqueBounds.yMin + plaqueBounds.height * (9f / 99f);
        var arrowBounds = GameplayPixelLayoutController.ScreenRect((RectTransform)gem.transform.Find("UpArrow"));
        var effectBounds = GameplayPixelLayoutController.ScreenRect((RectTransform)effect.transform.Find("EffectIcon"));
        float pixel = effectBounds.width / 24f;
        Assert.That((effectBounds.xMin - arrowBounds.xMax) / pixel, Is.InRange(1f, 3f),
            "The two icons should read as a pair");
        Assert.That((skullBottom - effectBounds.yMax) / pixel, Is.InRange(0f, 4f),
            "The pair should sit directly below the visible plaque ornament");
        Assert.AreSame(Run.Board.GetSpecialBombSourceIcon(zone.affiliatedGem), gem.transform.Find("Gem").GetComponent<Image>().sprite);
        Assert.IsNotNull(gem.transform.Find("UpArrow").GetComponent<Image>().sprite);
        Assert.IsNotNull(effect.transform.Find("EffectIcon").GetComponent<Image>().sprite);
        Assert.AreEqual(zoneId, effect.transform.Find("EffectIcon").GetComponent<Image>().sprite.name);
        if (zoneId == "dungeon") Assert.AreEqual(GemType.Ruby, zone.affiliatedGem);
        foreach (GemType color in System.Enum.GetValues(typeof(GemType)))
            Assert.That(Run.Zone.EligibleDamageMultiplier(new BoardClearContext(color, 3, 0, BoardClearSource.Match)),
                Is.EqualTo(color == zone.affiliatedGem ? 1.15f : 1f));
        string output = Path.GetFullPath(".utmp/ZoneBadges");
        Directory.CreateDirectory(output);
        ScreenCapture.CaptureScreenshot(Path.Combine(output, zoneId + ".png"));
        yield return null; yield return null;
        foreach (var badge in new[] { gem, effect })
        {
            var painted = badge.GetComponentsInChildren<Image>().Where(i => i.enabled && i.color.a > 0f);
            CollectionAssert.AreEquivalent(badge == gem ? new[] { "Gem", "UpArrow" } : new[] { "EffectIcon" },
                painted.Select(i => i.name));
            var bounds = GameplayPixelLayoutController.ScreenRect((RectTransform)badge.transform);
            // Tap the empty corner outside the art to exercise the full touch area.
            var pointer = new PointerEventData(EventSystem.current) { position = bounds.min + Vector2.one * 2 };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Assert.AreSame(badge, hits.FirstOrDefault().gameObject?.GetComponentInParent<Button>(), badge.name);
            ExecuteEvents.Execute(badge.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            var body = GameObject.Find("ZoneDetailText").GetComponent<TMP_Text>();
            Assert.AreEqual(badge == gem ? ZoneHudBadges.EmpowermentText(Run.Zone) : zone.effectDescription, body.text);
            Assert.AreEqual(0, Time.timeScale);
            Assert.IsTrue(Run.Board.IsExternalInputBlocked);
            yield return null;
            if (zoneId == "drowned-court") ScreenCapture.CaptureScreenshot(Path.Combine(output, zoneId + "-" + badge.name + ".png"));
            yield return null; yield return null;
            ExecuteEvents.Execute(GameObject.Find("CloseZoneDetail"), pointer, ExecuteEvents.pointerClickHandler);
            Assert.AreEqual(1, Time.timeScale);
            Assert.IsFalse(Run.Board.IsExternalInputBlocked);
            yield return null;
        }
    }

    [Test] public void WaveEntrancesVaryWithoutMovingFormationSlots()
    {
        var openings = new HashSet<int>();
        for (int wave = 1; wave <= 24; wave++)
        {
            var order = WaveController.EntranceOrder(781, wave, 3);
            CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, order);
            CollectionAssert.AreEqual(order, WaveController.EntranceOrder(781, wave, 3));
            openings.Add(order[0]);
        }
        CollectionAssert.AreEquivalent(new[] { 0, 1, 2 }, openings);
        CollectionAssert.AreEqual(new[] { 0 }, WaveController.EntranceOrder(15, 1, 1));
    }
}

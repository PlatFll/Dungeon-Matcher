using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class UpgradePickPresentationTests
{
    private static string Output => Environment.GetEnvironmentVariable("DUNGEON_MATCHER_UPGRADE_CAPTURE_DIR")
        ?? "Docs/Validation/UpgradeCardPick";
    private static readonly string[] Zones = { "dungeon", "magical-forest", "ironvein-excavation", "frostwake-peaks", "drowned-court" };

    [Test]
    public void EveryCatalogPortraitIsUniqueNativeArtwork()
    {
        var catalog = Resources.Load<RunUpgradeCatalog>("RunUpgrades/PrototypeRunUpgradeCatalog");
        var art = new HashSet<Sprite>();
        foreach (var card in catalog.Upgrades)
        {
            Assert.That(card.Artwork, Is.Not.Null, card.UpgradeId);
            Assert.That(art.Add(card.Artwork), Is.True, card.UpgradeId);
            Assert.That(card.Artwork.name, Is.EqualTo("CardArt_" + card.UpgradeId));
            Assert.That(card.Artwork.rect.size, Is.EqualTo(new Vector2(64, 64)));
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(card.Artwork));
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.mipmapEnabled, Is.False);
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
        }
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        GlobalMenuPixelRoot.ValidationSafeArea = GameplayPixelLayoutController.ValidationSafeArea = null;
        RunLaunchOptions.ClearDevelopmentLaunch();
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    [UnityTest]
    public IEnumerator PickThroughTheGameCanvasInEveryZone()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        Time.timeScale = 1f;
        Directory.CreateDirectory(Output);
        using (CharacterSelectionSettings.UseTemporarySelection("bardley"))
        for (int z = 0; z < Zones.Length; z++)
        {
            var size = new[] { new Vector2Int(1080,1920), new Vector2Int(360,640), new Vector2Int(720,1280),
                new Vector2Int(1080,2400), new Vector2Int(1080,1920) }[z];
            GameplayPixelLayoutTests.SetGameViewSize(size);
            yield return Until(() => UnityEngine.Device.Screen.width == size.x && UnityEngine.Device.Screen.height == size.y, "Game view size");
            Rect? cutout = z == 3 ? new Rect(30, 105, size.x-60, size.y-225) : (Rect?)null;
            GlobalMenuPixelRoot.ValidationSafeArea = GameplayPixelLayoutController.ValidationSafeArea = cutout;
            var profile = Path.GetFullPath(".utmp/UpgradePick/" + Guid.NewGuid() + ".json");
            Directory.CreateDirectory(Path.GetDirectoryName(profile));
            using (AccountProgression.UseDisposableProfile(profile))
            {
                RunLaunchOptions.StartingZone = Zones[z];
                yield return SceneManager.LoadSceneAsync("Game");
                yield return Until(GameplayPixelLayoutTests.BattleHudReady,
                    $"encounter in {Zones[z]}, starting time scale {Time.timeScale}");
                var run = RunSession.Current;
                Assert.That(run.Zone.Definition.zoneId, Is.EqualTo(Zones[z]));
                var ui = Object.FindFirstObjectByType<UpgradeChoiceUI>();
                var catalog = RunUpgradeRuntime.Current.Catalog.Upgrades;
                if (z == 0 && Application.platform == RuntimePlatform.WindowsEditor)
                {
                    int accepted = 0;
                    var singleton = new[] { catalog.Single(c => c.UpgradeId == "emergency_plating") };
                    var saveError = new System.Text.RegularExpressions.Regex("Could not save account");
                    using (new FileStream(profile, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        LogAssert.Expect(LogType.Error, saveError);
                        Assert.That(ui.Show(singleton, _ => { accepted++; return true; }), Is.True);
                        LogAssert.Expect(LogType.Error, saveError);
                        VisibleRows().Single().GetComponent<Button>().onClick.Invoke();
                        Assert.That(accepted, Is.Zero);
                        Assert.That(GameObject.Find("RetryNotice"), Is.Not.Null);
                    }
                    VisibleRows().Single().GetComponent<Button>().onClick.Invoke();
                    Assert.That(accepted, Is.EqualTo(1));
                    Assert.That(ui.IsOpen, Is.False);
                }
                if (z == 0 || z == 1)
                {
                    var ids = z == 0 ? new[] { "prototype_thicker_hide","glass_cannon","sour_note" }
                        : new[] { "chromatic_conductor","developing_fluid","long_exposure" };
                    var examples = ids.Select(id => catalog.Single(c => c.UpgradeId == id)).ToArray();
                    Assert.That(ui.Show(examples, _ => false), Is.True);
                    yield return null; yield return null;
                    CheckRows(examples);
                    yield return Screenshot(z == 0 ? "tier-silver-blue-amethyst" : "tier-emerald-and-long-text");
                    Click(VisibleRows()[0]); // A denied transaction stays open and exposes retry feedback.
                    Assert.That(ui.IsOpen, Is.True);
                    Assert.That(GameObject.Find("RetryNotice"), Is.Not.Null);
                    ui.Hide();
                }
                if (z == 1)
                {
                    bool motion = PresentationPreferences.ReducedMotion;
                    bool muted = AudioPreferences.SfxMuted;
                    try
                    {
                        PresentationPreferences.SetReducedMotion(true);
                        AudioPreferences.SetSfxMuted(true);
                        var layoutFailures = new List<string>();
                        for (int i = 0; i < catalog.Count; i += 3)
                        {
                            var batch = catalog.Skip(i).Take(3).ToArray();
                            Assert.That(ui.Show(batch, _ => false), Is.True);
                            yield return null; yield return null;
                            try { CheckRows(batch); }
                            catch (AssertionException error) { layoutFailures.Add(error.Message); }
                            foreach (var row in VisibleRows())
                                Assert.That(row.transform.Find("EdgeGlint").GetComponent<Image>().enabled, Is.False);
                        }
                        Assert.That(layoutFailures, Is.Empty, string.Join("\n", layoutFailures));
                        ui.Hide();
                    }
                    finally
                    {
                        PresentationPreferences.SetReducedMotion(motion);
                        AudioPreferences.SetSfxMuted(muted);
                    }
                }
                // Seed only the diagnostic threshold and encounter finish. The production
                // coordinator banks it, persists the real random offer and locks the board.
                run.Resonance.State.charge = 11;
                foreach (var enemy in run.Waves.ActiveEnemies.ToArray()) enemy.ResolveDirectDamage(99999);
                yield return Until(() => ui.IsOpen, "settled Resonance draft");
                Assert.That(run.Board.IsExternalInputBlocked, Is.True);
                Assert.That(run.Continuation.SaveNow(), Is.True);
                string[] offer = AccountProgression.Current.ActiveRun.checkpoint.draft.ToArray();
                Assert.That(offer.Length, Is.EqualTo(3));
                var expected = offer.Select(id => catalog.Single(c => c.UpgradeId == id)).ToArray();
                yield return null; yield return null;
                CheckRows(expected);
                yield return Screenshot(Zones[z] + "-" + size.x + "x" + size.y);
                var controls = run.GetComponent<RunControlsUI>();
                if (z == 0)
                {
                    Click(controls.SettingsButton.gameObject);
                    Assert.That(controls.IsModalOpen && Time.timeScale == 0, Is.True);
                    controls.Close();
                    CheckRows(expected);
                }
                var first = VisibleRows()[0];
                Click(first); first.GetComponent<Button>().onClick.Invoke();
                Assert.That(RunUpgradeRuntime.Current.GetStackCount(offer[0]), Is.EqualTo(1));
                Assert.That(ui.IsOpen, Is.False);
                if (expected[0].MaxStacks > 1)
                {
                    Assert.IsTrue(ui.Show(expected, _ => false));
                    yield return null; yield return null;
                    CheckRows(expected);
                    Assert.That(VisibleRows()[0].transform.Find("Rarity").GetComponent<TMP_Text>().text, Does.EndWith("x1 > x2"));
                    ui.Hide();
                }
                run.ExitTo("MainMenu"); yield return null;
            }
        }
        yield return new ExitPlayMode();
    }

    private static UpgradeCardView[] VisibleRows() => Object.FindObjectsByType<UpgradeCardView>(FindObjectsSortMode.None)
        .OrderByDescending(row => row.transform.position.y).ToArray();

    private static void CheckRows(RunUpgradeDefinition[] expected)
    {
        Canvas.ForceUpdateCanvases();
        var rows = VisibleRows();
        Assert.That(rows.Length, Is.EqualTo(expected.Length));
        var safe = GlobalMenuPixelRoot.ValidationSafeArea ?? UnityEngine.Device.Screen.safeArea;
        for (int i = 0; i < rows.Length; i++)
        {
            var row = rows[i].transform;
            Assert.That(row.Find("Artwork").GetComponent<Image>().sprite, Is.EqualTo(expected[i].Artwork));
            string suffix = ((RectTransform)row).rect.height > UpgradeCardView.CardHeight ? "Tall" : "";
            Assert.That(row.GetComponent<Image>().sprite.name, Is.EqualTo(expected[i].Rarity + suffix));
            Assert.That(row.Find("Title").GetComponent<TMP_Text>().text, Is.EqualTo(expected[i].DisplayTitle));
            Assert.That(row.Find("Description").GetComponent<TMP_Text>().text, Is.EqualTo(expected[i].Description));
            var tier = row.Find("Rarity").GetComponent<TMP_Text>();
            Assert.That(tier.text, Does.StartWith(expected[i].Rarity.ToString().ToUpperInvariant()));
            var title = row.Find("Title").GetComponent<TMP_Text>();
            Assert.That(GameplayPixelLayoutController.ScreenRect(title.rectTransform).xMax,
                Is.LessThan(GameplayPixelLayoutController.ScreenRect(tier.rectTransform).xMin));
            foreach (var label in row.GetComponentsInChildren<TMP_Text>())
            {
                label.ForceMeshUpdate();
                Assert.That(label.isTextOverflowing, Is.False, $"{expected[i].UpgradeId} {label.name}, {label.fontSize}pt, {label.textInfo.lineCount} lines, {label.textBounds.size} in {label.rectTransform.rect.size}");
                Assert.That(label.textBounds.size.y, Is.LessThanOrEqualTo(label.rectTransform.rect.height+1), label.text);
            }
            var bounds = GameplayPixelLayoutController.ScreenRect((RectTransform)row);
            Assert.That(safe.Contains(bounds.min) && safe.Contains(bounds.max), Is.True);
        }
        Assert.That(GameObject.Find("RefineBoard"), Is.Null);
        foreach (var name in new[] { "UpgradeHeading", "UpgradeHeadingSecondLine" })
        {
            var heading = GameObject.Find(name).GetComponent<TMP_Text>();
            heading.ForceMeshUpdate();
            Assert.That(heading.isTextOverflowing, Is.False, heading.text);
        }
    }

    private static void Click(UpgradeCardView row) => Click(row.gameObject);

    private static void Click(GameObject button)
    {
        var data = new PointerEventData(EventSystem.current)
        {
            position = GameplayPixelLayoutController.ScreenRect((RectTransform)button.transform).center,
            button = PointerEventData.InputButton.Left
        };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, hits);
        Assert.That(hits.Count, Is.Positive);
        var target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject);
        Assert.That(target, Is.EqualTo(button));
        ExecuteEvents.Execute(target,data,ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(target,data,ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(target,data,ExecuteEvents.pointerClickHandler);
    }

    private static IEnumerator Screenshot(string name)
    {
        var path = Path.GetFullPath(Output + "/" + name + ".png");
        if (name.StartsWith("tier-", StringComparison.Ordinal))
        {
            var crops = VisibleRows().Select(row =>
            {
                var bounds = GameplayPixelLayoutController.ScreenRect((RectTransform)row.transform);
                return string.Join(",", Mathf.RoundToInt(bounds.xMin), Mathf.RoundToInt(Screen.height - bounds.yMax),
                    Mathf.RoundToInt(bounds.width), Mathf.RoundToInt(bounds.height));
            });
            File.WriteAllLines(".utmp/UpgradePick/" + name + "-crops.csv", crops);
        }
        if (File.Exists(path)) File.Delete(path);
        ScreenCapture.CaptureScreenshot(path);
        yield return Until(() => File.Exists(path), name);
    }

    private static IEnumerator Until(Func<bool> ready, string context)
    {
        float end = Time.realtimeSinceStartup + 55;
        while (!ready())
        {
            if (Time.realtimeSinceStartup >= end)
            {
                var run = RunSession.Current;
                Assert.Fail($"{context}: {SceneManager.GetActiveScene().name}, scale {Time.timeScale}, " +
                    $"wave {run?.Waves?.CurrentWave} active {run?.Waves?.IsWaveActive}, initial {run?.InitialStateReady}, " +
                    $"busy {run?.Board?.IsBusy}, modal {Object.FindFirstObjectByType<RunControlsUI>()?.IsModalOpen}, " +
                    $"saved {run?.Continuation?.CanCapture}, save error {run?.NeedsSaveRetry}, restoring {run?.Continuation?.IsRestoring}, " +
                    $"tutorial {DungeonTutorial.Current != null}, focused {Application.isFocused}");
            }
            yield return null;
        }
    }
}

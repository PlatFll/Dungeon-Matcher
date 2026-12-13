using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Real scene renders. Panel dimensions follow the documented devices.
/// Insets are synthetic stress cases, not claims about a particular handset's OS bars.</summary>
public sealed class MobilePolishReviewTests
{
    private static readonly (string id, int w, int h, int top, int bottom, int side)[] Cases =
    {
        ("Compact", 360, 640, 0, 0, 0),
        ("Gesture", 360, 640, 36, 28, 0),
        ("FWVGA", 480, 854, 38, 42, 0),
        ("HD", 720, 1280, 44, 42, 0),
        ("FullHD", 1080, 1920, 54, 54, 0),
        ("OffGrid", 1079, 2399, 121, 71, 13),
        ("QHD", 1440, 2560, 100, 62, 0),
        ("S20", 1440, 3200, 144, 90, 0),
        ("A12", 720, 1600, 76, 56, 0),
        ("Xperia", 1644, 3840, 108, 116, 0),
        ("Pixel7", 1080, 2400, 108, 84, 0),
        ("Pixel8Pro", 1344, 2992, 134, 96, 0),
        ("Fold", 2076, 2152, 100, 80, 28),
        ("Pixel10Pro", 1280, 2856, 136, 92, 0),
        ("Pixel10a", 1080, 2424, 118, 80, 0),
    };

    private string directory;
    private Rect safe;
    private readonly List<string> errors = new List<string>();

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        GlobalMenuPixelRoot.ValidationSafeArea = GameplayPixelLayoutController.ValidationSafeArea = null;
        RunLaunchOptions.ClearDevelopmentLaunch();
        if (Application.isPlaying) yield return new ExitPlayMode();
    }

    [Test]
    public void PortraitPlayfieldHasNoDensityCliff()
    {
        // Exercise the pixels just either side of common density changes. The
        // five columns of insets include off-centre cutouts and gesture bars.
        foreach (int width in new[] { 360, 412, 480, 540, 600, 720, 768, 800, 900, 1080, 1170, 1280, 1344, 1440, 1644, 2076 })
        foreach (float aspect in new[] { 16f / 9, 18f / 9, 19.5f / 9, 20f / 9, 21f / 9 })
        foreach (float trim in new[] { 0, .02f, .04f, .06f, .09f })
        {
            int height = Mathf.RoundToInt(width * aspect);
            int top = Mathf.RoundToInt(height * trim * .6f);
            int bottom = Mathf.RoundToInt(height * trim) - top;
            float previous = 0;
            for (int side = 0; side < 4; side++)
            {
                var area = new Rect(side, bottom, width - side, height - bottom - top);
                var g = GameplayPixelLayoutController.CalculateShared(width, height, area, new Vector2(544, 544));
                string context = $"{width}x{height} with safe area {area}";
                Assert.True(g.Fits, context);
                float board = g.Board.width * g.Scale;
                Assert.AreEqual(g.Board.width, g.Board.height, context);
                Assert.GreaterOrEqual(board, .68f * Mathf.Min(area.width, area.height * .59f), context);
                Assert.GreaterOrEqual(g.Viewport.xMin, area.xMin, context);
                Assert.GreaterOrEqual(g.Viewport.yMin, area.yMin, context);
                Assert.LessOrEqual(g.Viewport.xMax, area.xMax, context);
                Assert.LessOrEqual(g.Viewport.yMax, area.yMax, context);
                Assert.LessOrEqual(g.Bottom.yMax, g.Board.yMin, context);
                Assert.LessOrEqual(g.Board.yMax, g.Top.yMin, context);
                if (side > 0) Assert.GreaterOrEqual(board, previous * .85f, context);
                previous = board;
            }
        }
    }

    [UnityTest, Explicit("Full resolution device gallery. Run by name on a graphics-capable editor.")]
    public IEnumerator GameViewsWithInsets()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        yield return new EnterPlayMode();
        yield return CaptureScenes();
    }

    // Construct closures only after the editor domain reload.
    private IEnumerator CaptureScenes()
    {
        Application.runInBackground = true;
        var only = Environment.GetEnvironmentVariable("DM_POLISH_SET")?.Split(',');
        var devices = Cases.Where(c => only == null || only.Contains(c.id)).ToArray();
        Assert.IsNotEmpty(devices);
        directory = Path.GetFullPath(".utmp/MobileReview/" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "frames.csv"), "device,view,width,height,left,bottom,right,top,gameScale,boardPixels\n");
        var file = Path.Combine(directory, "account.json");
        var save = new AccountSave {
            gold = 2450, potions = 4, bombs = 5, shieldPotions = 1, megaPotions = 2, colorBombs = 3,
            equipPotions = true, equipBombs = true,
            discoveredCards = new List<string> { "prototype_gem_grinder", "prototype_thicker_hide", "glass_cannon",
                "aegis_reservoir", "cascade_catalyst", "boss_hunter", "opening_volley", "chromatic_conductor",
                "chain_reaction", "emergency_plating", "longer_reign", "final_word" }
        };
        save.characters.Add(new CharacterProgress { id = "skeleton", level = 7 });
        File.WriteAllText(file, JsonUtility.ToJson(save));
        using (AccountProgression.UseDisposableProfile(file))
        using (CharacterSelectionSettings.UseTemporarySelection("skeleton"))
        {
            Assert.True(AccountProgression.Current.RememberLesson(DungeonTutorial.LessonId));
            Assert.True(AccountProgression.Current.RememberLesson(AccountProgression.ShopLessonId));
            bool battleOnly = Environment.GetEnvironmentVariable("DM_POLISH_COMBAT") == "1";
            foreach (var c in devices)
            {
                yield return Resize(c);
                yield return SceneManager.LoadSceneAsync("MainMenu");
                yield return new WaitForSecondsRealtime(.55f);
                if (battleOnly) break;
                var menu = Object.FindFirstObjectByType<MainMenuController>();
                yield return Shot(c.id, "Home", "ShopButton", "CharactersButton", "MenuSettings");
                Tap("MenuSettings");
                yield return Shot(c.id, "Options", "CloseMenuSettings");
                Tap("CloseMenuSettings");
                yield return Until(() => GameObject.Find("MenuSettingsOverlay") == null, "close options");
                Tap("ShopButton");
                yield return new WaitForSecondsRealtime(1.35f);
                yield return Shot(c.id, "Shop", "Back");
                menu.ShowHome();
                yield return Until(() => GameObject.Find("CharactersButton"), "shop closes");
                yield return new WaitForSecondsRealtime(.4f);
                Tap("CharactersButton");
                yield return Shot(c.id, "Characters", "CardsTab", "SpecialGemsTab", "LevelUp");
                Tap("CardsTab");
                yield return Shot(c.id, "Cards", "SortCards", "SpecialGemsTab");
                Tap("SpecialGemsTab");
                yield return Shot(c.id, "Gems", "CardsTab", "AssignPoisonBomb", "AssignHealBomb");
                menu.ShowHome();
                yield return null;
            }

            Object.FindFirstObjectByType<MainMenuController>().PlayGame();
            yield return Until(GameplayPixelLayoutTests.BattleHudReady, "ready combat");
            yield return new WaitForSecondsRealtime(.85f);
            var controls = Object.FindFirstObjectByType<RunControlsUI>();
            foreach (var c in devices)
            {
                yield return Resize(c);
                yield return SettleView(controls);
                yield return Shot(c.id, "Game", "Settings");
                var run = RunSession.Current;
                int before = run.Charges(run.BombKind);
                var score = Object.FindFirstObjectByType<CrystalResonanceHud>().GetComponentInChildren<TMP_Text>();
                string originalScore = score.text;
                Tap("Bomb");
                yield return Shot(c.id, "Aim", "Bomb");
                Assert.IsTrue(run.Board.IsSelectingTarget, c.id);
                bool compact = !GameObject.Find("ConsumableHint");
                if (compact)
                {
                    Assert.AreEqual("AIM BOMB", score.text, c.id);
                    Assert.IsNull(GameObject.Find("HintBacking"), c.id + " empty caption");
                }
                run.Board.BeginPointerGesture(run.Board.GetGem(3, 3), Vector2.zero, 0);
                yield return Shot(c.id, "Preview", "Bomb", "ConfirmBomb");
                Assert.IsTrue(run.HasBombPreview, c.id);
                if (compact) Assert.AreEqual("USE BOMB?", score.text, c.id);
                var confirm = GameplayPixelLayoutController.ScreenRect((RectTransform)GameObject.Find("ConfirmBomb").transform);
                foreach (string slot in new[] { "HealthPotion", "Bomb" })
                    Assert.IsFalse(confirm.Overlaps(GameplayPixelLayoutController.ScreenRect(
                        (RectTransform)GameObject.Find(slot).transform)), c.id + " confirm obscures " + slot);
                Tap("Bomb");
                yield return null;
                yield return null;
                Assert.IsFalse(run.Board.IsSelectingTarget, c.id);
                Assert.AreEqual(before, run.Charges(run.BombKind), "Cancelling spends nothing");
                Assert.AreEqual(originalScore, score.text, c.id);
                Tap("Settings");
                yield return Shot(c.id, "Pause", "Resume", "Suspend", "Retry", "Quit");
                Tap("Resume");
                yield return Until(() => !controls.IsModalOpen, "resume");
            }
        }
        Assert.IsEmpty(errors, string.Join("\n", errors));
    }

    // A Game view resize can trigger desktop pause after a frame of apparently
    // healthy rendering. Use the actual Resume control, then test the gear separately.
    private static IEnumerator SettleView(RunControlsUI controls)
    {
        float end = Time.realtimeSinceStartup + 15;
        float since = Time.realtimeSinceStartup;
        int frames = 0;
        while (frames < 10 || Time.realtimeSinceStartup - since < .5f)
        {
            Assert.Less(Time.realtimeSinceStartup, end, "Battle did not settle after resize");
            if (controls.IsModalOpen || Time.timeScale == 0)
            {
                if (GameObject.Find("Resume")) Tap("Resume");
                since = Time.realtimeSinceStartup;
                frames = 0;
            }
            else frames++;
            yield return null;
        }
    }

    private IEnumerator Resize((string id, int w, int h, int top, int bottom, int side) c)
    {
        GlobalMenuPixelRoot.ValidationSafeArea = GameplayPixelLayoutController.ValidationSafeArea = null;
        GameplayPixelLayoutTests.SetGameViewSize(new Vector2Int(c.w, c.h));
        yield return Until(() => Screen.width == c.w && Screen.height == c.h, c.id);
        safe = Rect.MinMaxRect(c.side, c.bottom, c.w - c.side, c.h - c.top);
        GlobalMenuPixelRoot.ValidationSafeArea = GameplayPixelLayoutController.ValidationSafeArea = safe;
        yield return new WaitForSecondsRealtime(.4f);
    }

    private static IEnumerator Until(Func<bool> ready, string context)
    {
        float end = Time.realtimeSinceStartup + 40f;
        while (!ready())
        {
            Assert.That(Time.realtimeSinceStartup, Is.LessThan(end), context);
            yield return null;
        }
    }

    private static void Tap(string name)
    {
        var target = GameObject.Find(name).GetComponent<Button>();
        var data = new PointerEventData(EventSystem.current)
        {
            position = GameplayPixelLayoutController.ScreenRect(target.image.rectTransform).center,
            pointerId = -1
        };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(data, hits);
        Assert.IsNotEmpty(hits, name);
        var hit = hits[0].gameObject;
        Assert.AreEqual(target, hit.GetComponentInParent<Button>(), $"{name} blocked by {hit.name} at {data.position}");
        ExecuteEvents.ExecuteHierarchy(hit, data, ExecuteEvents.pointerDownHandler);
        ExecuteEvents.ExecuteHierarchy(hit, data, ExecuteEvents.pointerUpHandler);
        ExecuteEvents.ExecuteHierarchy(hit, data, ExecuteEvents.pointerClickHandler);
    }

    private IEnumerator Shot(string id, string view, params string[] buttons)
    {
        yield return new WaitForSecondsRealtime(.3f);
        Canvas.ForceUpdateCanvases();
        foreach (string name in buttons)
        {
            var button = GameObject.Find(name);
            Assert.IsNotNull(button, $"{id}/{view}/{name}");
            var bounds = GameplayPixelLayoutController.ScreenRect((RectTransform)button.transform);
            if (bounds.xMin < safe.xMin - 1 || bounds.xMax > safe.xMax + 1 ||
                bounds.yMin < safe.yMin - 1 || bounds.yMax > safe.yMax + 1)
                errors.Add($"{id}/{view}/{name} {bounds} outside {safe}");
            foreach (var label in button.GetComponentsInChildren<TMP_Text>())
            {
                label.ForceMeshUpdate();
                if (label.isTextTruncated) errors.Add($"{id}/{view}/{name} cut off {label.text}");
            }
        }
        var layout = Object.FindFirstObjectByType<GameplayPixelLayoutController>();
        var g = layout ? layout.Current : default;
        if ((view == "Aim" || view == "Preview") && GameObject.Find("ConsumableHint") is GameObject strip)
        {
            var prompt = strip.GetComponent<TMP_Text>();
            prompt.ForceMeshUpdate();
            Assert.AreEqual(1, prompt.textInfo.lineCount, id);
            Assert.IsFalse(prompt.isTextOverflowing, id + " " + prompt.text);
            StringAssert.Contains("cancel", prompt.text);
            Assert.GreaterOrEqual(prompt.fontSize * prompt.canvas.rootCanvas.scaleFactor, 16f * g.Scale - .1f, id);
            var backing = GameObject.Find("HintBacking").GetComponent<Image>();
            Assert.IsFalse(backing.raycastTarget, id);
            Assert.Greater(backing.rectTransform.rect.width, prompt.textBounds.size.x, id);
            Assert.Greater(backing.rectTransform.rect.height, prompt.textBounds.size.y, id);
            Rect bounds = GameplayPixelLayoutController.ScreenRect(prompt.rectTransform);
            Assert.That(bounds.yMin, Is.GreaterThanOrEqualTo(safe.yMin - 1), id);
            foreach (string button in new[] { "HealthPotion", "Bomb", "ConfirmBomb" })
                if (GameObject.Find(button) is GameObject item)
                    Assert.IsFalse(bounds.Overlaps(GameplayPixelLayoutController.ScreenRect(
                        (RectTransform)item.transform)), id + " caption covers " + button);
        }
        if (view == "Game" && (!g.Fits || Mathf.Abs(g.Board.width - g.Board.height) > 1))
            errors.Add($"{id} board {g.Board} fits {g.Fits}");
        // A square can fit and still be far too small to use on a wide screen.
        float available = Mathf.Min(safe.width, safe.height * .59f);
        if (view == "Game" && g.Board.width * g.Scale < available * .68f)
            errors.Add($"{id} playable board only {g.Board.width * g.Scale}px across, {available}px available");
        if (view == "Game")
        {
            if (id == "HD" || id == "QHD" || id == "A12")
                Assert.AreEqual(Screen.width / 360, g.Scale, "Avoid half-sized bars on " + id);
            var player = layout.TopHud.Find("GeneratedTopBattleLayout/PlayerSection") as RectTransform;
            Assert.IsNotNull(player, id);
            var frame = GameplayPixelLayoutController.ScreenRect(player);
            float previous = frame.xMax;
            var occupied = layout.TopHud.GetComponentsInChildren<EnemySlotUI>()
                .Where(slot => slot.CurrentEnemy)
                .OrderBy(slot => slot.transform.position.x).ToArray();
            Assert.IsNotEmpty(occupied, id + " encounter missing");
            foreach (var slot in occupied)
            {
                var art = slot.CombatBarRect.Find("GeneratedModularHealthBar") as RectTransform;
                Assert.IsNotNull(art, id + " health art");
                var bar = GameplayPixelLayoutController.ScreenRect(art);
                if (bar.xMin <= previous || bar.xMax > safe.xMax)
                    errors.Add($"{id}/{slot.name} {bar} overlaps previous {previous} or screen edge");
                previous = bar.xMax;
                var body = slot.CurrentEnemy.transform.Find("VisualRoot").GetComponent<Image>();
                var width = GameplayPixelLayoutController.ScreenRect(body.rectTransform).width;
                if (width / body.sprite.rect.width < g.Scale - .01f)
                    errors.Add($"{id}/{slot.name} {width} too small for a {g.Scale}x canvas");
            }
            foreach (string element in new[] { "PlayerAffinityGem", "PlayerHPBarBackground" })
            {
                var rect = player.Find("PlayerPanel/" + element) as RectTransform;
                Assert.IsNotNull(rect, id + "/" + element);
                var actual = GameplayPixelLayoutController.ScreenRect(rect);
                if (actual.yMin < frame.yMin || actual.yMax > frame.yMax)
                    errors.Add($"{id}/{element} {actual} outside {frame}");
            }
        }
        var path = Path.Combine(directory, id + "-" + view + ".png");
        ScreenCapture.CaptureScreenshot(path);
        yield return Until(() => File.Exists(path) && new FileInfo(path).Length > 0, path);
        yield return null;
        File.AppendAllText(Path.Combine(directory, "frames.csv"), FormattableString.Invariant(
            $"{id},{view},{Screen.width},{Screen.height},{safe.xMin},{safe.yMin},{Screen.width-safe.xMax},{Screen.height-safe.yMax},{g.Scale},{g.Board.width*g.Scale}\n"));
    }
}

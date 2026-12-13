using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using TMPro;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class DungeonTutorialTests
{
    private IDisposable profile, selection;
    private string path, folder;
    private AccountProgression account;
    private bool priorReducedMotion;

    private static IEnumerator Until(Func<bool> predicate, string step)
    {
        float deadline = Time.realtimeSinceStartup + 20;
        while (!predicate())
        {
            var run = RunSession.Current;
            Assert.Less(Time.realtimeSinceStartup, deadline,
                $"{step}: {SceneManager.GetActiveScene().name}, wave {run?.Waves?.CurrentWave}, moves {run?.Board?.CompletedValidPlayerMoves}, HP {run?.Player?.CurrentHealth}, input blocked {run?.Board?.IsExternalInputBlocked}, time scale {Time.timeScale}, busy {run?.Board?.IsBusy}, ready {run?.InitialStateReady}");
            yield return null;
        }
    }

    private static IEnumerator WaitForButton(string name)
    {
        // Unity can report the new Game view size before the raycaster changes
        // projection. Wait for the actual control to own its hit, not a timer.
        var hits = new List<RaycastResult>();
        yield return Until(() =>
        {
            var control = GameObject.Find(name);
            if (!control || !EventSystem.current) return false;
            hits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current)
                { position = Center(control.transform), pointerId = -1 }, hits);
            return hits.Count > 0 && hits[0].gameObject.GetComponentInParent<Button>() == control.GetComponent<Button>();
        }, "raycast for " + name);
    }

    private static void Tap(Vector2 point, string expected = null, Vector2? end = null)
    {
        var pointer = new PointerEventData(EventSystem.current) { position = point, pointerId = -1, pressPosition = point };
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer,hits);
        Assert.IsNotEmpty(hits, $"Missing raycast at {point} on {Screen.width}x{Screen.height} for {expected}, " +
            $"stage {SceneManager.GetActiveScene().name}, frame {Time.frameCount}, focus {Application.isFocused}");
        var hit = hits[0].gameObject;
        if (expected != null) Assert.AreEqual(expected,hit.name);
        var pressed = ExecuteEvents.ExecuteHierarchy(hit,pointer,ExecuteEvents.pointerDownHandler);
        if (end.HasValue)
        {
            Assert.IsNotNull(pressed.GetComponent<Gem>(), $"Expected a gem at {point}, got {hit.name}");
            pointer.position = end.Value;
            ExecuteEvents.Execute(pressed,pointer,ExecuteEvents.dragHandler);
        }
        if (pressed) ExecuteEvents.Execute(pressed,pointer,ExecuteEvents.pointerUpHandler);
        if (!end.HasValue) ExecuteEvents.ExecuteHierarchy(hit,pointer,ExecuteEvents.pointerClickHandler);
    }

    private static Vector2 Center(Transform rect) => GameplayPixelLayoutController.ScreenRect((RectTransform)rect).center;
    private static Vector2 Cell(int x, int y) => Camera.main.WorldToScreenPoint(RunSession.Current.Board.GetGem(x,y).transform.position);
    private static Vector2 TextCenter => Center(GameObject.Find("MerchantLine").transform);

    private IEnumerator Capture(string name)
    {
        string file = Path.Combine(folder,name+".png");
        ScreenCapture.CaptureScreenshot(file);
        yield return Until(()=>File.Exists(file) && new FileInfo(file).Length>0,"Capture "+name);
        // Screenshots are written by the render callback. Dispatch touches
        // on a subsequent player frame with the regular Game view projection.
        yield return null;
    }

    private IEnumerator CapturePortal(bool arrival)
    {
        if (Screen.width != 360 || PresentationPreferences.ReducedMotion) yield break;
        string frames = Directory.CreateDirectory(Path.Combine(folder, arrival ? "enter" : "leave")).FullName;
        int frame = 0;
        Rect previous = default;
        var poses = new HashSet<int>();
        float deadline = Time.realtimeSinceStartup + 10f;
        while (GameObject.Find("MousePortal") is GameObject portal && !GameObject.Find("MerchantLine"))
        {
            Assert.Less(Time.realtimeSinceStartup, deadline, "Merchant entrance or exit stalled");
            var portrait = portal.GetComponent<RawImage>();
            var cel = portrait.uvRect;
            if (cel != previous)
            {
                Assert.AreEqual(640, portrait.texture.width);
                Assert.AreEqual(640, portrait.texture.height);
                Assert.AreEqual(new Vector2(.125f, .125f), cel.size);
                poses.Add(Mathf.RoundToInt(cel.x * 8) + (7 - Mathf.RoundToInt(cel.y * 8)) * 8);
                ScreenCapture.CaptureScreenshot(Path.Combine(frames,$"{frame++:00}.png"));
                previous = cel;
            }
            yield return null;
        }
        if (arrival)
        {
            Assert.IsTrue(poses.Contains(8) && poses.Contains(12), "Expected folded and released ears");
        }
        else
        {
            Assert.IsTrue(poses.Contains(38) && poses.Contains(46) && poses.Contains(49),
                "Expected a squeeze, an empty ring, then the closing burst");
        }
    }

    private IEnumerator Read(string fragment, string shot = null, bool next = true)
    {
        yield return Until(()=>GameObject.Find("MerchantLine")?.GetComponent<TMP_Text>().text.Contains(fragment)==true,fragment);
        var line = GameObject.Find("MerchantLine").GetComponent<TMP_Text>();
        yield return new WaitForSecondsRealtime(.28f);
        if (line.maxVisibleCharacters < line.textInfo.characterCount) Tap(TextCenter, "LessonFocus");
        yield return null;
        Assert.IsFalse(line.isTextOverflowing, line.text);
        if (shot != null) yield return Capture(shot);
        if (next) Tap(TextCenter,"LessonFocus");
    }

    private IEnumerator Inspect(string fragment, Button button, string expected)
    {
        yield return Read(fragment,expected,false);
        Tap(Center(button.transform),"LessonFocus");
        yield return Until(()=>GameObject.Find("CloseDetail"),expected+" detail");
        Assert.That(GameObject.Find("DetailText").GetComponent<TMP_Text>().text.ToLowerInvariant(),Does.Contain(expected));
        yield return null;
        Tap(Center(GameObject.Find("CloseDetail").transform));
        yield return Until(()=>!GameObject.Find("CloseDetail"),"close "+expected);
    }

    private IEnumerator Open(int width, int height)
    {
        GameplayPixelLayoutTests.SetGameViewSize(new Vector2Int(width,height));
        folder = Path.GetFullPath(".utmp/Tutorial/"+width+"-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        path = Path.Combine(folder,"profile.json");
        profile = AccountProgression.UseDisposableProfile(path);
        selection = CharacterSelectionSettings.UseTemporarySelection("bardley");
        account = AccountProgression.Current;
        Assert.IsTrue(account.NeedsDungeonLesson);
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return new WaitForSecondsRealtime(.4f);
        yield return WaitForButton("PlayButton");
        Tap(Center(GameObject.Find("PlayButton").transform));
        yield return Until(()=>GameObject.Find("MousePortal"), "merchant appeared");
        yield return CapturePortal(true);
        yield return Until(()=>DungeonTutorial.Current && RunSession.Current && GameObject.Find("MerchantLine"), "tutorial opened");
        Assert.AreEqual(DungeonTutorial.SceneName,SceneManager.GetActiveScene().name);
        Assert.AreEqual("dungeon",RunSession.Current.Zone.Definition.zoneId);
        Assert.AreEqual("skeleton",CharacterSelectionSettings.SelectedPlayerId);
        Assert.IsNull(account.ActiveRun);
    }

    [UnitySetUp] public IEnumerator Enter()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        Time.timeScale = 1;
        priorReducedMotion = PresentationPreferences.ReducedMotion;
    }

    [UnityTearDown] public IEnumerator Cleanup()
    {
        if (Application.isPlaying)
        {
            yield return SceneManager.LoadSceneAsync("MainMenu");
            if (PresentationPreferences.ReducedMotion != priorReducedMotion)
                PresentationPreferences.SetReducedMotion(priorReducedMotion);
            selection?.Dispose();
            profile?.Dispose();
            yield return new ExitPlayMode();
        }
    }

    [UnityTest] public IEnumerator StartGameSelectsRattlebonesAfterFirstLesson() => Play(true, 360, 640);
    [UnityTest] public IEnumerator TallPhoneReturnToMenuKeepsSelection() => Play(false, 1080, 2400);
    [UnityTest] public IEnumerator FirstShopTourEquipsHealingBeforeAnyGoldIsEarned() => Play(false, 1080, 2400, visitShop: true);

    private static IEnumerator Click(string control)
    {
        yield return WaitForButton(control);
        Tap(Center(GameObject.Find(control).transform));
        yield return null;
    }

    [UnityTest] public IEnumerator CrossCharacterUnlocksReflectOnTheActualMasteryPage()
    {
        GameplayPixelLayoutTests.SetGameViewSize(new Vector2Int(1080, 2400));
        folder = Directory.CreateDirectory(Path.GetFullPath(".utmp/MasteryUnlocks/" + Guid.NewGuid().ToString("N"))).FullName;
        path = Path.Combine(folder, "profile.json");
        File.WriteAllText(path, JsonUtility.ToJson(new AccountSave { gold = 7000 }));
        profile = AccountProgression.UseDisposableProfile(path);
        selection = CharacterSelectionSettings.UseTemporarySelection("bardley");
        account = AccountProgression.Current;
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return WaitForButton("CharactersButton");
        Assert.IsNull(GameObject.Find("ShopNotice"));
        yield return Click("CharactersButton");
        yield return Click("SpecialGemsTab");
        bool Unlocked(string action) => GameObject.Find(action).GetComponent<Button>().interactable;
        Assert.IsTrue(Unlocked("AssignColorCrystal"));
        Assert.IsFalse(Unlocked("AssignHealBomb"));
        Assert.IsFalse(Unlocked("AssignPoisonBomb"));
        Assert.IsFalse(Unlocked("AssignShieldBomb"));
        Assert.IsNull(GameObject.Find("HealingNotice"));
        yield return new WaitForSecondsRealtime(.3f);
        yield return Capture("before-tutorial");
        Assert.True(account.RememberLesson(DungeonTutorial.LessonId));
        yield return Click("CharactersTab");
        foreach (int milestone in new[] { 7, 15 })
        {
            yield return Click("BardleyButton");
            for (int target = account.Level("bardley") + 1; target <= milestone; target++)
            {
                yield return Click("LevelUp");
                Assert.That(account.Level("bardley"), Is.EqualTo(target));
                yield return new WaitForSecondsRealtime(.18f);
            }
            yield return Capture("bardley-level-" + milestone);
            yield return Click("RattlebonesButton");
            yield return Click("SpecialGemsTab");
            Assert.AreEqual(1, account.Level("skeleton"));
            Assert.IsTrue(Unlocked("AssignHealBomb"));
            Assert.IsTrue(Unlocked("AssignPoisonBomb"));
            Assert.AreEqual(milestone == 15, Unlocked("AssignShieldBomb"));
            yield return new WaitForSecondsRealtime(.3f);
            yield return Capture("rattlebones-after-" + milestone);
            yield return Click("CharactersTab");
        }
    }

    [UnityTest] public IEnumerator GuidedShopVisitsRealPagesAndAssignsOnlyAfterConsent() => VisitShop(false);
    [UnityTest] public IEnumerator CompactShopGuideKeepsLevelPreviewClearOfTheMouse() => VisitShop(false, compact: true);
    [UnityTest] public IEnumerator SkippingShopGuideKeepsTheNewBombAndDoesNotResetTheShop() => VisitShop(true);

    [UnityTest] public IEnumerator MaxedDefenderHasNoPriceInTheGuide() => ReadLockedUpgrade(true);
    [UnityTest] public IEnumerator SavedRunDefersTheUpgradeUntilAfterCombat() => ReadLockedUpgrade(false);

    private IEnumerator ReadLockedUpgrade(bool capped)
    {
        GameplayPixelLayoutTests.SetGameViewSize(new Vector2Int(360,640));
        var save = new AccountSave { gold = 500 };
        int level = capped ? BalanceV1.Current.levelCap : 1;
        save.characters.Add(new CharacterProgress { id = "bardley", level = level });
        folder = Directory.CreateDirectory(Path.GetFullPath(".utmp/Tour/"+Guid.NewGuid().ToString("N"))).FullName;
        path = Path.Combine(folder,"profile.json");
        File.WriteAllText(path, JsonUtility.ToJson(save));
        profile = AccountProgression.UseDisposableProfile(path);
        selection = CharacterSelectionSettings.UseTemporarySelection("bardley");
        account = AccountProgression.Current;
        Assert.IsTrue(account.RememberLesson(DungeonTutorial.LessonId));
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return WaitForButton("ShopButton");
        if (!capped) Assert.IsNotEmpty(account.BeginRun("bardley"));
        yield return Click("ShopButton");
        yield return WaitForButton("NextTour");
        yield return new WaitForSecondsRealtime(.35f);
        yield return Click("NextTour");
        yield return Until(()=>GameObject.Find("MerchantLine"),"level lesson");
        Tap(TextCenter,"TourFocus");
        yield return null;
        var line = GameObject.Find("MerchantLine").GetComponent<TMP_Text>();
        StringAssert.StartsWith(capped ? "Max level!" : "Finish your run first.", line.text);
        Assert.IsFalse(line.isTextOverflowing, line.text);
        Assert.IsFalse(GameObject.Find("LevelUp").GetComponent<Button>().interactable);
        if (capped) Assert.AreEqual("MAX LEVEL", GameObject.Find("GoldCost").GetComponent<TMP_Text>().text);
        yield return Capture(capped ? "level-cap" : "level-locked");
        yield return Click("SkipTour");
        yield return Until(()=>!GameObject.Find("TourFocus"),"guide dismissed");
        Assert.AreEqual(500,account.Gold);
        Assert.AreEqual(level,account.Level("bardley"));
        Assert.AreEqual(!capped,account.HasActiveRun);
        Assert.IsFalse(account.HasShopLesson);
    }

    private IEnumerator VisitShop(bool skip, bool compact = false)
    {
        PresentationPreferences.SetReducedMotion(skip || compact);
        GameplayPixelLayoutTests.SetGameViewSize(skip || compact ? new Vector2Int(360,640) : new Vector2Int(1080,2400));
        folder = Directory.CreateDirectory(Path.GetFullPath(".utmp/Tour/"+Guid.NewGuid().ToString("N"))).FullName;
        path = Path.Combine(folder,"profile.json");
        var save = new AccountSave { gold = 500 };
        if (compact) save.discoveredCards = new List<string> { "prototype_gem_grinder" };
        File.WriteAllText(path,JsonUtility.ToJson(save));
        profile = AccountProgression.UseDisposableProfile(path);
        selection = CharacterSelectionSettings.UseTemporarySelection("bardley");
        account = AccountProgression.Current;
        Assert.IsTrue(account.RememberLesson(DungeonTutorial.LessonId));
        yield return SceneManager.LoadSceneAsync("MainMenu");
        if (compact)
        {
            // A player can browse the journal before visiting the marked Shop.
            yield return Click("CharactersButton");
            yield return Click("CardsTab");
            Assert.IsNotNull(GameObject.Find("prototype_gem_grinder"));
            yield return Click("BackButton");
        }
        yield return WalkCounter(skip, 500);
        var menu = Object.FindFirstObjectByType<MainMenuController>();
        menu.ShowHome();
        Assert.IsNull(GameObject.Find("ShopNotice"));
        yield return Click("ShopButton");
        yield return new WaitForSecondsRealtime(.5f);
        Assert.IsNull(GameObject.Find("TourFocus"));
    }

    private IEnumerator WalkCounter(bool skip, int expectedGold)
    {
        yield return WaitForButton("ShopButton");
        Assert.IsNotNull(GameObject.Find("ShopNotice"));
        yield return Capture("01-shop-alert");
        yield return Click("ShopButton");
        yield return WaitForButton("NextTour");
        yield return new WaitForSecondsRealtime(.5f);
        Tap(Center(GameObject.Find("Shopkeeper").transform),"TourFocus");
        yield return null;
        yield return Capture("02-supplies");
        Assert.IsFalse(GameObject.Find("PackingTip").GetComponent<TMP_Text>().isTextOverflowing);
        if (expectedGold == 0)
        {
            var shop = Object.FindFirstObjectByType<ShopMenuController>();
            int purchases = 0;
            foreach (var action in shop.GetComponentsInChildren<Button>())
            {
                if (action.name != "Buy") continue;
                purchases++;
                Assert.IsFalse(action.interactable);
                StringAssert.Contains("Need",action.GetComponentInChildren<TMP_Text>().text);
            }
            Assert.AreEqual(Enum.GetValues(typeof(ConsumableKind)).Length,purchases);
        }
        if (skip)
        {
            yield return Click("SkipTour");
            Assert.IsNotNull(GameObject.Find("Shopkeeper"));
        }
        else
        {
            foreach (var page in new[] { "02a-characters","03-cards","04-healing","05-levels" })
            {
                yield return Click("NextTour");
                yield return new WaitForSecondsRealtime(.32f);
                Tap(TextCenter,"TourFocus");
                yield return null;
                var text = GameObject.Find("MerchantLine").GetComponent<TMP_Text>();
                Assert.IsFalse(text.isTextOverflowing, text.text);
                if (page == "02a-characters")
                {
                    int level = account.Level("bardley");
                    int cost = BalanceV1.Current.UpgradeCost(level);
                    string verb = expectedGold < cost ? "Save" : "Spend";
                    StringAssert.Contains($"{verb} {cost:N0} gold to level up", text.text);
                    var upgrade = GameObject.Find("LevelUp").GetComponent<Button>();
                    Assert.AreEqual(expectedGold >= cost, upgrade.interactable);
                    var guide = GameplayPixelLayoutController.ScreenRect((RectTransform)GameObject.Find("MerchantGuide").transform);
                    Assert.Less(guide.yMax, GameplayPixelLayoutController.ScreenRect(upgrade.image.rectTransform).yMin);
                    foreach (int stat in new[] { 1, 2 })
                    {
                        var current = GameObject.Find("Current" + stat).GetComponent<TMP_Text>();
                        var preview = GameObject.Find("Next" + stat).GetComponent<TMP_Text>();
                        Assert.AreNotEqual(current.text, preview.text);
                        Assert.Greater(preview.color.g, preview.color.r);
                    }
                    // Even an affordable Level Up must be a read-only example during the tour.
                    Tap(Center(upgrade.transform),"TourFocus");
                    yield return null;
                    Assert.AreEqual(expectedGold,account.Gold);
                    Assert.AreEqual(level,account.Level("bardley"));
                    yield return Capture(page);
                    continue;
                }
                Assert.IsNotNull(GameObject.Find(page == "03-cards" ? "CardLibrary" : "HealingNotice"));
                if (page == "05-levels")
                {
                    Assert.IsFalse(GameObject.Find("AssignPoisonBomb").GetComponent<Button>().interactable);
                    Assert.IsFalse(GameObject.Find("AssignShieldBomb").GetComponent<Button>().interactable);
                    Assert.That(text.text, Does.Contain("7").And.Contain("15"));
                    Tap(Center(GameObject.Find("AssignHealBomb").transform),"TourFocus");
                }
                yield return Capture(page);
                if (page == "03-cards")
                {
                    var first = GameObject.Find("EmptyJournal") ?? GameObject.Find("prototype_gem_grinder");
                    Assert.IsNotNull(first);
                    var shade = GameObject.Find("TourFocus").GetComponent<TutorialSpotlight>();
                    var openings = (List<Rect>)typeof(TutorialSpotlight).GetField("holes",
                        System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(shade);
                    Assert.IsTrue(openings.Exists(hole => hole.Contains(Center(first.transform))),
                        "The guide must light the visible card or the first-discovery panel after the journal rebuilds.");
                }
            }
            yield return Click("NextTour");
        }
        yield return Until(()=>!GameObject.Find("TourFocus"),"tour finished");
        Assert.AreEqual(expectedGold,account.Gold);
        Assert.IsTrue(account.ShowHealingNotice);
        Assert.IsFalse(new AccountProgression(path).HasShopLesson);
        foreach (GemMasteryShape s in Enum.GetValues(typeof(GemMasteryShape)))
            Assert.AreEqual(GemMasteryReward.ColorCrystal,GemMasterySettings.GetReward(s));
        if (!skip)
        {
            yield return Click("TShape");
            yield return Click("AssignHealBomb");
            Assert.IsFalse(GameObject.Find("HealingNotice"));
            Assert.IsFalse(new AccountProgression(path).ShowHealingNotice);
            Assert.AreEqual(GemMasteryReward.HealBomb,GemMasterySettings.GetReward(GemMasteryShape.TShape));
            Assert.AreEqual(GemMasteryReward.ColorCrystal,GemMasterySettings.GetReward(GemMasteryShape.CrossShape));
            using (CharacterSelectionSettings.UseTemporarySelection("skeleton"))
                Assert.AreEqual(GemMasteryReward.ColorCrystal,GemMasterySettings.GetReward(GemMasteryShape.TShape));
            yield return new WaitForSecondsRealtime(.3f);
            yield return Capture("06-equipped");
        }
        Assert.AreEqual(expectedGold,account.Gold);
        foreach (ConsumableKind kind in Enum.GetValues(typeof(ConsumableKind)))
            Assert.Zero(account.Owned(kind));
    }

    [UnityTest] public IEnumerator InterruptedLessonCanRestart()
    {
        PresentationPreferences.SetReducedMotion(true);
        yield return Open(390, 844);
        yield return Read("skeleton");
        yield return Read("affinity");
        yield return Read("Slide that Emerald", null, false);
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return new WaitForSecondsRealtime(.4f);
        Assert.IsTrue(account.NeedsDungeonLesson);
        Assert.IsNull(account.ActiveRun);
        Assert.AreSame(account, AccountProgression.Current);
        Assert.AreEqual("bardley", CharacterSelectionSettings.SelectedPlayerId);
        yield return WaitForButton("PlayButton");
        Tap(Center(GameObject.Find("PlayButton").transform));
        yield return Read("skeleton", null, false);
        Assert.AreEqual(RunSession.Current.Player.MaximumHealth, RunSession.Current.Player.CurrentHealth);
    }

    private IEnumerator Play(bool startGame, int width, int height, bool visitShop = false)
    {
        yield return Open(width,height);
        var run = RunSession.Current;
        yield return Read("skeleton","01-monster");
        yield return Read("affinity","02-affinity");
        yield return Read("Slide that Emerald","03-heal",false);
        int hurt = run.Player.CurrentHealth;
        Assert.Less(hurt,run.Player.MaximumHealth);
        Tap(Cell(0,0),"LessonFocus");
        Tap(Cell(2,3),null,Cell(3,3));
        yield return null;
        Assert.Zero(run.Board.CompletedValidPlayerMoves);
        Tap(Cell(2,3),null,Cell(2,2));
        yield return Read("HP back","04-healed");
        Assert.Greater(run.Player.CurrentHealth,hurt);
        Assert.AreEqual(1,run.Board.CompletedValidPlayerMoves);
        yield return Read("weakness","05-weakness");
        yield return Read("Slide the Ruby","06-hit",false);
        run.Continuation.SendMessage("OnApplicationPause", true);
        yield return null;
        run.Continuation.SendMessage("OnApplicationPause", false);
        Assert.IsFalse(run.GetComponent<RunControlsUI>().IsModalOpen, "No Settings panel behind the lesson");
        Assert.Greater(Time.timeScale, 0);
        Assert.IsNull(account.ActiveRun);
        Tap(Cell(6,3));
        yield return null;
        Tap(Cell(6,4));
        yield return Read("normal foe","07-ranks");
        Assert.AreEqual(2,run.Board.CompletedValidPlayerMoves);
        Assert.AreEqual(2,run.Waves.CurrentWave);
        yield return Read("barricades");
        yield return Read("miniboss","08-marshal");
        yield return Read("sword","09-clock");
        yield return Read("fills the gem","09a-stagger-meter");
        yield return Read("Slide this Ruby","09b-stagger-swap",false);
        var builder = run.Waves.ContinuationEnemy(0);
        Assert.IsFalse(builder.GetComponent<EnemyStagger>().IsStaggered);
        Tap(Cell(1,5),null,Cell(1,6));
        yield return Until(() => builder.GetComponent<EnemyStagger>().IsStaggered, "stagger applied");
        int cues = 0;
        foreach (var number in Object.FindObjectsByType<FloatingCombatText>(FindObjectsSortMode.None))
            if (number.GetComponentInChildren<TMP_Text>()?.text == "STAGGER") cues++;
        Assert.AreEqual(1, cues, "One cue per stagger, even after binding a new wave");
        yield return Capture("09b-stagger-hit");
        yield return Read("Staggered!","09c-staggered",false);
        Assert.AreEqual(3,run.Board.CompletedValidPlayerMoves);
        Assert.IsTrue(builder && !builder.IsDefeated);
        Assert.IsTrue(builder.GetComponent<EnemyStagger>().IsStaggered);
        Assert.AreEqual(1,builder.GetComponent<EnemyStagger>().RemainingStaggerTime);
        Tap(TextCenter,"LessonFocus");
        yield return Until(()=>run.Player.Statuses.Has(PlayerStatusKind.Wounded),"wounded");
        yield return null;
        yield return Inspect("Buffs",Object.FindFirstObjectByType<PlayerStatusPanel>().StatusRoot.GetComponentInChildren<Button>(),"healing");
        yield return Inspect("poison",run.Waves.ContinuationEnemy(0).GetComponent<EnemyUnifiedIntentView>().Statuses.GetComponentInChildren<Button>(),"poison");
        yield return Read("Score tallies","10-score");
        yield return Read("diamond","11-cards");
        yield return Read("packed a bag","12-crystal");
        yield return Inspect("arrow",GameObject.Find("EmpoweredGem").GetComponent<Button>(),"empowered");
        yield return Inspect("hazard",GameObject.Find("ZoneEffect").GetComponent<Button>(),"shaking");
        yield return Read("charge your ability","13-ability");
        yield return Read("level up","13a-levels");
        yield return Read("last tip","14-farewell");
        yield return Until(()=>!GameObject.Find("MerchantLine"),"merchant waving");
        yield return CapturePortal(false);
        yield return Until(()=>GameObject.Find("TutorialStartGame"),"finish");
        yield return new WaitForSecondsRealtime(.6f);
        var start = GameObject.Find("TutorialStartGame");
        var menu = GameObject.Find("TutorialReturnToMenu");
        Assert.AreEqual("Start game", start.GetComponentInChildren<TMP_Text>().text);
        Assert.AreEqual("Return to menu", menu.GetComponentInChildren<TMP_Text>().text);
        yield return Capture("15-finish");
        Assert.IsTrue(new AccountProgression(path).HasSeenLesson(DungeonTutorial.LessonId));
        Assert.IsTrue(new AccountProgression(path).IsUnlocked(GemSpecialType.HealingBomb));
        Assert.IsTrue(account.HasShopLesson);
        Assert.IsTrue(account.ShowHealingNotice);
        Assert.IsNull(account.ActiveRun);
        Assert.IsNull(account.LastReward);
        Assert.Zero(account.Gold);
        Tap(Center((startGame ? start : menu).transform));
        yield return Until(()=>!DungeonTutorial.Current,"tutorial released");
        Assert.AreSame(account,AccountProgression.Current);
        Assert.IsFalse(new AccountProgression(path).NeedsDungeonLesson);
        string expectedPlayer = startGame ? CharacterSelectionSettings.RattlebonesPlayerId : CharacterSelectionSettings.BardleyPlayerId;
        Assert.AreEqual(expectedPlayer, CharacterSelectionSettings.SelectedPlayerId);
        if (!startGame)
        {
            yield return Until(()=>GameObject.Find("PlayButton"),"returned to menu");
            Assert.NotNull(GameObject.Find("ShopNotice"));
            Assert.IsNull(account.ActiveRun);
            if (visitShop)
            {
                yield return WalkCounter(false, 0);
                yield return Click("BackButton");
                yield return WaitForButton("PlayButton");
                Assert.IsNull(GameObject.Find("ShopNotice"));
            }
            yield return Click("PlayButton");
        }
        yield return Until(()=>RunSession.Current && RunSession.Current.Waves.IsWaveActive && account.ActiveRun!=null,"first normal run");
        Assert.AreEqual("Game",SceneManager.GetActiveScene().name);
        Assert.AreEqual(expectedPlayer, account.ActiveRun.playerId);
        Assert.AreEqual(expectedPlayer, RunSession.Current.Player.Definition.PlayerId);
        Assert.AreEqual(1, RunSession.Current.Waves.CurrentWave);
        Assert.Zero(RunSession.Current.Board.CompletedValidPlayerMoves);
        Assert.AreEqual("dungeon",RunSession.Current.Zone.Definition.zoneId);
        Assert.IsNull(GameObject.Find("LessonFocus"));
        if (visitShop)
        {
            var mastery = account.ActiveRun.mastery;
            Assert.AreEqual(4, mastery.Count);
            foreach (GemMasteryShape shape in Enum.GetValues(typeof(GemMasteryShape)))
                Assert.AreEqual(shape == GemMasteryShape.TShape ? GemMasteryReward.HealBomb : GemMasteryReward.ColorCrystal,
                    mastery[(int)shape], shape.ToString());
        }
        yield return new WaitForSecondsRealtime(.6f);
        yield return Capture("16-normal-run");
    }
}

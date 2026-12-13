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

    [UnityTest] public IEnumerator FirstGameOnCompactPhonePacksOneHealthPotion() => Play(360,640);
    [UnityTest] public IEnumerator TallPhoneCanChooseHealingAfterTheFundedVisit() => Play(1080,2400,changeBuild:true);
    [UnityTest] public IEnumerator ReducedMotionVisitReachesTheFirstRunWithoutBounce() => Play(390,844,reduced:true);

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

    private IEnumerator ReloadHome()
    {
        if (profile != null)
        {
            var old = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(SceneManager.CreateScene("BetweenVisits"));
            yield return SceneManager.UnloadSceneAsync(old);
            profile.Dispose();
        }
        profile = AccountProgression.UseDisposableProfile(path);
        account = AccountProgression.Current;
        yield return SceneManager.LoadSceneAsync("MainMenu");
        yield return new WaitForSecondsRealtime(.55f);
    }

    private IEnumerator WithBlockedSave(Transform button)
    {
        string original = File.ReadAllText(path);
        using (var locked = new FileStream(path+".tmp",FileMode.Create,FileAccess.ReadWrite,FileShare.None))
        {
            LogAssert.Expect(LogType.Error,new System.Text.RegularExpressions.Regex("Could not save account"));
            Tap(Center(button));
        }
        yield return null;
        Assert.AreEqual(original,File.ReadAllText(path));
        Assert.NotNull(account.LastError);
    }

    [UnityTest] public IEnumerator ReopeningAndRetryingEveryPurchaseKeepsJustOnePotion()
    {
        GameplayPixelLayoutTests.SetGameViewSize(new Vector2Int(390,844));
        folder = Directory.CreateDirectory(Path.GetFullPath(".utmp/ReopenTour/"+Guid.NewGuid().ToString("N"))).FullName;
        path = Path.Combine(folder,"profile.json");
        selection = CharacterSelectionSettings.UseTemporarySelection("bardley");
        Assert.True(new AccountProgression(path).CompleteDungeonLesson());
        yield return ReloadHome();
        Assert.AreEqual("skeleton", CharacterSelectionSettings.SelectedPlayerId);
        yield return WaitForButton("LevelUp");
        yield return WithBlockedSave(GameObject.Find("LevelUp").transform);
        yield return ReadTour("Your gold is safe","01-retry-training");
        Assert.AreEqual(BalanceV1.Current.UpgradeCost(1),account.Gold);
        yield return Click("LevelUp");
        yield return ReloadHome();
        yield return ReadTour("Level 2!","02-restored-training");
        Assert.Zero(account.Gold);
        for (int i=0; i<4; i++)
        {
            yield return Click("NextTour");
            yield return new WaitForSecondsRealtime(.32f);
        }
        yield return WithBlockedSave(GameObject.Find("NextTour").transform);
        yield return new WaitForSecondsRealtime(.3f);
        StringAssert.Contains("Couldn't save",GameObject.Find("PackingTip").GetComponent<TMP_Text>().text);
        Assert.Zero(account.Gold);
        yield return Click("NextTour");
        yield return ReloadHome();
        yield return ReadCounter("Try a Health Potion","03-restored-offer");
        Assert.AreEqual(SupplyCatalog.Price(ConsumableKind.HealthPotion),account.Gold);
        var buy = Buy(ConsumableKind.HealthPotion);
        yield return WithBlockedSave(buy.transform);
        yield return ReadCounter("Couldn't save","04-retry-purchase");
        StringAssert.Contains("Your gold is safe", GameObject.Find("PackingTip").GetComponent<TMP_Text>().text);
        Tap(Center(buy.transform),"Buy");
        yield return null;
        Assert.AreEqual(FirstVisitStep.Farewell,account.FirstVisit);
        yield return ReloadHome();
        yield return ReadCounter("defending the artifact","05-restored-goodbye");
        Assert.AreEqual("Bought",Buy(ConsumableKind.HealthPotion).GetComponentInChildren<TMP_Text>().text);
        yield return WithBlockedSave(GameObject.Find("NextTour").transform);
        yield return new WaitForSecondsRealtime(.3f);
        StringAssert.Contains("Couldn't save",GameObject.Find("PackingTip").GetComponent<TMP_Text>().text);
        yield return Click("NextTour");
        yield return WaitForButton("PlayButton");
        yield return ReloadHome();
        Assert.AreEqual(FirstVisitStep.None,account.FirstVisit);
        yield return Click("ShopButton");
        yield return new WaitForSecondsRealtime(.55f);
        Assert.IsNull(GameObject.Find("TourFocus"));
        Assert.IsFalse(Buy(ConsumableKind.HealthPotion).interactable);
        StringAssert.Contains("Need",Buy(ConsumableKind.HealthPotion).GetComponentInChildren<TMP_Text>().text);
        Assert.AreEqual(1,account.Owned(ConsumableKind.HealthPotion));
        Assert.AreEqual(2,account.Level("skeleton"));
        Assert.Zero(account.Gold);
        var equip = GameObject.Find("HealthPotion/Contents/Equip").transform;
        Assert.AreEqual("Unequip",equip.GetComponentInChildren<TMP_Text>().text);
        Tap(Center(equip),"Equip");
        Assert.False(account.Equipped(ConsumableKind.HealthPotion),"Normal shop controls must be restored");
    }

    [UnityTest] public IEnumerator SavedHomeWalletFitsLongNamesAndLargeAmounts()
    {
        GameplayPixelLayoutTests.SetGameViewSize(new Vector2Int(360,640));
        folder = Directory.CreateDirectory(Path.GetFullPath(".utmp/HomeWallet/"+Guid.NewGuid().ToString("N"))).FullName;
        path = Path.Combine(folder,"profile.json");
        selection = CharacterSelectionSettings.UseTemporarySelection("grandma_werewolf");
        var save = new AccountSave { gold = int.MaxValue };
        save.characters.Add(new CharacterProgress { id = "grandma_werewolf", level = 15 });
        File.WriteAllText(path,JsonUtility.ToJson(save));
        Assert.IsNotEmpty(new AccountProgression(path).BeginRun("grandma_werewolf"));
        yield return ReloadHome();
        var gold = GameObject.Find("HomeGold").GetComponent<TMP_Text>();
        var text = GameObject.Find("AccountSummary").GetComponent<TMP_Text>();
        var frame = GameplayPixelLayoutController.ScreenRect((RectTransform)gold.transform.parent);
        yield return Capture("saved-run");
        Assert.AreEqual(int.MaxValue.ToString("N0"),gold.text);
        Assert.False(gold.isTextOverflowing);
        Assert.False(text.isTextOverflowing);
        StringAssert.Contains("SAVED RUN",text.text);
        Assert.False(frame.Overlaps(GameplayPixelLayoutController.ScreenRect(text.rectTransform)));
        Assert.Greater(frame.yMin,GameplayPixelLayoutController.ScreenRect((RectTransform)GameObject.Find("PlayButton").transform).yMax);
        Assert.IsNull(GameObject.Find("TourFocus"));
    }

    private IEnumerator WatchHome(int price)
    {
        yield return Until(()=>GameObject.Find("HomeGold") && GameObject.Find("TourFocus"),"Home reward");
        Assert.AreEqual("skeleton",CharacterSelectionSettings.SelectedPlayerId);
        Assert.AreEqual("MainMenu",SceneManager.GetActiveScene().name);
        Assert.IsNull(GameObject.Find("ShopNotice"));
        var amount = GameObject.Find("HomeGold").GetComponent<TMP_Text>();
        var plaque = (RectTransform)amount.transform.parent;
        Assert.IsNotNull(plaque.Find("Coin").GetComponent<Image>().sprite);
        int previous = -1;
        bool moving = false, bounced = false, photographed = false;
        string frames = Screen.width == 360 && !PresentationPreferences.ReducedMotion
            ? Directory.CreateDirectory(Path.Combine(folder,"wallet")).FullName : null;
        float first = Time.realtimeSinceStartup, last = first - 1;
        Rect bounds = default;
        float limit = Time.realtimeSinceStartup + 10;
        while (amount.gameObject.activeInHierarchy)
        {
            Assert.Less(Time.realtimeSinceStartup,limit,"Gold animation stalled");
            int value = int.Parse(amount.text);
            Assert.That(value,Is.InRange(Math.Max(0,previous),price));
            Assert.AreEqual(price,account.Gold,"The wallet is already saved while the digits count");
            if (value > 0 && value < price) moving = true;
            if (amount.rectTransform.localScale.x > 1.05f) bounced = true;
            var frame = GameplayPixelLayoutController.ScreenRect(plaque);
            if (previous < 0)
            {
                bounds = frame;
                Tap(Center(GameObject.Find("PlayButton").transform),"TourFocus");
            }
            else Assert.AreEqual(bounds,frame,"Only the digits bounce");
            Assert.False(amount.isTextOverflowing);
            if (!photographed && (value >= price/2 && value < price || PresentationPreferences.ReducedMotion))
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,"16-count.png"));
                photographed = true;
            }
            if (value == price && previous != price)
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,"17-wallet.png"));
            float now = Time.realtimeSinceStartup;
            if (frames != null && now - last >= .033f)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(frames,Mathf.RoundToInt((now-first)*1000).ToString("D5")+".png"));
                last = now;
            }
            previous = value;
            yield return null;
        }
        Assert.AreEqual(price,previous);
        Assert.AreEqual(Vector3.one,amount.rectTransform.localScale);
        Assert.AreEqual(!PresentationPreferences.ReducedMotion,moving);
        Assert.AreEqual(!PresentationPreferences.ReducedMotion,bounced);
    }

    private IEnumerator ReadTour(string fragment,string shot)
    {
        yield return Until(()=>GameObject.Find("MerchantLine")?.GetComponent<TMP_Text>().text.Contains(fragment)==true,fragment);
        yield return new WaitForSecondsRealtime(.3f);
        Tap(TextCenter,"TourFocus");
        yield return null;
        var line = GameObject.Find("MerchantLine").GetComponent<TMP_Text>();
        Assert.False(line.isTextOverflowing,line.text);
        yield return Capture(shot);
    }

    private IEnumerator ReadCounter(string fragment,string shot)
    {
        yield return Until(()=>GameObject.Find("MerchantComment")?.GetComponent<TMP_Text>().text.Contains(fragment)==true,fragment);
        yield return new WaitForSecondsRealtime(.35f);
        Tap(Center(GameObject.Find("Shopkeeper").transform),"TourFocus");
        yield return null;
        foreach (var label in new[]{"PackingTip","MerchantComment"})
        {
            var text = GameObject.Find(label).GetComponent<TMP_Text>();
            Assert.False(text.isTextOverflowing,text.text);
        }
        Assert.IsNull(GameObject.Find("MousePortal"),"Only one speaker in the shop");
        yield return Capture(shot);
    }

    private static Button Buy(ConsumableKind kind) => GameObject.Find(kind + "/Contents/Buy").GetComponent<Button>();

    private IEnumerator FollowMouse(bool changeBuild)
    {
        int cost = BalanceV1.Current.UpgradeCost(1);
        int price = SupplyCatalog.Price(ConsumableKind.HealthPotion);
        yield return WatchHome(cost);
        yield return ReadTour("Tap Level Up","18-training");
        Assert.IsNull(GameObject.Find("NextTour"));
        Assert.IsNull(GameObject.Find("SkipTour"));
        var upgrade = GameObject.Find("LevelUp").GetComponent<Button>();
        var guide = GameplayPixelLayoutController.ScreenRect((RectTransform)GameObject.Find("MerchantGuide").transform);
        Assert.Less(guide.yMax, GameplayPixelLayoutController.ScreenRect(upgrade.image.rectTransform).yMin);
        Assert.IsTrue(upgrade.interactable);
        Tap(Center(GameObject.Find("CardsTab").transform),"TourFocus");
        Assert.AreEqual(1,account.Level("skeleton"));
        Assert.AreEqual(cost,account.Gold);
        string hp = GameObject.Find("Next1").GetComponent<TMP_Text>().text;
        string hit = GameObject.Find("Next2").GetComponent<TMP_Text>().text;
        yield return Click("LevelUp");
        yield return ReadTour("Level 2!","19-upgraded");
        Assert.AreEqual(2,account.Level("skeleton"));
        Assert.AreEqual(1,account.Level("bardley"));
        var line = GameObject.Find("MerchantLine").GetComponent<TMP_Text>().text;
        Assert.That(line,Does.Contain(hp+" HP").And.Contain(hit+" gem damage"));
        Assert.Zero(account.Gold);
        Tap(Center(upgrade.transform),"TourFocus");
        yield return Click("NextTour");
        yield return ReadTour("Cards","20-cards");
        Assert.NotNull(GameObject.Find("CardLibrary"));
        Assert.NotNull(GameObject.Find("EmptyJournal"));
        yield return Click("NextTour");
        yield return ReadTour("Healing Bomb","21-mastery");
        Assert.NotNull(GameObject.Find("HealingNotice"));
        Tap(Center(GameObject.Find("AssignHealBomb").transform),"TourFocus");
        yield return Click("NextTour");
        yield return ReadTour("Shared unlocks","22-unlocks");
        Assert.False(GameObject.Find("AssignPoisonBomb").GetComponent<Button>().interactable);
        Assert.False(GameObject.Find("AssignShieldBomb").GetComponent<Button>().interactable);
        yield return Click("NextTour");
        yield return ReadCounter("Out of gold","23-shop");
        Assert.Zero(account.Gold);
        foreach (var kind in SupplyCatalog.DisplayOrder)
        {
            Assert.False(Buy(kind).interactable);
            StringAssert.Contains("Need",Buy(kind).GetComponentInChildren<TMP_Text>().text);
        }
        yield return Click("NextTour");
        yield return ReadCounter($"take {price:N0} gold","24-offer");
        Assert.AreEqual(price,account.Gold);
        Assert.IsTrue(Buy(ConsumableKind.HealthPotion).interactable);
        Assert.IsNull(GameObject.Find("NextTour"));
        Tap(Center(Buy(ConsumableKind.Bomb).transform),"TourFocus");
        Assert.AreEqual(price,account.Gold);
        Assert.Zero(account.Owned(ConsumableKind.HealthPotion));
        Tap(Center(Buy(ConsumableKind.HealthPotion).transform),"Buy");
        yield return ReadCounter("defending the artifact","25-packed");
        Assert.IsNull(account.ActiveRun);
        Assert.AreEqual("Bought",Buy(ConsumableKind.HealthPotion).GetComponentInChildren<TMP_Text>().text);
        Assert.AreEqual("Equipped",GameObject.Find("HealthPotion/Contents/Equip").GetComponentInChildren<TMP_Text>().text);
        Assert.AreEqual(1,account.Owned(ConsumableKind.HealthPotion));
        Assert.True(account.Equipped(ConsumableKind.HealthPotion));
        Assert.Zero(account.Gold);
        Tap(Center(Buy(ConsumableKind.HealthPotion).transform),"TourFocus");
        yield return Click("NextTour");
        yield return WaitForButton("PlayButton");
        var saved = new AccountProgression(path);
        Assert.IsFalse(saved.HasShopLesson);
        Assert.AreEqual(FirstVisitStep.None,saved.FirstVisit);
        Assert.AreEqual(2,saved.Level("skeleton"));
        Assert.Zero(saved.Gold);
        Assert.AreEqual(1,saved.Owned(ConsumableKind.HealthPotion));
        Assert.AreEqual("0",GameObject.Find("HomeGold").GetComponent<TMP_Text>().text);
        Assert.True(saved.ShowHealingNotice);
        Assert.IsNull(GameObject.Find("TourFocus"));
        Assert.IsNull(GameObject.Find("ShopNotice"));
        Assert.IsNull(account.ActiveRun);
        yield return Capture("26-home");
        if (changeBuild)
        {
            yield return Click("GemMasteryButton");
            yield return Click("TShape");
            yield return Click("AssignHealBomb");
            Assert.False(account.ShowHealingNotice);
            yield return Click("BackButton");
            yield return WaitForButton("PlayButton");
        }
    }

    private IEnumerator Play(int width, int height, bool changeBuild = false, bool reduced = false)
    {
        PresentationPreferences.SetReducedMotion(reduced);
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
        yield return Until(()=>GameObject.Find("TutorialContinue"),"finish");
        yield return new WaitForSecondsRealtime(.6f);
        var proceed = GameObject.Find("TutorialContinue");
        Assert.AreEqual("Continue",proceed.GetComponentInChildren<TMP_Text>().text);
        Assert.AreEqual(1,GameObject.Find("GameOverPanel").GetComponentsInChildren<Button>().Length);
        Assert.IsNull(GameObject.Find("TutorialReturnToMenu"));
        Assert.IsNull(GameObject.Find("TutorialStartGame"));
        int upgrade = BalanceV1.Current.UpgradeCost(1);
        Assert.AreEqual($"+{upgrade:N0} gold",GameObject.Find("TutorialGold").GetComponent<TMP_Text>().text);
        yield return Capture("15-finish");
        var owner = new AccountProgression(path);
        Assert.True(owner.HasSeenLesson(DungeonTutorial.LessonId));
        Assert.True(owner.IsUnlocked(GemSpecialType.HealingBomb));
        Assert.True(owner.HasShopLesson && owner.ShowHealingNotice);
        Assert.IsNull(owner.ActiveRun);
        Assert.IsNull(owner.LastReward);
        Assert.AreEqual(upgrade,owner.Gold);
        Assert.AreEqual(FirstVisitStep.LevelUp,owner.FirstVisit);
        Tap(Center(proceed.transform));
        yield return Until(()=>!DungeonTutorial.Current,"tutorial released");
        Assert.AreSame(account,AccountProgression.Current);
        Assert.False(account.NeedsDungeonLesson);
        yield return FollowMouse(changeBuild);
        yield return Click("PlayButton");
        const string expectedPlayer = CharacterSelectionSettings.RattlebonesPlayerId;
        yield return Until(()=>RunSession.Current && RunSession.Current.Waves.IsWaveActive && account.ActiveRun!=null,"first normal run");
        Assert.AreEqual("Game",SceneManager.GetActiveScene().name);
        Assert.AreEqual(expectedPlayer, account.ActiveRun.playerId);
        Assert.AreEqual(expectedPlayer, RunSession.Current.Player.Definition.PlayerId);
        Assert.AreEqual(1, RunSession.Current.Waves.CurrentWave);
        Assert.Zero(RunSession.Current.Board.CompletedValidPlayerMoves);
        Assert.AreEqual("dungeon",RunSession.Current.Zone.Definition.zoneId);
        Assert.IsNull(GameObject.Find("LessonFocus"));
        Assert.AreEqual(2,account.ActiveRun.level);
        Assert.AreEqual(1,account.ActiveRun.potionCharges);
        Assert.AreEqual(ConsumableKind.HealthPotion,account.ActiveRun.potionKind);
        Assert.Zero(account.ActiveRun.bombCharges);
        if (changeBuild)
        {
            var mastery = account.ActiveRun.mastery;
            Assert.AreEqual(4, mastery.Count);
            foreach (GemMasteryShape shape in Enum.GetValues(typeof(GemMasteryShape)))
                Assert.AreEqual(shape == GemMasteryShape.TShape ? GemMasteryReward.HealBomb : GemMasteryReward.ColorCrystal,
                    mastery[(int)shape], shape.ToString());
        }
        yield return new WaitForSecondsRealtime(.6f);
        yield return Capture("27-normal-run");
    }
}

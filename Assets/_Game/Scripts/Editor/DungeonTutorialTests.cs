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
        Tap(Center(GameObject.Find("PlayButton").transform));
        yield return Read("skeleton", null, false);
        Assert.AreEqual(RunSession.Current.Player.MaximumHealth, RunSession.Current.Player.CurrentHealth);
    }

    private IEnumerator Play(bool startGame, int width, int height)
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
        yield return Read("bosses");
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
            Assert.IsNull(account.ActiveRun);
            yield return null;
            Tap(Center(GameObject.Find("PlayButton").transform));
        }
        yield return Until(()=>RunSession.Current && RunSession.Current.Waves.IsWaveActive && account.ActiveRun!=null,"first normal run");
        Assert.AreEqual("Game",SceneManager.GetActiveScene().name);
        Assert.AreEqual(expectedPlayer, account.ActiveRun.playerId);
        Assert.AreEqual(expectedPlayer, RunSession.Current.Player.Definition.PlayerId);
        Assert.AreEqual(1, RunSession.Current.Waves.CurrentWave);
        Assert.Zero(RunSession.Current.Board.CompletedValidPlayerMoves);
        Assert.AreEqual("dungeon",RunSession.Current.Zone.Definition.zoneId);
        Assert.IsNull(GameObject.Find("LessonFocus"));
        yield return new WaitForSecondsRealtime(.6f);
        yield return Capture("16-normal-run");
    }
}

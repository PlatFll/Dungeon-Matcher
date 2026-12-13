using System;
using System.Collections;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public sealed class DungeonEntryTests
{
    private static IEnumerator Wait(Func<bool> ready,string description)
    {
        float end=Time.realtimeSinceStartup+35;
        while(!ready())
        {
            if (Time.realtimeSinceStartup >= end)
            {
                var run=RunSession.Current;
                Assert.Fail($"{description}. Scene={SceneManager.GetActiveScene().name}, " +
                    $"holding formation={DungeonEntryTransition.HoldsFirstFormation}, run ready={run?.InitialStateReady}, " +
                    $"board ready={run?.Board?.CanCaptureContinuation}, board busy={run?.Board?.IsBusy}, " +
                    $"pending mutation={run?.Board?.HasPendingBoardMutation}, gem present={run?.Board?.GetGem(0,0)!=null}, " +
                    $"blocked={run?.Board?.IsExternalInputBlocked}, legal moves={run?.Board?.GetImmediateResponses()?.Count}, " +
                    $"waves ready={run?.Waves?.CanCaptureContinuation}, restoring={run?.Continuation?.IsRestoring}, " +
                    $"time scale={Time.timeScale}, modal={Object.FindFirstObjectByType<RunControlsUI>()?.IsModalOpen}, " +
                    $"restore error={run?.Continuation?.Error}.");
            }
            yield return null;
        }
    }
    private static void Tap(string name)
    {
        var button=Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b=>b.name==name);
        Assert.IsTrue(button.IsInteractable(),name);
        var input=new PointerEventData(EventSystem.current){button=PointerEventData.InputButton.Left};
        ExecuteEvents.Execute(button.gameObject,input,ExecuteEvents.pointerDownHandler);
        ExecuteEvents.Execute(button.gameObject,input,ExecuteEvents.pointerUpHandler);
        ExecuteEvents.Execute(button.gameObject,input,ExecuteEvents.pointerClickHandler);
    }
    private static IEnumerator OpenMenu()
    {
        // The interruption test can reload MainMenu from MainMenu. The outgoing
        // Play button can still exist until the requested scene has activated.
        yield return SceneManager.LoadSceneAsync("MainMenu", LoadSceneMode.Single);
        yield return Wait(()=>GameObject.Find("PlayButton"),"Home did not open");
        yield return null;
    }

    [UnityTest] public IEnumerator MenuSlidesAndDungeonEntry()
    {
        GameplayPixelLayoutTests.SetGameViewSize(new Vector2Int(360,640));
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        Application.runInBackground = true;
        using(var recorder=new EntryCapture())
        using(AccountProgression.UseDisposableProfile(Path.GetFullPath(".utmp/Entry/profile-"+Guid.NewGuid()+".json")))
        {
            Assert.IsTrue(AccountProgression.Current.RememberLesson(DungeonTutorial.LessonId));
            Assert.IsTrue(AccountProgression.Current.RememberLesson(AccountProgression.ShopLessonId));
            yield return OpenMenu();
            recorder.Start("menu-screens");
            yield return new WaitForSecondsRealtime(.3f);
            Tap("ShopButton");
            if (!PresentationPreferences.ReducedMotion) Assert.NotNull(GameObject.Find("NavigationInputShield"));
            yield return Wait(()=>!GameObject.Find("NavigationInputShield"),"Shop failed to settle");
            Assert.NotNull(GameObject.Find("ShopScreen"));
            Assert.IsNull(Object.FindFirstObjectByType<DungeonEntryTransition>());
            yield return new WaitForSecondsRealtime(.5f);
            Tap("Back");
            yield return Wait(()=>!GameObject.Find("ShopScreen"),"Merchant failed to leave");
            yield return new WaitForSecondsRealtime(.35f);
            Tap("CharactersButton");
            Assert.IsNull(GameObject.Find("NavigationInputShield"), "Characters should open immediately");
            yield return new WaitForSecondsRealtime(.5f);
            Tap("CardsTab");
            Assert.IsNull(GameObject.Find("NavigationInputShield"), "Cards should open immediately");
            yield return new WaitForSecondsRealtime(.35f);
            Tap("SpecialGemsTab");
            Assert.IsNull(GameObject.Find("NavigationInputShield"), "Mastery should open immediately");
            yield return new WaitForSecondsRealtime(.35f);
            Tap("BackButton");
            Assert.IsNull(GameObject.Find("NavigationInputShield"), "Back should restore the roster immediately");
            Tap("BackButton");
            yield return Wait(()=>!GameObject.Find("CharacterSelectScreen"),"Roster failed to leave");
            yield return new WaitForSecondsRealtime(.3f);
            recorder.Stop();
            recorder.Start("new-run");
            yield return new WaitForSecondsRealtime(.35f);
            Tap("PlayButton");
            Tap("PlayButton");
            Assert.AreEqual(1,Object.FindObjectsByType<DungeonEntryTransition>(FindObjectsSortMode.None).Length);
            var gem = GameObject.Find("DungeonEntry/Gate/Crystal").GetComponent<RawImage>();
            var gate = gem.transform.parent;
            var children = gate.Cast<Transform>().Select(child => child.name);
            CollectionAssert.AreEquivalent(new[]{"Upper","Lower","Crystal","UpperFacets","LowerFacets","CoreLight","LoadingTip"}, children);
            var tip = gate.Find("LoadingTip").GetComponent<TMPro.TMP_Text>();
            Assert.AreEqual(Color.white, tip.color);
            Assert.IsNotEmpty(tip.text);
            var tipBounds = GameplayPixelLayoutController.ScreenRect(tip.rectTransform);
            Assert.GreaterOrEqual(tipBounds.yMin, Screen.safeArea.yMin);
            Assert.Less(tipBounds.yMax, Screen.height * .2f);
            Assert.AreEqual(Vector2.zero, gem.rectTransform.anchoredPosition);
            Assert.AreSame(Resources.Load<Texture2D>("UI/DungeonEntry/CrystalCycle"), gem.texture);
            Assert.NotNull(gem.texture);
            Assert.AreEqual(FilterMode.Point, gem.texture.filterMode);
            Assert.AreEqual(384, gem.texture.width);
            Assert.AreEqual(480, gem.texture.height);
            Assert.AreEqual(new Vector2(96,96), gem.rectTransform.rect.size, "One native crystal cell at 360 px");
            yield return Wait(()=>RunSession.Current && DungeonEntryTransition.HoldsFirstFormation,"Game did not initialize under the wall");
            var run=RunSession.Current;
            bool sawBanner=false;
            float deadline=Time.realtimeSinceStartup+35;
            while(DungeonEntryTransition.HoldsFirstFormation)
            {
                Assert.Less(Time.realtimeSinceStartup,deadline,"Dungeon introduction stalled");
                Assert.IsEmpty(Object.FindObjectsByType<EnemyActor>(FindObjectsSortMode.None));
                Assert.IsFalse(run.Continuation.CanCapture);
                var banner=GameObject.Find("LocationBanner")?.GetComponent<CanvasGroup>();
                if(banner && banner.alpha>.1f)
                {
                    sawBanner=true;
                    Assert.IsTrue(run.Board.CanCaptureContinuation);
                    Assert.IsTrue(Object.FindFirstObjectByType<DungeonPresentationArt>().HasRenderedScenery);
                    var bar=(RectTransform)banner.transform;
                    var plaque=Object.FindFirstObjectByType<CrystalResonanceHud>().GetComponent<RectTransform>();
                    Assert.Less(GameplayPixelLayoutController.ScreenRect(bar).yMax,
                        GameplayPixelLayoutController.ScreenRect(plaque).yMin,"Location banner clears the score plaque");
                }
                Assert.IsNull(GameObject.Find("ReturnToMenu"),"Entry readiness failed");
                yield return null;
            }
            Assert.IsTrue(sawBanner,"Expected the empty Dungeon and its title before formation one");
            yield return Wait(GameplayPixelLayoutTests.BattleHudReady,"First formation did not settle");
            Assert.AreEqual(1,run.Waves.CurrentWave);
            Assert.IsFalse(run.Board.IsExternalInputBlocked);
            yield return new WaitForSecondsRealtime(.55f);
            recorder.Stop();
            yield return null;
            yield return null;
            Assert.IsTrue(run.Continuation.SaveNow());
            string id=run.RunId;
            yield return OpenMenu();
            Tap("PlayButton");
            Assert.IsFalse(DungeonEntryTransition.HoldsFirstFormation);
            yield return Wait(()=>RunSession.Current && RunSession.Current.InitialStateReady &&
                !RunSession.Current.Continuation.IsRestoring && !Object.FindFirstObjectByType<DungeonEntryTransition>(),"Continue did not settle");
            Assert.AreEqual(id,RunSession.Current.RunId);
            Assert.AreEqual(1,RunSession.Current.Waves.CurrentWave);
        }
        yield return new ExitPlayMode();
    }

    [UnityTest] public IEnumerator InterruptedEntryResumesFirstEncounterOnTallPhone()
    {
        GameplayPixelLayoutTests.SetGameViewSize(new Vector2Int(390,844));
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        yield return new EnterPlayMode();
        bool hadMotion=PlayerPrefs.HasKey(PresentationPreferences.ReducedMotionKey);
        bool oldMotion=PresentationPreferences.ReducedMotion;
        try
        {
            foreach(string phase in new[]{"Loading","Opening","Title","Formation"})
            {
                string path=Path.GetFullPath(".utmp/Entry/interruption-"+Guid.NewGuid()+".json");
                string id;
                using(AccountProgression.UseDisposableProfile(path))
                {
                    Assert.IsTrue(AccountProgression.Current.RememberLesson(DungeonTutorial.LessonId));
                    PresentationPreferences.SetReducedMotion(phase=="Title");
                    yield return OpenMenu();
                    Tap("MenuSettings");
                    Assert.IsNull(GameObject.Find("NavigationInputShield"), "Options should open immediately");
                    Tap("CloseMenuSettings");
                    yield return Wait(()=>!GameObject.Find("MenuSettingsOverlay"),"Settings return");
                    Tap("PlayButton");
                    yield return Wait(()=>RunSession.Current && DungeonEntryTransition.HoldsFirstFormation,"Run journal");
                    var run=RunSession.Current;
                    id=run.RunId;
                    if (phase=="Title")
                    {
                        var still=GameObject.Find("DungeonEntry/Gate/Crystal").GetComponent<RawImage>();
                        Assert.AreEqual(new Rect(0,.8f,.25f,.2f),still.uvRect,
                            "Reduced Motion should hold the intact crystal");
                    }
                    if(phase=="Opening") yield return Wait(()=>GameObject.Find("DungeonEntry/Gate/Upper") &&
                        ((RectTransform)GameObject.Find("DungeonEntry/Gate/Upper").transform).anchoredPosition.y>0,"opening");
                    if(phase=="Title") yield return Wait(()=>GameObject.Find("LocationBanner")?.GetComponent<CanvasGroup>().alpha>.1f,"title");
                    if(phase=="Formation")
                        yield return Wait(()=>Object.FindFirstObjectByType<EnemyActor>(),"first enemy");
                    else
                    {
                        Assert.IsFalse(run.Continuation.CanCapture);
                        Assert.IsTrue(AccountProgression.Current.ActiveRun.AwaitingFirstBoard);
                    }
                    yield return OpenMenu();
                }
                using(AccountProgression.UseDisposableProfile(path))
                {
                    yield return OpenMenu();
                    Tap("PlayButton");
                    if (phase == "Loading")
                    {
                        yield return Wait(() => RunSession.Current && RunSession.Current.Board.IsBusy &&
                            RunSession.Current.GetComponent<RunControlsUI>().SettingsButton, "Continue during the opening drop");
                        var resumed = RunSession.Current;
                        resumed.Continuation.SendMessage("OnApplicationPause", true);
                        yield return null;
                        resumed.Continuation.SendMessage("OnApplicationPause", false);
                        float deadline = Time.realtimeSinceStartup + 6f;
                        while (GameObject.Find("DungeonEntry") && Time.realtimeSinceStartup < deadline) yield return null;
                        Assert.IsNull(GameObject.Find("DungeonEntry"),
                            $"Continue blocked after foregrounding. Busy={resumed.Board.IsBusy}, " +
                            $"settings={resumed.GetComponent<RunControlsUI>().IsModalOpen}, scale={Time.timeScale}");
                        yield return Wait(() => resumed.GetComponent<RunControlsUI>().IsModalOpen, "Options after entry");
                        Assert.Zero(Time.timeScale);
                        Tap("Resume");
                        Assert.Greater(Time.timeScale, 0);
                    }
                    yield return Wait(()=>RunSession.Current && RunSession.Current.Continuation.CanCapture,$"Resumed first formation after {phase}");
                    Assert.AreEqual(id,RunSession.Current.RunId);
                    Assert.NotNull(RunSession.Current.MoveClock);
                    Assert.AreEqual(1,RunSession.Current.Waves.CurrentWave);
                    Assert.IsTrue(RunSession.Current.Waves.IsWaveActive);
                    yield return OpenMenu();
                }
            }
        }
        finally
        {
            if(hadMotion)PresentationPreferences.SetReducedMotion(oldMotion);
            else PlayerPrefs.DeleteKey(PresentationPreferences.ReducedMotionKey);
        }
        yield return new ExitPlayMode();
    }

    private sealed class EntryCapture : IDisposable
    {
        private string folder;
        private double start,last;
        private int count,lastFrame;
        public void Start(string name)
        {
            string output=Environment.GetEnvironmentVariable("DM_ENTRY_CAPTURE");
            if(string.IsNullOrEmpty(output)) return;
            folder=Path.Combine(output,name);
            Directory.CreateDirectory(folder);
            start=Time.realtimeSinceStartupAsDouble;last=-1;count=0;lastFrame=-1;
            EditorApplication.update+=Frame;
        }
        private void Frame()
        {
            double time=Time.realtimeSinceStartupAsDouble-start;
            if(Time.frameCount==lastFrame || time-last<1d/30d) return;
            lastFrame=Time.frameCount;last=time;
            ScreenCapture.CaptureScreenshot(Path.Combine(folder,$"{count++:0000}-{Math.Round(time*1000):000000}.png"));
        }
        public void Stop(){EditorApplication.update-=Frame;}
        public void Dispose()=>Stop();
    }
}

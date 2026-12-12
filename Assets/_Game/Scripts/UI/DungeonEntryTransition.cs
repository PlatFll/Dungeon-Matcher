using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Screen = UnityEngine.Device.Screen;

/// <summary>Menu entry presentation. The board, saved run and first formation retain their gameplay owners.</summary>
public sealed class DungeonEntryTransition : MonoBehaviour
{
    private static DungeonEntryTransition active;
    private static int nextTip;
    private static readonly string[] Tips = {
        "Match four gems in a straight line to create a row or column bomb.",
        "Match an enemy's weakness color to damage it.",
        "Choose one of three cards when you reach a Resonance card milestone."
    };
    private bool fresh;
    private void OnEnable() => SceneManager.sceneLoaded += SceneLoaded;
    private void OnDisable() => SceneManager.sceneLoaded -= SceneLoaded;
    private void SceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single && scene.name != "Game" && scene.name != DungeonTutorial.SceneName)
        {
            StopAllCoroutines();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
    private WaveController firstWave;
    private IDisposable boardBlock;
    private RectTransform root, upper, lower;
    private RawImage crystal, departingTop, departingBottom, departingCore;
    private CanvasGroup wall;
    private ZoneTitleCard titleCard;
    private TMP_Text tip;
    private float elapsed, crystalFrame, opening;
    private const int SplitPose = TransitionCrystalArt.OpenPose;
    private const int CycleFrames = 16;
    private const int CrystalCell = TransitionCrystalArt.Cell;
    private int zoom, tipIndex;
    private Vector2Int screenSize;
    private Rect safe;
    internal static bool IsActive => active;
    public static bool HoldsFirstFormation => (active && active.fresh) || ZoneTitleCard.HoldingDirectOpening;
    public static bool DeferFirstFormation(WaveController waves)
    {
        if (!active || !active.fresh) return false;
        active.firstWave = waves;
        return true;
    }

    public static void Open(bool newRun, bool tutorial = false)
    {
        if (active) return;
        var host = new GameObject("DungeonEntry", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        active = host.AddComponent<DungeonEntryTransition>();
        DontDestroyOnLoad(host);
        active.fresh = newRun;
        active.Build();
        active.StartCoroutine(active.Enter(tutorial));
    }

    private void Build()
    {
        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        root = (RectTransform)transform;
        Stretch("EntryInputShield", root).gameObject.AddComponent<Image>().color = Color.clear;
        var shell = Stretch("Gate", root);
        wall = shell.gameObject.AddComponent<CanvasGroup>();
        upper = Picture("Upper", shell);
        lower = Picture("Lower", shell);
        upper.pivot = new Vector2(.5f, 0);
        lower.pivot = new Vector2(.5f, 1);
        var film = Resources.Load<Texture2D>(TransitionCrystalArt.Cycle);
        crystal = Film("Crystal", shell, film);
        departingTop = Film("UpperFacets", shell, film);
        departingBottom = Film("LowerFacets", shell, film);
        departingCore = Film("CoreLight", shell, film);
        SetFrame(departingTop, 16, CrystalCell);
        SetFrame(departingBottom, 17, CrystalCell);
        SetFrame(departingCore, 18, CrystalCell);
        tipIndex = nextTip++ % Tips.Length;
        tip = GameUi.Label("LoadingTip",shell,Tips[tipIndex],Vector2.one,Vector2.zero,16);
        titleCard = ZoneTitleCard.Create(root, "");
        ApplyLayout();
        wall.alpha = 0;
    }

    private static RectTransform Stretch(string name,Transform parent)
    {
        var rect = GameUi.Rect(name,parent,Vector2.zero,Vector2.zero);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
    private static RectTransform Picture(string name,Transform parent)
    {
        var rect=GameUi.Rect(name,parent,Vector2.zero,Vector2.zero);
        var image=rect.gameObject.AddComponent<Image>();
        image.sprite=Resources.Load<Sprite>("UI/DungeonEntry/"+name);
        image.raycastTarget=false;
        return rect;
    }
    private static RawImage Film(string name, Transform parent, Texture2D texture)
    {
        var image = GameUi.Rect(name, parent, Vector2.zero, Vector2.zero).gameObject.AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        image.enabled = texture;
        return image;
    }
    private static void SetFrame(RawImage image, int index, int pixels)
    {
        if (!image.texture) return;
        int cols = image.texture.width / pixels;
        int rows = image.texture.height / pixels;
        image.uvRect = new Rect((index % cols) / (float)cols, 1f - (index / cols + 1f) / rows,
            1f / cols, 1f / rows);
    }
    private void ApplyLayout()
    {
        screenSize=new Vector2Int(Screen.width,Screen.height);
        safe=Screen.safeArea;
        zoom=TransitionCrystalArt.ScreenZoom(Screen.width,Screen.height);
        upper.sizeDelta=lower.sizeDelta=Vector2.one*(512*zoom);
        crystal.rectTransform.sizeDelta = departingTop.rectTransform.sizeDelta =
            departingBottom.rectTransform.sizeDelta = departingCore.rectTransform.sizeDelta = Vector2.one * (CrystalCell * zoom);
        float width=Mathf.Max(1,safe.width-28*zoom);
        var center=Vector2.right*Mathf.Round(safe.center.x-Screen.width*.5f);
        float y = safe.yMin - Screen.height * .5f + 42 * zoom;
        tip.rectTransform.sizeDelta=new Vector2(width,50*zoom);
        tip.rectTransform.anchoredPosition=center+Vector2.up*Mathf.Round(y);
        PixelTextFitter.ApplyNativeMenu(tip,16*zoom);
    }
    private IEnumerator Enter(bool tutorial)
    {
        yield return Tween(.13f,t=>wall.alpha=t);
        yield return null;
        AsyncOperation load=null;
        try {load=SceneManager.LoadSceneAsync(tutorial ? DungeonTutorial.SceneName : "Game",LoadSceneMode.Single);}
        catch(Exception e){Debug.LogException(e);}
        if(load==null){ShowFailure();yield break;}
        while(!load.isDone){TickCrystal();yield return null;}
        if (tutorial)
        {
            var lesson = DungeonTutorial.Current;
            if (!lesson || lesson.BattleLoad == null) { ShowFailure(); yield break; }
            while (!lesson.BattleLoad.isDone) { TickCrystal(); yield return null; }
        }
        var run=RunSession.Current;
        if(!run){ShowFailure();yield break;}
        if(fresh) boardBlock=run.Board.AcquireExternalInputBlock();
        var scenery=FindFirstObjectByType<DungeonPresentationArt>();
        float wait=0;
        while(run && !(run.InitialStateReady && run.Board.CanCaptureContinuation && scenery &&
            scenery.HasRenderedScenery && (!fresh || firstWave)))
        {
            if(!fresh && (!string.IsNullOrEmpty(run.Continuation.Error) || ZoneTransitionView.Active)) break;
            if(!scenery) scenery=FindFirstObjectByType<DungeonPresentationArt>();
            // A phone can resume with a large delta after backgrounding.
            wait+=Mathf.Min(Time.unscaledDeltaTime,.25f);
            if(wait>30){ShowFailure();yield break;}
            TickCrystal();yield return null;
        }
        if(!run){Destroy(gameObject);yield break;}
        float from=crystalFrame;
        yield return Tween(.18f,t=>{crystalFrame=Mathf.Lerp(from,SplitPose,t); tip.alpha=1-t;});
        if(PresentationPreferences.ReducedMotion) yield return Tween(.16f,t=>wall.alpha=1-t);
        else yield return Tween(.43f,t=>opening=t);
        wall.gameObject.SetActive(false);
        if(fresh)
        {
            titleCard.Title = run.Zone.Definition.displayName;
            titleCard.BindPlaque();
            yield return Tween(.13f, t => titleCard.Alpha = t);
            yield return new WaitForSecondsRealtime(.48f);
            yield return Tween(.2f, t => titleCard.Alpha = 1-t);
            titleCard.gameObject.SetActive(false);
            fresh=false;
            if (tutorial) DungeonTutorial.Current.Begin();
            else firstWave.SpawnCurrentWave();
        }
        Destroy(gameObject);
    }

    private void TickCrystal()
    {
        // Hold the readable intact and open silhouettes at the two ends of their drawn sequences.
        float phase=Mathf.Repeat(elapsed,1.64f);
        crystalFrame = phase < .86f
            ? Mathf.Lerp(0, SplitPose, Mathf.InverseLerp(.14f, .78f, phase))
            : Mathf.Lerp(SplitPose, CycleFrames, Mathf.InverseLerp(.98f, 1.62f, phase));
        tip.text=Tips[(tipIndex+(int)(elapsed/6))%Tips.Length];
    }
    private void LateUpdate()
    {
        if(screenSize.x!=Screen.width || screenSize.y!=Screen.height || safe!=Screen.safeArea) ApplyLayout();
        float distance=Mathf.Ceil(Screen.height*.5f)+1;
        bool reducedMotion=PresentationPreferences.ReducedMotion;
        elapsed+=Mathf.Min(Time.unscaledDeltaTime,.1f);
        upper.anchoredPosition=Vector2.up*Mathf.Round(distance*opening);
        lower.anchoredPosition=-upper.anchoredPosition;
        bool departing=opening>0 && !reducedMotion;
        crystal.enabled=crystal.texture && !departing;
        departingTop.enabled=departingBottom.enabled=departingCore.enabled=crystal.texture && departing;
        SetFrame(crystal, reducedMotion ? 0 : Mathf.RoundToInt(crystalFrame) % CycleFrames, CrystalCell);
        departingTop.rectTransform.anchoredPosition = upper.anchoredPosition;
        departingBottom.rectTransform.anchoredPosition = lower.anchoredPosition;
        departingCore.color=new Color(1,1,1,Mathf.Clamp01(1-opening*4));
    }
    private static IEnumerator Tween(float duration,Action<float> draw)
    {
        for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
        {draw(Mathf.SmoothStep(0,1,t/duration));yield return null;}
        draw(1);
    }
    private void ShowFailure()
    {
        wall.alpha=1;
        tip.gameObject.SetActive(false);
        var stage = GlobalMenuSkin.Root(root,"EntryRecovery",new Vector2(360,640));
        var panel = GameUi.Rect("Panel",stage,new Vector2(304,282),Vector2.zero);
        SettingsMenuArt.Frame(panel,"Couldn't load",282);
        SettingsMenuArt.Body(panel,"Message","Couldn't open the Dungeon. Your saved run is kept.",78,111,24);
        SettingsMenuArt.Action(panel,"ReturnToMenu","Back to menu","Back",205,
            ()=>{SceneManager.LoadScene("MainMenu");Destroy(gameObject);});
    }
    private void OnDestroy()
    {
        boardBlock?.Dispose();
        if(active==this) active=null;
    }
}

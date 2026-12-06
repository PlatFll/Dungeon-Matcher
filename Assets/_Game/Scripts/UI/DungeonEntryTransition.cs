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
        if (mode == LoadSceneMode.Single && scene.name != "Game")
        {
            StopAllCoroutines();
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
    private WaveController firstWave;
    private IDisposable boardBlock;
    private RectTransform root, upper, lower, strip, halo, scorePlaque;
    private Image tipTop, tipBottom;
    private RawImage crystal, departingTop, departingBottom, departingCore, leftFlame, rightFlame;
    private CanvasGroup wall, titleGroup;
    private TMP_Text loading, tip, title;
    private float elapsed, crystalFrame, opening;
    private const int SplitPose = 8;
    private const int CycleFrames = 16;
    private const int GemHeight = 54;
    private int zoom, tipIndex;
    private Vector2Int screenSize;
    private Rect safe;
    public static bool HoldsFirstFormation => active && active.fresh;
    public static bool DeferFirstFormation(WaveController waves)
    {
        if (!HoldsFirstFormation) return false;
        active.firstWave = waves;
        return true;
    }

    public static void Open(bool newRun)
    {
        if (active) return;
        var host = new GameObject("DungeonEntry", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        active = host.AddComponent<DungeonEntryTransition>();
        DontDestroyOnLoad(host);
        active.fresh = newRun;
        active.Build();
        active.StartCoroutine(active.Enter());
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
        halo = Picture("Halo",shell);
        var flames = Resources.Load<Texture2D>("UI/DungeonEntry/BrazierFlames");
        leftFlame = Film("LeftFlame", shell, flames);
        rightFlame = Film("RightFlame", shell, flames);
        var film = Resources.Load<Texture2D>("UI/DungeonEntry/CrystalCycle");
        crystal = Film("Crystal", shell, film);
        departingTop = Film("UpperFacets", shell, film);
        departingBottom = Film("LowerFacets", shell, film);
        departingCore = Film("CoreLight", shell, film);
        SetFrame(departingTop, 16, 128);
        SetFrame(departingBottom, 17, 128);
        SetFrame(departingCore, 18, 128);
        loading = GameUi.Label("Loading",shell,"Loading...",Vector2.one,Vector2.zero,24);
        tipIndex = nextTip++ % Tips.Length;
        tip = GameUi.Label("LoadingTip",shell,Tips[tipIndex],Vector2.one,Vector2.zero,16);
        tipTop = Picture("TipRule",shell).GetComponent<Image>();
        tipBottom = Picture("TipRule",shell).GetComponent<Image>();
        tipBottom.name = "LowerTipRule";
        strip = GameUi.Rect("LocationBanner",root,Vector2.zero,Vector2.zero);
        strip.gameObject.AddComponent<Image>().color = new Color(0,0,0,.58f);
        titleGroup = strip.gameObject.AddComponent<CanvasGroup>();
        titleGroup.alpha = 0;
        title = GameUi.Label("Location",strip,"The Dungeon",Vector2.one,Vector2.zero,24);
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
        zoom=Mathf.Max(1,Mathf.RoundToInt(Screen.width/360f),
            Mathf.CeilToInt(Screen.width/512f),Mathf.CeilToInt(Screen.height/1024f));
        upper.sizeDelta=lower.sizeDelta=Vector2.one*(512*zoom);
        halo.sizeDelta = Vector2.one * (224 * zoom);
        halo.anchoredPosition = Vector2.up * (GemHeight * zoom);
        crystal.rectTransform.sizeDelta = departingTop.rectTransform.sizeDelta =
            departingBottom.rectTransform.sizeDelta = departingCore.rectTransform.sizeDelta = Vector2.one * (256 * zoom);
        leftFlame.rectTransform.sizeDelta = rightFlame.rectTransform.sizeDelta = Vector2.one * (48 * zoom);
        crystal.rectTransform.anchoredPosition = departingCore.rectTransform.anchoredPosition = halo.anchoredPosition;
        float width=Mathf.Max(1,safe.width-28*zoom);
        var center=Vector2.right*Mathf.Round(safe.center.x-Screen.width*.5f);
        loading.rectTransform.sizeDelta=new Vector2(width,36*zoom);
        loading.rectTransform.anchoredPosition=center+Vector2.down*(67*zoom);
        float y=safe.yMin-Screen.height*.5f+Mathf.Min(safe.height*.16f,85*zoom);
        tip.rectTransform.sizeDelta=new Vector2(width,50*zoom);
        tip.rectTransform.anchoredPosition=center+Vector2.up*Mathf.Round(y);
        int ruleWidth = Mathf.Min(248,Mathf.FloorToInt(width/zoom));
        tipTop.rectTransform.sizeDelta=tipBottom.rectTransform.sizeDelta=new Vector2(ruleWidth,10)*zoom;
        tipTop.rectTransform.anchoredPosition=tip.rectTransform.anchoredPosition+Vector2.up*(27*zoom);
        tipBottom.rectTransform.anchoredPosition=tip.rectTransform.anchoredPosition+Vector2.down*(27*zoom);
        strip.sizeDelta=new Vector2(Screen.width,36*zoom);
        PlaceTitle();
        title.rectTransform.sizeDelta=new Vector2(width,36*zoom);
        title.rectTransform.anchoredPosition=center;
        PixelTextFitter.ApplyNativeMenu(title,32*zoom);
        PixelTextFitter.ApplyNativeMenu(loading,32*zoom);
        PixelTextFitter.ApplyNativeMenu(tip,16*zoom);
    }
    private void PlaceTitle()
    {
        float top = safe.yMax - 86 * zoom;
        if (scorePlaque)
        {
            var plaque = GameplayPixelLayoutController.ScreenRect(scorePlaque);
            top = plaque.yMin - plaque.height * .25f - 4 * zoom;
        }
        float center = Mathf.Clamp(top - strip.rect.height * .5f,
            safe.yMin + strip.rect.height * .5f, safe.yMax - strip.rect.height * .5f);
        strip.anchoredPosition = Vector2.up * Mathf.Round(center - Screen.height * .5f);
    }
    private IEnumerator Enter()
    {
        yield return Tween(.13f,t=>wall.alpha=t);
        yield return null;
        AsyncOperation load=null;
        try {load=SceneManager.LoadSceneAsync("Game",LoadSceneMode.Single);}
        catch(Exception e){Debug.LogException(e);}
        if(load==null){ShowFailure();yield break;}
        while(!load.isDone){TickCrystal();yield return null;}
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
        yield return Tween(.18f,t=>{crystalFrame=Mathf.Lerp(from,SplitPose,t); SetTextAlpha(1-t);});
        if(PresentationPreferences.ReducedMotion) yield return Tween(.16f,t=>wall.alpha=1-t);
        else yield return Tween(.43f,t=>opening=t);
        wall.gameObject.SetActive(false);
        if(fresh)
        {
            var hud = FindFirstObjectByType<CrystalResonanceHud>();
            if (hud) scorePlaque = (RectTransform)hud.transform;
            PlaceTitle();
            yield return Tween(.13f,t=>titleGroup.alpha=t);
            yield return new WaitForSecondsRealtime(.48f);
            yield return Tween(.2f,t=>titleGroup.alpha=1-t);
            strip.gameObject.SetActive(false);
            fresh=false;
            firstWave.SpawnCurrentWave();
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
        SetFrame(crystal, reducedMotion ? 0 : Mathf.RoundToInt(crystalFrame) % CycleFrames, 128);
        departingTop.rectTransform.anchoredPosition=halo.anchoredPosition+upper.anchoredPosition;
        // The jewel sits above the wall seam. Give its lower facets the extra
        // clearance they need to travel completely past the bottom screen edge.
        departingBottom.rectTransform.anchoredPosition=halo.anchoredPosition+lower.anchoredPosition
            +Vector2.down*Mathf.Round((GemHeight+4)*zoom*opening);
        departingCore.color=new Color(1,1,1,Mathf.Clamp01(1-opening*4));
        int flicker = reducedMotion ? 0 : Mathf.FloorToInt(elapsed * 8);
        SetFrame(leftFlame, flicker % 6, 48);
        SetFrame(rightFlame, (flicker + 2) % 6, 48);
        leftFlame.rectTransform.anchoredPosition = new Vector2(-146,65)*zoom + upper.anchoredPosition;
        rightFlame.rectTransform.anchoredPosition = new Vector2(146,65)*zoom + upper.anchoredPosition;
    }
    private static IEnumerator Tween(float duration,Action<float> draw)
    {
        for(float t=0;t<duration;t+=Time.unscaledDeltaTime)
        {draw(Mathf.SmoothStep(0,1,t/duration));yield return null;}
        draw(1);
    }
    private void SetTextAlpha(float alpha)
    {
        loading.alpha=tip.alpha=alpha;
        tipTop.color=tipBottom.color=new Color(1,1,1,alpha);
        halo.GetComponent<Image>().color=new Color(1,1,1,alpha);
    }
    private void ShowFailure()
    {
        wall.alpha=1;
        loading.text="Couldn't open the Dungeon";
        tip.text="Your saved run is kept.";
        GameUi.Button("ReturnToMenu",root,"Back to menu",new Vector2(180,40)*zoom,
            Vector2.down*(120*zoom),()=>{SceneManager.LoadScene("MainMenu");Destroy(gameObject);});
    }
    private void OnDestroy()
    {
        boardBlock?.Dispose();
        if(active==this) active=null;
    }
}

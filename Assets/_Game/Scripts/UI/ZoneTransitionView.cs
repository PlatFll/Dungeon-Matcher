using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

/// <summary>Crystal/smoke presentation. The caller owns destination selection and saving.</summary>
public sealed class ZoneTransitionView : MonoBehaviour
{
    public static ZoneTransitionView Active { get; private set; }
    public static ZoneTransitionView Create(RunSession owner)
    {
        if(Active!=null) return Active;
        var go=new GameObject("ZoneTravelPresentation",typeof(RectTransform));
        DontDestroyOnLoad(go);
        var view=go.AddComponent<ZoneTransitionView>();view.run=owner;view.controls=owner.GetComponent<RunControlsUI>();
        return view;
    }
    public bool IsPlaying { get; private set; }
    public string Phase { get; private set; } = "Idle";
    public float Cover { get; private set; }
    public bool PreparationSucceeded { get; private set; }
    private RunSession run;
    private RunControlsUI controls;
    private IDisposable input;
    private RectTransform root,crystal;
    private Image veil;
    private RawImage crystalImage;
    private Texture2D handoffFilm, cycleFilm, burstFilm;
    private CrystalResonanceHud sourceHud;
    private Rect sourcePixels;
    private float coveredAt;
    private bool resumedCover, applicationPaused, hadFocus, lostFocus;
    private bool PresentationPaused => applicationPaused || lostFocus || (controls && controls.IsModalOpen);
    private ZoneTitleCard title;
    private bool announced;
    private readonly List<(CanvasGroup group, float alpha, bool temporary)> arrivingSlots = new();
    private Canvas canvas;
    // Keep the next zone's Resources dependencies resident across scene activation.
    private ScriptableObject arrivalArt;
    private static string ArrivalArtPath(string zoneId) => zoneId switch
    {
        "dungeon" => DungeonPixelLabBattleArt.DungeonPath,
        "magical-forest" => DungeonPixelLabBattleArt.ForestPath,
        "ironvein-excavation" => IronveinBattleAssembly.ResourcePath,
        "frostwake-peaks" => SnowyMountainBattleAssembly.ResourcePath,
        "drowned-court" => DrownedCourtBattleAssembly.ResourcePath,
        _ => null
    };
    private float priorScale,elapsed;
    private readonly List<RectTransform> clouds=new List<RectTransform>(),sparks=new List<RectTransform>();
    private readonly List<RawImage> cloudImages=new List<RawImage>();
    private readonly List<Image> sparkImages=new List<Image>();
    private readonly List<Vector2> cloudPositions=new List<Vector2>();

    public bool TryPlay(string destinationName,Func<bool> prepareUnderCover=null,bool revealOnly=false, string destinationZoneId=null,
        bool resumeUnderCover=false)
    {
        if(IsPlaying) return false;
        if(run==null || run.IsFinished || controls?.GameplayCanvas==null || controls.IsModalOpen ||
            run.Board.IsBusy || run.Board.IsExternalInputBlocked || run.Continuation?.IsRestoring==true) return false;
        IsPlaying=true;Active=this;PreparationSucceeded=false;elapsed=0;
        priorScale=Time.timeScale;Time.timeScale=0;
        input=run.Board.AcquireExternalInputBlock();run.CancelTargeting();
        resumedCover=revealOnly || resumeUnderCover;
        hadFocus=Application.isFocused;
        Build(destinationName);
        if (!resumedCover && crystalImage.texture)
        {
            var hud=FindFirstObjectByType<CrystalResonanceHud>();
            if(hud && hud.TakeCrystal(out sourcePixels))
            {
                sourceHud=hud;
                if(hud.CrystalDensity>1)
                {
                    var film=Resources.Load<Texture2D>("UI/Transition/TravelCrystal_"+hud.CrystalDensity+"x");
                    if(film) handoffFilm=film;
                }
            }
        }
        StartCoroutine(Play(prepareUnderCover,revealOnly,destinationZoneId));return true;
    }
    private static RectTransform Stretch(string name,Transform parent)
    {
        var rect=GameUi.Rect(name,parent,Vector2.zero,Vector2.zero);
        rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=rect.offsetMax=Vector2.zero;return rect;
    }
    private void Build(string destinationName)
    {
        var source=controls.GameplayCanvas;
        root=(RectTransform)transform;root.name="ZoneTransition";
        canvas=root.gameObject.AddComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder=source.sortingOrder+200;
        var scaler=root.gameObject.AddComponent<CanvasScaler>();var original=source.GetComponent<CanvasScaler>();
        if(original!=null) {scaler.uiScaleMode=original.uiScaleMode;scaler.referenceResolution=original.referenceResolution;
            scaler.screenMatchMode=original.screenMatchMode;scaler.matchWidthOrHeight=original.matchWidthOrHeight;scaler.scaleFactor=original.scaleFactor;}
        root.gameObject.AddComponent<GraphicRaycaster>();root.gameObject.AddComponent<Image>().color=Color.clear;
        veil=Stretch("OpaqueSmokeCoverage",root).gameObject.AddComponent<Image>();veil.raycastTarget=false;veil.color=Color.clear;
        var smoke=Resources.Load<Texture2D>("UI/Transition/TravelSmoke");
        for(int y=0;y<9;y++) for(int x=0;x<5;x++)
        {
            var cloud=GameUi.Rect("Smoke_"+x+"_"+y,root,Vector2.zero,Vector2.zero);
            var image=cloud.gameObject.AddComponent<RawImage>();image.texture=smoke;image.enabled=smoke;image.raycastTarget=false;image.color=Color.clear;
            cloudImages.Add(image); clouds.Add(cloud);
            cloudPositions.Add(new Vector2(x/4f-.5f+(y%2==0?-.045f:.045f),y/8f-.5f+.019f*Mathf.Sin(x*4+y)));
        }
        for(int i=0;i<18;i++)
        {
            var spark=GameUi.Rect("BurstSpark_"+i,root,new Vector2(3,3),Vector2.zero);
            var image=spark.gameObject.AddComponent<Image>();image.color=Color.clear;image.raycastTarget=false;sparkImages.Add(image);sparks.Add(spark);
        }
        crystal=GameUi.Rect("TravelCrystal",root,Vector2.zero,Vector2.zero);
        handoffFilm=Resources.Load<Texture2D>("UI/Transition/TravelCrystal");
        cycleFilm=Resources.Load<Texture2D>(TransitionCrystalArt.Cycle);
        burstFilm=Resources.Load<Texture2D>(TransitionCrystalArt.Burst);
        crystalImage=crystal.gameObject.AddComponent<RawImage>();crystalImage.texture=handoffFilm;
        crystalImage.enabled=crystalImage.texture;crystalImage.raycastTarget=false;
        title = ZoneTitleCard.Create(root, destinationName);
    }
    private IEnumerator Play(Func<bool> prepare,bool revealOnly,string destinationZoneId)
    {
        try
        {
            if(!resumedCover)
            {
                Phase="Charging";Draw(0,0,0);yield return null;
                yield return Animate(.55f,t=>Draw(0,t,0));
                Phase="Covering";yield return Animate(.4f,t=>Draw(t,1,0));
            }
            coveredAt=elapsed;Phase="Covered";Draw(1,1,0);
            // Present the opaque frame before checkpoint serialization or scene activation.
            yield return null;
            string artPath = ArrivalArtPath(destinationZoneId);
            if (!revealOnly && artPath != null)
            {
                var load = Resources.LoadAsync<ScriptableObject>(artPath);
                while (!load.isDone)
                {
                    TickCoveredSmoke();
                    yield return null;
                }
                arrivalArt = load.asset as ScriptableObject;
            }
            while(PresentationPaused) yield return null;
            var source = run;
            try { PreparationSucceeded=prepare==null || prepare(); }
            catch(Exception exception) { Debug.LogException(exception);PreparationSucceeded=false; }
            if(!PreparationSucceeded) title.Title="Travel interrupted";
            yield return null;
            if (PreparationSucceeded && destinationZoneId != null)
            {
                DungeonPresentationArt scenery = null;
                while (true)
                {
                    var current = RunSession.Current;
                    if (current != null && (revealOnly || current != source) &&
                        current.Zone?.Definition?.zoneId == destinationZoneId && current.Travel.State.stage == 2)
                    {
                        Rebind();
                        if (current.Continuation.IsRestoring && !string.IsNullOrEmpty(current.Continuation.Error))
                            yield break; // Let the saved-run recovery UI take over.
                        if (controls != null && !PresentationPaused && current.InitialStateReady &&
                            !current.Continuation.IsRestoring)
                        {
                            if (!announced)
                            {
                                title.Title = current.Zone.Definition.displayName;
                                title.BindPlaque();
                                yield return Animate(.13f, t => Draw(1, 1, t));
                                yield return Animate(.48f, t => Draw(1, 1, 1));
                                announced = true;
                            }
                            current.Travel.AllowCoveredOpening();
                            if (!scenery) scenery = FindFirstObjectByType<DungeonPresentationArt>();
                            if (current.Waves.IsWaveActive && current.Waves.CurrentWave == current.Travel.State.visitStartWave &&
                                current.Continuation.CanCapture && scenery != null && scenery.HasRenderedScenery)
                                break;
                        }
                    }
                    TickCoveredSmoke();
                    yield return null;
                }
            }
            Rebind();Time.timeScale=0;
            if (sourceHud) sourceHud.ReturnCrystal();
            sourceHud=null;
            if (announced) HideArrivingFormation();
            Phase="Revealing";yield return Animate(.45f,t=>Draw(1-t,1-t,announced ? 1 : t));
            Phase="Title";yield return Animate(announced ? .2f : .7f,t=>Draw(0,0,1-t));
            if (arrivingSlots.Count > 0)
            {
                float duration = .12f + .14f * (arrivingSlots.Count - 1);
                yield return Animate(duration, t =>
                {
                    for (int i = 0; i < arrivingSlots.Count; i++)
                    {
                        var slot = arrivingSlots[i];
                        if (slot.group) slot.group.alpha = slot.alpha * Mathf.Clamp01((t * duration - i * .14f) / .12f);
                    }
                });
            }
        }
        finally { Release(); }
    }
    private void TickCoveredSmoke()
    {
        if (PresentationPaused) return;
        elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
        Draw(1, 1, announced ? 1 : 0);
    }
    private void Rebind()
    {
        if(RunSession.Current==null || RunSession.Current==run) return;
        input?.Dispose();run=RunSession.Current;controls=run.GetComponent<RunControlsUI>();
        input=run.Board.AcquireExternalInputBlock();
    }
    private void Update()
    {
        if(IsPlaying && SceneManager.GetActiveScene().name!="Game") {StopAllCoroutines();Release();}
    }
    private void OnApplicationPause(bool paused) => applicationPaused=paused;
    private void OnApplicationFocus(bool focused)
    {
        hadFocus |= focused;
        lostFocus=hadFocus && !focused;
    }
    private IEnumerator Animate(float seconds,Action<float> draw)
    {
        float time=0;
        while(time<seconds)
        {
            if(controls==null || run==null || run.IsFinished) yield break;
            if(!PresentationPaused)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, .05f);
                time += dt; elapsed += dt; draw(Mathf.Clamp01(time/seconds));
            }
            yield return null;
        }
        draw(1);
    }
    private void Draw(float cover,float gem,float label)
    {
        if(root==null) return;
        Cover=cover;bool reduced=PresentationPreferences.ReducedMotion;
        float scale=Mathf.Max(.001f,canvas.scaleFactor),pixel=1/scale;
        Vector2 origin=Vector2.zero;
        float startZoom=1;
        if(sourcePixels.width>0)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(root,sourcePixels.center,null,out origin);
            origin-=root.rect.center;
            startZoom=sourcePixels.width/20f;
        }
        DrawCrystal(cover, gem, reduced, origin, startZoom, pixel);
        veil.color=new Color(.18f,.12f,.23f,cover);
        Vector2 extent=new Vector2(Screen.width/scale,Screen.height/scale);
        float size=Mathf.Max(1,Mathf.Ceil(Screen.width/3.7f/64))*64*pixel;
        for(int i=0;i<clouds.Count;i++)
        {
            Vector2 end=Vector2.Scale(cloudPositions[i],extent);
            float lag=Mathf.Min(.48f,cloudPositions[i].magnitude*.63f);
            float billow=Mathf.SmoothStep(0,1,Mathf.InverseLerp(lag,1,cover));
            var cloud=clouds[i];cloud.sizeDelta=Vector2.one*(size+(i%3)*32*pixel);
            cloud.localScale=new Vector3(i%2==0?1:-1,1,1);
            var p=reduced?end:Vector2.Lerp(end*.36f,end,billow);
            if (!reduced)
            {
                float phase = elapsed * 2.2f + i * 1.7f;
                p += new Vector2(Mathf.Sin(phase) * 9f, Mathf.Cos(phase * .8f) * 7f) * (cover * pixel);
            }
            cloud.anchoredPosition=new Vector2(Mathf.Round(p.x*scale)/scale,Mathf.Round(p.y*scale)/scale);
            int exposure=reduced ? i%8 : (Mathf.FloorToInt(elapsed*9.5f)+i*3)%8;
            SetCell(cloudImages[i],exposure,4,2);
            float shade=.5f+.13f*(i%3);
            cloudImages[i].color=new Color(shade,shade*.93f,shade+.13f,reduced?cover:billow);
        }
        for(int i=0;i<sparks.Count;i++)
        {
            float t=Mathf.InverseLerp(.18f+i%3*.045f,.96f,gem);
            float angle=i*2.399963f,radius=(8+25*t)*(1+i%3*.25f)*startZoom*pixel;
            sparks[i].sizeDelta=Vector2.one*((1+i%2)*startZoom*pixel);
            sparks[i].anchoredPosition=origin+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
            sparkImages[i].color=new Color(1,1,1,!reduced && Phase=="Charging" && t>0 ? 1-t : 0);
        }
        title.Alpha = label;
    }

    private void DrawCrystal(float cover, float charge, bool reduced, Vector2 origin, float hudZoom, float pixel)
    {
        bool departing = Phase == "Charging" || Phase == "Covering";
        int zoom = TransitionCrystalArt.ScreenZoom(Screen.width, Screen.height);
        float flight = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.22f, .82f, charge));
        bool atPlaque = departing && handoffFilm && (reduced || flight == 0 || !cycleFilm);
        bool bursting = !reduced && Phase == "Covering" && burstFilm;
        float opacity = 1;
        float size;
        if (atPlaque)
        {
            crystalImage.texture = handoffFilm;
            SetCell(crystalImage, reduced ? 0 : Mathf.Min(2, Mathf.RoundToInt(charge * 9)), 4, 4);
            size = 48 * hudZoom;
            crystal.anchoredPosition = origin;
            opacity = 1-cover;
        }
        else if (bursting)
        {
            crystalImage.texture = burstFilm;
            SetCell(crystalImage, Mathf.RoundToInt(cover * 8), 3, 3);
            crystal.anchoredPosition = Vector2.zero;
            size = TransitionCrystalArt.BurstCell * zoom;
            opacity = 1-Mathf.InverseLerp(.82f,1,cover);
        }
        else
        {
            crystalImage.texture = cycleFilm;
            float scale = departing ? Mathf.Lerp(hudZoom / 3f, zoom, flight) : zoom;
            size = TransitionCrystalArt.Cell * scale;
            crystal.anchoredPosition = departing ? Vector2.Lerp(origin,Vector2.zero,flight) : Vector2.zero;
            int pose = departing && !reduced ? Mathf.RoundToInt(TransitionCrystalArt.OpenPose *
                Mathf.InverseLerp(.45f,.96f,charge)) : 0;
            SetCell(crystalImage, pose, 4, 5);
            if (!departing)
            {
                // A resumed trip begins under an opaque cover. Do not replay its departure burst.
                opacity = resumedCover ? cover : reduced ? cover * Mathf.Clamp01((elapsed-coveredAt)/.18f) : 0;
            }
            else if (Phase == "Covering") opacity = 1-cover;
        }
        crystal.sizeDelta = Vector2.one * (size * pixel);
        crystalImage.enabled = crystalImage.texture && opacity > 0;
        crystalImage.color = new Color(1,1,1,opacity);
    }

    private void HideArrivingFormation()
    {
        // Bind and checkpoint real enemies under cover, then reveal their slots on the paused presentation clock.
        var waves = run.Waves;
        var order = WaveController.EntranceOrder(waves.EncounterSeed, waves.CurrentWave, waves.ActiveEnemies.Count);
        foreach (int index in order)
        {
            var slot = waves.ActiveEnemies[index].GetComponentInParent<EnemySlotUI>();
            if (!slot) continue;
            bool temporary = !slot.TryGetComponent<CanvasGroup>(out var group);
            if (temporary) group = slot.gameObject.AddComponent<CanvasGroup>();
            arrivingSlots.Add((group, group.alpha, temporary));
            group.alpha = 0;
        }
    }
    private static void SetCell(RawImage image,int frame,int columns,int rows)
    {
        image.uvRect=new Rect((frame%columns)/(float)columns,1-(frame/columns+1f)/rows,1f/columns,1f/rows);
    }
    private void Release()
    {
        if(!IsPlaying) return;
        IsPlaying=false;Phase="Idle";Cover=0;input?.Dispose();input=null;
        if(Active==this) Active=null;
        if(sourceHud) sourceHud.ReturnCrystal();
        sourceHud=null;
        foreach (var slot in arrivingSlots)
        {
            if (!slot.group) continue;
            slot.group.alpha = slot.alpha;
            if (slot.temporary) Destroy(slot.group);
        }
        arrivingSlots.Clear();
        arrivalArt = null;
        clouds.Clear();cloudPositions.Clear();sparks.Clear();
        if(controls!=null && controls.IsModalOpen) controls.RestoreTimeAfterTransition(priorScale);
        else if(Time.timeScale==0) Time.timeScale=priorScale;
        Destroy(gameObject);
    }
    private void OnDisable() {StopAllCoroutines();Release();}
}

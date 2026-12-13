using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Presentation beneath the existing WaveTracker owner. Never awards or gates gameplay.</summary>
[DisallowMultipleComponent]
public sealed class CrystalResonanceHud : MonoBehaviour
{
    private CrystalResonanceRuntime resonance;
    private RectTransform root, track;
    private TMP_Text score;
    private string aimPrompt;
    private Image committed, pending, crystal;
    private Image[] notches;
    private readonly UIPixelParticle[] motes = new UIPixelParticle[28];
    private Vector2 priorSize;
    // X is banked Resonance. Y is the endpoint including provisional mastery.
    private Vector2 displayedFill, targetFill, fillVelocity;
    private float priorScale, phase, emission, trackWidth, pixel = 1;
    private int previousCharge, previousMask, serial;
    private bool reduced, handedOff;
    private Sprite star, cleanCrystal, risingCrystal, chargedCrystal, upcoming, queued, claimed;
    public int CrystalDensity { get; private set; }
    private const string Art = "UI/Transition/";
    private CrystalResonanceSnapshot displayedState;
    private int displayedVisit;
    private static readonly Color Pale = new Color32(246,173,207,255);
    private static readonly Color Light = new Color32(255,224,255,255);

    public void Initialize(TMP_Text existingScore)
    {
        resonance = RunSession.Current.Resonance; root = (RectTransform)transform; score = existingScore;
        crystal = Picture("ResonanceStoryCrystal", root, Color.white);
        SetCrystalDensity(1);
        upcoming = Resources.Load<Sprite>(Art + "DiamondUpcoming");
        queued = Resources.Load<Sprite>(Art + "DiamondQueued");
        claimed = Resources.Load<Sprite>(Art + "DiamondClaimed");
        crystal.sprite = cleanCrystal; crystal.preserveAspect = true;
        star = Resources.Load<Sprite>("UI/Transition/ChargeStar");
        track = GameUi.Rect("ResonanceTrack", root, Vector2.zero, Vector2.zero);
        var well = track.gameObject.AddComponent<Image>(); well.sprite = Resources.Load<Sprite>(Art + "ScoreTrack"); well.type = Image.Type.Sliced; well.color = Color.white; well.raycastTarget = false;
        committed = Picture("Committed", track, Color.white);
        committed.sprite = Resources.Load<Sprite>(Art + "ScoreFill"); committed.type = Image.Type.Sliced; pending = Picture("Provisional", track, Pale);
        notches = new Image[resonance.Tuning.milestones.Length];
        for (int i = 0; i < notches.Length; i++) notches[i] = Picture("CardNotch" + resonance.Tuning.milestones[i], track, Color.white);
        score.textWrappingMode = TextWrappingModes.NoWrap;
        for (int i = 0; i < motes.Length; i++)
        {
            var r = GameUi.Rect("ResonancePixel" + i, root, Vector2.one, Vector2.zero);
            r.gameObject.AddComponent<Image>().raycastTarget = false;
            motes[i] = r.gameObject.AddComponent<UIPixelParticle>(); motes[i].Stop();
        }
        previousCharge = resonance.Committed; previousMask = resonance.State.triggeredMask;
        resonance.Changed += Changed; resonance.MasteryEarned += Mastery; resonance.CapstoneApproaching += Approaching;
        Changed(); Layout();
    }
    private static Image Picture(string name, Transform parent, Color color)
    {
        var rect = GameUi.Rect(name, parent, Vector2.zero, Vector2.zero);
        var image = rect.gameObject.AddComponent<Image>(); image.color = color; image.raycastTarget = false; return image;
    }
    private static void Position(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0,1);
        rect.anchoredPosition = new Vector2(x,-y); rect.sizeDelta = new Vector2(width,height);
    }
    // Choose a registered drawing whose texels occupy whole screen pixels.
    private void SetCrystalDensity(int physicalPixels)
    {
        int density = physicalPixels % 3 == 0 ? 3 : physicalPixels % 2 == 0 ? 2 : 1;
        if (CrystalDensity == density) return;
        string suffix = density == 1 ? "" : "_" + density + "x";
        cleanCrystal = Resources.Load<Sprite>(Art + "ScoreCrystal" + suffix);
        risingCrystal = Resources.Load<Sprite>(Art + "ScoreCrystalRising" + suffix);
        chargedCrystal = Resources.Load<Sprite>(Art + "ScoreCrystalCharged" + suffix);
        if (density > 1 && (!cleanCrystal || !risingCrystal || !chargedCrystal))
        {
            CrystalDensity = 0;
            SetCrystalDensity(1);
            return;
        }
        CrystalDensity = density;
    }
    private void Layout()
    {
        float scale = score != null && score.canvas != null ? score.canvas.rootCanvas.scaleFactor : 1;
        if (priorSize == root.rect.size && Mathf.Approximately(priorScale,scale)) return;
        priorSize = root.rect.size; priorScale = scale;
        // Existing sparks use the previous plaque's pixel spacing.
        foreach (var mote in motes) if (mote.IsPlaying) mote.Stop();
        float w = root.rect.width, h = root.rect.height;
        pixel = h / BattlePresentationSkin.ScorePlaqueHeight;
        SetCrystalDensity(Mathf.Max(1,Mathf.RoundToInt(pixel*scale)));
        RefreshCrystal();
        // The plaque edges are already on physical pixels. On safe-area layouts
        // its width can end partway through a native texel.
        Position(crystal.rectTransform, w-28*pixel, 6*pixel, 20*pixel, 26*pixel);
        float left = 12*pixel;
        trackWidth = Mathf.Max(pixel, Mathf.Floor((crystal.rectTransform.anchoredPosition.x-left)/pixel-7)*pixel);
        Position(score.rectTransform, left, 4*pixel, trackWidth, 19*pixel);
        score.alignment = TextAlignmentOptions.MidlineLeft;
        RefreshScore();
        Position(track,left,25*pixel,trackWidth,7*pixel);
        var well = track.GetComponent<Image>();
        if (well.sprite != null)
            committed.pixelsPerUnitMultiplier = well.pixelsPerUnitMultiplier =
                score.canvas.referencePixelsPerUnit / (well.sprite.pixelsPerUnit * pixel);
        for (int i=0;i<notches.Length;i++)
        {
            float x=Mathf.Round(trackWidth*resonance.Tuning.milestones[i]/resonance.Tuning.capacity/pixel)*pixel;
            Position(notches[i].rectTransform,x-2.5f*pixel,pixel,5*pixel,5*pixel);
            GameplayPixelGrid.Snap(notches[i].rectTransform);
        }
        DrawFill();
    }
    // On a compact control strip the normal targeting caption cannot fit.
    // Borrow only the score text until aim ends. Leave the bar and crystal live.
    internal void SetAimPrompt(string prompt)
    {
        if (aimPrompt == prompt) return;
        aimPrompt = prompt;
        if (score && resonance != null) RefreshScore();
    }

    private void RefreshScore()
    {
        if (aimPrompt != null)
        {
            score.text = aimPrompt;
            PixelTextFitter.ApplyNativeMenu(score, 20 * pixel, true);
            return;
        }
        float scale=score.canvas!=null?Mathf.Max(.01f,score.canvas.rootCanvas.scaleFactor):1;
        string em=(Mathf.Max(1,Mathf.FloorToInt(pixel*scale*.80f))*16/scale).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture);
        string value = resonance.RunScore.ToString("N0");
        score.richText = true;
        score.text = "<size=" + em + ">SCORE</size> " + value;
        PixelTextFitter.ApplyNativeMenu(score, 26 * pixel);
        if (score.preferredWidth > score.rectTransform.rect.width)
        {
            score.text = value + " PTS";
            if (score.preferredWidth > score.rectTransform.rect.width)
            {
                score.text = value;
                PixelTextFitter.ApplyNativeMenu(score,26*pixel,true);
            }
        }
    }
    private void Changed()
    {
        RefreshScore();
        bool replaced=displayedState!=resonance.State || displayedVisit!=resonance.State.visit;
        displayedState=resonance.State; displayedVisit=displayedState.visit;
        float capacity = resonance.Tuning.capacity;
        targetFill = new Vector2(Mathf.Clamp01(resonance.Committed / capacity),
            Mathf.Clamp01((resonance.Committed + resonance.Pending) / capacity));
        if (replaced || PresentationPreferences.ReducedMotion)
        {
            displayedFill = targetFill;
            fillVelocity = Vector2.zero;
        }
        else if (targetFill.y < displayedFill.y)
        {
            // Discarded mastery should disappear as soon as the game revokes it.
            displayedFill.y = targetFill.y;
            fillVelocity.y = 0;
        }
        if (replaced)
        {
            phase=emission=0;
            foreach (var mote in motes) mote.Stop();
        }
        if (!replaced && resonance.State.triggeredMask != previousMask)
        { CombatAudioController.PlayMechanism(CombatSoundCue.ResonanceNotch); }
        if (!replaced && previousCharge < resonance.Tuning.capacity && resonance.Committed >= resonance.Tuning.capacity)
        { CombatAudioController.PlayMechanism(CombatSoundCue.ResonanceFull); }
        previousCharge=resonance.Committed; previousMask=resonance.State.triggeredMask;
        DrawFill();
        for (int i=0;i<notches.Length;i++)
            notches[i].sprite = (resonance.State.claimedMask & (1<<i)) != 0 ? claimed :
                (resonance.State.triggeredMask & (1<<i)) != 0 ? queued : upcoming;
        RefreshCrystal();
    }
    private void RefreshCrystal()
    {
        float fraction = resonance.Committed / (float)resonance.Tuning.capacity;
        crystal.sprite = fraction >= .95f && chargedCrystal ? chargedCrystal :
            fraction >= .5f && risingCrystal ? risingCrystal : cleanCrystal;
    }
    private void DrawFill()
    {
        if (trackWidth <= 0) return;
        float fill = Mathf.Round(trackWidth * displayedFill.x / pixel) * pixel;
        float preview = Mathf.Round(trackWidth * displayedFill.y / pixel) * pixel;
        Position(committed.rectTransform, 0, 0, fill, track.rect.height);
        Position(pending.rectTransform, fill, 0, Mathf.Max(0, preview-fill), track.rect.height);
    }
    private void Mastery(ResonanceMastery earned)
    {
        CombatAudioController.PlayMechanism(CombatSoundCue.ResonanceMastery);
        if (PresentationPreferences.ReducedMotion) return;
        var mote=FreeMote(); if (mote==null) return;
        mote.GetComponent<Image>().sprite=null;
        var canvas=score.canvas.rootCanvas;
        var screen=Camera.main!=null ? (Vector2)Camera.main.WorldToScreenPoint(resonance.LastMasteryOrigin) : (Vector2)resonance.LastMasteryOrigin;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root,screen,canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,out var start);
        start-=root.rect.center;
        Vector2 end=(Vector2)track.localPosition+new Vector2(trackWidth*.5f,-track.rect.height*.5f)-root.rect.center;
        mote.PlayToward(start,end,.4f,2*pixel,Light,pixel);
    }
    private void Approaching()
    {
        CombatAudioController.PlayMechanism(CombatSoundCue.CapstoneApproach);
    }
    public void Tick()
    {
        if (resonance == null || score == null) return;
        Layout();
        bool nowReduced=PresentationPreferences.ReducedMotion;
        if (nowReduced && !reduced) foreach (var mote in motes) mote.Stop();
        reduced=nowReduced;
        if (displayedFill != targetFill)
        {
            displayedFill = Vector2.SmoothDamp(displayedFill, targetFill, ref fillVelocity,
                .18f, Mathf.Infinity, Time.unscaledDeltaTime);
            if (reduced || (targetFill - displayedFill).sqrMagnitude < .0000001f)
            {
                displayedFill = targetFill;
                fillVelocity = Vector2.zero;
            }
            DrawFill();
        }
        float dt=Time.deltaTime;
        if (dt<=0 || handedOff || (Application.isMobilePlatform && !Application.isFocused) ||
            RunSession.Current?.Continuation?.IsRestoring==true) return;
        phase+=dt;
        pending.color=reduced || (int)(phase*4)%2==0 ? Pale : Light;
        float charge=resonance.Committed/(float)resonance.Tuning.capacity;
        for (int i=0;i<notches.Length;i++)
        {
            bool near = notches[i].sprite == upcoming && resonance.Committed >= resonance.Tuning.milestones[i]-4;
            notches[i].color = near && !reduced && (int)(phase*2)%2==1 ? new Color32(220,220,238,255) : Color.white;
        }
        if (reduced) return;
        // A bounded local pool; no gameplay randomness, blurred particles or per-frame spawning allocations.
        if (charge>=.25f)
        {
            float intensity=Mathf.InverseLerp(.25f,1,charge);
            emission+=Mathf.Min(dt,.1f)*Mathf.Lerp(1.3f,20,intensity*intensity);
            if (emission>=1) { int count=Mathf.FloorToInt(emission); emission-=count; Burst(count); }
        }
    }
    private UIPixelParticle FreeMote()
    { foreach(var mote in motes) if (!mote.IsPlaying) return mote; return null; }
    private void Burst(int count)
    {
        if (PresentationPreferences.ReducedMotion || Time.timeScale<=0) return;
        for(int i=0;i<count;i++)
        {
            var mote=FreeMote();if(mote==null)return;
            serial=(serial+1)%360;
            float angle=serial*2.399963f;
            Vector2 outward=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            var rect=crystal.rectTransform;
            Vector2 center=(Vector2)root.InverseTransformPoint(rect.TransformPoint(rect.rect.center))-root.rect.center;
            Vector2 start=center+Vector2.Scale(outward,rect.rect.size)*.40f;
            bool isStar=serial%6==0;
            mote.GetComponent<Image>().sprite=isStar?star:null;
            mote.Play(start,outward*(14+serial%12)*pixel,.34f+serial%4*.05f,
                (isStar?3:1+serial%2)*pixel,Color.white,true,pixel);
        }
    }
    public bool TakeCrystal(out Rect screenRect)
    {
        screenRect=default;
        if (handedOff || !crystal || !crystal.sprite || !isActiveAndEnabled) return false;
        screenRect=GameplayPixelLayoutController.ScreenRect(crystal.rectTransform);
        if (screenRect.width<=0 || screenRect.height<=0) return false;
        handedOff=true; crystal.enabled=false;
        foreach(var mote in motes) mote.Stop();
        return true;
    }
    public void ReturnCrystal()
    {
        handedOff=false; crystal.enabled=true; emission=0;
    }
    private void OnDestroy()
    {
        if(resonance==null)return;
        resonance.Changed-=Changed;resonance.MasteryEarned-=Mastery;resonance.CapstoneApproaching-=Approaching;
    }
}

using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Presentation beneath the existing WaveTracker owner. Never awards or gates gameplay.</summary>
[DisallowMultipleComponent]
public sealed class CrystalResonanceHud : MonoBehaviour
{
    private CrystalResonanceRuntime resonance;
    private RectTransform root, track;
    private TMP_Text score, notice;
    private Image committed, pending, crystal, highlight, noticeBacking, fillEdge;
    private Image[] notches;
    private readonly UIPixelParticle[] motes = new UIPixelParticle[28];
    private Vector2 priorSize;
    private float priorScale, phase, emission, flash, noticeTime, trackWidth, pixel = 1;
    private int previousCharge, previousMask, serial;
    private bool reduced, handedOff;
    private Sprite star;
    private CrystalResonanceSnapshot displayedState;
    private int displayedVisit;
    private string pendingNotice = "";
    private static readonly Color Pink = new Color32(208,44,123,255);
    private static readonly Color Pale = new Color32(246,173,207,255);
    private static readonly Color Light = new Color32(255,224,255,255);
    private static readonly Color Gold = new Color32(197,136,38,255);

    public void Initialize(TMP_Text existingScore)
    {
        resonance = RunSession.Current.Resonance; root = (RectTransform)transform; score = existingScore;
        crystal = Picture("ResonanceStoryCrystal", root, Color.white);
        crystal.sprite = Resources.Load<Sprite>("UI/Transition/ScoreCrystal"); crystal.preserveAspect = true;
        star = Resources.Load<Sprite>("UI/Transition/ChargeStar");
        track = GameUi.Rect("ResonanceTrack", root, Vector2.zero, Vector2.zero);
        var well = track.gameObject.AddComponent<Image>(); well.color = new Color32(48,38,65,255); well.raycastTarget = false;
        committed = Picture("Committed", track, Pink); pending = Picture("Provisional", track, Pale);
        fillEdge = Picture("FacetLight", committed.rectTransform, new Color32(255,126,187,255));
        highlight = Picture("ChargeGlint", root, Light);
        notches = new Image[resonance.Tuning.milestones.Length];
        for (int i = 0; i < notches.Length; i++) notches[i] = Picture("CardNotch" + resonance.Tuning.milestones[i], track, Gold);
        noticeBacking = Picture("ResonanceFeedbackBacking", root, new Color32(10,13,17,255));
        notice = GameUi.Label("ResonanceFeedback", root, "", Vector2.zero, Vector2.zero, 16);
        score.textWrappingMode = notice.textWrappingMode = TextWrappingModes.NoWrap;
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
    private void Layout()
    {
        float scale = score != null && score.canvas != null ? score.canvas.rootCanvas.scaleFactor : 1;
        if (priorSize == root.rect.size && Mathf.Approximately(priorScale,scale)) return;
        priorSize = root.rect.size; priorScale = scale;
        float w = root.rect.width, h = root.rect.height, s = h / 66f;
        // Existing frame, settings, actor anchors and board hitboxes stay in their original layout.
        Vector2 size = new Vector2(20,26)*s;
        Position(crystal.rectTransform, 0, 0, size.x, size.y);
        GameplayPixelGrid.FitImage(crystal, size);
        var gem = crystal.rectTransform;
        gem.anchoredPosition = new Vector2(w-22*s-gem.rect.width, -(h-gem.rect.height)*.5f);
        GameplayPixelGrid.Snap(gem);
        pixel = crystal.sprite != null ? crystal.rectTransform.rect.width / crystal.sprite.rect.width : 1/scale;
        float left = Mathf.Round(19*s/pixel)*pixel;
        float width = Mathf.Max(pixel, gem.anchoredPosition.x-8*pixel-left);
        Position(score.rectTransform, left, 15*s, width, 25*s);
        score.alignment = TextAlignmentOptions.MidlineLeft;
        RefreshScore();
        trackWidth = Mathf.Floor(width/pixel)*pixel;
        Position(track,left,40*s,trackWidth,5*pixel);
        Position(notice.rectTransform,0,h+1*s,w,16*s); PixelTextFitter.ApplyNativeMenu(notice,16*s);
        for (int i=0;i<notches.Length;i++)
        {
            float x=Mathf.Round(trackWidth*resonance.Tuning.milestones[i]/resonance.Tuning.capacity/pixel)*pixel;
            Position(notches[i].rectTransform,x, -pixel, pixel,track.rect.height+2*pixel);
        }
        Position(highlight.rectTransform,gem.anchoredPosition.x+gem.rect.width*.5f-pixel,
            -gem.anchoredPosition.y+gem.rect.height*.5f-pixel,3*pixel,2*pixel);
        DrawFill(); DrawNoticeBacking();
    }
    private void RefreshScore()
    {
        float scale=score.canvas!=null?Mathf.Max(.01f,score.canvas.rootCanvas.scaleFactor):1;
        string em=(16/scale).ToString("0.###",System.Globalization.CultureInfo.InvariantCulture);
        string value = resonance.RunScore.ToString("N0");
        score.richText = true;
        score.text = "<size=" + em + ">SCORE</size> " + value;
        PixelTextFitter.ApplyNativeMenu(score, 28 * root.rect.height / 66f);
        if (score.preferredWidth > score.rectTransform.rect.width)
        {
            score.text = value + " PTS";
            if (score.preferredWidth > score.rectTransform.rect.width)
            {
                score.text = value;
                PixelTextFitter.ApplyNativeMenu(score,28*root.rect.height/66f,true);
            }
        }
    }
    private void Changed()
    {
        RefreshScore();
        bool replaced=displayedState!=resonance.State || displayedVisit!=resonance.State.visit;
        displayedState=resonance.State; displayedVisit=displayedState.visit;
        if (replaced)
        {
            phase=emission=noticeTime=flash=0;
            foreach (var mote in motes) mote.Stop();
        }
        if (!replaced && resonance.State.triggeredMask != previousMask)
        { flash=0.5f; CombatAudioController.PlayMechanism(CombatSoundCue.ResonanceNotch); }
        if (!replaced && previousCharge < resonance.Tuning.capacity && resonance.Committed >= resonance.Tuning.capacity)
        { flash=.65f; CombatAudioController.PlayMechanism(CombatSoundCue.ResonanceFull); }
        previousCharge=resonance.Committed; previousMask=resonance.State.triggeredMask;
        pendingNotice=resonance.Pending>0 ? "+"+resonance.Pending+" PENDING VICTORY" : "";
        if(noticeTime<=0) SetStatus();
        DrawFill();
    }
    private void DrawFill()
    {
        if (track == null || trackWidth <= 0) return;
        float capacity=resonance.Tuning.capacity;
        float fill=Mathf.Round(trackWidth*Mathf.Clamp01(resonance.Committed/capacity)/pixel)*pixel;
        float preview=Mathf.Round(trackWidth*Mathf.Clamp01((resonance.Committed+resonance.Pending)/capacity)/pixel)*pixel;
        Position(committed.rectTransform,0,0,fill,track.rect.height);
        Position(fillEdge.rectTransform,0,0,fill,pixel);
        Position(pending.rectTransform,fill,0,Mathf.Max(0,preview-fill),track.rect.height);
        for (int i=0;i<notches.Length;i++)
            notches[i].color=(resonance.State.claimedMask&(1<<i))!=0 ? Light :
                (resonance.State.triggeredMask&(1<<i))!=0 ? Pale : Gold;
    }
    private void DrawNoticeBacking()
    {
        if (noticeBacking == null || notice == null) return;
        noticeBacking.enabled = !string.IsNullOrEmpty(notice.text);
        if (!noticeBacking.enabled) return;
        PixelTextFitter.ApplyNativeMenu(notice,16*root.rect.height/66f);
        float width = Mathf.Min(root.rect.width, Mathf.Ceil((notice.preferredWidth + 6*pixel)/pixel)*pixel);
        float x = Mathf.Round((root.rect.width-width)*.5f/pixel)*pixel;
        float top = -notice.rectTransform.anchoredPosition.y;
        float y = Mathf.Floor((top-pixel)/pixel)*pixel;
        float bottom = Mathf.Ceil((top+notice.rectTransform.rect.height+pixel)/pixel)*pixel;
        Position(noticeBacking.rectTransform,x,y,width,bottom-y);
    }
    private void Mastery(ResonanceMastery earned)
    {
        notice.text="+1 RESONANCE  (PENDING)"; notice.color=Light; noticeTime=1.4f; flash=.3f;
        DrawNoticeBacking();
        CombatAudioController.PlayMechanism(CombatSoundCue.ResonanceMastery);
        if (PresentationPreferences.ReducedMotion) return;
        var mote=FreeMote(); if (mote==null) return;
        mote.GetComponent<Image>().sprite=null;
        var canvas=score.canvas.rootCanvas;
        var screen=Camera.main!=null ? (Vector2)Camera.main.WorldToScreenPoint(resonance.LastMasteryOrigin) : (Vector2)resonance.LastMasteryOrigin;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(root,screen,canvas.renderMode==RenderMode.ScreenSpaceOverlay?null:canvas.worldCamera,out var start);
        start-=root.rect.center;
        Vector2 end=(Vector2)track.localPosition+new Vector2(trackWidth*.5f,0)-root.rect.center;
        mote.PlayToward(start,end,.4f,2*pixel,Light,pixel);
    }
    private void Approaching()
    {
        notice.text="A POWERFUL PRESENCE APPROACHES";notice.color=Pale;noticeTime=2.2f;flash=.55f;
        DrawNoticeBacking();
        CombatAudioController.PlayMechanism(CombatSoundCue.CapstoneApproach);
    }
    public void Tick()
    {
        if (resonance == null || score == null) return;
        Layout();
        bool nowReduced=PresentationPreferences.ReducedMotion;
        if (nowReduced && !reduced) foreach (var mote in motes) mote.Stop();
        reduced=nowReduced;
        float dt=Time.deltaTime;
        if (dt<=0 || handedOff || (Application.isMobilePlatform && !Application.isFocused) ||
            RunSession.Current?.Continuation?.IsRestoring==true) return;
        phase+=dt; flash=Mathf.Max(0,flash-dt);noticeTime=Mathf.Max(0,noticeTime-dt);
        if (noticeTime==0) SetStatus();
        pending.color=reduced || (int)(phase*4)%2==0 ? Pale : Light;
        float charge=resonance.Committed/(float)resonance.Tuning.capacity;
        highlight.enabled=crystal.sprite && (charge>=.25f || flash>0);
        highlight.color=new Color(1,1,1,flash>0 ? 1 : Mathf.Clamp01(charge*(reduced?1:.72f+.28f*Mathf.Sin(phase*4))));
        if (reduced) return;
        // A bounded local pool; no gameplay randomness, blurred particles or per-frame spawning allocations.
        if (charge>=.25f)
        {
            float intensity=Mathf.InverseLerp(.25f,1,charge);
            emission+=Mathf.Min(dt,.1f)*Mathf.Lerp(1.3f,20,intensity*intensity);
            if (emission>=1) { int count=Mathf.FloorToInt(emission); emission-=count; Burst(count); }
        }
        for(int i=0;i<notches.Length;i++)
            if ((resonance.State.triggeredMask&(1<<i))==0 && resonance.Committed>=resonance.Tuning.milestones[i]-4)
                notches[i].color=(int)(phase*.7f)%2==0 ? Gold : Pale;
    }
    private void SetStatus()
    {
        string message=resonance.HasPendingDrafts ? "CARD REWARD PENDING" : resonance.Sealed ? "SEALED - DEFEAT THE CAPSTONE" :
            resonance.Committed>=resonance.Tuning.capacity ? (resonance.PortalReady ? "CRYSTAL READY" : "CRYSTAL CHARGED") : pendingNotice;
        if (notice.text==message) return;
        notice.text=message; notice.color=Light; DrawNoticeBacking();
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
        handedOff=true; crystal.enabled=highlight.enabled=false;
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

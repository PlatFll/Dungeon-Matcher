using UnityEngine;
using UnityEngine.UI;

// Presentation follows the accepted note and pose. The reel cannot score a match.
public sealed class MusicBoxNoteView : MonoBehaviour
{
    private const float RollSeconds = .18f;
    private Image body, incoming, outgoing;
    private RectTransform aperture;
    private ClockworkWaltzRuntime dance;
    private EnemyWeaknessIndicatorConfig icons;
    private Animator animator;
    private int poseState, color, completed;
    private float lastPoseTime;
    private static readonly int Idle=Animator.StringToHash("Base Layer.Idle");
    private static readonly int Entry=Animator.StringToHash("Base Layer.EnterNote1");
    private static readonly int Recover=Animator.StringToHash("Base Layer.Recover");
    private static readonly int[] Notes={Idle,Animator.StringToHash("Base Layer.Note1"),
        Animator.StringToHash("Base Layer.Note2"),Animator.StringToHash("Base Layer.Note3")};
    private float elapsed;

    public void Bind(Image image, ClockworkWaltzRuntime runtime)
    {
        body=image;
        dance=runtime;
        animator=GetComponent<Animator>();
        if (aperture==null && dance!=null)
        {
            icons=Resources.Load<EnemyWeaknessIndicatorConfig>("UI/EnemyWeaknessIndicatorConfig");
            aperture=GameUi.Rect("GemAperture",transform,Vector2.zero,Vector2.zero);
            aperture.gameObject.AddComponent<RectMask2D>();
            outgoing=GemImage("PreviousGem");
            incoming=GemImage("RequiredGem");
        }
        if (aperture!=null) aperture.gameObject.SetActive(dance!=null);
        poseState=0;
        lastPoseTime=-1;
        color=-1;
        completed=0;
        if (incoming!=null) incoming.enabled=outgoing.enabled=false;
        enabled=dance!=null;
    }

    private Image GemImage(string label)
    {
        var image=GameUi.Rect(label,aperture,Vector2.zero,Vector2.zero).gameObject.AddComponent<Image>();
        image.raycastTarget=false;
        image.preserveAspect=true;
        return image;
    }

    private void LateUpdate()
    {
        if (dance==null || body==null || body.sprite==null || aperture==null) return;
        ShowPose();
        var size=body.sprite.rect.size;
        var rect=body.GetPixelAdjustedRect();
        float scale=Mathf.Min(rect.width/size.x,rect.height/size.y);
        aperture.sizeDelta=Vector2.one*18*scale;
        aperture.anchoredPosition=(new Vector2(37,22)-size*.5f)*scale;
        incoming.rectTransform.sizeDelta=outgoing.rectTransform.sizeDelta=Vector2.one*16*scale;

        var progress=dance.Progress;
        int next=progress.notesLeft>0 ? progress.note : -1;
        if (!dance.WaitingForNextNote && (next!=color || completed!=progress.completed))
        {
            outgoing.sprite=incoming.sprite;
            outgoing.enabled=incoming.enabled;
            color=next;
            completed=progress.completed;
            incoming.sprite=color>=0 && icons!=null ? icons.GetSprite((GemType)color) : null;
            incoming.enabled=incoming.sprite!=null;
            elapsed=0;
        }
        elapsed+=Time.deltaTime;
        float t=PresentationPreferences.ReducedMotion ? 1 : Mathf.SmoothStep(0,1,elapsed/RollSeconds);
        float travel=18*scale;
        incoming.rectTransform.anchoredPosition=Vector2.up*((1-t)*travel);
        outgoing.rectTransform.anchoredPosition=Vector2.down*(t*travel);
        if (t>=1) outgoing.enabled=false;
    }

    private void ShowPose()
    {
        int target=dance.DisplayPose;
        float time=PresentationPreferences.ReducedMotion ? 1 : dance.PoseProgress;
        int state=Notes[target];
        if (target==1 && dance.PreviousPose==0) state=Entry;
        if (target==0 && dance.PreviousPose==3 && time<1) state=Recover;
        if (state==Idle) time=0; // Let the ordinary idle loop on its own.
        if (state==poseState && time==lastPoseTime) return;
        if (animator==null || !animator.isActiveAndEnabled || !animator.HasState(0,state)) return;
        animator.Play(state,0,time);
        animator.Update(0);
        poseState=state;
        lastPoseTime=time;
    }
}

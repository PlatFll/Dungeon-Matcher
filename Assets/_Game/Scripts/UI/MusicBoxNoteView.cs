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
    private int pose, color, completed;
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
        pose=-1;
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
        if (pose!=dance.DisplayPose)
        {
            pose=dance.DisplayPose;
            string state=pose==0 ? "Idle" : "Note"+pose;
            int hash=Animator.StringToHash("Base Layer."+state);
            if (animator!=null && animator.isActiveAndEnabled && animator.HasState(0,hash))
            {
                animator.Play(hash,0,0);
                animator.Update(0);
            }
        }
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
}

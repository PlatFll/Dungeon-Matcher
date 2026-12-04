using UnityEngine;
using UnityEngine.UI;

// The doll and the gem use the same sprite-space transform, including on a letterboxed HUD.
public sealed class MusicBoxNoteView : MonoBehaviour
{
    private Image body, symbol;
    private ClockworkWaltzRuntime dance;
    private EnemyWeaknessIndicatorConfig icons;
    private Animator animator;
    private int pose;
    public void Bind(Image image,ClockworkWaltzRuntime runtime)
    {
        body=image;dance=runtime;animator=GetComponent<Animator>();
        if(symbol==null && dance!=null)
        {
            icons=Resources.Load<EnemyWeaknessIndicatorConfig>("UI/EnemyWeaknessIndicatorConfig");
            symbol=GameUi.Rect("RequiredGem",transform,Vector2.zero,Vector2.zero).gameObject.AddComponent<Image>();
            symbol.raycastTarget=false;symbol.preserveAspect=true;
        }
        if(symbol!=null)symbol.enabled=false;
        pose=runtime!=null?runtime.PoseRevision:0;
        enabled=dance!=null;
    }
    private void LateUpdate()
    {
        if(dance==null || body==null || body.sprite==null || symbol==null) return;
        if(pose!=dance.PoseRevision)
        {
            pose=dance.PoseRevision;
            string state=dance.Progress.completed%3==0?"Ability":"Note"+(dance.Progress.completed%3);
            if(animator!=null && animator.HasState(0,Animator.StringToHash("Base Layer."+state))) animator.Play(state,0,0);
        }
        var p=dance.Progress;
        symbol.enabled=p.notesLeft>0 && p.note>=0 && icons!=null;
        if(!symbol.enabled)return;
        var r=body.GetPixelAdjustedRect();var size=body.sprite.rect.size;
        float scale=Mathf.Min(r.width/size.x,r.height/size.y);
        symbol.sprite=icons.GetSprite((GemType)p.note);
        symbol.rectTransform.sizeDelta=Vector2.one*16*scale;
        // The box starts at (9,64) within the 73 x 106 playback cell.
        symbol.rectTransform.anchoredPosition=(new Vector2(37,22)-size*.5f)*scale;
    }
}

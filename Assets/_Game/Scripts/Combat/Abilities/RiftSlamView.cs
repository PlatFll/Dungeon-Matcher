using System;
using UnityEngine;
using UnityEngine.UI;

public sealed class RiftSlamView : MonoBehaviour
{
    private static readonly float[] Starts={0,.035f,.075f,.12f,.155f,TentaclePortalsRuntime.SlamContact,.25f,.30f,.36f,.40f};
    private static Sprite[] frames;
    private Image art;

    public static RiftSlamView Open(EnemyActor actor)
    {
        var slot=actor!=null ? actor.GetComponentInParent<EnemySlotUI>() : null;
        if (slot==null || slot.CombatBarRect==null || !(slot.transform.parent is RectTransform area)) return null;
        if (frames==null)
        {
            frames=Resources.LoadAll<Sprite>("PlayableExpansion/FormationSlam");
            Array.Sort(frames,(a,b)=>string.CompareOrdinal(a.name,b.name));
        }
        if (frames.Length!=Starts.Length) return null;
        var canvas=area.GetComponentInParent<Canvas>().rootCanvas;
        Camera camera=canvas.renderMode==RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        float floor=BattleFloorAnchor.EnemyFeetScreenY(slot);
        Vector2 Local(float x)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area,new Vector2(x,floor),camera,out var point);
            return point;
        }
        var root=Local(canvas.pixelRect.xMax-8*BattleFloorAnchor.PhysicalPixelScale);
        float span=root.x-Local(GameplayPixelLayoutController.ScreenRect(area).xMin).x;
        if (span<=0) return null;
        var surface=GameUi.Rect("Rift Slam",area,Vector2.zero,Vector2.zero);
        surface.pivot=new Vector2(200f/216,12f/96);
        surface.localPosition=root;
        surface.sizeDelta=new Vector2(span*216/194,Mathf.Min(span*96/194,area.rect.height));
        var view=surface.gameObject.AddComponent<RiftSlamView>();
        view.art=surface.gameObject.AddComponent<Image>();
        view.art.raycastTarget=false;
        view.Sample(0);
        return view;
    }

    public void Sample(float elapsed)
    {
        int frame=0;
        while (frame+1<Starts.Length && elapsed>=Starts[frame+1]) frame++;
        if (PresentationPreferences.ReducedMotion) frame=elapsed<TentaclePortalsRuntime.SlamContact ? 0 : 5;
        art.sprite=frames[frame];
        art.color=new Color(1,1,1,1-Mathf.InverseLerp(.36f,TentaclePortalsRuntime.SlamEnd,elapsed));
    }
}

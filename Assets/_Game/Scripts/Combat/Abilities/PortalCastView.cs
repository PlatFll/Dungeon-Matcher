using System.Collections;
using UnityEngine;

// Cosmetic only. The board determines targets, crossings, cascades and damage.
public sealed class PortalCastView : MonoBehaviour
{
    public static void Show(BoardController board, Vector2Int start, Vector2Int end)
    {
        Sprite portal=Resources.Load<Sprite>("PlayableExpansion/Rift");
        Sprite limb=Resources.Load<Sprite>("PlayableExpansion/Tentacle");
        if(portal==null || limb==null) return;
        var go=new GameObject("Tentacle portal");
        go.transform.SetParent(board.transform,false);
        var view=go.AddComponent<PortalCastView>();
        view.StartCoroutine(view.Play(board,start,end,portal,limb));
    }
    private IEnumerator Play(BoardController board,Vector2Int start,Vector2Int end,Sprite portal,Sprite limb)
    {
        Vector3 a=board.GetCellLocalPosition(start.x,start.y),b=board.GetCellLocalPosition(end.x,end.y);
        Vector3 dir=(b-a).normalized;
        if(dir==Vector3.zero)dir=Vector3.right;
        a-=dir*board.CellSize*.43f;
        transform.localPosition=a;
        transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
        var mouth=Part("Rift",portal,42); var hand=Part("Tentacle",limb,43);
        float cell=board.CellSize, distance=Vector3.Distance(a,b)+cell*.43f;
        mouth.transform.localScale=Vector3.one*cell*.92f/portal.bounds.size.y;
        for(float t=0;t<.50f;t+=Time.deltaTime)
        {
            float k=PresentationPreferences.ReducedMotion?1:Mathf.SmoothStep(0,1,Mathf.Min(t/.19f,(.50f-t)/.17f));
            float length=Mathf.Max(.01f,distance*k);
            hand.transform.localScale=new Vector3(length/limb.bounds.size.x,cell*.65f/limb.bounds.size.y,1);
            hand.transform.localPosition=Vector3.right*length*.5f;
            yield return null;
        }
        Destroy(gameObject);
    }
    public static void Slam(EnemyActor target)
    {
        var visual = target.transform.Find("VisualRoot") as RectTransform;
        var sprite = Resources.Load<Sprite>("PlayableExpansion/Tentacle");
        if (visual == null || sprite == null) return;
        var surface = GameUi.Rect("Rift Slam", target.transform, Vector2.zero, Vector2.zero);
        surface.position = visual.position;
        float size = Mathf.Clamp(visual.rect.width, 32f, 96f);
        surface.sizeDelta = new Vector2(size, size * .45f);
        var image = surface.gameObject.AddComponent<UnityEngine.UI.Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        var view = surface.gameObject.AddComponent<PortalCastView>();
        view.StartCoroutine(view.Sweep(surface, image, size));
    }

    private IEnumerator Sweep(RectTransform surface, UnityEngine.UI.Image image, float size)
    {
        Vector2 contact = surface.anchoredPosition + Vector2.up * size * .15f;
        for (float t=0; t<.32f; t+=Time.deltaTime)
        {
            float swing = PresentationPreferences.ReducedMotion ? 1f : Mathf.SmoothStep(0f,1f,t/.15f);
            surface.anchoredPosition = contact + Vector2.up * (1f-swing) * size * .3f;
            surface.localRotation = Quaternion.Euler(0,0,Mathf.Lerp(-65f,-18f,swing));
            image.color = new Color(1,1,1,1f-Mathf.Clamp01((t-.21f)/.11f));
            yield return null;
        }
        Destroy(gameObject);
    }

    private SpriteRenderer Part(string label,Sprite sprite,int order)
    {
        var child=new GameObject(label);child.transform.SetParent(transform,false);
        var renderer=child.AddComponent<SpriteRenderer>();renderer.sprite=sprite;
        renderer.sortingLayerName="Gems";renderer.sortingOrder=order;
        return renderer;
    }
}

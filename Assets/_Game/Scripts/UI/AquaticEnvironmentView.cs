using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Optional presentation of board-owned state. Never advances AIR, moves or casts.</summary>
[DefaultExecutionOrder(11200)]
public sealed class AquaticEnvironmentView : MonoBehaviour
{
    private BoardController board;
    private RunSession run;
    private GameplayThemeDefinition theme;
    private readonly Dictionary<string, SpriteRenderer> overlays = new Dictionary<string, SpriteRenderer>();
    private readonly Dictionary<string, TMP_Text> captions = new Dictionary<string, TMP_Text>();
    private readonly Dictionary<int, FrostwakeGemView> bubbleViews = new Dictionary<int, FrostwakeGemView>();
    private readonly List<int> retiredBubbles = new List<int>();
    private MaterialPropertyBlock overlayTexture;
    private RectTransform water;
    private CourtAirGauge airGauge;
    private PlayerHudCenteringController playerHud;
    private CourtFloodGraphic flood;
    private TMP_Text airReturn;
    private readonly Queue<(int air,string label)> airSteps=new Queue<(int,string)>();
    private float airStepUntil;
    private int displayedAir=-1;
    private bool animateNextFlood;
    private void Start()
    {
        overlayTexture=new MaterialPropertyBlock();
        run=RunSession.Current;board=GetComponent<BoardController>();theme=run?.Zone?.Definition?.theme;
        if(board==null || theme==null || run.Zone.Definition.periodicallyFloods!=true) {enabled=false;return;}
        var layout=FindFirstObjectByType<GameplayPixelLayoutController>();
        if(layout?.TopHud==null) return;
        playerHud=layout.GetComponentInChildren<PlayerHudCenteringController>(true);
        if(playerHud!=null)
        {
            airGauge=new CourtAirGauge((RectTransform)playerHud.transform,AquaticEnvironmentState.AirCapacity);
            playerHud.CourtAir=airGauge;
            airReturn=airGauge.Receipt;
        }
        // Composite across the whole battle, including UI-rendered characters.
        // The safe area is the battle layer; dialogs above it keep their own colors.
        var canvas=layout.GetComponentInParent<Canvas>().rootCanvas.transform;
        Transform battle=layout.transform;
        while (battle != canvas && battle.parent != canvas) battle=battle.parent;
        water=GameUi.Rect("CourtWater",canvas,Vector2.zero,Vector2.zero);
        water.anchorMin=Vector2.zero;water.anchorMax=Vector2.one;water.offsetMin=water.offsetMax=Vector2.zero;
        if (battle != canvas) water.SetSiblingIndex(battle.GetSiblingIndex()+1);
        flood=water.gameObject.AddComponent<CourtFloodGraphic>();
        if(airGauge!=null)board.AirReceipt+=AnimateAirReceipt;
        if(GetComponent<CourtBoardEffects>()==null)gameObject.AddComponent<CourtBoardEffects>();
    }
    private void LateUpdate()
    {
        if(board==null || theme==null || run==null) return;
        var state=board.Aquatic;bool wet=board.IsFlooded;
        bool reducedMotion=PresentationPreferences.ReducedMotion;
        if(flood!=null)flood.Present(wet,Time.deltaTime,reducedMotion);
        if(!wet) {airSteps.Clear();displayedAir=-1;airStepUntil=0;}
        else if(airGauge!=null && Time.time>=airStepUntil)
        {
            if(airSteps.Count>0)
            {
                var step=airSteps.Dequeue();displayedAir=step.air;airReturn.text=step.label;
                airReturn.color=step.label.StartsWith("-")?new Color(1,.8f,.6f):new Color(.5f,1,.85f);
                airStepUntil=Time.time+.24f;
            }
            else displayedAir=state.air;
        }
        if(airReturn!=null)airReturn.gameObject.SetActive(wet && Time.time<airStepUntil);
        BackgroundMusicPlayer.Instance?.SetUnderwaterMix(wet);
        if(airGauge!=null)
        {
            if(!wet)
            {
                airGauge.Root.gameObject.SetActive(false);
                animateNextFlood=run.InitialStateReady && run.Continuation?.IsRestoring!=true;
            }
            else
            {
                // A saved wet visit or a spend/refill during the rise needs its real reading immediately.
                if(reducedMotion || state.air!=AquaticEnvironmentState.AirCapacity || Time.time<airStepUntil)
                    animateNextFlood=false;
                if(!animateNextFlood || flood==null || flood.FillAmount>=1)
                    airGauge.ShowAmount(displayedAir<0?state.air:displayedAir,reducedMotion,animateNextFlood);
            }
        }
        var used=new HashSet<string>();
        retiredBubbles.Clear();
        foreach(var pair in bubbleViews)
            if(pair.Value==null || state==null || !state.bubbles.Contains(pair.Key))
                retiredBubbles.Add(pair.Key);
        foreach(int id in retiredBubbles)
        {
            if(bubbleViews[id]!=null)bubbleViews[id].ShowBubble(false,null);
            bubbleViews.Remove(id);
        }
        if(state!=null)
        {
            foreach(int id in state.bubbles)
            {
                var gem=board.FindAquaticGem(id);if(gem==null)continue;
                if(bubbleViews.TryGetValue(id,out var old) && old!=null)
                {
                    if(old.gameObject==gem.gameObject)continue;
                    old.ShowBubble(false,null);
                }
                var view=gem.GetComponent<FrostwakeGemView>() ?? gem.gameObject.AddComponent<FrostwakeGemView>();
                view.ShowBubble(true,theme.airBubble);
                bubbleViews[id]=view;
            }
            foreach(var snare in state.snares)
            {
                var gem=board.FindAquaticGem(snare.gemId);if(gem==null)continue;
                // The net covers its complete cell until board-owned expiry.
                // Remaining duration must not shrink the physical rope mesh.
                Show("snare"+snare.gemId,theme.thornySnare,gem.transform.position,1,used,cellFill:1);
            }
            if(state.coffer!=null)
            {
                var c=state.coffer;var p=board.AirCofferVisualPosition ?? board.transform.TransformPoint(board.GetCellLocalPosition(c.x,c.y));
                Caption("coffer",c.charges.ToString(),p,used);
            }
        }
        // Active caster targets are presented by BoardCasterSigilView. Keep this
        // layer for physical bubbles, snares and coffers, without effect icons.
        foreach(var key in overlays.Keys.ToArray())if(!used.Contains(key)){Destroy(overlays[key].gameObject);overlays.Remove(key);}
        foreach(var key in captions.Keys.ToArray())if(!used.Contains(key)){Destroy(captions[key].gameObject);captions.Remove(key);}
    }
    private void Show(string key,Sprite sprite,Vector3 position,float size,HashSet<string> used,float alpha=1,float cellFill=.95f)
    {
        if(sprite==null)return;used.Add(key);
        if(!overlays.TryGetValue(key,out var renderer))
        {var go=new GameObject(key);go.transform.SetParent(board.transform,false);renderer=go.AddComponent<SpriteRenderer>();overlays.Add(key,renderer);
         renderer.sortingLayerName="Gems";renderer.sortingOrder=20;renderer.sprite=sprite;renderer.maskInteraction=SpriteMaskInteraction.VisibleInsideMask;}
        renderer.transform.position=position;renderer.transform.localScale=Vector3.one*board.CellSize/sprite.bounds.size.x*cellFill*size;
        renderer.color=new Color(1,1,1,alpha);
        // Keep separate textures explicit when same-sized bubble/net sprites
        // share Unity's default 2D material and dynamic batches.
        renderer.GetPropertyBlock(overlayTexture);
        overlayTexture.SetTexture("_MainTex",sprite.texture);
        renderer.SetPropertyBlock(overlayTexture);
    }
    private void Caption(string key,string value,Vector3 position,HashSet<string> used)
    {
        used.Add(key);
        if(!captions.TryGetValue(key,out var label))
        {var go=new GameObject(key);go.transform.SetParent(board.transform,false);var tmp=go.AddComponent<TextMeshPro>();
         tmp.font=GameUi.TmpFont;tmp.fontSize=4;tmp.alignment=TextAlignmentOptions.Center;tmp.color=Color.white;
         tmp.GetComponent<MeshRenderer>().sortingLayerName="Gems";tmp.GetComponent<MeshRenderer>().sortingOrder=24;
         label=tmp;captions.Add(key,label);}
        label.text=value;label.ForceMeshUpdate();
        // A world TMP em is not a board pixel. Fit seven-pixel Thaleah capitals
        // to a small integer screen scale, below the pearl rather than over it.
        var camera=Camera.main;
        float pixelsPerUnit=camera!=null?Mathf.Abs(camera.WorldToScreenPoint(position+Vector3.up).y-camera.WorldToScreenPoint(position).y):64;
        float height=7*Mathf.Max(1,Mathf.Floor(board.CellSize*pixelsPerUnit*.2f/7))/Mathf.Max(1,pixelsPerUnit);
        label.transform.localScale=Vector3.one*height/Mathf.Max(.001f,label.textBounds.size.y);
        label.transform.position=position+Vector3.down*board.CellSize*.36f;
    }
    private void AnimateAirReceipt(int opening,int spent,int[] gains)
    {
        int current=Mathf.Clamp(opening-spent,0,AquaticEnvironmentState.AirCapacity);
        if(spent>0)airSteps.Enqueue((current,"-"+spent));
        foreach(int gain in gains) {current=Mathf.Clamp(current+gain,0,AquaticEnvironmentState.AirCapacity);airSteps.Enqueue((current,"+"+gain));}
    }
    private void OnEnable()
    {
        if(board!=null && airGauge!=null)board.AirReceipt+=AnimateAirReceipt;
        if(water!=null)water.gameObject.SetActive(true);
    }
    private void OnDestroy()
    {
        if(playerHud!=null && playerHud.CourtAir==airGauge)playerHud.CourtAir=null;
        if(airGauge!=null && airGauge.Root!=null)Destroy(airGauge.Root.gameObject);
        if(water!=null)Destroy(water.gameObject);
    }
    private void OnDisable()
    {
        animateNextFlood=false;
        if(board!=null)board.AirReceipt-=AnimateAirReceipt;
        if(airGauge!=null && airGauge.Root!=null)airGauge.Root.gameObject.SetActive(false);
        if(water!=null)
        {
            water.gameObject.SetActive(false);
            BackgroundMusicPlayer.Instance?.SetUnderwaterMix(false);
        }
        airSteps.Clear();displayedAir=-1;airStepUntil=0;
        foreach(var view in bubbleViews.Values)if(view!=null)view.ShowBubble(false,null);
        bubbleViews.Clear();
    }
}

using System.Collections.Generic;
using UnityEngine;

// Board state selects the shell. The real gem stays in its grid position and
// keeps receiving input and combat animation while its inset reflection is drawn.
[DisallowMultipleComponent]
public sealed class FrostwakeGemView : MonoBehaviour
{
    private enum Shell { None, Rime, Heavy, Bifrost, Cracked, Leaking, Bubble }
    private const string Directory = "Combat/BoardEnclosures/";
    private static readonly Dictionary<string,Sprite[]> strips = new Dictionary<string,Sprite[]>();
    private static readonly string[] rimeNames = { "rime-0","rime-1","rime-2","rime-3","rime-4","rime-5" };
    private Gem gem;
    private SpriteRenderer source, back, inset, front, effect, shadow;
    private MaterialPropertyBlock properties;
    private Sprite[] animation;
    private FrostStage stage;
    private IceFracture fracture;
    private Sprite iceFallback, bubbleFallback;
    private Shell shell;
    private GemType lastType;
    private bool bubble, hidingSource;
    private int lastFrame = -1;

    public void Show(FrostStage value, IceFracture damage, FrostwakeRules rules, Sprite fallback)
    {
        stage = value;
        fracture = damage;
        iceFallback = rules == null ? null : stage == FrostStage.Frost ? rules.frostOverlay :
            stage == FrostStage.HeavyIce ? rules.heavyIceOverlay : rules.bifrostOverlay;
        if(iceFallback == null) iceFallback = fallback;
        Refresh();
    }

    public void ShowBubble(bool visible, Sprite fallback)
    {
        bubble = visible;
        bubbleFallback = fallback;
        Refresh();
    }

    private Shell CurrentShell()
    {
        if(stage == FrostStage.Frost) return Shell.Rime;
        if(stage == FrostStage.Bifrost) return Shell.Bifrost;
        if(fracture == IceFracture.LeakingBifrost) return Shell.Leaking;
        if(fracture == IceFracture.Cracked) return Shell.Cracked;
        if(stage == FrostStage.HeavyIce) return Shell.Heavy;
        return bubble ? Shell.Bubble : Shell.None;
    }

    private SpriteRenderer Layer(string name, int order)
    {
        var child = new GameObject(name);
        child.transform.SetParent(transform,false);
        var renderer = child.AddComponent<SpriteRenderer>();
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder + order;
        renderer.maskInteraction = source.maskInteraction;
        return renderer;
    }

    private void Awake()
    {
        properties = new MaterialPropertyBlock();
        gem = GetComponent<Gem>();
        source = GetComponent<SpriteRenderer>();
    }

    private static Sprite[] Frames(string name)
    {
        if(strips.TryGetValue(name,out var frames)) return frames;
        var asset = Resources.Load<Sprite>(Directory + name);
        if(asset == null) return strips[name] = System.Array.Empty<Sprite>();
        var texture = asset.texture;
        int side = texture.height, count = texture.width / side;
        if(count == 1) return strips[name] = new[] { asset };
        frames = new Sprite[count];
        for(int i = 0; i < count; i++)
        {
            frames[i] = Sprite.Create(texture,new Rect(i*side,0,side,side),new Vector2(.5f,.5f),64f,0,SpriteMeshType.FullRect);
            frames[i].name = name + "-" + i;
        }
        return strips[name] = frames;
    }

    private static Sprite Still(string name)
    {
        var frames = Frames(name);
        return frames.Length > 0 ? frames[0] : null;
    }

    private void Refresh()
    {
        var next = CurrentShell();
        if(next == Shell.None)
        {
            shell = next;
            enabled = false;
            return;
        }
        if(enabled && next == shell && lastType == gem.Type && front != null) return;
        enabled = true;
        shell = next;
        lastType = gem.Type;
        if(front == null)
        {
            shadow = Layer("BubbleShadow",-2);
            back = Layer("EnclosureBack",-1);
            inset = Layer("EnclosedGem",0);
            front = Layer("FrostwakeIce",13);
            effect = Layer("EnclosureEffect",14);
        }

        bool water = shell == Shell.Bubble;
        bool rime = shell == Shell.Rime;
        string radius = gem.Type == GemType.Amber || gem.Type == GemType.Emerald ? "35" : "32";
        string rear = water ? "bubble-back-r"+radius : shell == Shell.Bifrost ? "bifrost-back" : "heavy-ice-back";
        back.sprite = rime ? null : Still(rear);
        front.sprite = rime ? null : Still(water ? "bubble-front-r"+radius : shell == Shell.Bifrost ? "bifrost-front" :
            shell == Shell.Heavy ? "heavy-ice-front" : "cracked-front");
        shadow.sprite = water ? Still("bubble-shadow") : null;
        animation = rime ? Frames(rimeNames[(int)gem.Type]) : shell == Shell.Bifrost ? Frames("aurora") :
            shell == Shell.Leaking ? Frames("seep") : null;
        if(front.sprite == null && (!rime || animation.Length == 0)) front.sprite = water ? bubbleFallback : iceFallback;
        bool useInset = !rime && back.sprite != null && front.sprite != null && gem.SpecialType == GemSpecialType.None;
        SetInset(useInset);
        inset.transform.localScale = Vector3.one * (water ? 1.045f : .86f);
        var layerScale = Vector3.one * gem.CellToLocalScale;
        back.transform.localScale = front.transform.localScale = shadow.transform.localScale = layerScale;
        effect.transform.localScale = rime ? Vector3.one * (source.sprite != null ? source.sprite.rect.width/source.sprite.pixelsPerUnit : 1f) : layerScale;
        lastFrame = -1;
        effect.sprite = null;
        Draw();
    }

    private void SetInset(bool on)
    {
        if(hidingSource != on)
        {
            if(source!=null) source.forceRenderingOff = on;
            hidingSource = on;
        }
        if(!on && inset != null) inset.enabled = false;
    }

    private void LateUpdate()
    {
        if(gem.Type != lastType) Refresh();
        else Draw();
    }

    private void Draw()
    {
        if(front == null || shell == Shell.None) return;
        bool moving = !PresentationPreferences.ReducedMotion;
        float clock = moving ? Time.time + (gem.BoardIdentity % 13) * .09f : 0f;
        bool water = shell == Shell.Bubble;
        var offset = Vector3.zero;
        if(water)
            offset.y = (2 + (moving ? Mathf.Round(Mathf.Sin(clock*3.49f)*1.45f) : 0f)) * gem.CellToLocalScale / 64f;

        front.transform.localPosition = back.transform.localPosition = effect.transform.localPosition = offset;
        back.enabled = back.sprite != null;
        front.enabled = front.sprite != null;
        shadow.enabled = shadow.sprite != null;
        if(hidingSource && gem.SpecialType != GemSpecialType.None) SetInset(false);
        if(hidingSource)
        {
            inset.enabled = source.enabled;
            inset.sprite = source.sprite;
            inset.color = source.color;
            inset.flipX = source.flipX;
            inset.flipY = source.flipY;
            inset.sharedMaterial = source.sharedMaterial;
            source.GetPropertyBlock(properties);
            inset.SetPropertyBlock(properties);
            inset.transform.localPosition = offset + (water ? Vector3.down : Vector3.left) * gem.CellToLocalScale/64f;
        }
        if(animation == null || animation.Length == 0) { effect.enabled = false; return; }
        int frame = Mathf.FloorToInt(clock*10f) % animation.Length;
        if(frame != lastFrame) { effect.sprite = animation[frame]; lastFrame = frame; }
        effect.enabled = true;
    }

    private void OnDisable()
    {
        SetInset(false);
        if(front == null) return;
        back.enabled = inset.enabled = front.enabled = effect.enabled = shadow.enabled = false;
    }

    private void OnEnable()
    {
        if(shell == Shell.None) return;
        shell = Shell.None;
        Refresh();
    }
}

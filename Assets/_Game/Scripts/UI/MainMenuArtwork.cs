using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Decorates the existing home controls while MainMenuController retains all navigation.</summary>
public sealed class MainMenuArtwork : MonoBehaviour
{
    private Image character;
    private Animator animator;
    private RectTransform settings;
    private bool hasSavedRun;
    private FramedActionContent playContent;
    private const int ArchOverlap = 32;
    private Image arch;
    private Sprite lowArch, middleArch, highArch;
    private RectTransform[] actions;
    private int lastExtra = -1;
    internal static GlobalMenuPixelRoot AddMasonry(RectTransform stage)
    {
        var layout = stage.GetComponent<GlobalMenuPixelRoot>();
        var masonry = GameUi.Rect("HallMasonry", stage, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
        masonry.sprite = Resources.Load<Sprite>("UI/CharacterChamber/Masonry");
        masonry.type = Image.Type.Tiled;
        masonry.enabled = masonry.sprite != null;
        if (masonry.sprite)
            masonry.pixelsPerUnitMultiplier = masonry.canvas.referencePixelsPerUnit / masonry.sprite.pixelsPerUnit;
        masonry.raycastTarget = false;
        layout.FullBleedBackground = masonry.rectTransform;
        return layout;
    }

    public void Initialize(GameObject home,Button play,Button mastery,TMP_Text account,Button endSaved,Button options)
    {
        var stage=GlobalMenuSkin.Root(home.transform,"NativeMenuStage",new Vector2(360,640));
        var layout = AddMasonry(stage);
        layout.AlignTop = true;
        var hall = GlobalMenuSkin.Art("MenuDungeonArtwork", stage, "HallTall", new Vector2(360,640), Vector2.zero);
        if (hall.sprite)
        {
            hall.rectTransform.sizeDelta = hall.sprite.rect.size;
            hall.rectTransform.anchoredPosition = Vector2.up * ((640 - hall.sprite.rect.height) * .5f);
            arch = GlobalMenuSkin.Art("HallUpperCourses", hall.transform, "HallUpperLow",
                new Vector2(hall.sprite.rect.width, 0), Vector2.down * ArchOverlap);
            arch.rectTransform.anchorMin = arch.rectTransform.anchorMax = new Vector2(.5f, 1);
            arch.rectTransform.pivot = new Vector2(.5f, 0);
            lowArch = arch.sprite;
            middleArch = GlobalMenuSkin.Load("HallUpperMid");
            highArch = GlobalMenuSkin.Load("HallUpperCourses");
            arch.enabled = lowArch != null;
            if (arch.enabled)
            {
                arch.type = Image.Type.Tiled;
                arch.pixelsPerUnitMultiplier = arch.canvas.referencePixelsPerUnit / lowArch.pixelsPerUnit;
                layout.HomeArtwork = this;
            }
        }
        GlobalMenuSkin.Art("DungeonMatcherLogo",stage,"Logo",new Vector2(280,124),new Vector2(0,236));
        character=GlobalMenuSkin.Art("MenuCharacter",stage,"CrownedSkull",new Vector2(64,64),new Vector2(0,53));
        animator=character.gameObject.AddComponent<Animator>();animator.updateMode=AnimatorUpdateMode.UnscaledTime;
        Arrange(play, stage, "Play", "IconPlay", -60, 44, 40);
        playContent = play.GetComponent<FramedActionContent>();
        var destinations = new[]
        {
            Arrange(home.transform.Find("CharactersButton").GetComponent<Button>(), stage, "Slate", "IconCharacters"),
            Arrange(home.transform.Find("ShopButton").GetComponent<Button>(), stage, "Slate", "IconShop"),
            Arrange(mastery, stage, "Slate", "IconMastery"),
            Arrange(options, stage, "Slate", "Cog")
        };
        actions = new[] { (RectTransform)play.transform, destinations[0], destinations[1], destinations[2], destinations[3],
            Arrange(endSaved, stage, "End", "IconEnd", -278, 32, 24) };
        FitActions(layout.AvailableHeight);
        GlobalMenuSkin.Place(account.rectTransform, stage, new Vector2(330, 34), new Vector2(0, -25));
        GlobalMenuSkin.StyleText(account, 16);
        var title=home.transform.Find("Title");if(title!=null)title.gameObject.SetActive(false);
        var oldContent=home.transform.Find("HomeContent");if(oldContent!=null)oldContent.gameObject.SetActive(false);
        if(home.TryGetComponent<Image>(out var fill))fill.color=new Color32(17,12,29,255);
        var backdrop=home.GetComponentInParent<Canvas>().transform.Find("Backdrop");
        if(backdrop!=null&&backdrop.TryGetComponent<Image>(out var bg))bg.color=new Color32(17,12,29,255);
    }
    internal void FitActions(float height)
    {
        int extra = Mathf.Clamp(Mathf.RoundToInt(height - 640),0,180);
        if (actions == null || lastExtra == extra) return;
        lastExtra = extra;
        float shift = Mathf.Round(extra * .11f);
        float growth = Mathf.Round(extra * .07f);
        for (int i = 0; i < actions.Length; i++)
        {
            float y = i == 0 ? -60 : -106 - (i-1) * 43;
            float h = i == 0 ? 44 : i == actions.Length - 1 ? 32 : 38;
            // Leave room for End Run below Options even on a tall, inset display.
            actions[i].anchoredPosition = Vector2.up * (y - shift - i * Mathf.Round(extra * .09f));
            actions[i].SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical,h + growth);
        }
    }

    internal void FitArch(float headroom)
    {
        // Every drawing meets the same piers. Choose the tallest complete
        // crown that fits, keeping each stone at the hall's native scale.
        Sprite drawing = headroom >= 40 && highArch ? highArch :
                         headroom >= 20 && middleArch ? middleArch : lowArch;
        if (arch.sprite != drawing) arch.sprite = drawing;
        float height = Mathf.Max(drawing.border.y, ArchOverlap + Mathf.Ceil(headroom));
        var rect = arch.rectTransform;
        if (rect.rect.height != height) rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
    }

    private static RectTransform Arrange(Button button, RectTransform parent, string face, string symbol,
        int y = 0, int height = 38, int fontSize = 34)
    {
        string asset = "HomeActions/" + symbol;
        Vector2 iconSize = GlobalMenuSkin.Load(asset).rect.size;
        const int width = 264;
        const int gap = 10;
        var rect = (RectTransform)button.transform;
        GlobalMenuSkin.Place(rect, parent, new Vector2(width, height), new Vector2(0, y));
        SettingsMenuArt.ApplyButton(button, face);
        var text = button.GetComponentInChildren<TMP_Text>();
        text.text = text.text.ToUpperInvariant();
        GlobalMenuSkin.Place(text.rectTransform, rect, new Vector2(width - iconSize.x - gap - 20, height - 3), Vector2.zero);
        GlobalMenuSkin.StyleText(text, fontSize);
        var icon = GlobalMenuSkin.Art("ActionIcon", rect, asset, iconSize, Vector2.zero);
        button.gameObject.AddComponent<FramedActionContent>().Initialize(text, icon, new Rect(Vector2.zero, iconSize), gap);
        return rect;
    }

    public void Refresh(PlayerDefinition definition,bool saved)
    {
        if (hasSavedRun != saved)
        {
            playContent.SetTrimmedIcon(GlobalMenuSkin.Load(saved ? "HomeActions/IconContinue" : "HomeActions/IconPlay"));
        }
        hasSavedRun = saved;
        if(definition==null||character==null)return;
        // The music box and its affinity socket belong only in combat. Use the
        // same floor-registered idle as the roster, including the box-free Doll.
        character.sprite = definition.ChamberSprite;
        if (animator.runtimeAnimatorController != definition.ChamberAnimator)
            animator.runtimeAnimatorController = definition.ChamberAnimator;
    }
    private void LateUpdate()
    {
        if(character!=null && character.sprite!=null)
        {
            var size=character.sprite.rect.size;
            character.rectTransform.sizeDelta=size;
            character.rectTransform.anchoredPosition=new Vector2(0,20+size.y*.5f-character.sprite.pivot.y);
        }
    }
    public void OpenSettings()
    {
        if(settings!=null)return;
        // HomeScreen is an inset serialized panel. The dimmer/input shield must
        // cover the canvas, including the decorative art outside that panel.
        settings=GameUi.Rect("MenuSettingsOverlay",GetComponentInParent<Canvas>().rootCanvas.transform,Vector2.zero,Vector2.zero);
        settings.anchorMin=Vector2.zero;settings.anchorMax=Vector2.one;settings.offsetMin=settings.offsetMax=Vector2.zero;
        settings.gameObject.AddComponent<Image>().color=new Color(0,0,0,.65f);
        var stage=GlobalMenuSkin.Root(settings,"SettingsStage",new Vector2(360,640));
        var panel=GameUi.Panel("Panel",stage,new Vector2(304,348));
        SettingsMenuArt.Panel(panel,false);
        SettingsMenuArt.Action(panel,"CloseMenuSettings","BACK","Back",280,RemoveSettings);
        BackgroundMusicPlayer.Instance?.SetOptionsOpen(this, true);
    }
    private void RemoveSettings()
    {
        if (settings) Destroy(settings.gameObject);
        settings = null;
        BackgroundMusicPlayer.Instance?.SetOptionsOpen(this, false);
    }
    private void OnDisable()=>RemoveSettings();
}

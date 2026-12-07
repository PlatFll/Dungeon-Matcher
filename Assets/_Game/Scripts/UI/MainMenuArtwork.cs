using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Decorates the existing home controls while MainMenuController retains all navigation.</summary>
public sealed class MainMenuArtwork : MonoBehaviour
{
    private Image character;
    private Animator animator;
    private RectTransform settings;
    private GlobalMenuPixelRoot layout;
    private RectTransform gearRect,tagline;
    private bool hasSavedRun;
    private FramedActionContent playContent;
    private RectTransform[] destinations;
    private RectTransform summary;
    public void Initialize(GameObject home,Button play,Button mastery,TMP_Text account,Button endSaved)
    {
        var stage=GlobalMenuSkin.Root(home.transform,"NativeMenuStage",new Vector2(360,640));
        layout=stage.GetComponent<GlobalMenuPixelRoot>();
        layout.AlignTop=true;
        var hall=GlobalMenuSkin.Art("MenuDungeonArtwork",stage,"HallTall",new Vector2(360,800),new Vector2(0,-80));
        hall.transform.SetAsFirstSibling();
        GlobalMenuSkin.Art("DungeonMatcherLogo",stage,"Logo",new Vector2(280,124),new Vector2(0,236));
        character=GlobalMenuSkin.Art("MenuCharacter",stage,"CrownedSkull",new Vector2(64,64),new Vector2(0,53));
        animator=character.gameObject.AddComponent<Animator>();animator.updateMode=AnimatorUpdateMode.UnscaledTime;
        Arrange(play, stage, "Play", "Play", -60, 44, 40);
        playContent = play.GetComponent<FramedActionContent>();
        destinations = new[]
        {
            Arrange(home.transform.Find("CharactersButton").GetComponent<Button>(), stage, "Slate", "Characters"),
            Arrange(home.transform.Find("ShopButton").GetComponent<Button>(), stage, "Slate", "Shop"),
            Arrange(mastery, stage, "Slate", "Mastery"),
            Arrange(home.transform.Find("PracticeButton").GetComponent<Button>(), stage, "Slate", "Practice"),
            Arrange(home.transform.Find("ChallengesButton").GetComponent<Button>(), stage, "Slate", "Challenges")
        };
        Arrange(endSaved, stage, "End", "End", -281, 32, 24);
        summary = account.rectTransform;
        GlobalMenuSkin.Place(summary, stage, new Vector2(330, 34), Vector2.zero);
        GlobalMenuSkin.StyleText(account, 16);
        SpaceDestinations(false);
        var footer=GlobalMenuSkin.Label("Tagline",stage,"MATCH   BATTLE   DESCEND",new Vector2(330,16),new Vector2(0,-307),16);
        footer.color=new Color32(170,158,188,255);tagline=footer.rectTransform;
        var gear = GameUi.Button("MenuSettings", stage, "", new Vector2(38, 38), new Vector2(156, 296), OpenSettings);
        SetHomeFace(gear, "Slate");
        GlobalMenuSkin.Art("SettingsCog", gear.transform, "HomeActions/Cog", GlobalMenuSkin.Load("HomeActions/Cog").rect.size, Vector2.zero);
        gearRect = (RectTransform)gear.transform;
        var title=home.transform.Find("Title");if(title!=null)title.gameObject.SetActive(false);
        var oldContent=home.transform.Find("HomeContent");if(oldContent!=null)oldContent.gameObject.SetActive(false);
        if(home.TryGetComponent<Image>(out var fill))fill.color=new Color32(17,12,29,255);
        var backdrop=home.GetComponentInParent<Canvas>().transform.Find("Backdrop");
        if(backdrop!=null&&backdrop.TryGetComponent<Image>(out var bg))bg.color=new Color32(17,12,29,255);
    }
    private static RectTransform Arrange(Button button, RectTransform parent, string face, string symbol,
        int y = 0, int height = 38, int fontSize = 32)
    {
        string asset = "HomeActions/Icon" + symbol;
        Vector2 iconSize = GlobalMenuSkin.Load(asset).rect.size;
        const int width = 264;
        const int gap = 10;
        var rect = (RectTransform)button.transform;
        GlobalMenuSkin.Place(rect, parent, new Vector2(width, height), new Vector2(0, y));
        SetHomeFace(button, face);
        var text = button.GetComponentInChildren<TMP_Text>();
        text.text = text.text.ToUpperInvariant();
        GlobalMenuSkin.Place(text.rectTransform, rect, new Vector2(width - iconSize.x - gap - 20, height - 3), Vector2.zero);
        GlobalMenuSkin.StyleText(text, fontSize);
        var icon = GlobalMenuSkin.Art("ActionIcon", rect, asset, iconSize, Vector2.zero);
        button.gameObject.AddComponent<FramedActionContent>().Initialize(text, icon, new Rect(Vector2.zero, iconSize), gap);
        return rect;
    }

    private void SpaceDestinations(bool saved)
    {
        // Keep all five destinations in the same order. A saved run needs a sixth row.
        int height = saved ? 32 : 38;
        int firstCenter = saved ? -102 : -106;
        int pitch = saved ? 36 : 43;
        for (int i = 0; i < destinations.Length; i++)
        {
            var rect = destinations[i];
            rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            rect.anchoredPosition = new Vector2(0, firstCenter - i * pitch);
        }
        summary.anchoredPosition = new Vector2(0, saved ? -23 : -25);
    }

    private static void SetHomeFace(Button button, string face)
    {
        GlobalMenuSkin.Skin(button, "HomeActions/" + face);
        var image = button.image;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = button.GetComponentInParent<Canvas>(true).referencePixelsPerUnit / image.sprite.pixelsPerUnit;
    }

    public void Refresh(PlayerDefinition definition,bool saved)
    {
        if (hasSavedRun != saved)
        {
            SpaceDestinations(saved);
            playContent.SetTrimmedIcon(GlobalMenuSkin.Load(saved ? "HomeActions/IconContinue" : "HomeActions/IconPlay"));
        }
        hasSavedRun = saved;
        if(definition==null||character==null)return;
        // Same selected/saved identity and approved idle used by the existing character menu.
        character.sprite=definition.BattleCharacterSprite;
        if(animator.runtimeAnimatorController!=definition.BattleAnimatorController)
            animator.runtimeAnimatorController=definition.BattleAnimatorController;
    }
    private void LateUpdate()
    {
        if(layout!=null)
        {
            gearRect.anchoredPosition=new Vector2(156,Mathf.Floor(Mathf.Min(296,layout.AvailableHeight/2-24)));
            tagline.anchoredPosition=new Vector2(0,Mathf.Ceil(layout.AvailableHeight>640?332-layout.AvailableHeight:Mathf.Max(-307,-layout.AvailableHeight/2+12)));
            tagline.gameObject.SetActive(!hasSavedRun && layout.AvailableHeight >= 638);
        }
        if(character!=null && character.sprite!=null)
        {
            var size=character.sprite.rect.size;
            character.rectTransform.sizeDelta=size;
            character.rectTransform.anchoredPosition=new Vector2(0,20+size.y*.5f-character.sprite.pivot.y);
        }
    }
    private void OpenSettings()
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
        SettingsMenuArt.Action(panel,"CloseMenuSettings","BACK","Back",280,CloseSettings);
        BackgroundMusicPlayer.Instance?.SetOptionsOpen(this, true);
        MenuScreenSlide.Play(settings,true);
    }
    private void CloseSettings(){if(settings)MenuScreenSlide.Play(settings,false,RemoveSettings);}
    private void RemoveSettings()
    {
        if (settings) Destroy(settings.gameObject);
        settings = null;
        BackgroundMusicPlayer.Instance?.SetOptionsOpen(this, false);
    }
    private void OnDisable()=>RemoveSettings();
}

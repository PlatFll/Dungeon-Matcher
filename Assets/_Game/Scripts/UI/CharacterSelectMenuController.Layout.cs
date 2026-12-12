using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class CharacterSelectMenuController
{
    private static readonly Color Cream = new Color32(255, 239, 210, 255);
    private static readonly Color Growth = new Color32(180, 232, 134, 255);
    private ScrollRect rosterScroll;
    private RectTransform safe, page, chamber, figures, details, collection, footer, modal, cardPage;
    private Image hero, affinity, abilityIcon, costCoin;
    private RectTransform footAnchor, contactShadow;
    private Animator heroIdle;
    private PlayerDefinition previewDefinition;
    private TMP_Text nameLabel, abilityName, abilityBody, wallet, costLabel, progress, feedback, startLabel, resetMessage, titleLabel;
    private readonly TMP_Text[] currents = new TMP_Text[6], nexts = new TMP_Text[6], arrows = new TMP_Text[6];
    private readonly Image[] statIcons = new Image[6];
    private Button levelUp, reset, cardsTab, charactersTab, gemsTab;
    private Image header;
    private Vector2 lastSize;

    private static Sprite Art(string name) => Resources.Load<Sprite>("UI/CharacterChamber/" + name);
    private static Sprite ShopArt(string name) => Resources.Load<Sprite>("UI/MerchantStall/" + name);

    private static RectTransform Box(string name, Transform parent, float x, float y, float w, float h)
    {
        var rt = GameUi.Rect(name, parent, new Vector2(w,h), Vector2.zero);
        rt.anchorMin = rt.anchorMax = rt.pivot = Vector2.up;
        rt.anchoredPosition = new Vector2(x,-y);
        return rt;
    }

    private static Image Picture(string name, Transform parent, Sprite sprite, float x, float y, float w, float h, bool fit = false)
    {
        var img = Box(name,parent,x,y,w,h).gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        img.preserveAspect = fit;
        if (sprite != null && sprite.border != Vector4.zero && !fit)
        {
            SettingsMenuArt.Face(img, sprite);
            if (h < 60 || w < 110) img.pixelsPerUnitMultiplier *= 1.6f;
        }
        return img;
    }

    // Combat sprites share a floor pivot even when the canvas includes extra space for weapons.
    private static void Ground(Image image, Sprite sprite, float x, float baseline, float zoom)
    {
        image.sprite = sprite;
        if (sprite == null) { image.enabled = false; return; }
        image.enabled = true;
        var rect = image.rectTransform;
        rect.pivot = sprite.pivot / sprite.rect.size;
        rect.sizeDelta = sprite.rect.size * zoom;
        rect.anchoredPosition = new Vector2(x,-baseline);
    }

    private void SetPreview(PlayerDefinition definition)
    {
        // Refresh also runs on purchases and wallet changes. Only a new selection starts a new idle.
        if (previewDefinition == definition) return;
        previewDefinition = definition;
        var sprite = definition.ChamberSprite;
        Ground(hero,sprite,0,0,2f);
        contactShadow.gameObject.SetActive(sprite != null);
        if (sprite != null) contactShadow.sizeDelta = new Vector2(sprite.rect.width * .75f,6);
        heroIdle.runtimeAnimatorController = definition.ChamberAnimator;
    }

    private TMP_Text Text(string name, Transform parent, string text, float x, float y, float w, float h,
        int em, TextAlignmentOptions align = TextAlignmentOptions.Midline, bool wrap = false)
    {
        var label = Box(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        // The narrower stat, card and mastery fields need intermediate sizes
        // on compact phones. Keep their fit separate from the shared font face.
        if (em <= 25)
        {
            label.font = GameUi.TmpFont;
            label.fontSize = label.fontSizeMax = em;
            label.fontSizeMin = Mathf.Min(em, 10);
            label.enableAutoSizing = true;
            label.overflowMode = TextOverflowModes.Truncate;
        }
        else GlobalMenuSkin.StyleText(label,em);
        label.raycastTarget = false;
        label.text = text;
        label.color = Cream;
        label.alignment = align;
        label.textWrappingMode = wrap ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
        return label;
    }

    // The primary button's steel end caps are twice the width of the slate
    // caps. On a portrait or shape tile keep the same clear interior either way.
    private static void HighlightTile(Image frame, bool selected)
    {
        SettingsMenuArt.Face(frame, SettingsMenuArt.Surface(selected));
        frame.pixelsPerUnitMultiplier *= selected ? 2.8f : 1.6f;
    }

    private static Button Control(string name, Transform parent, Sprite sprite, float x, float y, float w, float h, Action action, MenuCue sound = MenuCue.Press)
    {
        var img = Picture(name,parent,sprite,x,y,w,h);
        img.raycastTarget = true;
        var button = img.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        var colors = button.colors;
        colors.disabledColor = new Color(.72f,.68f,.75f);
        button.colors = colors;
        MenuButtonFeedback.Attach(button, sound);
        button.onClick.AddListener(() => action());
        return button;
    }

    private void BuildScreen()
    {
        var wall = Picture("StoneCourses",transform,Art("Masonry"),0,0,0,0);
        wall.type = Image.Type.Tiled;
        wall.rectTransform.anchorMax = Vector2.one;
        wall.rectTransform.anchorMin = Vector2.zero;
        wall.rectTransform.offsetMin = wall.rectTransform.offsetMax = Vector2.zero;
        safe = Box("CharacterSafeArea",transform,0,0,0,0);
        safe.anchorMin = Vector2.zero; safe.anchorMax = Vector2.one;
        safe.offsetMin = safe.offsetMax = Vector2.zero;
        if (!GetComponentInParent<SafeAreaFitter>()) safe.gameObject.AddComponent<SafeAreaFitter>();
        page = Box("CharacterPage",safe,0,0,360,640);
        page.anchorMin = page.anchorMax = new Vector2(.5f,1);
        page.pivot = new Vector2(.5f,1);
        chamber = Picture("TorchlitChamber",page,Art("Chamber"),0,0,360,288,true).rectTransform;
        // The walkable top of the dais spans rows 162-179 of the 240 x 192 source.
        // Attach the feet to a point inside it so phone layout changes move the art and actor together.
        footAnchor = Box("DaisFootAnchor",chamber,0,0,0,0);
        footAnchor.anchorMin = footAnchor.anchorMax = new Vector2(48f/240f, 1f-173f/192f);
        contactShadow = Picture("ContactShadow",footAnchor,Art("ContactShadow"),0,0,48,6).rectTransform;
        contactShadow.pivot = new Vector2(.5f,.5f);
        hero = Picture("CharacterPreview",footAnchor,null,0,0,0,0,true);
        heroIdle = hero.gameObject.AddComponent<Animator>();
        heroIdle.updateMode = AnimatorUpdateMode.UnscaledTime;
        figures = Box("CharacterAndStats",page,0,0,360,286);
        var nameplate = Picture("NamePlaque",figures,SettingsMenuArt.Slate,133,63,222,45);
        nameLabel = Text("CharacterName",nameplate.transform,"",11,6,200,33,25);
        var panel = Picture("StatsPanel",figures,SettingsMenuArt.Slate,136,109,216,151);
        string[] stats = {"Level","HP","Gem Damage","Ability Damage","Energy Cost","Shield Cap"};
        Sprite[] icons = {Art("LevelStar"),Art("Heart"),null,null,Art("Energy"),Art("Shield")};
        for (int i=0; i<stats.Length; i++)
        {
            int y = 8 + i*23;
            if (i>0) {
                var rule = Picture("Rule",panel.transform,null,8,y-1,200,1);
                rule.color = new Color32(57,65,91,255);
            }
            statIcons[i] = Picture("Icon"+i,panel.transform,icons[i],10,y+3,15,15,true);
            Text("StatLabel"+i,panel.transform,stats[i],30,y,80,21,17,TextAlignmentOptions.MidlineLeft);
            currents[i] = Text("Current"+i,panel.transform,"",112,y,39,21,20,TextAlignmentOptions.MidlineRight);
            arrows[i] = Text("Arrow"+i,panel.transform,">",153,y,12,21,20);
            arrows[i].color = new Color32(238,182,96,255);
            nexts[i] = Text("Next"+i,panel.transform,"",166,y,39,21,20,TextAlignmentOptions.MidlineRight);
        }
        affinity = statIcons[2];
        details = Box("AbilityAndUpgrade",page,0,278,360,161);
        var parchment = Picture("AbilityParchment",details,SettingsMenuArt.Slate,9,0,342,94);
        var badge = Picture("AbilityHeading",parchment.transform,SettingsMenuArt.Slate,100,-14,142,34);
        Text("Caption",badge.transform,"ACTIVE ABILITY",8,6,126,22,21);
        var socket = Picture("AbilitySocket",parchment.transform,SettingsMenuArt.Slate,13,24,51,52);
        abilityIcon = Picture("AbilityIcon",socket.transform,null,9,9,33,34,true);
        abilityName = Text("AbilityName",parchment.transform,"",73,19,253,22,25,TextAlignmentOptions.MidlineLeft);
        abilityBody = Text("AbilityDescription",parchment.transform,"",73,38,250,48,19,TextAlignmentOptions.MidlineLeft,true);
        abilityName.color = new Color32(255,217,130,255);
        var levelPlate = Picture("Progression",details,SettingsMenuArt.Slate,10,106,196,45);
        progress = Text("LevelProgress",levelPlate.transform,"",7,4,182,37,25);
        levelUp = Control("LevelUp",details,SettingsMenuArt.Primary,211,102,138,53,LevelUp, MenuCue.None);
        Text("Action",levelUp.transform,"LEVEL UP",14,4,110,24,24);
        var price = Box("UpgradePrice", levelUp.transform, 8, 25, 122, 23);
        costCoin = Picture("GoldCoin", price, ShopArt("Coin"), 0, 0, 13, 13, true);
        costLabel = Text("GoldCost", price, "", 0, 0, 100, 23, 20);
        GlobalMenuSkin.Place(costCoin.rectTransform, price, new Vector2(13,13), Vector2.zero);
        GlobalMenuSkin.Place(costLabel.rectTransform, price, new Vector2(100,23), Vector2.zero);
        price.gameObject.AddComponent<FramedActionContent>().Initialize(costLabel, costCoin, new Rect(0,0,13,13), 5);

        collection = Box("RosterSection",page,0,442,360,143);
        var shelf = Picture("Shelf",collection,ShopArt("Footer"),0,-3,360,10);
        shelf.type = Image.Type.Tiled;
        int visible = Mathf.Clamp(roster.Length,1,4);
        float cardWidth = (340f-4*(visible-1))/visible;
        var rosterWindow = Box("RosterWindow",collection,10,9,340,94);
        rosterWindow.gameObject.AddComponent<RectMask2D>();
        var strip=Box("Characters",rosterWindow,0,0,roster.Length*(cardWidth+4)-4,94);
        var scroll = rosterScroll = rosterWindow.gameObject.AddComponent<ScrollRect>();
        scroll.viewport=rosterWindow; scroll.content=strip; scroll.vertical=false;
        scroll.horizontal=roster.Length>visible; scroll.movementType=ScrollRect.MovementType.Clamped;
        for (int i=0;i<roster.Length;i++)
        {
            var entry = roster[i];
            var button = Control(entry.cardName+"Button",strip,SettingsMenuArt.Slate,i*(cardWidth+4),1,cardWidth,92,() => Select(entry), MenuCue.None);
            entry.frame = button.image;
            var portrait = Picture("Portrait",button.transform,null,0,0,0,0,true);
            Ground(portrait,entry.definition.ChamberSprite,cardWidth / 2,55,.74f);
            Text("Name",button.transform,entry.cardName,10,56,cardWidth-20,17,17);
            entry.levelLabel = Text("Level",button.transform,"",4,73,cardWidth-8,14,18);
            entry.levelLabel.color = new Color32(240,204,137,255);
        }
        if (scroll.horizontal)
        {
            // Four portraits fit exactly. Show the second group without cropping
            // a face or taking drag input away from the portrait row.
            var track = Picture("RosterTrack",collection,null,12,103,336,2);
            track.color = new Color32(55,61,88,255);
            float span = track.rectTransform.rect.width;
            float length = Mathf.Round(span * visible / roster.Length);
            var thumb = Picture("RosterThumb",track.transform,null,0,0,length,2);
            thumb.color = new Color32(245,211,137,255);
            scroll.onValueChanged.AddListener(value => thumb.rectTransform.anchoredPosition =
                Vector2.right * Mathf.Round((span - length) * Mathf.Clamp01(value.x)));
        }
        reset = Control("ResetLevel",collection,SettingsMenuArt.Slate,10,108,73,35,OpenReset);
        Text("ResetLabel",reset.transform,"RESET",6,4,61,27,18);
        feedback = Text("UnlockFeedback",collection,"",86,106,185,38,18,TextAlignmentOptions.Midline,true);
        var play = Control("StartButton",collection,SettingsMenuArt.Primary,274,108,77,35,() => startRequested?.Invoke());
        startLabel = Text("PlayLabel",play.transform,"PLAY",10,4,57,27,18);

        BuildLibrary();
        BuildMastery();
        footer = Box("Navigation",page,0,593,360,46);
        cardsTab = Tab("Cards","CARDS",6,104,JournalIcon,() => ShowPage(MenuPage.Cards));
        charactersTab = Tab("Characters","CHARACTERS",113,126,GlobalMenuSkin.Load("Characters"),() => ShowPage(MenuPage.Characters));
        gemsTab = Tab("SpecialGems","GEM MASTERY",242,112,GlobalMenuSkin.Load("Mastery"),() => { masteryBackToRoster = true; ShowPage(MenuPage.Gems); });

        var back = Control("BackButton",page,SettingsMenuArt.Slate,7,10,48,44,GoBack);
        Picture("Arrow",back.transform,ShopArt("Arrow"),14,13,20,18,true);
        header = Picture("TitlePlaque",page,SettingsMenuArt.Slate,96,16,168,38);
        SettingsMenuArt.TitlePlate(header);
        titleLabel = Text("ScreenTitle",header.transform,"CHARACTERS",12,4,144,30,25);
        var purse = Picture("Wallet",page,SettingsMenuArt.Slate,268,14,86,36);
        Picture("Coin",purse.transform,ShopArt("Coin"),8,9,18,18,true);
        wallet = Text("Gold",purse.transform,"",27,4,49,28,21,TextAlignmentOptions.MidlineRight);
        BuildConfirmation();
    }

    private Button Tab(string name,string label,int x,int width,Sprite icon,Action action)
    {
        var button = Control(name+"Tab",footer,SettingsMenuArt.Slate,x,0,width,42,action,MenuCue.Page);
        Picture("Symbol",button.transform,icon,(width-20)/2f,2,20,20,true);
        Text("Title",button.transform,label,12,21,width-24,16,18);
        return button;
    }

    private void BuildConfirmation()
    {
        modal = Box("ResetLevelConfirmation",transform,0,0,0,0);
        modal.anchorMin = Vector2.zero;
        modal.anchorMax = Vector2.one;
        modal.offsetMin = modal.offsetMax = Vector2.zero;
        modal.gameObject.AddComponent<Image>().color = new Color(0,0,0,.7f);
        var stage = GlobalMenuSkin.Root(modal,"ResetStage",new Vector2(360,640));
        var panel = GameUi.Rect("ConfirmPanel",stage,new Vector2(304,360),Vector2.zero);
        SettingsMenuArt.Frame(panel,"Reset level",360);
        resetMessage = SettingsMenuArt.Body(panel,"Message","",78,135,22);
        SettingsMenuArt.Action(panel,"CancelResetLevel","Cancel","Back",226,CloseReset,true);
        SettingsMenuArt.Action(panel,"ConfirmResetLevel","Reset level","EndRun",282,ConfirmReset);
        modal.gameObject.SetActive(false);
    }

    private void LateUpdate()
    {
        if (safe != null && safe.rect.size != lastSize) Layout();
    }

    private void Layout()
    {
        lastSize = safe.rect.size;
        if (lastSize.x < 1 || lastSize.y < 1) return;
        float scale = Mathf.Min(lastSize.x/360f,lastSize.y/640f);
        float height = lastSize.y/scale;
        float extra = height-640;
        page.localScale = new Vector3(scale,scale,1);
        page.sizeDelta = new Vector2(360,height);
        // Keep the stones, ground contact and actor at the same aspect on every phone.
        chamber.anchoredPosition = new Vector2(0,-extra*.34f);
        figures.anchoredPosition = new Vector2(0,-extra*.34f);
        details.anchoredPosition = new Vector2(0,-278-extra*.45f);
        collection.anchoredPosition = new Vector2(0,-442-extra*.74f);
        footer.anchoredPosition = new Vector2(0,-593-extra);
        LayoutLibrary(extra);
    }

    private void RevealSelection()
    {
        if (!rosterScroll || !rosterScroll.horizontal || selected?.frame == null) return;
        var strip = rosterScroll.content;
        var item = selected.frame.rectTransform;
        float left = item.anchoredPosition.x;
        float limit = Mathf.Max(0,strip.rect.width - rosterScroll.viewport.rect.width);
        float start = Mathf.Clamp(-strip.anchoredPosition.x,left + item.rect.width - rosterScroll.viewport.rect.width,left);
        rosterScroll.StopMovement();
        strip.anchoredPosition = Vector2.left * Mathf.Clamp(start,0,limit);
    }
}

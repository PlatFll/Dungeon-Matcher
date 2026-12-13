using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class ShopMenuController : MonoBehaviour
{
    private const string Folder = "UI/MerchantStall/";
    private const float Width = 480, HeaderHeight = 246, FooterHeight = 26;
    private static readonly Color Cream = new Color32(255, 239, 207, 255);
    private static readonly Color Ink = new Color32(43, 28, 43, 255);

    private sealed class Row
    {
        public ConsumableKind kind;
        public RectTransform root, body;
        public Image card;
        public TMP_Text owned, buyCaption, equipCaption;
        public Button buy, equip;
    }

    private readonly List<Row> rows = new List<Row>();
    private readonly Dictionary<string, Sprite> art = new Dictionary<string, Sprite>();
    private RectTransform safe, page, viewport, content, rail, footer;
    private RawImage alcoveSurround;
    private Canvas shopCanvas;
    private Rect lastShopWindow;
    private Vector3 lastPageOrigin, lastPageScale;
    private float lastSlideOffset;
    private ScrollRect scroll;
    private Image mouse;
    private TMP_Text wallet, comment, spendReceipt;
    private Row purchasedRow;
    private float receiptUntil;
    private RectTransform walletCoin;
    private ConsumableKind? featured;

    private bool initialized;
    private Vector2 lastSize;
    private AccountProgression account;

    public void Initialize(Action back)
    {
        if (initialized) return;
        account = AccountProgression.Current;
        var background = gameObject.AddComponent<Image>();
        background.sprite = Resources.Load<Sprite>("UI/CharacterChamber/Masonry");
        background.type = Image.Type.Tiled;
        background.color = new Color32(170,174,208,255);
        safe = Box("ShopSafeArea", transform, 0, 0, 0, 0);
        Stretch(safe);
        if (transform.GetComponentInParent<SafeAreaFitter>() == null) safe.gameObject.AddComponent<SafeAreaFitter>();
        page = Box("ShopPage", safe, 0, 0, Width, 854);
        page.anchorMin = page.anchorMax = page.pivot = new Vector2(.5f,1);
        page.anchoredPosition = Vector2.zero;
        // The page is measured in one common portrait width; only the list changes height.
        BuildList();
        BuildHeader();
        PrepareMerchant(back);
        footer = Picture("BottomTrim", page, "Footer", 0, 0, Width, FooterHeight, sliced: true).rectTransform;
        footer.GetComponent<Image>().type = Image.Type.Tiled;
        footer.GetComponent<Image>().pixelsPerUnitMultiplier = .58f;
        Picture("CenterJewel", footer, "FooterJewel", 227, 0, 26, 26, preserve:true);
        initialized = true;
        Layout();
        Refresh();
    }

    private void OnEnable()
    {
        BackgroundMusicPlayer.Instance?.SetShopOpen(true);
        AccountProgression.Current.Changed += Refresh;
        AudioPreferences.Changed += ApplySoundSettings;
        if (initialized)
        {
            Greet();
        }
        Refresh();
    }

    private void OnDisable()
    {
        BackgroundMusicPlayer.Instance?.SetShopOpen(false);
        AccountProgression.Current.Changed -= Refresh;
        AudioPreferences.Changed -= ApplySoundSettings;
        StopMerchantAudio();
        ClearReceipt();
    }

    private void LateUpdate()
    {
        if (initialized && (safe.rect.size - lastSize).sqrMagnitude > .01f) Layout();
        if (initialized) FitAlcoveSurround();
        if (purchasedRow != null && Time.unscaledTime >= receiptUntil) ClearReceipt();
    }

    private void BuildHeader()
    {
        var header = Box("Merchant", page, 0, 0, Width, HeaderHeight);
        shopCanvas = GetComponentInParent<Canvas>().rootCanvas;
        alcoveSurround = Box("AlcoveSurround", header, 0, 0, 0, 0).gameObject.AddComponent<RawImage>();
        alcoveSurround.texture = Art("AlcoveSurround")?.texture;
        alcoveSurround.raycastTarget = false;
        Picture("StoneAlcove", header, "Alcove", 0, 0, Width, 219);
        mouse = Picture("Shopkeeper", header, "MouseHappy", 101, 88, 143, 137, preserve: true);
        Picture("CounterEdge", header, "Counter", 0, 219, Width, 27);
        var title = Picture("TitlePlaque", header, "Title", 134, 1, 212, 90, preserve: true);
        // The crest rises above the lettering face. Center SHOP between the two laurels.
        Label("Title", title.transform, "SHOP", 36, 27, 140, 44, 32, TextAlignmentOptions.Midline, true);
        var exit = Control("Back", header, "Wallet", 8, 19, 61, 50, LeaveShop);
        Picture("Arrow", exit.transform, "Arrow", 16, 12.5f, 29, 25, preserve: true);
        var purse = Picture("CurrencyPlaque", header, "Wallet", 352, 21, 118, 43, sliced: true);
        wallet = MakeAmount(purse.rectTransform, "Gold", 24, 21, out walletCoin);
        wallet.fontSizeMin = 10;
        spendReceipt = Label("GoldSpent", header, "", 344, 65, 126, 23, 16, TextAlignmentOptions.Midline, true);
        spendReceipt.color = new Color32(255, 222, 136, 255);
        var bubble = Picture("SpeechBubble", header, "Speech", 244, 98, 172, 75, sliced: true);
        // The tail sits below the speech face.
        comment = Label("MerchantComment", bubble.transform, "Have a look around!", 9, 5, 154, 59, 17, TextAlignmentOptions.Midline, true);
        comment.color = Ink;
    }

    private void FitAlcoveSurround()
    {
        const float nativeWidth = 320, nativeHeight = 146;
        const float unitsPerPixel = Width / nativeWidth;
        var texture = alcoveSurround.texture;
        if (!texture) { alcoveSurround.enabled = false; return; }

        // Measure the resting page. The entire assembly then moves with the shop slide.
        var window = shopCanvas.pixelRect;
        float slide = MenuScreenSlide.ScreenOffset(page);
        var origin = page.position;
        var scale = page.lossyScale;
        if (window == lastShopWindow && origin == lastPageOrigin && scale == lastPageScale && slide == lastSlideOffset) return;
        lastShopWindow = window;
        lastPageOrigin = origin;
        lastPageScale = scale;
        lastSlideOffset = slide;
        var camera = shopCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : shopCanvas.worldCamera;
        float top = window.yMax + slide;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(page, new Vector2(window.xMin, top), camera, out var left);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(page, new Vector2(window.xMax, top), camera, out var right);
        left.x += page.rect.width * .5f;
        right.x += page.rect.width * .5f;
        bool exposed = left.y > .01f || left.x < -.01f || right.x > Width + .01f;
        alcoveSurround.enabled = exposed;
        if (!exposed) return;
        float height = Mathf.Max(0, left.y + nativeHeight * unitsPerPixel);
        var size = new Vector2(right.x - left.x, height);
        var rect = alcoveSurround.rectTransform;
        if (rect.anchoredPosition != left) rect.anchoredPosition = left;
        if (rect.sizeDelta != size) rect.sizeDelta = size;
        float gutter = (texture.width - nativeWidth) * .5f;
        alcoveSurround.uvRect = new Rect((gutter + left.x / unitsPerPixel) / texture.width, 0,
            size.x / (unitsPerPixel * texture.width), size.y / (unitsPerPixel * texture.height));
    }

    private void BuildList()
    {
        viewport = Box("ItemViewport", page, 8, HeaderHeight + 3, 449, 550);
        var hit = viewport.gameObject.AddComponent<Image>();
        hit.color = new Color(0,0,0,0);
        viewport.gameObject.AddComponent<RectMask2D>();
        content = Box("Items", viewport, 0, 0, 449, 1);
        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 44;
        foreach (var kind in SupplyCatalog.DisplayOrder) MakeRow(kind);

        rail = Picture("ScrollRail", page, "Rail", 461, HeaderHeight + 10, 11, 540, sliced:true).rectTransform;
        rail.GetComponent<Image>().raycastTarget = true;
        var slide = Box("Slider", rail, 0, 0, 0, 0);
        Stretch(slide);
        var handle = Picture("Handle", slide, "Thumb", 0, 0, 0, 0, sliced:true);
        handle.raycastTarget = true;
        Stretch(handle.rectTransform);
        var bar = rail.gameObject.AddComponent<Scrollbar>();
        bar.handleRect = handle.rectTransform;
        bar.targetGraphic = handle;
        bar.direction = Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = bar;
    }

    private void MakeRow(ConsumableKind kind)
    {
        var card = Picture(kind.ToString(), content, "Card", 0, 0, 449, 120, sliced: true);
        var row = new Row {kind = kind, card = card, root = card.rectTransform};
        rows.Add(row);
        var parent = row.body = Box("Contents", row.root, 0, 0, 449, 116);
        var well = Picture("ItemSocket", parent, "Socket", 12, 14, 83, 88, sliced: true);
        var icon = Picture("ItemIcon", well.transform, kind.ToString(), 0, 0, 0, 0, preserve: true);
        Stretch(icon.rectTransform);
        // The nine-sliced stone rim uses part of the inset. Leave empty face around the silhouette.
        const float itemInset = 22;
        icon.rectTransform.offsetMin = new Vector2(itemInset, itemInset);
        icon.rectTransform.offsetMax = -icon.rectTransform.offsetMin;

        var details = Box("Details", parent, 106, 8, 191, 100);
        var stack = details.gameObject.AddComponent<VerticalLayoutGroup>();
        stack.childAlignment = TextAnchor.MiddleLeft;
        stack.spacing = 4;
        stack.childForceExpandHeight = false;
        stack.childForceExpandWidth = true;
        stack.childControlWidth = stack.childControlHeight = true;
        Label("ItemName", details, SupplyCatalog.Name(kind), 0, 0, 191, 32, 22, TextAlignmentOptions.MidlineLeft, true);
        Label("Description", details, SupplyCatalog.Description(kind), 0, 0, 191, 42, 16, TextAlignmentOptions.Left);
        row.owned = Label("Owned", details, "", 0, 0, 191, 24, 14, TextAlignmentOptions.MidlineLeft);

        var priceArea = Box("PriceGroup", parent, 306, 7, 126, 26);
        var price = MakeAmount(priceArea, "Price", 20, 19, out var coin);
        CenterAmount(coin, price, SupplyCatalog.Price(kind).ToString("N0"));
        row.buy = Control("Buy", parent, "Buy", 306, 35, 126, 39, () => Purchase(row), MenuCue.None);
        row.buyCaption = ButtonLabel(row.buy, "Buy", 19);
        row.buyCaption.color = Ink;
        row.equip = Control("Equip", parent, "Equip", 312, 78, 114, 29, () => Equip(row), MenuCue.None);
        row.equipCaption = ButtonLabel(row.equip, "Equip", 14);
        row.equipCaption.color = Ink;
        row.buy.image.raycastPadding = row.equip.image.raycastPadding = new Vector4(0,-2,0,-2);
    }

    private TMP_Text MakeAmount(RectTransform region, string name, float iconSize, float fontSize, out RectTransform coin)
    {
        float height = region.rect.height;
        coin = Picture("Coin", region, "Coin", 0, (height - iconSize) / 2, iconSize, iconSize, preserve: true).rectTransform;
        var amount = Label(name, region, "", 0, 0, region.rect.width, height, fontSize, TextAlignmentOptions.Midline, true);
        amount.textWrappingMode = TextWrappingModes.NoWrap;
        return amount;
    }

    private static void CenterAmount(RectTransform coin, TMP_Text label, string value)
    {
        label.text = value;
        var region = (RectTransform)coin.parent;
        const float gap = 5;
        float iconSize = coin.rect.width;
        float textWidth = Mathf.Min(Mathf.Ceil(label.GetPreferredValues(value).x) + 2, region.rect.width - iconSize - gap - 12);
        float left = (region.rect.width - iconSize - gap - textWidth) / 2;
        coin.anchoredPosition = new Vector2(left + iconSize / 2, -region.rect.height / 2);
        label.rectTransform.sizeDelta = new Vector2(textWidth, region.rect.height);
        label.rectTransform.anchoredPosition = new Vector2(left + iconSize + gap, 0);
    }

    private TMP_Text ButtonLabel(Button button, string caption, float size)
    {
        var rect = (RectTransform)button.transform;
        return Label("Label", rect, caption, 5, 2, rect.rect.width - 10, rect.rect.height - 6,
            size, TextAlignmentOptions.Midline, true);
    }

    private void Layout()
    {
        lastSize = safe.rect.size;
        if (lastSize.x <= 0 || lastSize.y <= 0) return;
        float scale = Mathf.Min(lastSize.x / Width,lastSize.y / 808f);
        float height = lastSize.y / scale;
        page.localScale = new Vector3(scale, scale, 1);
        page.sizeDelta = new Vector2(Width, height);
        float viewHeight = Mathf.Max(1, height - HeaderHeight - FooterHeight - 6);
        viewport.sizeDelta = new Vector2(449, viewHeight);
        rail.sizeDelta = new Vector2(11, Mathf.Max(12, viewHeight - 14));
        footer.anchoredPosition = new Vector2(0, -(height - FooterHeight));
        float pitch = Mathf.Max(122, Mathf.Floor(viewHeight / 4.25f));
        for (int i = 0; i < rows.Count; i++)
        {
            rows[i].root.anchoredPosition = new Vector2(0, -(i * pitch + 3));
            rows[i].root.sizeDelta = new Vector2(449, pitch - 4);
            rows[i].body.anchoredPosition = new Vector2(0, -Mathf.Floor((pitch - 120) / 2));
        }
        content.sizeDelta = new Vector2(449, rows.Count * pitch + 6);
        rail.gameObject.SetActive(content.sizeDelta.y > viewHeight);
    }

    private void Purchase(Row row)
    {
        if (merchantState == MerchantState.Leaving) return;
        int previousGold = account.Gold;
        int previousStock = account.Owned(row.kind);
        if (!account.TryPurchase(row.kind)) { MenuSoundPlayer.Play(MenuCue.Denied); Refresh(); return; }
        featured = row.kind;
        string line = row.kind switch {
            ConsumableKind.HealthPotion => "A sip for those scrapes!",
            ConsumableKind.ShieldPotion => "Let the shield take the hit!",
            ConsumableKind.Bomb => "Mind that little fuse!",
            ConsumableKind.MegaPotion => "Full health in one gulp!",
            ConsumableKind.ColorBomb => "Pick a color. Poof!",
            _ => throw new ArgumentOutOfRangeException()
        };
        Speak(line);
        Refresh();
        ClearReceipt();
        purchasedRow = row;
        receiptUntil = Time.unscaledTime + 0.85f;
        spendReceipt.text = $"-{previousGold - account.Gold:N0} GOLD";
        row.owned.text = $"Owned: {account.Owned(row.kind):N0}   <color=#FFDE88>+{account.Owned(row.kind) - previousStock}</color>";
        MenuSoundPlayer.Play(MenuCue.Coin);
    }

    private void ClearReceipt()
    {
        if (purchasedRow == null) return;
        purchasedRow.owned.text = $"Owned: {account.Owned(purchasedRow.kind):N0}";
        spendReceipt.text = "";
        purchasedRow = null;
    }

    private void Equip(Row row)
    {
        if (merchantState == MerchantState.Leaving) return;
        bool equip = !account.Equipped(row.kind);
        if (!account.SetEquipped(row.kind, equip)) { MenuSoundPlayer.Play(MenuCue.Denied); Refresh(); return; }
        MenuSoundPlayer.Play(equip ? MenuCue.Socket : MenuCue.Release);
        featured = row.kind;
        Speak(equip ? (SupplyCatalog.IsPotion(row.kind) ? "Within paw's reach!" : "Packed for a big entrance!") : "Back on the shelf!",
            Art(equip ? "MouseHelpful" : "MousePlayful"));
        Refresh();
    }

    private void Refresh()
    {
        if (!initialized) return;
        CenterAmount(walletCoin, wallet, account.Gold.ToString("N0"));
        bool locked = account.HasActiveRun;
        if (merchantState == MerchantState.Leaving) return;
        if (locked) SpeakStatus("Finish your run to change supplies.");
        else if (account.LastError != null) SpeakStatus("Couldn't save. Try again?");
        foreach (var row in rows)
        {
            int count = account.Owned(row.kind);
            bool equipped = account.Equipped(row.kind);
            row.owned.text = $"Owned: {count:N0}";
            row.card.sprite = Art(row.kind == featured ? "SelectedCard" : "Card");
            row.buy.interactable = !locked && count < 9999 && account.Gold >= SupplyCatalog.Price(row.kind);
            int shortfall = SupplyCatalog.Price(row.kind) - account.Gold;
            row.buyCaption.text = locked ? "Run active" : count >= 9999 ? "Full" : shortfall > 0 ? $"Need {shortfall:N0}" : "Buy";
            row.equip.interactable = !locked && (count > 0 || equipped);
            row.equipCaption.text = locked ? (equipped ? "Equipped" : "Locked")
                : equipped ? "Unequip" : count > 0 ? "Equip" : "Empty";
            row.buy.image.sprite = Art(row.buy.interactable ? "Buy" : "Disabled");
            row.equip.image.sprite = Art(row.equip.interactable ? "Equip" : "Disabled");
            row.buyCaption.color = row.buy.interactable ? Ink : Cream;
            row.equipCaption.color = row.equip.interactable ? Ink : Cream;
        }
    }

    private Sprite Art(string name)
    {
        if (!art.TryGetValue(name, out var sprite))
            art[name] = sprite = Resources.Load<Sprite>(Folder + name);
        return sprite;
    }

    private static RectTransform Box(string name, Transform parent, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.sizeDelta = new Vector2(w,h);
        rect.anchoredPosition = new Vector2(x,-y);
        return rect;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private Image Picture(string name, Transform parent, string sprite, float x, float y, float w, float h, bool sliced = false, bool preserve = false)
    {
        var image = Box(name,parent,x,y,w,h).gameObject.AddComponent<Image>();
        image.sprite = sprite == null ? null : Art(sprite);
        image.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        if (sliced) image.pixelsPerUnitMultiplier = .7f;
        image.preserveAspect = preserve;
        if (preserve)
        {
            // Unity fits a Simple Image around its pivot, including any letterboxing.
            image.rectTransform.pivot = new Vector2(.5f, .5f);
            image.rectTransform.anchoredPosition = new Vector2(x + w / 2, -y - h / 2);
        }
        image.raycastTarget = false;
        return image;
    }

    private Button Control(string name, Transform parent, string sprite, float x, float y, float w, float h, UnityEngine.Events.UnityAction action, MenuCue sound = MenuCue.Press)
    {
        var image = Picture(name,parent,sprite,x,y,w,h,sliced:true);
        image.raycastTarget = true;
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.transition = Selectable.Transition.ColorTint;
        var colors = button.colors;
        colors.pressedColor = new Color(.78f,.72f,.8f);
        colors.disabledColor = new Color(.9f,.87f,.92f);
        button.colors = colors;
        MenuButtonFeedback.Attach(button, sound);
        button.onClick.AddListener(action);
        return button;
    }

    private TMP_Text Label(string name, Transform parent, string value, float x, float y, float w, float h, float size, TextAlignmentOptions alignment, bool bold = false)
    {
        var label = Box(name,parent,x,y,w,h).gameObject.AddComponent<TextMeshProUGUI>();
        label.font = GameUi.TmpFont;
        label.text = value; label.fontSize = size;
        label.fontStyle = FontStyles.Normal;
        label.color = Cream; label.alignment = alignment;
        label.textWrappingMode = TextWrappingModes.Normal;
        // Thaleah has a seven-pixel cap height in its native 16-point em.
        label.enableAutoSizing = true; label.fontSizeMin = Mathf.Min(14,size); label.fontSizeMax = size * (bold ? 1.65f : 1.5f);
        label.raycastTarget = false;
        return label;
    }
}

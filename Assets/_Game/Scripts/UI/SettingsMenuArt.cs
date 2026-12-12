using System;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Approved modular settings art. Existing controllers own every action and preference.</summary>
public static class SettingsMenuArt
{
    private const string Folder = "SettingsV2/";
    private static Sprite Load(string name) => GlobalMenuSkin.Load(Folder + name);
    public static bool Available => Load("BodyTile") != null;

    // The approved home actions are the resizable equivalents of the Options
    // faces. Keep their corner widths independent of the destination aspect.
    public static Sprite Slate => GlobalMenuSkin.Load("HomeActions/Slate");
    public static Sprite Primary => GlobalMenuSkin.Load("HomeActions/Play");
    public static Sprite Danger => GlobalMenuSkin.Load("HomeActions/End");
    public static Sprite Muted => GlobalMenuSkin.Load("HomeActions/SlateDisabled");
    public static Sprite Surface(bool selected) => selected ? Primary : Slate;

    public static void Face(Image image, Sprite sprite)
    {
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = image.GetComponentInParent<Canvas>(true).referencePixelsPerUnit / sprite.pixelsPerUnit;
    }

    public static void TitlePlate(Image plate)
    {
        Face(plate, Slate);
        var crown = GlobalMenuSkin.Art("CrownedCrest",plate.transform,Folder+"CrownedCrest",new Vector2(42,21),Vector2.zero);
        crown.rectTransform.anchorMin = crown.rectTransform.anchorMax = new Vector2(.5f,1);
        crown.rectTransform.anchoredPosition = Vector2.up * 2;
    }

    public static void ApplyButton(Button button, string face = "Slate")
    {
        GlobalMenuSkin.Skin(button, "HomeActions/" + face);
        Face(button.image, button.image.sprite);
    }

    public static TMP_Text Body(RectTransform panel, string name, string text, float top, float height, int em = 22)
    {
        var label = GlobalMenuSkin.Label(name, panel, text, new Vector2(panel.rect.width - 48,height),
            Vector2.up * (panel.rect.height * .5f - top - height * .5f), em);
        label.textWrappingMode = TextWrappingModes.Normal;
        PixelTextFitter.ApplyNativeMenu(label, em);
        return label;
    }

    public static RectTransform Notice(Transform parent, string name, int right, int top)
    {
        var root = GameUi.Rect(name, parent, new Vector2(20, 20), Vector2.zero);
        root.anchorMin = root.anchorMax = Vector2.one;
        root.anchoredPosition = new Vector2(-right, -top);
        void Band(int w, int h, Color32 color)
        {
            var band = GameUi.Rect("Rim", root, new Vector2(w,h), Vector2.zero).gameObject.AddComponent<Image>();
            band.color = color;
            band.raycastTarget = false;
        }
        var edge = new Color32(26, 16, 33, 255);
        var gold = new Color32(255, 201, 65, 255);
        Band(20,16,edge); Band(16,20,edge);
        Band(16,12,gold); Band(12,16,gold);
        var symbol = GlobalMenuSkin.Label("Exclamation", root, "!", new Vector2(16,20), Vector2.zero, 20);
        symbol.color = edge;
        return root;
    }

    // Coordinates are native top-left pixels within the panel, matching the reviewed assembly.
    private static Vector2 Position(RectTransform parent, float x, float y, float w, float h) =>
        new Vector2(x + w / 2 - parent.rect.width / 2, parent.rect.height / 2 - y - h / 2);

    private static Image Art(RectTransform parent, string name, float x, float y, float w = 0, float h = 0, bool tile = false)
    {
        var sprite = Load(name);
        if (w == 0) w = sprite.rect.width;
        if (h == 0) h = sprite.rect.height;
        var image = GlobalMenuSkin.Art(name, parent, Folder + name, new Vector2(w, h), Position(parent, x, y, w, h));
        if (tile)
        {
            image.type = Image.Type.Tiled;
            image.pixelsPerUnitMultiplier = image.canvas.referencePixelsPerUnit / sprite.pixelsPerUnit;
        }
        return image;
    }

    public static void Panel(RectTransform panel, bool battle)
    {
        float height = battle ? 532 : 348;
        Frame(panel, "OPTIONS", height);
        Rows(panel);
        if (battle) Divider(panel,272);
    }

    public static void Divider(RectTransform panel, float top)
    {
        var line = Load("Divider");
        Art(panel, "Divider", (panel.rect.width - line.rect.width) * .5f, top);
    }

    public static TMP_Text Frame(RectTransform panel, string title, float height, float width = 304)
    {
        panel.sizeDelta = new Vector2(width, height);
        if (panel.TryGetComponent<NativePixelUiSurface>(out var native)) native.enabled = false;
        if (panel.TryGetComponent<Outline>(out var outline)) outline.enabled = false;
        if (panel.TryGetComponent<Image>(out var old)) { old.sprite = null; old.color = Color.clear; }
        var oldTitle = panel.Find("Title");
        if (oldTitle != null) oldTitle.gameObject.SetActive(false);
        Art(panel, "BodyTile", 0, 0, width, height, true);
        Art(panel, "HeaderTile", 12, 12, width - 24, 48, true);
        Art(panel, "EdgeTop", 12, 0, width - 24, 12, true);
        Art(panel, "EdgeBottom", 12, height - 12, width - 24, 12, true);
        Art(panel, "EdgeLeft", 0, 12, 12, height - 24, true);
        Art(panel, "EdgeRight", width - 12, 12, 12, height - 24, true);
        Art(panel, "HeaderRule", 12, 60, width - 24, 8, true);
        Art(panel, "CornerTL", 0, 0); Art(panel, "CornerTR", width - 26, 0);
        Art(panel, "CornerBL", 0, height - 26); Art(panel, "CornerBR", width - 26, height - 26);
        Art(panel, "CrownedCrest", width / 2 - 32, -18);
        return GlobalMenuSkin.Label("SettingsHeading", panel, title, new Vector2(width - 48, 48),
            Position(panel, 24, 12, width - 48, 48), 40);
    }

    private static void Rows(RectTransform panel)
    {
        Row(panel, "Music", "MUSIC", "Music", 70, () => !AudioPreferences.MusicMuted, () => AudioPreferences.SetMusicMuted(!AudioPreferences.MusicMuted));
        Row(panel, "SFX", "SFX", "SFX", 120, () => !AudioPreferences.SfxMuted, () => AudioPreferences.SetSfxMuted(!AudioPreferences.SfxMuted));
        Row(panel, "ReducedMotion", "REDUCED MOTION", "Motion", 170, () => PresentationPreferences.ReducedMotion, () => PresentationPreferences.SetReducedMotion(!PresentationPreferences.ReducedMotion));
        Row(panel, "Vibration", "VIBRATION", "Vibration", 220, () => !AudioPreferences.VibrationMuted, () => AudioPreferences.SetVibrationMuted(!AudioPreferences.VibrationMuted));
    }

    private static void Row(RectTransform panel, string name, string text, string icon, float y, Func<bool> value, UnityAction toggle)
    {
        var button = GameUi.Button(name, panel, text, new Vector2(264, 44), Position(panel, 20, y, 264, 44), () => { });
        GlobalMenuSkin.Skin(button, Folder + "Row");
        var label = button.GetComponentInChildren<TMP_Text>();
        GlobalMenuSkin.Place(label.rectTransform, button.transform, new Vector2(138, 28), new Vector2(-19, 0));
        GlobalMenuSkin.StyleText(label, 22); label.alignment = TextAlignmentOptions.MidlineLeft;
        var rect = (RectTransform)button.transform;
        Art(rect, "Icon" + icon, 8, 8);
        var state = Art(rect, value() ? "ToggleOn" : "ToggleOff", 186, 7);
        state.name = "Toggle";
        var word = GlobalMenuSkin.Label("State", state.transform, "", new Vector2(34, 26), Vector2.zero, 22);
        void Refresh()
        {
            bool on = value(); state.sprite = Load(on ? "ToggleOn" : "ToggleOff"); word.text = on ? "ON" : "OFF";
            // Text occupies the exposed half, opposite the physical slider thumb.
            word.rectTransform.anchoredPosition = new Vector2(on ? -15 : 15, 0);
        }
        MenuButtonFeedback.Attach(button, MenuCue.None);
        Refresh();
        button.onClick.AddListener(() =>
        {
            toggle();
            Refresh();
            if (button.gameObject.scene.name == "MainMenu") MenuSoundPlayer.Play(MenuCue.Press);
        });
    }

    public static Button Action(RectTransform panel, string name, string text, string kind, float top, UnityAction action, bool? secondary = null)
    {
        bool gray = secondary ?? (kind == "Suspend" || kind == "Retry");
        string family = "Button" + (gray ? "Gray" : kind == "EndRun" ? "Red" : "Green");
        var size = Load(family).rect.size;
        var button = GameUi.Button(name, panel, text, size, Position(panel, 28, top, size.x, size.y), action);
        GlobalMenuSkin.Skin(button, Folder + family);
        var label = button.GetComponentInChildren<TMP_Text>();
        GlobalMenuSkin.Place(label.rectTransform, button.transform, new Vector2(204, 36), Vector2.zero);
        GlobalMenuSkin.StyleText(label, gray ? kind == "Retry" ? 20 : 22 : 28);
        var icon = GlobalMenuSkin.Art("ActionIcon", button.transform, Folder + "Icon" + kind, new Vector2(24, 24), Vector2.zero);
        // Actual opaque bounds from the approved 24x24 glyph sources (top-left coordinates).
        Rect bounds = kind == "Resume" || kind == "Back" ? new Rect(5, 3, 14, 18) :
            kind == "Suspend" ? new Rect(1, 0, 21, 21) :
            kind == "Retry" ? new Rect(3, 2, 18, 19) : new Rect(2, 3, 18, 19);
        button.gameObject.AddComponent<FramedActionContent>().Initialize(label, icon, bounds);
        return button;
    }
}

/// <summary>Centers painted icon/text bounds together, including font-size changes at integer screen scales.</summary>
public sealed class FramedActionContent : MonoBehaviour
{
    private TMP_Text label;
    private Image icon;
    private Rect iconBounds;
    private float gap;
    public void Initialize(TMP_Text text, Image glyph, Rect bounds, float spacing = 12)
    {
        label = text;
        icon = glyph;
        iconBounds = bounds;
        gap = spacing;
    }

    public void SetTrimmedIcon(Sprite sprite)
    {
        icon.sprite = sprite;
        icon.rectTransform.sizeDelta = sprite.rect.size;
        iconBounds = new Rect(Vector2.zero, sprite.rect.size);
    }

    private void LateUpdate()
    {
        if (label == null) return;
        if (label.havePropertiesChanged) label.ForceMeshUpdate();
        var bounds = label.textBounds;
        float leading = icon.enabled ? iconBounds.width + gap : 0;
        float left = -(leading + bounds.size.x) * .5f;
        var half = icon.rectTransform.rect.size * .5f;
        icon.rectTransform.anchoredPosition = new Vector2(Mathf.Round(left + half.x - iconBounds.x), Mathf.Round(iconBounds.center.y - half.y));
        label.rectTransform.anchoredPosition = new Vector2(Mathf.Round(left + leading - bounds.min.x), Mathf.Round(-bounds.center.y));
    }
}

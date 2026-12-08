using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The flooded Court's AIR readout. All amounts come from the board.</summary>
internal sealed class CourtAirGauge
{
    private const string Folder = "UI/CourtAir/";
    private const float PanelDuration = .25f;
    private const float FirstBubbleDelay = .19f;
    private const float BubbleInterval = .075f;
    private const float BubbleDuration = .14f;
    private readonly RectTransform panel;
    private readonly RectTransform face;
    private readonly Canvas canvas;
    private readonly Image[] bubbles;
    private readonly Sprite full, empty, warning;
    private float entranceStarted;
    private bool opening;
    public RectTransform Root { get; }
    public TMP_Text Receipt { get; }

    public CourtAirGauge(RectTransform player, int capacity)
    {
        panel = player;
        canvas = player.GetComponentInParent<Canvas>().rootCanvas;
        full = Resources.Load<Sprite>(Folder + "Full");
        empty = Resources.Load<Sprite>(Folder + "Empty");
        warning = Resources.Load<Sprite>(Folder + "Low");
        bubbles = new Image[capacity];
        const float pitch = 11;
        float width = 9 + capacity * pitch;
        Root = GameUi.Rect("CourtAir", player, new Vector2(width, 26), Vector2.zero);
        // The layout measures Root at its resting size, including during the bounce.
        face = GameUi.Rect("Face", Root, Root.sizeDelta, Vector2.zero);
        var backing = face.gameObject.AddComponent<Image>();
        backing.sprite = Resources.Load<Sprite>(Folder + "Panel");
        backing.type = Image.Type.Sliced;
        backing.raycastTarget = false;
        Picture("BubbleEmblem", new Vector2(-12, 6), new Vector2(8, 7), Resources.Load<Sprite>(Folder + "Emblem"));
        var label = GameUi.Label("Air", face, "AIR", new Vector2(22, 12), new Vector2(3, 6), 16);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        PixelTextFitter.ApplyNativeMenu(label, 16, scaleReference: Root);
        Receipt = GameUi.Label("AirReturned", face, "", new Vector2(15, 12), new Vector2(width / 2 - 10, 6), 12);
        PixelTextFitter.ApplyNativeMenu(Receipt, 16, scaleReference: Root);
        Receipt.gameObject.SetActive(false);
        for (int i = 0; i < capacity; i++)
            bubbles[i] = Picture("Bubble" + i, new Vector2((i - (capacity - 1) * .5f) * pitch, -5),
                Vector2.one * 9, full);
        Root.gameObject.SetActive(false);
    }

    private Image Picture(string name, Vector2 position, Vector2 size, Sprite sprite)
    {
        var image = GameUi.Rect(name, face, size, position).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    // Keep the upper lane fixed when status badges appear or the body changes idle cels.
    // Return the remaining height for statuses above the character's authored rectangle.
    public float Place(float gemBottom, float bodyTop, float gap, float reservedForStatuses)
    {
        float room = gemBottom - bodyTop;
        float railWidth = ((RectTransform)panel.parent).rect.width;
        float gaugeRoom = room - reservedForStatuses - 2 * gap;
        float fit = Mathf.Min((railWidth - 12) / Root.rect.width, (gaugeRoom - 2) / Root.rect.height);
        float preferredPixels = Mathf.Round(railWidth * .72f * canvas.scaleFactor / Root.rect.width);
        float pixels = Mathf.Min(preferredPixels, Mathf.Floor(fit * canvas.scaleFactor));
        float scale = pixels >= 1 ? pixels / canvas.scaleFactor : Mathf.Max(.1f, fit);
        float margin = Mathf.Min(Mathf.Clamp(room * .12f, 2, 9),
            Mathf.Max(2, gaugeRoom - Root.rect.height * scale));
        Root.localScale = Vector3.one * scale;
        Root.localPosition = new Vector2(panel.rect.center.x, gemBottom - margin - Root.rect.height * scale * .5f);
        GameplayPixelGrid.Snap(Root);
        return Mathf.Max(1, Root.localPosition.y - Root.rect.height * scale * .5f - bodyTop - 2 * gap);
    }

    public void ShowAmount(int amount, bool reducedMotion, bool animateEntrance)
    {
        if (!Root.gameObject.activeSelf)
        {
            Root.gameObject.SetActive(true);
            entranceStarted = Time.time;
            // Also normalizes the transforms if the previous entrance was interrupted.
            opening = true;
        }
        if (opening)
        {
            float end = FirstBubbleDelay + (bubbles.Length - 1) * BubbleInterval + BubbleDuration;
            float elapsed = animateEntrance ? Time.time - entranceStarted : end;
            opening = elapsed < end;
            face.localScale = Vector3.one * PopScale(elapsed / PanelDuration, .20f, 1.08f);
            for (int i = 0; i < bubbles.Length; i++)
            {
                float progress = (elapsed - FirstBubbleDelay - i * BubbleInterval) / BubbleDuration;
                bubbles[i].rectTransform.localScale = Vector3.one * (opening ? PopScale(progress, 0, 1.12f) : 1);
            }
        }
        for (int i = 0; i < bubbles.Length; i++)
        {
            bool lastBreath = amount == 1 && i == 0;
            bubbles[i].sprite = lastBreath ? warning : i < amount ? full : empty;
            float light = lastBreath && !reducedMotion ? .87f + .13f * Mathf.Cos(Time.time * 3.5f) : 1;
            bubbles[i].color = new Color(light, light, light, 1);
        }
    }

    private static float PopScale(float progress, float start, float peak)
    {
        const float crest = .60f;
        return progress < crest
            ? Mathf.SmoothStep(start, peak, progress / crest)
            : Mathf.SmoothStep(peak, 1, (progress - crest) / (1 - crest));
    }
}

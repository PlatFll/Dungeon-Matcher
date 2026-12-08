using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The flooded Court's AIR readout. All amounts come from the board.</summary>
internal sealed class CourtAirGauge
{
    private const string Folder = "UI/CourtAir/";
    private readonly RectTransform panel;
    private readonly Canvas canvas;
    private readonly Image[] bubbles;
    private readonly Sprite full, empty, warning;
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
        var backing = Root.gameObject.AddComponent<Image>();
        backing.sprite = Resources.Load<Sprite>(Folder + "Panel");
        backing.type = Image.Type.Sliced;
        backing.raycastTarget = false;
        Picture("BubbleEmblem", new Vector2(-12, 6), new Vector2(8, 7), Resources.Load<Sprite>(Folder + "Emblem"));
        var label = GameUi.Label("Air", Root, "AIR", new Vector2(22, 12), new Vector2(3, 6), 16);
        PixelTextFitter.ApplyNativeMenu(label, 16);
        Receipt = GameUi.Label("AirReturned", Root, "", new Vector2(15, 12), new Vector2(width / 2 - 10, 6), 12);
        PixelTextFitter.ApplyNativeMenu(Receipt, 16);
        Receipt.gameObject.SetActive(false);
        for (int i = 0; i < capacity; i++)
            bubbles[i] = Picture("Bubble" + i, new Vector2((i - (capacity - 1) * .5f) * pitch, -5),
                Vector2.one * 9, full);
        Root.gameObject.SetActive(false);
    }

    private Image Picture(string name, Vector2 position, Vector2 size, Sprite sprite)
    {
        var image = GameUi.Rect(name, Root, size, position).gameObject.AddComponent<Image>();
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

    public void ShowAmount(int amount, bool reducedMotion)
    {
        for (int i = 0; i < bubbles.Length; i++)
        {
            bool lastBreath = amount == 1 && i == 0;
            bubbles[i].sprite = lastBreath ? warning : i < amount ? full : empty;
            float light = lastBreath && !reducedMotion ? .87f + .13f * Mathf.Cos(Time.time * 3.5f) : 1;
            bubbles[i].color = new Color(light, light, light, 1);
        }
    }
}

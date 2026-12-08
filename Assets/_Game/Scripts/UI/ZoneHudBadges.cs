using UnityEngine;
using UnityEngine.UI;

/// <summary>Two inspection buttons anchored to the score plaque on every battle theme.</summary>
public sealed class ZoneHudBadges : MonoBehaviour
{
    private RectTransform row, plaque;
    private float lastScale;
    private (RectTransform rect, Vector2 size, Vector2 offset)[] parts;

    public void Initialize(ZoneRuntimeContext zone, RunControlsUI controls)
    {
        plaque = (RectTransform)transform;
        row = GameUi.Rect("ZoneBadges", plaque, new Vector2(76, 36), Vector2.zero);
        // The silver plaque has nine transparent source rows below its skull.
        // Anchor inside that padding so the icons sit just below the ornament.
        float anchorY = BattlePresentationSkin.HasUnifiedControls && BattlePresentationSkin.Shared("Wave") ? 6f / 99f : 0f;
        row.anchorMin = row.anchorMax = new Vector2(.5f, anchorY);
        row.pivot = new Vector2(.5f, 1);
        var definition = zone.Definition;
        var gem = RunSession.Current.Board.GetSpecialBombSourceIcon(zone.CurrentGem);
        var effect = Resources.Load<Sprite>("UI/ZoneEffects/" + definition.zoneId);
        var empowered = MakeBadge("EmpoweredGem", -19, () =>
            controls.OpenZoneDetail(zone.CurrentGem + " empowered", EmpowermentText(zone), gem));
        // Place the art toward the shared upper edge of the two full-size touch areas.
        empowered.targetGraphic = Picture("Gem", empowered.transform, gem, new Vector2(4, 8));
        Picture("UpArrow", empowered.transform, Resources.Load<Sprite>("UI/ZoneEffects/empowered-arrow"), new Vector2(12.5f, 4.5f));
        var hazard = MakeBadge("ZoneEffect", 19, () =>
            controls.OpenZoneDetail(definition.effectTitle, definition.effectDescription, effect));
        hazard.targetGraphic = Picture("EffectIcon", hazard.transform, effect, new Vector2(-7, 6));
        var rects = row.GetComponentsInChildren<RectTransform>();
        parts = new (RectTransform, Vector2, Vector2)[rects.Length];
        for (int i = 0; i < rects.Length; i++)
            parts[i] = (rects[i], rects[i].sizeDelta, rects[i].anchoredPosition);
        LateUpdate();
    }

    public static string EmpowermentText(ZoneRuntimeContext zone)
    {
        int percent = Mathf.RoundToInt((zone.CurrentDamageMultiplier - 1f) * 100f);
        if (percent == 0) return "This saved encounter uses the original Dungeon rules. Ruby gains its bonus at the next checkpoint.";
        return $"{zone.CurrentGem} is empowered here. Clearing {zone.CurrentGem} gems deals +{percent}% gem damage.";
    }

    private Button MakeBadge(string name, int x, UnityEngine.Events.UnityAction inspect)
    {
        var hit = GameUi.Rect(name, row, new Vector2(38, 36), new Vector2(x, -18));
        hit.anchorMin = hit.anchorMax = new Vector2(.5f, 1);
        hit.gameObject.AddComponent<Image>().color = Color.clear;
        var button = hit.gameObject.AddComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(inspect);
        MenuButtonFeedback.Attach(button);
        return button;
    }

    private static Image Picture(string name, Transform parent, Sprite sprite, Vector2 position)
    {
        var image = GameUi.Rect(name, parent, sprite ? sprite.rect.size : Vector2.zero, position).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.enabled = sprite;
        image.color = new Color(1, 1, 1, .92f);
        image.raycastTarget = false;
        return image;
    }

    private void LateUpdate()
    {
        if (!row) return;
        float scale = Mathf.Max(1, Mathf.Round(UnityEngine.Device.Screen.width / 360f)) /
            Mathf.Max(.001f, plaque.lossyScale.x);
        if (Mathf.Approximately(lastScale, scale)) return;
        lastScale = scale;
        foreach (var part in parts)
        {
            part.rect.sizeDelta = part.size * scale;
            part.rect.anchoredPosition = part.offset * scale;
        }
        GameplayPixelGrid.Snap(row);
    }
}

using System.Collections.Generic;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Compact status rows inside the existing player combat panel.</summary>
[DefaultExecutionOrder(10010)]
public sealed class PlayerStatusPanel : MonoBehaviour
{
    private PlayerPanelUI panel;
    private PlayerActor player;
    private RectTransform root;
    private readonly Dictionary<PlayerStatusKind, PlayerStatusDefinition> definitions = new Dictionary<PlayerStatusKind, PlayerStatusDefinition>();
    private readonly List<RectTransform> cells = new List<RectTransform>();
    private CombatStatusStrip strip;
    private readonly List<Image> legacyIcons = new List<Image>();
    private Canvas ownerCanvas;
    private readonly List<CombatStatusDisplay> displayed = new List<CombatStatusDisplay>();
    public RectTransform StatusRoot => root;

    // Eight debuffs plus Royal Decree can coexist in the production strip.
    public float ReservedHeight
    {
        get
        {
            if (CombatMoveClock.Unified)
            {
                int rows = Mathf.CeilToInt((definitions.Count + 1f) / UnifiedColumns);
                return rows * (rows > 2 ? 24 : 28);
            }
            LegacyMetrics(out _, out float stepY, out int columns);
            return stepY * Mathf.CeilToInt(definitions.Count / (float)columns);
        }
    }

    private int UnifiedColumns
    {
        get
        {
            float width = ((RectTransform)transform).rect.width;
            // On narrow inset screens the character panel's padding can leave
            // less than 52px even though both badges fit between the portrait rails.
            var frame = transform.parent as RectTransform;
            float stripWidth = frame && frame.name == "PlayerSection"
                ? Mathf.Max(width, frame.rect.width - 2 * GameplayPixelLayoutController.NativeFrameThickness)
                : width;
            int minimum = stripWidth >= 24 * 2 + 4 ? 2 : 1;
            return Mathf.Clamp(Mathf.FloorToInt((width - 8) / 28), minimum, 8);
        }
    }

    private void LegacyMetrics(out float stepX, out float stepY, out int columns)
    {
        float scale = ownerCanvas != null ? Mathf.Max(.01f, ownerCanvas.rootCanvas.scaleFactor) : 1;
        float iconSize = Mathf.Max(16, largestLegacyIcon / scale);
        stepX = iconSize + 6;
        stepY = iconSize + 2;
        columns = Mathf.Clamp(Mathf.FloorToInt((((RectTransform)transform).rect.width - 8) / stepX), 1, 7);
    }

    private float largestLegacyIcon;

    private void Awake()
    {
        panel = GetComponent<PlayerPanelUI>();
        ownerCanvas = GetComponentInParent<Canvas>();
        foreach (var data in Resources.LoadAll<PlayerStatusDefinition>("PlayerStatuses"))
        {
            definitions[data.kind] = data;
            if (data.icon != null) largestLegacyIcon = Mathf.Max(largestLegacyIcon, data.icon.rect.height);
        }
        root = GameUi.Rect("PlayerStatuses", transform, Vector2.zero, Vector2.zero);
        strip = root.gameObject.AddComponent<CombatStatusStrip>();
        root.gameObject.SetActive(false);
    }
    private void LateUpdate()
    {
        var bound = panel != null ? panel.BoundPlayer : null;
        if (player != bound)
        {
            if (player != null) player.Statuses.Changed -= Refresh;
            player = bound;
            if (player != null) player.Statuses.Changed += Refresh;
            Refresh();
        }
        Layout();
    }
    private void Refresh()
    {
        if (CombatMoveClock.Unified) { RefreshUnified(); return; }
        foreach (var cell in cells) Destroy(cell.gameObject);
        cells.Clear();
        legacyIcons.Clear();
        if (player != null)
            foreach (var kind in player.Statuses.Effects.Select(e => e.kind).Distinct().OrderBy(k => k))
            {
                var cell = GameUi.Rect(kind.ToString(), root, new Vector2(22, 18), Vector2.zero);
                var icon = GameUi.Rect("Icon", cell, new Vector2(16, 16), new Vector2(-2, 1)).gameObject.AddComponent<Image>();
                icon.sprite = definitions.TryGetValue(kind, out var data) ? data.icon : null;
                icon.raycastTarget = true;
                var button = icon.gameObject.AddComponent<Button>(); button.targetGraphic = icon;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => RunSession.Current?.GetComponent<RunControlsUI>()?.OpenGuide(Describe()));
                var label = GameUi.Label("Moves", cell, player.Statuses.Remaining(kind).ToString(), new Vector2(10, 10), new Vector2(6, -5), 10);
                label.color = new Color32(242, 233, 208, 255); label.fontStyle = FontStyles.Normal;
                cells.Add(cell);
                legacyIcons.Add(icon);
            }
        root.gameObject.SetActive(cells.Count > 0);
        Layout();
    }
    private void Layout()
    {
        if (CombatMoveClock.Unified) { RefreshUnified(); return; }
        if (root == null || cells.Count == 0) return;
        float scale = ownerCanvas != null ? Mathf.Max(0.01f, ownerCanvas.rootCanvas.scaleFactor) : 1f;
        LegacyMetrics(out float stepX, out float stepY, out int columns);
        int rows = Mathf.CeilToInt(cells.Count / (float)columns);
        root.sizeDelta = new Vector2(Mathf.Min(columns, cells.Count) * stepX, rows * stepY);
        for (int i = 0; i < cells.Count; i++)
        {
            int row = i / columns, count = Mathf.Min(columns, cells.Count - row * columns);
            cells[i].anchoredPosition = new Vector2((i % columns - (count - 1) * .5f) * stepX, ((rows - 1) * .5f - row) * stepY);
            var icon = legacyIcons[i];
            if (icon.sprite != null)
            {
                // Keep each native sheet on whole physical texels, including the 32px Rattled sign.
                float ratio = Mathf.Max(1, Mathf.Floor(16 * scale / icon.sprite.rect.height));
                icon.rectTransform.sizeDelta = icon.sprite.rect.size * (ratio / scale);
            }
        }
    }
    private void RefreshUnified()
    {
        CombatStatusDisplay.Player(player, displayed);
        int columns = UnifiedColumns;
        // Three rows can use the badges' own transparent padding on short phone viewports.
        // Keep every 24px icon and its full button intact.
        int rowStep = displayed.Count > 2 * columns ? 24 : 28;
        strip.Show(displayed, columns, _ => RunSession.Current?.GetComponent<RunControlsUI>()?.OpenGuide(Describe()), rowStep);
    }
    public string Describe()
    {
        var text = new StringBuilder("PLAYER STATUSES\n\n");
        if (player == null) return text.ToString();
        foreach (var entry in player.Statuses.Effects.OrderBy(e => e.kind).ThenBy(e => e.sourceId))
        {
            definitions.TryGetValue(entry.kind, out var data);
            text.Append(data != null ? data.displayName : entry.kind.ToString());
            if (entry.kind == PlayerStatusKind.Fear)
            {
                var source = RunSession.Current?.Waves?.ActiveEnemies.FirstOrDefault(e => e != null && e.PersistentId == entry.sourceId);
                if (source != null) text.Append(" (" + source.Definition.DisplayName + ")");
            }
            text.Append(": " + entry.remainingMoves + " moves\n");
            if (data != null) text.AppendLine(data.description);
            text.AppendLine();
        }
        var decree=player.GetComponent<RoyalDecreeRuntime>();
        if(decree?.IsActive==true)text.AppendLine("Royal Decree: "+CombatStatusDisplay.Duration(decree.RemainingDuration,CombatMoveClock.MoveEffects)+" remaining. Bonus damage includes all cascades.");
        return text.ToString();
    }
    private void OnDestroy() { if (player != null) player.Statuses.Changed -= Refresh; }
}

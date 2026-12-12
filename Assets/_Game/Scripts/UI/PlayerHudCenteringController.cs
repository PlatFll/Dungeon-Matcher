using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Keeps the visible player HUD stack centered inside the PlayerPanel after all
/// responsive battle-layout and pixel-perfect character sizing has finished.
/// </summary>
[DefaultExecutionOrder(10020)]
[DisallowMultipleComponent]
public sealed class PlayerHudCenteringController : MonoBehaviour
{
    private const string CharacterName = "PlayerCharacter";
    private const string AffinityGemName = "PlayerAffinityGem";
    private const string HealthBarName = "PlayerHPBarBackground";
    private const float Epsilon = 0.01f;
    private const float StackGap = 4f;

    private RectTransform panel;
    private RectTransform character;
    private RectTransform affinityGem;
    private RectTransform healthBar;
    private PlayerStatusPanel statusPanel;
    internal CourtAirGauge CourtAir { get; set; }
    private readonly Vector3[] worldCorners = new Vector3[4];

    private void Awake()
    {
        panel = transform as RectTransform;
        ResolveReferences();
    }

    private void OnEnable()
    {
        if (panel == null)
        {
            panel = transform as RectTransform;
        }

        ResolveReferences();
    }

    private void LateUpdate()
    {
        if (panel == null)
        {
            return;
        }

        ResolveReferences();

        // Zone art can rebuild its portrait rails after the panel is laid out.
        // Keep the animated body in front even when an ability cel extends past a rail.
        if (panel.parent && panel.parent.name == "PlayerSection" && character)
        {
            if (panel.GetSiblingIndex() != panel.parent.childCount - 1) panel.SetAsLastSibling();
            if (character.GetSiblingIndex() != character.parent.childCount - 1) character.SetAsLastSibling();
        }

        // Budget for the full status strip even when it is empty. Its visible
        // row count never participates in positioning the three permanent HUD elements.
        var statuses = statusPanel != null ? statusPanel.StatusRoot : null;
        float fixedHeight = Height(character) + Height(healthBar) + Height(affinityGem);
        float bandHeight = statusPanel != null ? statusPanel.ReservedHeight : 0;
        // Narrow phones can have less space than a full stack of status icons.
        // Constrain only the empty reservation. The permanent stack never
        // shifts when a particular set of statuses is added or removed.
        if (panel.parent is RectTransform rails && rails.name == "PlayerSection")
        {
            float room = rails.rect.height - GameplayPixelLayoutController.NativeFrameThickness;
            bandHeight = Mathf.Min(bandHeight, Mathf.Max(0, room - fixedHeight - 6));
        }
        float freeHeight = panel.rect.height - fixedHeight - bandHeight;
        // Leave clearance for independent pixel snapping on short, inset viewports.
        float gap = Mathf.Clamp(Mathf.Floor((freeHeight - 2 * ShieldBarUI.TrackHeight) / 3), 2, StackGap);
        KeepAbove(character, healthBar, gap);
        KeepAbove(affinityGem, character, bandHeight + 2 * gap);
        if (!TryGetStackLocalBounds(out Rect bounds)) return;

        float logicalShift = Mathf.Round(
            panel.rect.center.y - bounds.center.y
        );

        if (Mathf.Abs(logicalShift) >= Epsilon)
        {
            Vector3 shift = panel.TransformVector(Vector3.up * logicalShift);
            Shift(character, shift);
            Shift(affinityGem, shift);
            Shift(healthBar, shift);
        }

        float availableStatusHeight = bandHeight;
        float upperRoom = 0;
        if (CourtAir != null && CourtAir.Root && affinityGem && character)
        {
            float gemBottom = panel.InverseTransformPoint(affinityGem.TransformPoint(0, affinityGem.rect.yMin, 0)).y;
            float bodyTop = panel.InverseTransformPoint(character.TransformPoint(0, character.rect.yMax, 0)).y;
            var frame = (RectTransform)panel.parent;
            float ceiling = panel.InverseTransformPoint(frame.TransformPoint(0, frame.rect.yMax, 0)).y;
            float gemTop = panel.InverseTransformPoint(affinityGem.TransformPoint(0, affinityGem.rect.yMax, 0)).y;
            upperRoom = ceiling - GameplayPixelLayoutController.NativeFrameThickness - gemTop - 2 * gap;
            float minimumStatusHeight = Mathf.Ceil(bandHeight * .5f) + 1;
            float reserve = upperRoom >= minimumStatusHeight ? 0 : minimumStatusHeight;
            float remaining = CourtAir.Place(gemBottom, bodyTop, gap, reserve);
            if (CourtAir.Root.gameObject.activeSelf) availableStatusHeight = Mathf.Min(bandHeight, remaining);
        }
        if (statusPanel != null) statusPanel.AvailableHeight = availableStatusHeight;
        if (IsVisible(statuses))
        {
            var statusAnchor = character;
            if (CourtAir != null && availableStatusHeight < statuses.rect.height && upperRoom > availableStatusHeight)
            {
                // Drowned Court can have more room above the gem than below AIR.
                statusAnchor = affinityGem;
                availableStatusHeight = upperRoom;
            }
            float fit = Mathf.Min(availableStatusHeight / Mathf.Max(1, statuses.rect.height),
                (panel.rect.width - 2) / Mathf.Max(1, statuses.rect.width));
            statuses.localScale = Vector3.one * Mathf.Clamp(fit, .1f, 1);
            KeepAbove(statuses, statusAnchor, gap);
            GameplayPixelGrid.Snap(statuses);
        }
    }

    private static float Height(RectTransform rect) => IsVisible(rect) ? rect.rect.height : 0;

    private void KeepAbove(RectTransform upper, RectTransform lower, float gap = StackGap)
    {
        if (!IsVisible(upper) || !IsVisible(lower)) return;
        upper.GetWorldCorners(worldCorners);
        float upperBottom = panel.InverseTransformPoint(worldCorners[0]).y;
        lower.GetWorldCorners(worldCorners);
        float lowerTop = panel.InverseTransformPoint(worldCorners[1]).y;
        float clearance = lowerTop + gap - upperBottom;
        if (Mathf.Abs(clearance) > Epsilon)
            Shift(upper, panel.TransformVector(Vector3.up * Mathf.Ceil(clearance)));
    }

    /// <summary>
    /// Returns the combined visible bounds of the player sprite, affinity gem,
    /// and health bar in PlayerPanel-local logical pixels.
    /// </summary>
    public bool TryGetStackLocalBounds(out Rect bounds)
    {
        bounds = default;

        if (panel == null)
        {
            return false;
        }

        bool hasBounds = false;
        float xMin = 0f;
        float xMax = 0f;
        float yMin = 0f;
        float yMax = 0f;

        IncludeVisibleRect(
            character,
            ref hasBounds,
            ref xMin,
            ref xMax,
            ref yMin,
            ref yMax
        );

        IncludeVisibleRect(
            affinityGem,
            ref hasBounds,
            ref xMin,
            ref xMax,
            ref yMin,
            ref yMax
        );

        IncludeVisibleRect(
            healthBar,
            ref hasBounds,
            ref xMin,
            ref xMax,
            ref yMin,
            ref yMax
        );

        if (!hasBounds)
        {
            return false;
        }

        bounds = Rect.MinMaxRect(
            xMin,
            yMin,
            xMax,
            yMax
        );

        return true;
    }

    private void ResolveReferences()
    {
        if (panel == null)
        {
            return;
        }
        if (statusPanel == null) statusPanel = GetComponent<PlayerStatusPanel>();

        if (character == null)
        {
            character = FindDescendant(
                panel,
                CharacterName
            );
        }

        if (affinityGem == null)
        {
            affinityGem = FindDescendant(
                panel,
                AffinityGemName
            );
        }

        if (healthBar == null)
        {
            healthBar = FindDescendant(
                panel,
                HealthBarName
            );
        }
    }

    private void IncludeVisibleRect(
        RectTransform rect,
        ref bool hasBounds,
        ref float xMin,
        ref float xMax,
        ref float yMin,
        ref float yMax)
    {
        if (!IsVisible(rect))
        {
            return;
        }

        rect.GetWorldCorners(worldCorners);

        for (int index = 0; index < worldCorners.Length; index++)
        {
            Vector3 local = panel.InverseTransformPoint(
                worldCorners[index]
            );

            if (!hasBounds)
            {
                xMin = xMax = local.x;
                yMin = yMax = local.y;
                hasBounds = true;
                continue;
            }

            xMin = Mathf.Min(xMin, local.x);
            xMax = Mathf.Max(xMax, local.x);
            yMin = Mathf.Min(yMin, local.y);
            yMax = Mathf.Max(yMax, local.y);
        }
    }

    private static bool IsVisible(
        RectTransform rect)
    {
        if (rect == null ||
            !rect.gameObject.activeInHierarchy)
        {
            return false;
        }

        if (rect.TryGetComponent(
                out Graphic graphic
            ))
        {
            if (graphic.enabled) return true;

            // Modular health bars disable the legacy root Image but render
            // through children. Their container still belongs in the stack.
            for (int index = 0; index < rect.childCount; index++)
            {
                if (IsVisible(rect.GetChild(index) as RectTransform)) return true;
            }

            return false;
        }

        return true;
    }

    private static void Shift(
        RectTransform rect,
        Vector3 worldShift)
    {
        if (!IsVisible(rect))
        {
            return;
        }

        rect.position += worldShift;
    }

    private static RectTransform FindDescendant(
        Transform root,
        string objectName)
    {
        if (root == null)
        {
            return null;
        }

        if (root.name == objectName)
        {
            return root as RectTransform;
        }

        for (int index = 0;
             index < root.childCount;
             index++)
        {
            RectTransform match = FindDescendant(
                root.GetChild(index),
                objectName
            );

            if (match != null)
            {
                return match;
            }
        }

        return null;
    }
}

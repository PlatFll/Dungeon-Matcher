using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class ModularHealthBarUI : MonoBehaviour
{
    private const string DefaultStyleResourcePath =
        "UI/ModularHealthBarStyle";

    private const string GeneratedRootName =
        "GeneratedModularHealthBar";

    [SerializeField]
    [Tooltip(
        "Optional per-bar style override. When empty, the shared Resources/UI/" +
        "ModularHealthBarStyle asset is used."
    )]
    private ModularHealthBarStyle styleOverride;

    private ModularHealthBarStyle style;
    private RectTransform rootRect;
    private Image legacyBackground;
    private Image legacyFill;

    private RectTransform generatedRoot;
    private RectTransform emptyFillRect;
    private RectTransform healthFillRect;
    private RectTransform startRect;
    private RectTransform middleRect;
    private RectTransform endRect;
    private RectTransform badgeRect;
    private EnemySlotUI enemySlot;
    // The three lanes each give the bar seven units of padding per side.
    // Physical width alone can select a 104-unit frame in a 62-unit lane.
    private static bool NeedsCompactFrame(RectTransform bar) => bar && bar.rect.width + 14 < 104;
    private bool CompactLayout => NeedsCompactFrame(rootRect);

    public static string FormatHealth(int current, int maximum, RectTransform bar) =>
        NeedsCompactFrame(bar) ? $"{current}/{maximum}" : $"{current} / {maximum}";

    public Vector2 ContentInsets => style != null ? new Vector2(style.FillInsetLeft, style.FillInsetRight) : new Vector2(4, 4);
    private static readonly System.Collections.Generic.Dictionary<string, ModularHealthBarStyle> RankStyles =
        new System.Collections.Generic.Dictionary<string, ModularHealthBarStyle>();

    private float targetNormalized = 1f;
    private float displayedNormalized = 1f;
    private float lastRenderedNormalized = float.NaN;

    private Vector2 lastRootSize =
        new Vector2(float.NaN, float.NaN);

    private bool modularVisualBuilt;

    private void Awake()
    {
        Initialize();
    }

    private void OnEnable()
    {
        Initialize();
    }

    private void LateUpdate()
    {
        var desired = ResolveContextStyle();
        if (style != desired)
        {
            style = desired;
            RemoveGeneratedVisual();
            RestoreLegacyVisuals();
        }

        if (!modularVisualBuilt)
        {
            TryBuildModularVisual();
        }

        CaptureLegacyValue();

        if (!modularVisualBuilt ||
            rootRect == null ||
            style == null)
        {
            return;
        }

        // Slot/player owners may re-enable their legacy fill after initialization.
        // Keep it as the value source, with only the generated HP art visible.
        HideLegacyVisuals();

        if (!Approximately(
                rootRect.rect.size,
                lastRootSize
            ))
        {
            RefreshGeometry();
        }

        float speed =
            style.FillAnimationSpeed;

        displayedNormalized =
            speed <= 0f
                ? targetNormalized
                : Mathf.MoveTowards(
                    displayedNormalized,
                    targetNormalized,
                    speed * Time.unscaledDeltaTime
                );

        if (!Mathf.Approximately(
                displayedNormalized,
                lastRenderedNormalized
            ))
        {
            RefreshHealthFillWidth();
        }
        // Parent slots can move without changing bar dimensions. Snap our
        // generated artwork, not the enclosing rectangle owned by the slot.
        GameplayPixelGrid.Snap(generatedRoot);
    }

    public void RefreshStyle()
    {
        ResolveStyle();
        RemoveGeneratedVisual();
        RestoreLegacyVisuals();
        TryBuildModularVisual();
    }

    private void Initialize()
    {
        ResolveReferences();
        var previousStyle = style;
        ResolveStyle();
        if (previousStyle != style && modularVisualBuilt) RemoveGeneratedVisual();
        CaptureLegacyValue();
        TryBuildModularVisual();
        RefreshGeometry();
    }

    private void ResolveReferences()
    {
        enemySlot = GetComponentInParent<EnemySlotUI>();
        rootRect =
            transform as RectTransform;

        legacyBackground =
            GetComponent<Image>();

        if (legacyFill == null)
        {
            legacyFill =
                FindLegacyFillImage(
                    transform
                );
        }
    }

    private void ResolveStyle()
    {
        style = ResolveContextStyle();
    }

    private ModularHealthBarStyle ResolveContextStyle()
    {
        var standard = ResolveStandardStyle();
        return CompactLayout && standard != null && standard.CompactVariant != null
            ? standard.CompactVariant : standard;
    }

    private ModularHealthBarStyle ResolveStandardStyle()
    {
        if (styleOverride != null) return styleOverride;
        var theme=RunSession.Current?.Zone?.Definition?.theme;
        var themed=theme?.HealthStyle(enemySlot!=null ? (EnemyCategory?)(enemySlot.CurrentEnemy?.Definition?.Category ?? EnemyCategory.Normal) : null);
        if(themed!=null) return themed;
        var rankStyle = enemySlot != null
            ? LoadRankStyle(enemySlot.CurrentEnemy != null && enemySlot.CurrentEnemy.Definition != null
                ? enemySlot.CurrentEnemy.Definition.Category : EnemyCategory.Normal)
            : LoadStyle("Player");
        return rankStyle != null ? rankStyle : Resources.Load<ModularHealthBarStyle>(DefaultStyleResourcePath);
    }

    public static ModularHealthBarStyle LoadRankStyle(EnemyCategory category)
    {
        string name = category switch
        {
            EnemyCategory.Special => "Special", EnemyCategory.Miniboss => "Miniboss",
            EnemyCategory.Boss => "Boss", _ => "Normal"
        };
        return LoadStyle(name);
    }

    private static ModularHealthBarStyle LoadStyle(string name)
    {
        if (RankStyles.TryGetValue(name, out var found) && found != null) return found;
        var result = Resources.Load<ModularHealthBarStyle>("UI/Finalized/Health/" + name);
        if (result != null) RankStyles[name] = result;
        return result;
    }

    private void CaptureLegacyValue()
    {
        if (legacyFill == null)
        {
            legacyFill =
                FindLegacyFillImage(
                    transform
                );
        }

        if (legacyFill == null)
        {
            return;
        }

        targetNormalized =
            Mathf.Clamp01(
                legacyFill.fillAmount
            );

        if (!modularVisualBuilt)
        {
            displayedNormalized =
                targetNormalized;
        }
    }

    private void TryBuildModularVisual()
    {
        if (modularVisualBuilt ||
            rootRect == null ||
            style == null ||
            !style.HasCompleteFrame)
        {
            return;
        }

        RemoveStaleGeneratedRoot();

        generatedRoot =
            CreateRectTransform(
                GeneratedRootName,
                rootRect
            );

        StretchToParent(
            generatedRoot
        );

        generatedRoot.SetAsFirstSibling();

        Image emptyFill =
            CreateImage(
                "EmptyHealthFill",
                generatedRoot,
                style.EmptyTrack
            );

        emptyFill.color = style.EmptyTrack != null ? Color.white : style.EmptyFillColor;
        if (style.EmptyTrack != null) emptyFill.type = Image.Type.Tiled;
        emptyFill.raycastTarget = false;
        emptyFillRect =
            emptyFill.rectTransform;

        Image currentFill =
            CreateImage(
                "CurrentHealthFill",
                generatedRoot,
                style.FillStrip
            );

        currentFill.color = style.FillStrip != null ? Color.white : style.FillColor;
        if (style.FillStrip != null) currentFill.type = Image.Type.Tiled;
        currentFill.raycastTarget = false;
        healthFillRect =
            currentFill.rectTransform;

        Image startImage =
            CreateImage(
                "StartPiece",
                generatedRoot,
                style.StartPiece
            );

        Image middleImage =
            CreateImage(
                "MiddlePiece",
                generatedRoot,
                style.MiddlePiece
            );

        Image endImage =
            CreateImage(
                "EndPiece",
                generatedRoot,
                style.EndPiece
            );

        startImage.type =
            Image.Type.Simple;
        middleImage.type = Image.Type.Tiled;
        endImage.type =
            Image.Type.Simple;

        startImage.raycastTarget = false;
        middleImage.raycastTarget = false;
        endImage.raycastTarget = false;

        startRect =
            startImage.rectTransform;
        middleRect =
            middleImage.rectTransform;
        endRect =
            endImage.rectTransform;

        if (style.Badge != null)
        {
            var badge = CreateImage("RankBadge", generatedRoot, style.Badge);
            badge.raycastTarget = false; badgeRect = badge.rectTransform;
        }

        HideLegacyVisuals();

        modularVisualBuilt = true;
        displayedNormalized =
            targetNormalized;
        lastRenderedNormalized =
            float.NaN;

        RefreshGeometry();
    }

    private void RefreshGeometry()
    {
        if (!modularVisualBuilt ||
            rootRect == null ||
            style == null)
        {
            return;
        }

        float rootWidth =
            Mathf.Max(
                0f,
                rootRect.rect.width
            );

        float rootHeight =
            Mathf.Max(
                0f,
                rootRect.rect.height
            );

        float badgeWidth = 0f;
        if (style.Badge != null)
        {
            // Preserve source pixels. The surrounding slot continues to own placement.
            // Native caps and badge retain their pixels. Only the repeatable
            // center span contracts on the shared compact viewport.
            bool compact = CompactLayout;
            if (compact && enemySlot)
                rootWidth = Mathf.Clamp(rootWidth + 14, 52, 100);
            else
                rootWidth = Mathf.Max(rootWidth, compact ? 80 : 104);

            generatedRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, rootWidth);
            rootHeight = style.StartPiece.rect.height * Mathf.Max(1, Mathf.FloorToInt(rootHeight / style.StartPiece.rect.height));
            generatedRoot.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, rootHeight);
            badgeWidth = Mathf.Round(rootHeight * style.Badge.rect.width / style.Badge.rect.height);
            ConfigureCap(badgeRect, true, badgeWidth, rootHeight);
            var label = rootRect.GetComponentInChildren<TMPro.TMP_Text>();
            if (label != null)
            {
                label.rectTransform.anchoredPosition = new Vector2((style.FillInsetLeft - style.FillInsetRight) * .5f, label.rectTransform.anchoredPosition.y);
                label.textWrappingMode=TMPro.TextWrappingModes.NoWrap;
                string value = label.text.Replace(" ", "");
                label.text = compact ? value : value.Replace("/", " / ");
                label.alignment = TMPro.TextAlignmentOptions.Center;
                label.characterSpacing = compact ? -4 : 0;
                label.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,
                    Mathf.Max(1, rootWidth - style.FillInsetLeft - style.FillInsetRight - 2));
                PixelTextFitter.ApplyNativeMenu(label, 16, fitSingleLineWidth: true);
            }
        }

        float startWidth =
            GetPieceWidthAtHeight(
                style.StartPiece,
                rootHeight
            );

        float endWidth =
            GetPieceWidthAtHeight(
                style.EndPiece,
                rootHeight
            );

        ConfigureCap(
            startRect,
            true,
            startWidth,
            rootHeight
        );

        ConfigureCap(
            endRect,
            false,
            endWidth,
            rootHeight
        );
        if (startRect != null && badgeWidth > 0) startRect.anchoredPosition = new Vector2(badgeWidth - 2, 0);

        if (middleRect != null)
        {
            if (style.MiddlePiece.rect.width == 1 && rootHeight > 0f)
            {
                var rail = middleRect.GetComponent<Image>();
                rail.pixelsPerUnitMultiplier = style.MiddlePiece.rect.height / (rootHeight * rail.pixelsPerUnit);
            }
            middleRect.anchorMin =
                Vector2.zero;
            middleRect.anchorMax =
                Vector2.one;
            middleRect.pivot =
                new Vector2(0.5f, 0.5f);
            middleRect.offsetMin =
                new Vector2(
                    startWidth + Mathf.Max(0, badgeWidth - 2),
                    0f
                );
            middleRect.offsetMax =
                new Vector2(
                    -endWidth,
                    0f
                );
            middleRect.localScale =
                Vector3.one;
        }

        float innerWidth =
            Mathf.Max(
                0f,
                rootWidth -
                style.FillInsetLeft -
                style.FillInsetRight
            );

        float innerHeight =
            Mathf.Max(
                0f,
                rootHeight -
                style.FillInsetVertical *
                2f
            );

        ConfigureInnerFillRect(
            emptyFillRect,
            innerWidth,
            innerHeight
        );

        ConfigureInnerFillRect(
            healthFillRect,
            innerWidth,
            innerHeight
        );

        lastRootSize =
            rootRect.rect.size;

        RefreshHealthFillWidth();
    }

    private void ConfigureInnerFillRect(
        RectTransform fillRect,
        float width,
        float height)
    {
        if (fillRect == null ||
            style == null)
        {
            return;
        }

        fillRect.anchorMin =
            new Vector2(0f, 0.5f);
        fillRect.anchorMax =
            new Vector2(0f, 0.5f);
        fillRect.pivot =
            new Vector2(0f, 0.5f);
        fillRect.anchoredPosition =
            new Vector2(
                style.FillInsetLeft,
                0f
            );
        fillRect.sizeDelta =
            new Vector2(
                width,
                height
            );
        fillRect.localScale =
            Vector3.one;
    }

    private void RefreshHealthFillWidth()
    {
        if (!modularVisualBuilt ||
            rootRect == null ||
            healthFillRect == null ||
            style == null)
        {
            return;
        }

        float availableWidth =
            Mathf.Max(
                0f,
                generatedRoot.rect.width -
                style.FillInsetLeft -
                style.FillInsetRight
            );

        float visibleWidth =
            Mathf.Round(
                availableWidth *
                Mathf.Clamp01(
                    displayedNormalized
                )
            );

        healthFillRect.SetSizeWithCurrentAnchors(
            RectTransform.Axis.Horizontal,
            visibleWidth
        );

        lastRenderedNormalized =
            displayedNormalized;
    }

    private void HideLegacyVisuals()
    {
        if (legacyBackground != null)
        {
            legacyBackground.enabled = false;
        }

        if (legacyFill != null)
        {
            legacyFill.enabled = false;
        }
    }

    private void RestoreLegacyVisuals()
    {
        if (legacyBackground != null)
        {
            legacyBackground.enabled = true;
        }

        if (legacyFill != null)
        {
            legacyFill.enabled = true;
        }
    }

    private void RemoveGeneratedVisual()
    {
        if (generatedRoot != null)
        {
            generatedRoot.gameObject.SetActive(false);
            Destroy(generatedRoot.gameObject);
        }

        generatedRoot = null;
        emptyFillRect = null;
        healthFillRect = null;
        startRect = null;
        middleRect = null;
        endRect = null;
        badgeRect = null;
        modularVisualBuilt = false;
    }

    private void RemoveStaleGeneratedRoot()
    {
        Transform staleRoot =
            transform.Find(
                GeneratedRootName
            );

        if (staleRoot == null)
        {
            return;
        }

        staleRoot.gameObject.SetActive(false);
        Destroy(staleRoot.gameObject);
    }

    private static void ConfigureCap(
        RectTransform cap,
        bool leftSide,
        float width,
        float height)
    {
        if (cap == null)
        {
            return;
        }

        float xAnchor =
            leftSide
                ? 0f
                : 1f;

        cap.anchorMin =
            new Vector2(xAnchor, 0.5f);
        cap.anchorMax =
            cap.anchorMin;
        cap.pivot =
            new Vector2(
                leftSide
                    ? 0f
                    : 1f,
                0.5f
            );
        cap.anchoredPosition =
            Vector2.zero;
        cap.sizeDelta =
            new Vector2(width, height);
        cap.localScale =
            Vector3.one;
    }

    private static float GetPieceWidthAtHeight(
        Sprite sprite,
        float targetHeight)
    {
        if (sprite == null ||
            sprite.rect.height <= 0f)
        {
            return 0f;
        }

        return
            targetHeight *
            (sprite.rect.width /
             sprite.rect.height);
    }

    private static Image FindLegacyFillImage(
        Transform root)
    {
        if (root == null)
        {
            return null;
        }

        for (int index = 0;
             index < root.childCount;
             index++)
        {
            Transform child =
                root.GetChild(index);

            if (child.name == GeneratedRootName)
            {
                continue;
            }

            if (child.name.Contains("HPBarFill") &&
                child.TryGetComponent(
                    out Image fill
                ))
            {
                return fill;
            }

            Image nested =
                FindLegacyFillImage(child);

            if (nested != null)
            {
                return nested;
            }
        }

        return null;
    }

    private static RectTransform CreateRectTransform(
        string objectName,
        RectTransform parent)
    {
        GameObject child =
            new GameObject(
                objectName,
                typeof(RectTransform)
            );

        RectTransform rect =
            child.GetComponent<RectTransform>();

        rect.SetParent(
            parent,
            false
        );

        return rect;
    }

    private static Image CreateImage(
        string objectName,
        RectTransform parent,
        Sprite sprite)
    {
        GameObject child =
            new GameObject(
                objectName,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image)
            );

        RectTransform rect =
            child.GetComponent<RectTransform>();

        rect.SetParent(
            parent,
            false
        );

        Image image =
            child.GetComponent<Image>();

        image.sprite = sprite;
        image.color = Color.white;

        return image;
    }

    private static void StretchToParent(
        RectTransform rect)
    {
        rect.anchorMin =
            Vector2.zero;
        rect.anchorMax =
            Vector2.one;
        rect.pivot =
            new Vector2(0.5f, 0.5f);
        rect.offsetMin =
            Vector2.zero;
        rect.offsetMax =
            Vector2.zero;
        rect.localScale =
            Vector3.one;
    }

    private static bool Approximately(
        Vector2 left,
        Vector2 right)
    {
        return
            Mathf.Approximately(left.x, right.x) &&
            Mathf.Approximately(left.y, right.y);
    }
}

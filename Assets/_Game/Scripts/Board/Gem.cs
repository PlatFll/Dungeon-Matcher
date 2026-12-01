using UnityEngine;
using System.Collections;
using UnityEngine.EventSystems;

public enum GemType
{
    Ruby,
    Amber,
    Topaz,
    Emerald,
    Sapphire,
    Amethyst
}

[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
public class Gem :
    MonoBehaviour,
    IPointerDownHandler,
    IDragHandler,
    IPointerUpHandler
{
    private static readonly int
        FlashAmountId =
            Shader.PropertyToID(
                "_FlashAmount"
            );

    public int Column { get; private set; }
    public int BoardIdentity { get; internal set; }

    // Replacing a saved state is not a physical clear. In particular it must
    // not release adjacent bolts or enqueue Royal Standard gravity.
    internal void RetireForStateRestoration()
    {
        board = null;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    public int Row { get; private set; }

    public GemType Type { get; private set; }

    public GemSpecialType SpecialType
    {
        get;
        private set;
    }

    private BoardController board;

    private SpriteRenderer spriteRenderer;

    private GemSpecialOverlayView
    specialOverlayView;

    /*
     * Legacy class name retained for serialized/runtime compatibility.
     * The view itself is intentionally shared by every socket-style
     * special bomb (shell + centered 16x16 source gem icon).
     */
    private PoisonBombGemView
    specialBombView;

    private MaterialPropertyBlock
        materialPropertyBlock;

    private float normalScale;
    internal float CellToLocalScale => board!=null && normalScale>0 ? board.CellSize/normalScale : 1f;
    private bool selected;
    private bool pointerPressed;
    private Coroutine creationFeedback;

    private readonly Color normalColor =
        Color.white;

    private readonly Color selectedColor =
        new Color(
            1f,
            1f,
            0.72f,
            1f
        );

    public void Initialize(
        BoardController boardController,
        int column,
        int row,
        GemType gemType,
        Sprite sprite,
        float scale)
    {
        board =
            boardController;

        spriteRenderer =
            GetComponent<SpriteRenderer>();

        specialOverlayView =
            GetComponentInChildren<
                GemSpecialOverlayView
            >(true);

        specialBombView =
            GetComponentInChildren<
                PoisonBombGemView
            >(true);

        normalScale =
            scale;

        SetGridPosition(
            column,
            row
        );

        SetType(
            gemType,
            sprite
        );

        SetSpecialType(
            GemSpecialType.None
        );

        transform.localScale =
            Vector3.one *
            normalScale;

        SetFlashAmount(0f);

        spriteRenderer.enabled =
            true;
    }

    public void SetGridPosition(
        int column,
        int row)
    {
        Column =
            column;

        Row =
            row;

        gameObject.name =
            $"Gem_{column}_{row}";
    }

    public void SetType(
        GemType gemType,
        Sprite sprite)
    {
        Type =
            gemType;

        if (spriteRenderer == null)
        {
            spriteRenderer =
                GetComponent<SpriteRenderer>();
        }

        spriteRenderer.sprite =
            sprite;

        spriteRenderer.color =
            normalColor;

        spriteRenderer.enabled =
            true;

        SetFlashAmount(0f);

        if (UsesSpecialBombShellVisual())
        {
            RefreshSpecialBombVisual();
        }
    }

    public void SetSpecialType(
        GemSpecialType specialType)
    {
        CancelCreationFeedback();
        if (board != null && specialType != SpecialType)
        {
            board.CancelTelegraphGem(this);
            board.ReleaseMovablePinOnReplacement(this);
        }
        SpecialType = specialType;

        if (specialOverlayView == null)
        {
            specialOverlayView =
                GetComponentInChildren<
                    GemSpecialOverlayView
                >(true);
        }

        if (specialBombView == null)
        {
            specialBombView =
                GetComponentInChildren<
                    PoisonBombGemView
                >(true);
        }

        if (spriteRenderer == null)
        {
            spriteRenderer =
                GetComponent<SpriteRenderer>();
        }

        if (SpecialType ==
            GemSpecialType.None)
        {
            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
            }

            if (specialOverlayView != null)
            {
                specialOverlayView.Hide();
            }

            if (specialBombView != null)
            {
                specialBombView.Hide();
            }

            return;
        }

        if (UsesSpecialBombShellVisual())
        {
            if (specialOverlayView != null)
            {
                specialOverlayView.Hide();
            }

            RefreshSpecialBombVisual();
            return;
        }

        if (specialBombView != null)
        {
            specialBombView.Hide();
        }

        if (specialOverlayView == null)
        {
            return;
        }

        /*
         * Row/column bombs are overlays, so keep the gem visible.
         * Color crystals replace the normal gem sprite.
         */
        bool isCrystal =
            SpecialType ==
            GemSpecialType.ColorCrystal;

        if (spriteRenderer != null)
        {
            spriteRenderer.enabled =
                !isCrystal;
        }

        specialOverlayView.Show(
            Type,
            SpecialType
        );
    }

    private bool UsesSpecialBombShellVisual()
    {
        return
            SpecialType ==
                GemSpecialType.PoisonBomb ||
            SpecialType ==
                GemSpecialType.HealingBomb ||
            SpecialType ==
                GemSpecialType.ShieldBomb ||
            SpecialType == GemSpecialType.RowBomb ||
            SpecialType == GemSpecialType.ColumnBomb;
    }

    private void RefreshSpecialBombVisual()
    {
        if (!UsesSpecialBombShellVisual())
        {
            return;
        }

        if (spriteRenderer == null)
        {
            spriteRenderer =
                GetComponent<SpriteRenderer>();
        }

        if (specialBombView == null)
        {
            specialBombView =
                PoisonBombGemView.GetOrCreate(
                    transform,
                    spriteRenderer
                );
        }

        Sprite bombSprite =
            board != null
                ? board.GetSpecialBombSprite(
                    SpecialType
                )
                : null;

        if (specialBombView == null ||
            bombSprite == null)
        {
            if (specialBombView != null)
            {
                specialBombView.Hide();
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.enabled = true;
            }

            return;
        }

        spriteRenderer.enabled = false;

        specialBombView.Show(
            bombSprite,
            board.GetSpecialBombSourceIcon(
                Type
            ),
            spriteRenderer,
            SpecialType
        );
    }

    public IEnumerator
        PlayColorCrystalMaterialization()
    {
        if (SpecialType !=
            GemSpecialType.ColorCrystal)
        {
            yield break;
        }

        if (specialOverlayView == null)
        {
            specialOverlayView =
                GetComponentInChildren<
                    GemSpecialOverlayView
                >(true);
        }

        if (specialOverlayView == null)
        {
            yield break;
        }

        yield return
            specialOverlayView
                .PlayColorCrystalMaterialization();
    }

    public IEnumerator
        PlayColorCrystalActivationPulse()
    {
        if (SpecialType !=
            GemSpecialType.ColorCrystal)
        {
            yield break;
        }

        if (specialOverlayView == null)
        {
            specialOverlayView =
                GetComponentInChildren<
                    GemSpecialOverlayView
                >(true);
        }

        if (specialOverlayView == null)
        {
            yield break;
        }

        yield return
            specialOverlayView
                .PlayColorCrystalActivationPulse();
    }

    public void SetFlashAmount(
        float amount)
    {
        if (spriteRenderer == null)
        {
            spriteRenderer =
                GetComponent<SpriteRenderer>();
        }

        if (materialPropertyBlock == null)
        {
            materialPropertyBlock =
                new MaterialPropertyBlock();
        }

        spriteRenderer.GetPropertyBlock(
            materialPropertyBlock
        );

        materialPropertyBlock.SetFloat(
            FlashAmountId,
            Mathf.Clamp01(amount)
        );

        spriteRenderer.SetPropertyBlock(
            materialPropertyBlock
        );

        if (specialBombView != null &&
            UsesSpecialBombShellVisual())
        {
            specialBombView.SetFlashAmount(
                amount
            );
        }
    }

    public void SetVFXFlashAmount(
        float amount)
    {
        SetFlashAmount(
            amount
        );

        if (specialOverlayView == null)
        {
            specialOverlayView =
                GetComponentInChildren<
                    GemSpecialOverlayView
                >(true);
        }

        if (specialOverlayView != null &&
            SpecialType !=
                GemSpecialType.None &&
            !UsesSpecialBombShellVisual())
        {
            specialOverlayView
                .SetVFXFlashAmount(
                    amount
                );
        }
    }

    public void OnPointerDown(
        PointerEventData eventData)
    {
        if (board == null ||
            board.IsGemPinned(this))
        {
            board?.CancelPointerInteraction(
                this
            );

            return;
        }

        board.BeginPointerGesture(
            this,
            eventData.position,
            eventData.pointerId
        );
    }

    public void OnDrag(
        PointerEventData eventData)
    {
        if (board == null ||
            board.IsGemPinned(this))
        {
            board?.CancelPointerInteraction(
                this
            );

            return;
        }

        board.UpdatePointerGesture(
            this,
            eventData.position,
            eventData.pointerId
        );
    }

    public void OnPointerUp(
        PointerEventData eventData)
    {
        if (board == null ||
            board.IsGemPinned(this))
        {
            board?.CancelPointerInteraction(
                this
            );

            return;
        }

        board.EndPointerGesture(
            this,
            eventData.position,
            eventData.pointerId
        );
    }

    public void SetSelected(
        bool selected)
    {
        this.selected = selected;
        ApplySelectionAppearance();
    }

    public void SetPointerPressed(bool pressed)
    {
        pointerPressed = pressed;
        ApplySelectionAppearance();
    }

    private void ApplySelectionAppearance()
    {
        if (spriteRenderer == null) return;
        transform.localScale =
            Vector3.one *
            normalScale *
            (
                selected
                    ? 1.12f
                    : pointerPressed && !PresentationPreferences.ReducedMotion ? 1.04f : 1f
            );

        spriteRenderer.color =
            selected || pointerPressed
                ? selectedColor
                : normalColor;

        spriteRenderer.sortingOrder =
            selected
                ? 1
                : 0;
    }

    // Only the material flashes: gravity remains the sole transform writer.
    public void PlayCreationFeedback()
    {
        CancelCreationFeedback();
        if (isActiveAndEnabled) creationFeedback = StartCoroutine(CreationFeedback());
    }

    public void CancelCreationFeedback()
    {
        if (creationFeedback == null) return;
        StopCoroutine(creationFeedback);
        creationFeedback = null;
        SetFlashAmount(0f);
    }

    private IEnumerator CreationFeedback()
    {
        float elapsed = 0f;
        while (elapsed < .12f)
        {
            SetFlashAmount((PresentationPreferences.ReducedMotion ? .25f : .55f) * (1f - elapsed / .12f));
            elapsed += Time.deltaTime;
            yield return null;
        }
        SetFlashAmount(0f);
        creationFeedback = null;
    }

    private void OnDestroy()
    {
        /*
         * Every actual board clear ultimately destroys its Gem object after
         * the clear flash. Reporting here gives pin/chain obstacles one common
         * physical-clear signal regardless of whether the gem was removed by
         * a normal match, cascade, bomb, crystal, ability, or environmental
         * board mutation.
         */
        if (!Application.isPlaying ||
            board == null)
        {
            return;
        }

        board.NotifyGemDestroyedForPins(
            this
        );
    }

#if UNITY_EDITOR
    [ContextMenu("Debug/Show Row Bomb")]
    private void DebugShowRowBomb()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        SetSpecialType(
            GemSpecialType.RowBomb
        );
    }

    [ContextMenu("Debug/Show Column Bomb")]
    private void DebugShowColumnBomb()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        SetSpecialType(
            GemSpecialType.ColumnBomb
        );
    }

    [ContextMenu("Debug/Clear Special Type")]
    private void DebugClearSpecialType()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        SetSpecialType(
            GemSpecialType.None
        );
    }

    [ContextMenu("Debug/Show Color Crystal")]
    private void DebugShowColorCrystal()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        SetSpecialType(
            GemSpecialType.ColorCrystal
        );
    }

    [ContextMenu("Debug/Show Poison Bomb")]
    private void DebugShowPoisonBomb()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        SetSpecialType(
            GemSpecialType.PoisonBomb
        );
    }

    [ContextMenu("Debug/Show Healing Bomb")]
    private void DebugShowHealingBomb()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        SetSpecialType(
            GemSpecialType.HealingBomb
        );
    }

    [ContextMenu("Debug/Show Shield Bomb")]
    private void DebugShowShieldBomb()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        SetSpecialType(
            GemSpecialType.ShieldBomb
        );
    }
#endif
}

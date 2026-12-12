using UnityEngine;
using UnityEngine.UI;

/// <summary>Character source texels use the shared gameplay physical pixel grid.</summary>
[DefaultExecutionOrder(10000)]
[DisallowMultipleComponent]
public sealed class PixelPerfectBattleCharacterUI : MonoBehaviour
{
    // Enemy body scale is authored against the normal 64x64 character canvas.
    // Larger animation frames (for example the Miner's 80x80 frames) keep the
    // same source-texel scale and are allowed to extend outside that envelope.
    private static readonly Vector2 EnemyReferenceCanvasSize = new Vector2(64f, 64f);

    private RectTransform root;
    private Image observedImage;
    private Vector2 requestedBox;
    private Vector2 appliedSize;
    private bool hasApplied;
    private RectTransform enemyRoot;
    private Vector2 enemyRestPosition;
    private EnemySlotUI enemySlot;
    private RectTransform header;
    private float standingHeight;

    private void Awake() => root = (RectTransform)transform;

    private void LateUpdate()
    {
        bool isPlayer = name == "PlayerCharacter";
        Image image = isPlayer ? GetComponent<Image>() : FindCharacterImage();
        if (image == null || image.sprite == null || image.canvas == null) return;
        RectTransform visual = image.rectTransform;
        if (!isPlayer && image != observedImage)
        {
            enemyRoot = image.GetComponentInParent<EnemyActor>()?.transform as RectTransform;
            if (enemyRoot != null)
            {
                enemyRestPosition = enemyRoot.anchoredPosition;
                enemySlot = enemyRoot.GetComponentInParent<EnemySlotUI>();
                var definition = enemyRoot.GetComponent<EnemyActor>().Definition;
                standingHeight = definition?.FallbackVisualSprite?.rect.height ?? EnemyReferenceCanvasSize.y;
                header = GetComponentInParent<GameplayPixelLayoutController>()?.TopHud?.Find("WaveTracker") as RectTransform;
            }
        }
        // A new definition supplies an authored box and preserveAspect=true.
        // Animation sprite changes do not replace that box with our last result.
        if (image != observedImage || !hasApplied || image.preserveAspect ||
            (visual.rect.size - appliedSize).sqrMagnitude > 0.0001f)
        {
            requestedBox = visual.rect.size;
            observedImage = image;
        }
        Vector2 available = requestedBox;
        // All five zones share the same pixel density and standing line.
        // A legacy 104-unit box would choose 3x on a 2x Court canvas.
        if(BattlePresentationSkin.HasUnifiedControls || DungeonPixelLabBattleArt.Current || (isPlayer && IronveinBattleAssembly.Current))
        {
            Vector2 sourceReference = isPlayer
                ? RunSession.Current?.Player?.Definition?.BattleReferenceCanvas ?? EnemyReferenceCanvasSize
                : EnemyReferenceCanvasSize;
            if(sourceReference.x<=0 || sourceReference.y<=0)sourceReference=EnemyReferenceCanvasSize;
            available = sourceReference * BattleFloorAnchor.Unit(image.canvas);
        }
        if (!isPlayer && root.parent is RectTransform slot)
            // The three-unit gutters on either side are safe for the
            // transparent standing canvas. Ignoring them halves 2x sprites
            // in a 62-unit lane on a narrow 720px Android screen.
            available.x = Mathf.Min(available.x, slot.rect.width + 6);
        root.localScale = Vector3.one;
        visual.localScale = Vector3.one;
        GameplayPixelGrid.Snap(root);
        if (isPlayer)
        {
            var definition=RunSession.Current?.Player?.Definition;
            Vector2 reference=definition!=null?definition.BattleReferenceCanvas:Vector2.zero;
            GameplayPixelGrid.FitImage(image, available, reference);
        }
        else
        {
            // Select one whole-pixel scale from the standing art and the floor-to-header
            // clearance. The current animation cel can extend beyond its standing canvas.
            if (standingHeight > EnemyReferenceCanvasSize.y && enemySlot?.CombatBarRect != null && header != null)
            {
                float ceiling = GameplayPixelLayoutController.ScreenRect(header).yMin;
                float freeHeight = ceiling - BattleFloorAnchor.EnemyFeetScreenY(enemySlot) - BattleFloorAnchor.PhysicalPixelScale;
                if (freeHeight > 0)
                    available.y = Mathf.Min(available.y, freeHeight / standingHeight * EnemyReferenceCanvasSize.y / image.canvas.rootCanvas.scaleFactor);
            }
            GameplayPixelGrid.FitImage(image, available, EnemyReferenceCanvasSize);
            // The center-pivoted Image grows downward with taller canvases.
            // Compensate on the actor, leaving the layout-owned spawn anchor
            // and the feedback-owned VisualRoot untouched, including resizes.
            if (enemyRoot != null)
            {
                // Sprite pivots encode the authored floor in source texels.
                // A padded frame may have transparent rows below that floor;
                // UI Image ignores the sprite pivot when drawing its rectangle.
                float sourceGroundOffset = Mathf.Max(0f, image.sprite.rect.height - EnemyReferenceCanvasSize.y) *
                    visual.pivot.y - image.sprite.pivot.y;
                float canvasGroundOffset = sourceGroundOffset * (visual.rect.height / image.sprite.rect.height);
                if(enemySlot != null && enemySlot.CombatBarRect != null)
                {
                    float scale=GameplayPixelLayoutController.ScreenRect(visual).height/image.sprite.rect.height;
                    float ground=GameplayPixelLayoutController.ScreenRect(root).center.y-32*scale;
                    float platform=BattleFloorAnchor.EnemyFeetScreenY(enemySlot);
                    canvasGroundOffset+=(platform-ground)/image.canvas.rootCanvas.scaleFactor;
                }
                enemyRoot.anchoredPosition = enemyRestPosition + Vector2.up * canvasGroundOffset;
                GameplayPixelGrid.Snap(enemyRoot);
            }
        }
        appliedSize = visual.rect.size;
        hasApplied = true;
    }

    private Image FindCharacterImage()
    {
        foreach (Image image in GetComponentsInChildren<Image>(true))
            if (image.name == "VisualRoot") return image;
        return null;
    }
}

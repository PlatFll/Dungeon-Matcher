using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Shows the actor's stagger pressure on its current weakness symbol. Move-based
/// stagger uses a cosmetic drain while the combat clock owns its expiry.
/// </summary>
[DisallowMultipleComponent]
public sealed class EnemyStaggerWeaknessFillUI : MonoBehaviour
{
    private static readonly int FlashAmountId = Shader.PropertyToID("_FlashAmount");
    private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

    private const float DrainSeconds = .7f;
    private static Sprite decreeSkull;
    private PlayerActor player;
    private RoyalDecreeRuntime decree;
    private EnemyStagger stagger;
    private bool previouslyStaggered;
    private float drainStart = -1f;
    private Image baseImage;
    private Image fillImage;
    private Material fillMaterial;

    public static bool TryInstall(EnemyStagger staggerSource)
    {
        if (staggerSource == null)
        {
            return false;
        }

        EnemySlotUI slot = staggerSource.GetComponentInParent<EnemySlotUI>();
        if (slot == null)
        {
            return false;
        }

        EnemyWeaknessIndicatorUI indicator =
            slot.GetComponentInChildren<EnemyWeaknessIndicatorUI>(true);
        if (indicator == null)
        {
            return false;
        }

        EnemyStaggerWeaknessFillUI presenter =
            indicator.GetComponent<EnemyStaggerWeaknessFillUI>();
        if (presenter == null)
        {
            presenter = indicator.gameObject.AddComponent<EnemyStaggerWeaknessFillUI>();
        }

        presenter.Bind(staggerSource);
        return true;
    }

    private void Awake()
    {
        baseImage = GetComponent<Image>();
        EnsureFillImage();
    }

    public void Bind(EnemyStagger staggerSource)
    {
        if (stagger != staggerSource)
        {
            previouslyStaggered = false;
            drainStart = -1f;
            stagger = staggerSource;
        }
        if (baseImage == null)
        {
            baseImage = GetComponent<Image>();
        }

        EnsureFillImage();
        RefreshFill();
    }

    private void LateUpdate()
    {
        RefreshFill();
    }

    private void EnsureFillImage()
    {
        if (baseImage == null)
        {
            baseImage = GetComponent<Image>();
        }

        if (fillImage == null)
        {
            Transform existing = transform.Find("StaggerWhiteFill");
            if (existing != null)
            {
                fillImage = existing.GetComponent<Image>();
            }
        }

        if (fillImage == null)
        {
            GameObject fillObject = new GameObject(
                "StaggerWhiteFill",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image)
            );
            fillObject.transform.SetParent(transform, false);
            fillImage = fillObject.GetComponent<Image>();

            RectTransform rect = fillImage.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        fillImage.raycastTarget = false;
        fillImage.preserveAspect = true;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Vertical;
        fillImage.fillOrigin = (int)Image.OriginVertical.Bottom;
        fillImage.fillClockwise = true;
        fillImage.color = Color.white;
        fillImage.transform.SetAsLastSibling();
    }

    private void EnsureFillMaterial()
    {
        if (fillMaterial != null ||
            baseImage == null ||
            baseImage.material == null ||
            !baseImage.material.HasProperty(FlashAmountId))
        {
            return;
        }

        fillMaterial = new Material(baseImage.material)
        {
            name = "Enemy Weakness Stagger White Fill (Runtime)"
        };

        fillMaterial.SetFloat(FlashAmountId, 1f);
        if (fillMaterial.HasProperty(FlashColorId))
        {
            fillMaterial.SetColor(FlashColorId, Color.white);
        }

        fillImage.material = fillMaterial;
    }

    private void RefreshFill()
    {
        if (fillImage == null || baseImage == null)
        {
            EnsureFillImage();
        }

        if (fillImage == null || baseImage == null)
        {
            return;
        }

        EnsureFillMaterial();

        var actor = stagger != null ? stagger.EnemyActor : null;
        var currentPlayer = RunSession.Current?.Player;
        if (player != currentPlayer)
        {
            player = currentPlayer;
            decree = player != null ? player.GetComponent<RoyalDecreeRuntime>() : null;
        }

        bool alive = actor != null && actor.IsInitialized && !actor.IsDefeated;
        bool marked = alive && decree != null && decree.IsActive && decree.CurrentTarget == actor;
        if (marked && decreeSkull == null)
            decreeSkull = Resources.Load<Sprite>("UI/BattlePresentation/Silver/RattleBonesAbilityIcon");

        // Image.sprite remains the slot's actual weakness throughout a Decree.
        baseImage.overrideSprite = marked ? decreeSkull : null;
        fillImage.sprite = baseImage.overrideSprite;
        float amount = DisplayedPressure(alive);
        fillImage.fillAmount = amount;
        fillImage.enabled = baseImage.enabled && fillImage.sprite != null && amount > 0f;
    }

    private float DisplayedPressure(bool alive)
    {
        if (!alive || !CombatMoveClock.MoveEffects)
        {
            previouslyStaggered = false;
            drainStart = -1f;
            return alive ? stagger.StaggerMeterNormalized : 0f;
        }

        if (stagger.IsStaggered && !previouslyStaggered)
            drainStart = Time.time;
        previouslyStaggered = stagger.IsStaggered;

        if (drainStart >= 0f && stagger.IsStaggerImmune)
            return 1f - Mathf.SmoothStep(0f, 1f, (Time.time - drainStart) / DrainSeconds);

        drainStart = -1f;
        return stagger.StaggerMeterNormalized;
    }

    private void OnDestroy()
    {
        if (fillMaterial != null)
        {
            Destroy(fillMaterial);
            fillMaterial = null;
        }
    }
}
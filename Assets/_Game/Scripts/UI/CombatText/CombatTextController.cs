using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class CombatTextController :
    MonoBehaviour
{
    /*
     * Enemy damage spread tuning.
     *
     * Rapid multi-hit attacks can emit many numbers in the same frame.
     * Instead of relying on random jitter, assign each enemy its own
     * repeating left/right fan. Four horizontal bands provide eight
     * distinct lanes; later hits reuse those lanes with a small extra
     * vertical lift so large Royal Decree-style bursts remain readable.
     *
     * These are presentation-only constants on purpose. If playtesting
     * shows the fan is too narrow or too wide, this is the single tuning
     * block to revisit without changing damage or combat logic.
     */
    private const float
        EnemyDamageBaseHorizontalSpread = 24f;

    private const float
        EnemyDamageHorizontalSpreadStep = 8f;

    private const int
        EnemyDamageHorizontalSpreadBands = 4;

    private const float
        EnemyDamageVerticalTierStep = 6f;

    private const int
        EnemyDamageVerticalTierCount = 3;

    [Header("UI References")]
    [SerializeField]
    private Canvas rootCanvas;

    [SerializeField]
    private RectTransform combatTextLayer;

    [SerializeField]
    private FloatingCombatText floatingTextPrefab;

    [SerializeField]
    private CombatTextStyleLibrary styleLibrary;

    [Header("Player")]
    [SerializeField]
    private PlayerActor playerActor;

    [SerializeField]
    [Tooltip(
        "Usually the PlayerCharacter RectTransform."
    )]
    private RectTransform playerTextAnchor;

    [SerializeField]
    private Vector2 playerTextOffset =
        new Vector2(0f, 92f);

    [Header("Enemies")]
    [SerializeField]
    private WaveController waveController;

    [SerializeField]
    private Vector2 enemyTextOffset =
        new Vector2(0f, 52f);

    [Header("Pooling")]
    [SerializeField, Min(0)]
    private int prewarmCount = 8;

    private readonly Queue<FloatingCombatText>
        availableTexts =
            new Queue<FloatingCombatText>();

    private readonly HashSet<EnemyActor>
        boundEnemies =
            new HashSet<EnemyActor>();

    private readonly Dictionary<EnemyActor, int>
        enemyDamageSequenceByTarget =
            new Dictionary<EnemyActor, int>();

    private void Awake()
    {
        ResolveCanvas();
    }

    private void OnEnable()
    {
        SubscribeToPlayer();
        SubscribeToWaves();
        BindCurrentEnemies();
    }

    private void Start()
    {
        if (!ValidateReferences())
        {
            enabled = false;
            return;
        }

        PrewarmPool();
        BindCurrentEnemies();
    }

    private void OnDisable()
    {
        UnsubscribeFromPlayer();
        UnsubscribeFromWaves();
        UnbindAllEnemies();
    }

    private void ResolveCanvas()
    {
        if (rootCanvas == null &&
            combatTextLayer != null)
        {
            rootCanvas =
                combatTextLayer
                    .GetComponentInParent<Canvas>();
        }
    }

    private void SubscribeToPlayer()
    {
        if (playerActor == null)
        {
            return;
        }

        playerActor.DamageTaken -=
            HandlePlayerDamaged;

        playerActor.DamageTaken +=
            HandlePlayerDamaged;

        playerActor.ShieldDamaged -= HandlePlayerShieldDamaged;
        playerActor.ShieldDamaged += HandlePlayerShieldDamaged;

        playerActor.Healed -=
            HandlePlayerHealed;

        playerActor.Healed +=
            HandlePlayerHealed;
        playerActor.ShieldGranted -= HandlePlayerShieldGranted;
        playerActor.ShieldGranted += HandlePlayerShieldGranted;
    }

    private void UnsubscribeFromPlayer()
    {
        if (playerActor == null)
        {
            return;
        }

        playerActor.DamageTaken -=
            HandlePlayerDamaged;
        playerActor.ShieldDamaged -= HandlePlayerShieldDamaged;

        playerActor.Healed -=
            HandlePlayerHealed;
        playerActor.ShieldGranted -= HandlePlayerShieldGranted;
    }

    private void SubscribeToWaves()
    {
        if (waveController == null)
        {
            return;
        }

        waveController.EnemySpawned -=
            HandleEnemySpawned;

        waveController.EnemySpawned +=
            HandleEnemySpawned;

        waveController.WaveStarted -=
            HandleWaveStarted;

        waveController.WaveStarted +=
            HandleWaveStarted;
    }

    private void UnsubscribeFromWaves()
    {
        if (waveController == null)
        {
            return;
        }

        waveController.EnemySpawned -=
            HandleEnemySpawned;

        waveController.WaveStarted -=
            HandleWaveStarted;
    }

    private void HandleEnemySpawned(
        EnemyActor spawnedEnemy)
    {
        BindEnemy(spawnedEnemy);
    }

    private void HandleWaveStarted(
        int waveNumber)
    {
        BindCurrentEnemies();
    }

    private void BindCurrentEnemies()
    {
        UnbindAllEnemies();

        if (waveController == null)
        {
            return;
        }

        foreach (
            EnemyActor enemy
            in waveController.ActiveEnemies)
        {
            BindEnemy(enemy);
        }
    }

    private void BindEnemy(
        EnemyActor enemy)
    {
        if (enemy == null ||
            !boundEnemies.Add(enemy))
        {
            return;
        }

        enemyDamageSequenceByTarget[enemy] = 0;

        enemy.DamageReceived +=
            HandleEnemyDamaged;
        enemy.Healed += HandleEnemyHealed;
        enemy.ShieldGranted += HandleEnemyShieldGranted;
        enemy.ShieldDamaged += HandleEnemyShieldDamaged;
        if (enemy.TryGetComponent(out EnemyStagger stagger))
            stagger.StaggerApplied += HandleStaggerApplied;

        enemy.Defeated +=
            HandleEnemyDefeated;
    }

    private void UnbindEnemy(
        EnemyActor enemy)
    {
        if (enemy == null)
        {
            return;
        }

        enemy.DamageReceived -=
            HandleEnemyDamaged;
        enemy.Healed -= HandleEnemyHealed;
        enemy.ShieldGranted -= HandleEnemyShieldGranted;
        enemy.ShieldDamaged -= HandleEnemyShieldDamaged;
        if (enemy.TryGetComponent(out EnemyStagger stagger))
            stagger.StaggerApplied -= HandleStaggerApplied;

        enemy.Defeated -=
            HandleEnemyDefeated;

        boundEnemies.Remove(enemy);
        enemyDamageSequenceByTarget.Remove(enemy);
    }

    private void UnbindAllEnemies()
    {
        List<EnemyActor> snapshot =
            new List<EnemyActor>(
                boundEnemies
            );

        foreach (EnemyActor enemy in snapshot)
            UnbindEnemy(enemy);

        boundEnemies.Clear();
        enemyDamageSequenceByTarget.Clear();
    }

    private void HandlePlayerDamaged(
        PlayerActor player,
        int actualDamage)
    {
        if (actualDamage <= 0 ||
            playerTextAnchor == null)
        {
            return;
        }

        ShowText(
            $"-{actualDamage}",
            CombatTextKind.Damage,
            playerTextAnchor,
            playerTextOffset
        );
    }

    private void HandlePlayerShieldDamaged(PlayerActor player, int actualDamage)
    {
        if (actualDamage <= 0 || playerTextAnchor == null) return;

        ShowShieldLoss(playerTextAnchor, player.CurrentShield, actualDamage, playerTextOffset, new Vector2(28f, 0f));
    }

    private void HandlePlayerHealed(
        PlayerActor player,
        int actualHealing)
    {
        if (actualHealing <= 0 ||
            playerTextAnchor == null)
        {
            return;
        }

        ShowText(
            $"+{actualHealing}",
            CombatTextKind.Healing,
            playerTextAnchor,
            playerTextOffset
        );
    }

    private void HandlePlayerShieldGranted(PlayerActor player, int amount)
    {
        if (amount > 0) ShowText($"+{amount}", CombatTextKind.Shield,
            playerTextAnchor, playerTextOffset + new Vector2(22, 0));
    }

    private void HandleEnemyHealed(EnemyActor enemy, int amount)
    {
        if (enemy != null && amount > 0) ShowText($"+{amount}", CombatTextKind.Healing,
            enemy.transform, enemyTextOffset);
    }

    private void HandleEnemyShieldGranted(EnemyActor enemy, int amount)
    {
        if (enemy != null && amount > 0) ShowText($"+{amount}", CombatTextKind.Shield,
            enemy.transform, enemyTextOffset + new Vector2(22, 10));
    }

    private void HandleEnemyShieldDamaged(EnemyActor enemy, int amount)
    {
        if (enemy != null && amount > 0)
            ShowShieldLoss(enemy.transform, enemy.CurrentShield, amount, enemyTextOffset, new Vector2(22, 10));
    }

    private void ShowShieldLoss(Transform anchor, int remaining, int actualLoss, Vector2 origin, Vector2 offset)
    {
        // One receipt for the actual shield loss. No second hit, even on a break.
        if (remaining == 0)
            ShowText($"BREAK -{actualLoss}", CombatTextKind.Block, anchor, origin - Vector2.up * 14f);
        else
            ShowText($"-{actualLoss}", CombatTextKind.Shield, anchor, origin + offset);
    }

    private void HandleStaggerApplied(EnemyStagger stagger, float duration, float remaining)
    {
        // A lethal hit can fill the meter too. Only label a stagger on a
        // surviving target. Pin the word near the feet, clear of the attack clock.
        var enemy = stagger.EnemyActor;
        if (!enemy || enemy.CurrentHealth <= 0 || !stagger.IsStaggered) return;
        var bar = enemy.GetComponentInParent<EnemySlotUI>()?.CombatBarRect;
        var position = bar ? bar.TransformPoint(new Vector2(bar.rect.center.x, bar.rect.yMax)) : enemy.transform.position;
        ShowTextAtWorldPosition("STAGGER", CombatTextKind.Stagger, position, Vector2.up * 14f, Vector2.zero, bar);
    }

    private void HandleEnemyDamaged(
        EnemyActor enemy,
        int actualDamage)
    {
        if (enemy == null ||
            actualDamage <= 0)
        {
            return;
        }

        Vector2 damageTravelOffset =
            GetNextEnemyDamageTravelOffset(
                enemy
            );

        ShowText(
            $"-{actualDamage}",
            CombatTextKind.Damage,
            enemy.transform,
            enemyTextOffset,
            damageTravelOffset
        );
    }

    /*
     * Alternate left/right on every hit, then widen the fan every pair.
     * After all eight horizontal lanes are used, reuse them slightly
     * higher. The style's existing +/-4 px jitter is still added by
     * FloatingCombatText, preventing repeated lanes from looking rigid.
     */
    private Vector2 GetNextEnemyDamageTravelOffset(
        EnemyActor enemy)
    {
        if (!enemyDamageSequenceByTarget.TryGetValue(
                enemy,
                out int sequenceIndex))
        {
            sequenceIndex = 0;
        }

        enemyDamageSequenceByTarget[enemy] =
            sequenceIndex + 1;

        bool travelLeft =
            sequenceIndex % 2 == 0;

        int pairIndex =
            sequenceIndex / 2;

        int horizontalBand =
            pairIndex %
            EnemyDamageHorizontalSpreadBands;

        float horizontalMagnitude =
            EnemyDamageBaseHorizontalSpread +
            horizontalBand *
            EnemyDamageHorizontalSpreadStep;

        float horizontalTravel =
            travelLeft
                ? -horizontalMagnitude
                : horizontalMagnitude;

        int verticalTier =
            (
                pairIndex /
                EnemyDamageHorizontalSpreadBands
            ) %
            EnemyDamageVerticalTierCount;

        float verticalTravel =
            verticalTier *
            EnemyDamageVerticalTierStep;

        return new Vector2(
            horizontalTravel,
            verticalTravel
        );
    }

    private void HandleEnemyDefeated(
        EnemyActor enemy)
    {
        UnbindEnemy(enemy);
    }

    public static void ShowText(
        string displayedText,
        Vector3 worldPosition,
        CombatTextKind kind,
        bool useEnemyOffset)
    {
        CombatTextController controller =
            Object.FindFirstObjectByType<
                CombatTextController
            >();

        if (controller == null)
        {
            return;
        }

        string resolvedText = displayedText;

        if (kind == CombatTextKind.Poison &&
            !string.IsNullOrWhiteSpace(displayedText) &&
            !displayedText.StartsWith("-"))
        {
            resolvedText = $"-{displayedText}";
        }

        controller.ShowTextAtWorldPosition(
            resolvedText,
            kind,
            worldPosition,
            useEnemyOffset
                ? controller.enemyTextOffset
                : Vector2.zero
        );
    }

    public void ShowText(
        string displayedText,
        CombatTextKind kind,
        Transform anchor,
        Vector2 localOffset)
    {
        ShowText(
            displayedText,
            kind,
            anchor,
            localOffset,
            Vector2.zero
        );
    }

    private void ShowText(
        string displayedText,
        CombatTextKind kind,
        Transform anchor,
        Vector2 localOffset,
        Vector2 additionalTravelDistance)
    {
        if (anchor == null ||
            string.IsNullOrWhiteSpace(
                displayedText
            ))
        {
            return;
        }

        ShowTextAtWorldPosition(
            displayedText,
            kind,
            anchor.position,
            localOffset,
            additionalTravelDistance
        );
    }

    public void ShowTextAtWorldPosition(
        string displayedText,
        CombatTextKind kind,
        Vector3 worldPosition,
        Vector2 localOffset)
    {
        ShowTextAtWorldPosition(
            displayedText,
            kind,
            worldPosition,
            localOffset,
            Vector2.zero
        );
    }

    private void ShowTextAtWorldPosition(
        string displayedText,
        CombatTextKind kind,
        Vector3 worldPosition,
        Vector2 localOffset,
        Vector2 additionalTravelDistance,
        RectTransform laneBar = null)
    {
        if (!TryConvertToLayerPosition(
                worldPosition,
                out Vector2 layerPosition))
        {
            return;
        }

        CombatTextStyle style =
            styleLibrary.GetStyle(kind);

        if (style == null)
        {
            Debug.LogError(
                $"No combat-text style exists for {kind}.",
                styleLibrary
            );

            return;
        }

        FloatingCombatText instance =
            GetTextInstance();

        instance.Play(
            displayedText,
            style,
            layerPosition + localOffset,
            additionalTravelDistance,
            ReleaseText
        );
        if (laneBar) instance.PinToLane(laneBar, localOffset);
    }

    private bool TryConvertToLayerPosition(
        Vector3 worldPosition,
        out Vector2 localPosition)
    {
        localPosition =
            Vector2.zero;

        if (combatTextLayer == null)
        {
            return false;
        }

        Vector3 localPoint =
            combatTextLayer.InverseTransformPoint(
                worldPosition
            );

        localPosition =
            new Vector2(
                localPoint.x,
                localPoint.y
            );

        return true;
    }

    private FloatingCombatText
        GetTextInstance()
    {
        while (availableTexts.Count > 0)
        {
            FloatingCombatText existing =
                availableTexts.Dequeue();

            if (existing != null)
            {
                return existing;
            }
        }

        return CreateTextInstance();
    }

    private FloatingCombatText
        CreateTextInstance()
    {
        FloatingCombatText instance =
            Instantiate(
                floatingTextPrefab,
                combatTextLayer,
                false
            );

        instance.gameObject.SetActive(false);

        return instance;
    }

    private void ReleaseText(
        FloatingCombatText instance)
    {
        if (instance == null)
        {
            return;
        }

        instance.gameObject.SetActive(false);

        instance.transform.SetParent(
            combatTextLayer,
            false
        );

        availableTexts.Enqueue(
            instance
        );
    }

    private void PrewarmPool()
    {
        for (int index = 0;
             index < prewarmCount;
             index++)
        {
            FloatingCombatText instance =
                CreateTextInstance();

            availableTexts.Enqueue(
                instance
            );
        }
    }

    private bool ValidateReferences()
    {
        ResolveCanvas();

        bool isValid = true;

        if (rootCanvas == null)
        {
            Debug.LogError(
                "CombatTextController requires a Canvas.",
                this
            );

            isValid = false;
        }

        if (combatTextLayer == null)
        {
            Debug.LogError(
                "CombatTextController requires a " +
                "CombatTextLayer.",
                this
            );

            isValid = false;
        }

        if (floatingTextPrefab == null)
        {
            Debug.LogError(
                "CombatTextController requires a " +
                "FloatingCombatText prefab.",
                this
            );

            isValid = false;
        }

        if (styleLibrary == null)
        {
            Debug.LogError(
                "CombatTextController requires a " +
                "CombatTextStyleLibrary.",
                this
            );

            isValid = false;
        }

        if (playerActor == null)
        {
            Debug.LogError(
                "CombatTextController requires a PlayerActor.",
                this
            );

            isValid = false;
        }

        if (playerTextAnchor == null)
        {
            Debug.LogError(
                "CombatTextController requires a " +
                "Player Text Anchor.",
                this
            );

            isValid = false;
        }

        if (waveController == null)
        {
            Debug.LogError(
                "CombatTextController requires a " +
                "WaveController.",
                this
            );

            isValid = false;
        }

        return isValid;
    }
}

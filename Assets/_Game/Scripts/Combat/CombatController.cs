using System;
using System.Collections.Generic;
using UnityEngine;

public sealed class GemDamageContext
{
    public PlayerActor Player { get; }
    public BoardClearContext ClearContext { get; }
    public GemType GemType => ClearContext.GemType;
    public int GemCount => ClearContext.GemCount;
    public int CascadeDepth => ClearContext.CascadeDepth;
    public BoardClearSource ClearSource => ClearContext.Source;
    public BoardMatchType MatchType => ClearContext.MatchType;
    public int OriginalDamage { get; }
    public int Damage { get; set; }
    public bool IsCancelled { get; private set; }

    public GemDamageContext(
        PlayerActor player,
        BoardClearContext clearContext,
        int damage)
    {
        Player = player;
        ClearContext = clearContext;
        OriginalDamage = Mathf.Max(0, damage);
        Damage = OriginalDamage;
    }

    public void Cancel()
    {
        IsCancelled = true;
        Damage = 0;
    }
}

[DisallowMultipleComponent]
public sealed class CombatController : MonoBehaviour
{
    [Header("Combat References")]
    [SerializeField]
    private PlayerActor playerActor;

    [SerializeField]
    private WaveController waveController;

    [Header("Per-Gem Damage")]
    [SerializeField, Min(0)]
    [Tooltip(
        "Base damage caused by each rewardable colored " +
        "gem cleared through any source."
    )]
    private int damagePerGem = 10;

    [SerializeField, Range(0f, 1f)]
    [Tooltip(
        "Extra damage for each cascade depth. " +
        "0.20 means twenty percent per depth."
    )]
    private float cascadeDamageBonusPerDepth = 0.20f;

    [Header("Poison")]
    [SerializeField, Min(0.05f)]
    [Tooltip("How long Poison Bomb poison remains active.")]
    private float poisonDuration = 7f;

    [SerializeField, Min(0.05f)]
    [Tooltip("Seconds between poison damage ticks.")]
    private float poisonTickInterval = 1f;

    [SerializeField, Min(1)]
    [Tooltip(
        "Prototype damage dealt by each poison tick. " +
        "This is intentionally data-tunable for later balance passes."
    )]
    private int poisonTickDamage = 5;

    [Header("Healing Bomb")]
    [SerializeField, Min(1)]
    [Tooltip(
        "Prototype HP restored by each activated Healing Bomb. " +
        "This is intentionally data-tunable for later balance passes."
    )]
    private int healingBombHealAmount = 30;

    [Header("Shield Bomb")]
    [SerializeField, Min(1)]
    [Tooltip(
        "Shield granted by each activated Shield Bomb. PlayerActor owns " +
        "the maximum shield cap and damage-reduction rules."
    )]
    private int shieldBombShieldAmount = 30;

    [Header("Prototype Debugging")]
    [SerializeField]
    private GemType debugGemType;

    [SerializeField, Min(1)]
    private int debugGemCount = 3;

    [SerializeField, Min(0)]
    private int debugCascadeDepth;

    public event Action<GemDamageContext> BeforeGemDamage;
    public event Action<GemDamageContext, int> GemDamageResolved;
    // Actual receiving actor and HP loss; shield-only hits still report zero HP.
    // The clear context retains the originally matched gem color/source.
    public event Action<EnemyActor, GemDamageContext, int>
        EnemyDamagedByGemClear;

    public PlayerActor PlayerActor => playerActor;
    public WaveController WaveController => waveController;

    public bool ResolveGemClear(BoardClearContext clearContext) => ResolveLineGemClear(clearContext, 0, 0);

    internal bool ResolveLineGemClear(BoardClearContext clearContext, int lineBonus, int agedGems)
    {
        if (!CanResolveCombat() || clearContext.GemCount <= 0)
        {
            return false;
        }

        int calculatedDamage = CalculateGemClearDamage(clearContext);
        calculatedDamage = RunCardEffects.Live?.GroupDamage(calculatedDamage, clearContext.GemCount) ?? calculatedDamage;
        calculatedDamage += lineBonus + Mathf.RoundToInt(calculatedDamage * .25f * agedGems / clearContext.GemCount);
        return ResolveGemDamage(clearContext, calculatedDamage);
    }

    public bool ResolveFixedGemDamage(
        BoardClearContext clearContext,
        int fixedDamage)
    {
        if (!CanResolveCombat() ||
            clearContext.GemCount <= 0 ||
            fixedDamage <= 0)
        {
            return false;
        }

        return ResolveGemDamage(clearContext, fixedDamage);
    }

    private bool ResolveGemDamage(
        BoardClearContext clearContext,
        int requestedDamage)
    {
        int safeDamage = Mathf.Max(0, requestedDamage);

        if (safeDamage <= 0)
        {
            return false;
        }

        GemDamageContext damageContext =
            new GemDamageContext(
                playerActor,
                clearContext,
                safeDamage
            );

        BeforeGemDamage?.Invoke(damageContext);

        var zone = RunSession.Current?.Zone;
        if (zone != null)
            damageContext.Damage = Mathf.RoundToInt(damageContext.Damage * zone.EligibleDamageMultiplier(clearContext));

        if (damageContext.IsCancelled)
        {
            return false;
        }

        damageContext.Damage = Mathf.Max(0, damageContext.Damage);

        if (damageContext.Damage == 0)
        {
            return false;
        }

        List<EnemyActor> enemySnapshot =
            new List<EnemyActor>(waveController.ActiveEnemies);

        // Freeze eligible recipients for this clear. A later cascade is a new receipt.
        enemySnapshot.RemoveAll(e => e == null || e.IsProtectedByTaunt);
        int enemiesHit = 0;

        foreach (EnemyActor enemy in enemySnapshot)
        {
            if (enemy == null ||
                enemy.IsDefeated ||
                !enemy.IsInitialized ||
                enemy.AssignedGemType != clearContext.GemType)
            {
                continue;
            }

            int resolvedTargetDamage =
                RunUpgradeResolver.ResolveEnemyDamage(
                    damageContext.Damage,
                    enemy
                );

            if (resolvedTargetDamage <= 0)
            {
                continue;
            }

            var cards = RunCardEffects.Live;
            var previousColor = cards?.DamageColor;
            if (cards != null) cards.DamageColor = clearContext.GemType;
            EnemyDamageResult result;
            try { result = enemy.ResolveDirectDamage(resolvedTargetDamage); }
            finally { if (cards != null) cards.DamageColor = previousColor; }

            if (!result.Applied)
            {
                continue;
            }

            EnemyActor damagedEnemy = result.Recipient;
            int actualDamage = result.HealthDamage;
            string damagedEnemyName = damagedEnemy != null && damagedEnemy.Definition != null
                ? damagedEnemy.Definition.DisplayName
                : "defeated enemy";

            enemiesHit++;
            if (clearContext.IsFixedDamageExplosionCenter) RunCardEffects.Live?.CenterHit(damagedEnemy);

            EnemyDamagedByGemClear?.Invoke(
                damagedEnemy,
                damageContext,
                actualDamage
            );

            Debug.Log(
                $"{clearContext.GemCount} " +
                $"{clearContext.GemType} gem(s) from " +
                $"{clearContext.Source} dealt " +
                $"{actualDamage} damage to " +
                $"{damagedEnemyName}.",
                damagedEnemy
            );
        }

        GemDamageResolved?.Invoke(damageContext, enemiesHit);

        if (enemiesHit == 0)
        {
            Debug.Log(
                $"{clearContext.GemCount} " +
                $"{clearContext.GemType} gem(s) were " +
                $"cleared through {clearContext.Source}, " +
                "but no active enemy had that weakness.",
                this
            );
        }

        return enemiesHit > 0;
    }

    public int ApplyPoisonToAllEnemies()
    {
        if (!CanResolveCombat())
        {
            return 0;
        }

        float effectiveDuration =
            RunUpgradeResolver.ResolvePoisonDuration(poisonDuration);
        int effectiveTickDamage =
            RunUpgradeResolver.ResolvePoisonTickDamage(poisonTickDamage);

        List<EnemyActor> enemySnapshot =
            new List<EnemyActor>(waveController.ActiveEnemies);

        enemySnapshot.RemoveAll(e => e == null || e.IsProtectedByTaunt);
        int enemiesPoisoned = 0;

        foreach (EnemyActor enemy in enemySnapshot)
        {
            if (enemy == null ||
                !enemy.IsInitialized ||
                enemy.IsDefeated)
            {
                continue;
            }

            EnemyPoisonStatus poisonStatus =
                enemy.GetComponent<EnemyPoisonStatus>();

            if (poisonStatus == null)
            {
                poisonStatus =
                    enemy.gameObject.AddComponent<EnemyPoisonStatus>();
            }

            try
            {
                EnemyPoisonStatusPresenter.EnsureInstalled(
                    enemy.gameObject,
                    poisonStatus
                );
            }
            catch (Exception exception)
            {
                Debug.LogError(
                    $"Poison presentation setup failed for " +
                    $"{enemy.name}. Gameplay Poison will continue.",
                    enemy
                );
                Debug.LogException(exception, enemy);
            }

            poisonStatus.Apply(
                effectiveDuration,
                poisonTickInterval,
                effectiveTickDamage
            );

            if (!poisonStatus.IsPoisoned)
            {
                continue;
            }

            enemiesPoisoned++;
        }

        if (enemiesPoisoned > 0)
        {
            Debug.Log(
                $"Poison applied to {enemiesPoisoned} " +
                $"active enemy/enemies for " +
                $"{effectiveDuration:0.##}s.",
                this
            );
        }

        return enemiesPoisoned;
    }

    public int HealPlayerFromBomb()
    {
        if (!CanResolvePlayerEffect())
        {
            return 0;
        }

        int actualHealing =
            playerActor.Heal(
                RunUpgradeResolver.ResolveHealingBombHealing(
                    healingBombHealAmount
                )
            );

        if (actualHealing > 0)
        {
            Debug.Log(
                $"Healing Bomb restored " +
                $"{actualHealing} HP to the player.",
                playerActor
            );
        }

        return actualHealing;
    }

    public int GrantPlayerShieldFromBomb()
    {
        if (!CanResolvePlayerEffect())
        {
            return 0;
        }

        int actualShieldGranted =
            playerActor.GrantShield(
                RunUpgradeResolver.ResolveShieldBombShield(
                    BalanceV1.Current.shieldBombBase + BalanceV1.Current.shieldBombGrowth * (playerActor.PermanentLevel - 1)
                )
            );

        if (actualShieldGranted > 0)
        {
            Debug.Log(
                $"Shield Bomb granted " +
                $"{actualShieldGranted} shield to the player.",
                playerActor
            );
        }

        return actualShieldGranted;
    }

    public int CalculateGemClearDamage(BoardClearContext clearContext)
    {
        int safeGemCount = Mathf.Max(0, clearContext.GemCount);
        float baseDamage = safeGemCount * (playerActor != null && playerActor.IsInitialized ? playerActor.GemDamage : damagePerGem);

        float cascadeMultiplier =
            1f +
            Mathf.Max(0, clearContext.CascadeDepth) *
            cascadeDamageBonusPerDepth;

        int calculatedDamage = Mathf.Max(
            0,
            Mathf.RoundToInt(baseDamage * cascadeMultiplier)
        );

        return RunUpgradeResolver.ResolveGemDamage(
            calculatedDamage,
            clearContext
        );
    }

    private bool CanResolvePlayerEffect()
    {
        if (playerActor == null)
        {
            Debug.LogError(
                "CombatController requires a PlayerActor.",
                this
            );
            return false;
        }

        // Bombs commit their utility effect at shatter, after clear damage.
        // The last enemy may already have ended the wave while that same
        // board resolution is still running. Player rewards need no enemy.
        return playerActor.IsInitialized && !playerActor.IsDefeated;
    }

    private bool CanResolveCombat()
    {
        if (!CanResolvePlayerEffect())
        {
            return false;
        }

        if (waveController == null)
        {
            Debug.LogError(
                "CombatController requires a WaveController.",
                this
            );
            return false;
        }

        // Enemy damage and poison must still belong to an active encounter.
        return waveController.IsWaveActive;
    }

    private void OnValidate()
    {
        damagePerGem = Mathf.Max(0, damagePerGem);
        cascadeDamageBonusPerDepth =
            Mathf.Max(0f, cascadeDamageBonusPerDepth);
        poisonDuration = Mathf.Max(0.05f, poisonDuration);
        poisonTickInterval = Mathf.Max(0.05f, poisonTickInterval);
        poisonTickDamage = Mathf.Max(1, poisonTickDamage);
        healingBombHealAmount = Mathf.Max(1, healingBombHealAmount);
        shieldBombShieldAmount = Mathf.Max(1, shieldBombShieldAmount);
        debugGemCount = Mathf.Max(1, debugGemCount);
        debugCascadeDepth = Mathf.Max(0, debugCascadeDepth);
    }

#if UNITY_EDITOR
    [ContextMenu("Prototype/Resolve Debug Gem Clear")]
    private void DebugResolveGemClear()
    {
        if (!Application.isPlaying)
        {
            return;
        }

        BoardClearContext clearContext =
            new BoardClearContext(
                debugGemType,
                debugGemCount,
                debugCascadeDepth,
                BoardClearSource.Match,
                BoardMatchType.Other
            );

        ResolveGemClear(clearContext);
    }

    [ContextMenu("Prototype/Match First Enemy Weakness")]
    private void DebugMatchFirstEnemyWeakness()
    {
        if (!Application.isPlaying || waveController == null)
        {
            return;
        }

        foreach (EnemyActor enemy in waveController.ActiveEnemies)
        {
            if (enemy == null || enemy.IsDefeated)
            {
                continue;
            }

            BoardClearContext clearContext =
                new BoardClearContext(
                    enemy.AssignedGemType,
                    debugGemCount,
                    debugCascadeDepth,
                    BoardClearSource.Match,
                    BoardMatchType.Other
                );

            ResolveGemClear(clearContext);
            return;
        }
    }
#endif
}

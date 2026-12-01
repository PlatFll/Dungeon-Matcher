using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RoyalDecreeRuntime :
    MonoBehaviour,
    IPlayerAbilityRuntime,
    IBoardClearDrivenEnemyHitSource
{
    [Header("References")]
    [SerializeField]
    private BoardController boardController;

    [SerializeField]
    private WaveController waveController;

    private RoyalDecreeAbilityDefinition activeDefinition;
    private EnemyActor currentTarget;
    private Coroutine durationCoroutine;
    private float abilityEndTime;
    private int moveRemaining, moveApplied;
    public int RemainingMoves => moveRemaining;
    public int AppliedMove => moveApplied;
    public void RestoreMoveExpiry(int applied) { moveApplied = applied; }
    public void ExpireAcceptedMove(int move)
    {
        if (!CombatMoveClock.MoveEffects || !IsActive || move <= moveApplied) return;
        if (--moveRemaining <= 0) ExpireNaturally();
        else StateChanged?.Invoke();
    }

    public event Action StateChanged;
    public event Action<EnemyActor> TargetChanged;
    public event Action<EnemyActor, int, BoardClearContext> HitResolved;

    public bool IsActive { get; private set; }
    public void RestoreContinuation(float remaining, EnemyActor target, CharacterAbilityDefinition definition)
    {
        Cancel();
        if(remaining<=0 || !(definition is RoyalDecreeAbilityDefinition royal)) return;
        activeDefinition=royal; IsActive=true; abilityEndTime=Time.time+remaining;
        SetTarget(target);
        if (CombatMoveClock.MoveEffects) { moveRemaining=Mathf.CeilToInt(remaining); moveApplied=CombatMoveClock.EffectAction; }
        else durationCoroutine=StartCoroutine(EndAfterDuration(remaining));
        StateChanged?.Invoke();
    }
    public EnemyActor CurrentTarget => currentTarget;
    public float RemainingDuration =>
        IsActive
            ? (CombatMoveClock.MoveEffects ? moveRemaining : Mathf.Max(0f, abilityEndTime - Time.time))
            : 0f;

    private void OnEnable()
    {
        ResolveReferences();
        Subscribe();
    }

    private void Start()
    {
        if (!ValidateReferences())
        {
            enabled = false;
        }
    }

    private void OnDisable()
    {
        Cancel();
        Unsubscribe();
    }

    public bool Supports(CharacterAbilityDefinition definition)
    {
        return definition is RoyalDecreeAbilityDefinition;
    }

    public bool CanActivate(CharacterAbilityDefinition definition)
    {
        return
            !IsActive &&
            definition is RoyalDecreeAbilityDefinition &&
            boardController != null &&
            waveController != null &&
            waveController.IsWaveActive &&
            HasAliveEnemy();
    }

    public bool TryActivate(CharacterAbilityDefinition definition)
    {
        if (!(definition is RoyalDecreeAbilityDefinition royalDefinition) ||
            !CanActivate(definition))
        {
            return false;
        }

        EnemyActor selectedTarget = FindRandomAliveEnemy();

        if (selectedTarget == null)
        {
            return false;
        }

        var cards = RunCardEffects.Live;
        if (cards != null)
        {
            cards.State.wax = cards.State.heir = cards.State.gavel = false;
            cards.State.audienceRemainder = 0;
            cards.State.decreeColors = 0;
        }
        activeDefinition = royalDefinition;
        IsActive = true;

        float resolvedDuration =
            RunUpgradeResolver.ResolveRoyalDecreeDuration(
                activeDefinition.Duration,
                activeDefinition
            );

        abilityEndTime = Time.time + resolvedDuration;
        SetTarget(selectedTarget);

        if (durationCoroutine != null)
        {
            StopCoroutine(durationCoroutine);
        }

        if (CombatMoveClock.MoveEffects)
        {
            moveRemaining = CombatMoveClock.Unified
                ? RunUpgradeResolver.ResolveRoyalDecreeMoves(activeDefinition.UnifiedDurationMoves)
                : 3 + Mathf.Min(1, RunUpgradeRuntime.Current?.GetStackCount("longer_reign") ?? 0);
            moveApplied = CombatMoveClock.EffectAction;
        }
        else durationCoroutine = StartCoroutine(EndAfterDuration(resolvedDuration));

        StateChanged?.Invoke();
        return true;
    }

    public void Cancel()
    {
        if (durationCoroutine != null)
        {
            StopCoroutine(durationCoroutine);
            durationCoroutine = null;
        }

        FinishAbility();
    }

    private IEnumerator EndAfterDuration(float duration)
    {
        yield return new WaitForSeconds(Mathf.Max(0.1f, duration));
        durationCoroutine = null;
        ExpireNaturally();
    }

    private void ExpireNaturally()
    {
        if (currentTarget != null && !currentTarget.IsDefeated && RunCardEffects.Live?.Has(RunUpgradeMechanic.EmptyThrone) == true)
            RunCardEffects.Live.State.emptyThrone = true;
        FinishAbility();
    }

    private void FinishAbility()
    {
        bool wasActive = IsActive;
        IsActive = false;
        abilityEndTime = 0f;
        moveRemaining = 0;
        activeDefinition = null;
        SetTarget(null);

        if (wasActive)
        {
            StateChanged?.Invoke();
        }
    }

    private void Subscribe()
    {
        if (boardController != null)
        {
            boardController.BoardClearResolved -= HandleBoardClearResolved;
            boardController.BoardClearResolved += HandleBoardClearResolved;
        }

        if (waveController != null)
        {
            waveController.EnemySpawned -= HandleEnemySpawned;
            waveController.EnemySpawned += HandleEnemySpawned;
            waveController.WaveStarted -= HandleWaveStarted;
            waveController.WaveStarted += HandleWaveStarted;
            waveController.WaveCompleted -= HandleWaveCompleted;
            waveController.WaveCompleted += HandleWaveCompleted;
        }
    }

    private void Unsubscribe()
    {
        if (boardController != null)
        {
            boardController.BoardClearResolved -= HandleBoardClearResolved;
        }

        if (waveController != null)
        {
            waveController.EnemySpawned -= HandleEnemySpawned;
            waveController.WaveStarted -= HandleWaveStarted;
            waveController.WaveCompleted -= HandleWaveCompleted;
        }
    }

    private void HandleBoardClearResolved(BoardClearContext context)
    {
        if (!IsActive ||
            activeDefinition == null ||
            context.GemCount <= 0)
        {
            return;
        }

        var cards = RunCardEffects.Live;
        if (cards?.ManualGroup == true && currentTarget != null && !currentTarget.IsDefeated)
        {
            if (!cards.State.wax && cards.Has(RunUpgradeMechanic.WaxWarrant))
            {
                cards.State.wax = true;
                currentTarget.GetComponent<EnemyStagger>()?.RegisterDamage(8);
            }
            if (!cards.ivoryPaid && currentTarget != null && currentTarget.AssignedGemType == context.GemType && cards.Has(RunUpgradeMechanic.IvoryStandard))
            { cards.ivoryPaid = true; cards.Shield(5); }
            if (!cards.decreeMoveColor && cards.Has(RunUpgradeMechanic.CourtColors) && cards.State.decreeColors >= 0)
            {
                cards.decreeMoveColor = true;
                cards.State.decreeColors |= 1 << cards.MainColor;
                if (RunCardEffects.CountColors(cards.State.decreeColors) >= 3)
                { cards.Energy(10); cards.State.decreeColors = -1; }
            }
        }
        int requestedDamagePerGem =
            CombatMoveClock.MoveEffects && !CombatMoveClock.Unified ? 5 : activeDefinition.CalculateDamagePerGem(context);

        requestedDamagePerGem =
            RunUpgradeResolver.ResolveRoyalDecreeDamage(
                requestedDamagePerGem,
                activeDefinition
            );

        if (requestedDamagePerGem <= 0)
        {
            return;
        }

        for (int gemIndex = 0;
             gemIndex < context.GemCount;
             gemIndex++)
        {
            if (!IsActive || activeDefinition == null)
            {
                break;
            }

            EnsureValidTarget();

            if (currentTarget == null)
            {
                break;
            }

            EnemyActor damagedTarget = currentTarget;

            int gemDamage = requestedDamagePerGem;
            if (moveRemaining == 1 && cards?.Has(RunUpgradeMechanic.LastAudience) == true)
            {
                // Carry sub-step damage across the final volley. Rounding 35% on each
                // individual five-damage skull would erase the entire card at level one.
                cards.State.audienceRemainder += requestedDamagePerGem * 35;
                int unit = CombatAmounts.Step * 100;
                gemDamage += cards.State.audienceRemainder / unit * CombatAmounts.Step;
                cards.State.audienceRemainder %= unit;
            }
            int resolvedTargetDamage =
                RunUpgradeResolver.ResolveEnemyDamage(
                    gemDamage,
                    damagedTarget
                );

            EnemyDamageResult result =
                damagedTarget.ResolveDirectDamage(resolvedTargetDamage);

            // Keep the established HP-only hit event, but report intercepted
            // HP loss on its real recipient rather than the unchanged target.
            if (result.HealthDamage <= 0)
            {
                continue;
            }

            HitResolved?.Invoke(
                result.Recipient,
                result.HealthDamage,
                context
            );
        }
    }

    private void HandleWaveStarted(int startedWave)
    {
        StateChanged?.Invoke();
    }

    private void HandleWaveCompleted(int completedWave)
    {
        StateChanged?.Invoke();
    }

    private void HandleEnemySpawned(EnemyActor spawnedEnemy)
    {
        if (!IsActive ||
            currentTarget != null ||
            spawnedEnemy == null ||
            !spawnedEnemy.CanReceivePlayerAttack)
        {
            return;
        }

        SetTarget(spawnedEnemy);
    }

    private void HandleTargetDefeated(EnemyActor defeatedEnemy)
    {
        if (defeatedEnemy != currentTarget)
        {
            return;
        }

        if (!IsActive)
        {
            SetTarget(null);
            return;
        }

        var cards = RunCardEffects.Live;
        if (cards != null)
        {
            if (cards.Has(RunUpgradeMechanic.RoyalPardon) && cards.Player.CurrentHealth * 2L < cards.Player.MaximumHealth)
                cards.Heal(5);
            cards.State.decreeColors = 0;
            if (!cards.State.heir && cards.Has(RunUpgradeMechanic.HeirApparent))
            {
                var successor = cards.FirstEnemy(e => e != defeatedEnemy);
                if (successor != null)
                {
                    cards.State.heir = true;
                    moveRemaining = Mathf.Max(1, moveRemaining);
                    moveApplied = CombatMoveClock.EffectAction;
                    SetTarget(successor);
                    StateChanged?.Invoke();
                    return;
                }
            }
        }
        SetTarget(FindRandomAliveEnemy());
    }

    private void EnsureValidTarget()
    {
        if (currentTarget != null && currentTarget.CanReceivePlayerAttack)
        {
            return;
        }

        SetTarget(FindRandomAliveEnemy());
    }

    private void SetTarget(EnemyActor newTarget)
    {
        if (currentTarget == newTarget)
        {
            return;
        }

        if (currentTarget != null)
        {
            currentTarget.Defeated -= HandleTargetDefeated;
        }

        currentTarget = newTarget;

        if (currentTarget != null)
        {
            currentTarget.Defeated -= HandleTargetDefeated;
            currentTarget.Defeated += HandleTargetDefeated;
        }

        TargetChanged?.Invoke(currentTarget);
    }

    private bool HasAliveEnemy()
    {
        if (waveController == null)
        {
            return false;
        }

        IReadOnlyList<EnemyActor> enemies = waveController.ActiveEnemies;

        for (int index = 0; index < enemies.Count; index++)
        {
            EnemyActor enemy = enemies[index];

            if (enemy != null && enemy.CanReceivePlayerAttack)
            {
                return true;
            }
        }

        return false;
    }

    private EnemyActor FindRandomAliveEnemy()
    {
        if (waveController == null)
        {
            return null;
        }

        IReadOnlyList<EnemyActor> enemies = waveController.ActiveEnemies;
        int aliveEnemyCount = 0;

        for (int index = 0; index < enemies.Count; index++)
        {
            EnemyActor enemy = enemies[index];

            if (enemy != null && enemy.CanReceivePlayerAttack)
            {
                aliveEnemyCount++;
            }
        }

        if (aliveEnemyCount == 0)
        {
            return null;
        }

        int selectedAliveIndex =
            GameplayRandom.Range(0, aliveEnemyCount);

        for (int index = 0; index < enemies.Count; index++)
        {
            EnemyActor enemy = enemies[index];

            if (enemy == null || !enemy.CanReceivePlayerAttack)
            {
                continue;
            }

            if (selectedAliveIndex == 0)
            {
                return enemy;
            }

            selectedAliveIndex--;
        }

        return null;
    }

    private void ResolveReferences()
    {
        if (waveController == null)
        {
            waveController = GetComponentInParent<WaveController>();
        }
    }

    private bool ValidateReferences()
    {
        bool isValid = true;

        if (boardController == null)
        {
            Debug.LogError(
                "RoyalDecreeRuntime requires a BoardController.",
                this
            );
            isValid = false;
        }

        if (waveController == null)
        {
            Debug.LogError(
                "RoyalDecreeRuntime requires a WaveController.",
                this
            );
            isValid = false;
        }

        return isValid;
    }
}

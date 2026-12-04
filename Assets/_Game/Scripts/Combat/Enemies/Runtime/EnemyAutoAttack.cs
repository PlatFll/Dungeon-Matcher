using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyActor))]
public sealed class EnemyAutoAttack : MonoBehaviour
{
    [Header("Attack Settings")]
    [SerializeField]
    private bool attackAutomatically = true;

    [SerializeField]
    [Tooltip(
        "The enemy waits for its full attack interval " +
        "before performing its first attack."
    )]
    private bool waitBeforeFirstAttack = true;

    [Header("Presentation Safety")]
    [SerializeField]
    [Min(0.1f)]
    [Tooltip(
        "Maximum real-time wait for an auto-attack presentation checkpoint. " +
        "If feedback or an Animation Event is missing or interrupted, the " +
        "attack advances automatically so the enemy cannot stall forever."
    )]
    private float animationImpactTimeout = 3f;

    [Header("Runtime Debug Information")]
    [SerializeField]
    private float remainingAttackTime;

    [SerializeField, Min(0.1f)]
    [Tooltip(
        "Additional runtime speed applied to the cooldown countdown. " +
        "1 is normal speed; 1.4 counts down 40% faster."
    )]
    private float runtimeAttackSpeedMultiplier = 1f;

    [SerializeField]
    private bool isRunning;

    [SerializeField]
    private bool isWaitingForAnimationImpact;

    [SerializeField]
    private bool isWaitingForPresentationImpact;

    [SerializeField]
    private bool isWaitingForPresentationCompletion;

    [SerializeField]
    private bool isAttackSequenceInProgress;

    [SerializeField]
    private int pendingAttackDamage;

    [SerializeField]
    private bool pendingHitFinishesSequence;

    [SerializeField]
    private int activeAttackPresentationId;

    private EnemyActor enemyActor;
    private EnemyStagger enemyStagger;
    private PlayerActor playerTarget;
    private Coroutine attackCoroutine;
    private Coroutine attackSequenceCoroutine;
    private int nextAttackPresentationId;
    private object commandOwner;
    private bool commandStrike;
    private bool commandMadeReady;
    private float reservedAttackTime;
    private int unifiedRemaining, reservedUnifiedRemaining;
    public int EffectiveMoveInterval => CurrentMoveInterval(CombatMoveClock.RevisedEnemyPressure
        ? enemyActor?.Definition?.PressureAttackMoves ?? 3
        : enemyActor?.Definition?.UnifiedAttackMoves ?? 4, EffectiveMoveSpeed);
    public static int MoveInterval(int baseMoves, float speed) => Mathf.Max(2, Mathf.CeilToInt(baseMoves / Mathf.Clamp(speed, .1f, 5f)));
    // Nearest whole moves keeps ordinary 25–40% haste useful at a three-move
    // baseline. Legacy v2 keeps ceiling rounding for exact saved-run replay.
    public static int PressureMoveInterval(int baseMoves, float speed) => Mathf.Max(2, Mathf.RoundToInt(baseMoves / Mathf.Clamp(speed, .1f, 5f)));
    private static int CurrentMoveInterval(int baseMoves, float speed) => CombatMoveClock.RevisedEnemyPressure
        ? PressureMoveInterval(baseMoves, speed) : MoveInterval(baseMoves, speed);
    private float EffectiveMoveSpeed
    {
        get
        {
            float speed = runtimeAttackSpeedMultiplier;
            foreach (float value in speedModifiers.Values) speed = Mathf.Max(speed, value);
            return speed;
        }
    }
    private void RefreshMoveSpeed(int previousInterval)
    {
        if (CombatMoveClock.Unified && RunSession.Current?.Continuation?.IsRestoring != true &&
            isRunning && unifiedRemaining > 0 && EffectiveMoveInterval < previousInterval)
            unifiedRemaining = Mathf.Max(1, unifiedRemaining - (previousInterval - EffectiveMoveInterval));
    }
    private bool resumeCooldown;
    private bool commandedAttackStarting;
    private bool isStopping;
    private float commandDamageMultiplier = 1f;
    private readonly Dictionary<object, float> damageModifiers = new Dictionary<object, float>();
    private readonly Dictionary<object, float> speedModifiers = new Dictionary<object, float>();
    private readonly Dictionary<object, float> nextSequenceModifiers = new Dictionary<object, float>();
    private readonly HashSet<object> activeSequenceModifierOwners = new HashSet<object>();
    private readonly HashSet<object> actionPauses = new HashSet<object>();
    public bool HasCommandReservation => commandOwner != null;
    public bool IsPausedByAction => actionPauses.Count > 0;
    public void AdvanceAcceptedMove()
    {
        if (!CombatMoveClock.MoveBasics || !isRunning || IsPausedByAction || IsPausedByStagger || commandOwner != null) return;
        if (CombatMoveClock.Unified) unifiedRemaining = Mathf.Max(0, unifiedRemaining - 1);
        else remainingAttackTime = Mathf.Max(0, remainingAttackTime - Mathf.Clamp(runtimeAttackSpeedMultiplier * Product(speedModifiers), .1f, 5f));
    }
    public void AdvanceReadinessWithoutAttack()
    {
        if (!isRunning || enemyActor == null || enemyActor.IsDefeated ||
            enemyActor.HasAnimationActionInProgress || IsPausedByAction || commandOwner != null) return;
        if (CombatMoveClock.Unified)
        {
            if (unifiedRemaining > 1) unifiedRemaining--;
        }
        else if (remainingAttackTime > 1)
            remainingAttackTime = Mathf.Max(1, remainingAttackTime - 1);
    }
    public bool TryPerformAcceptedMoveAttack()
    {
        if (!CombatMoveClock.MoveBasics || !isRunning || RemainingAttackTime > 0 || !CanPerformAttack()) return false;
        // Reset before callbacks, so a synchronous command cannot duplicate this readiness.
        remainingAttackTime = enemyActor.Definition.AttackMoves;
        if (CombatMoveClock.Unified) unifiedRemaining = EffectiveMoveInterval;
        return PerformAttackImmediately();
    }
    public void SetActionPaused(object owner, bool paused)
    {
        if (owner == null) return;
        if (paused) actionPauses.Add(owner); else actionPauses.Remove(owner);
    }
    public event Action<EnemyAutoAttack> NextSequenceModifiersChanged;
    public bool HasNextSequenceModifier(object owner) => nextSequenceModifiers.ContainsKey(owner);
    public bool IsSequenceUsingModifier(object owner) => owner != null && activeSequenceModifierOwners.Contains(owner);
    public bool CanCaptureContinuation => !isAttackSequenceInProgress && commandOwner==null;
    public void CaptureContinuation(EnemyCombatSnapshot saved)
    {
        saved.attackRemaining=remainingAttackTime; saved.attackSpeed=runtimeAttackSpeedMultiplier;
        saved.attackRunning=isRunning;
        saved.unifiedAttackRemaining=unifiedRemaining;
    }
    public void RestoreContinuation(EnemyCombatSnapshot saved)
    {
        StopAttacking(); remainingAttackTime=saved.attackRemaining;
        runtimeAttackSpeedMultiplier=saved.attackSpeed; resumeCooldown=true;
        if(saved.attackRunning) TryStartAttacking();
        // StartCoroutine can consume the current frame's delta synchronously.
        remainingAttackTime=saved.attackRemaining;
        if (CombatMoveClock.Unified) unifiedRemaining=saved.unifiedAttackRemaining;
    }
    public void SetNextSequenceModifier(object owner, float multiplier)
    {
        if (owner == null) return;
        nextSequenceModifiers[owner] = Mathf.Max(1f, multiplier);
        NextSequenceModifiersChanged?.Invoke(this);
    }
    public void RemoveNextSequenceModifier(object owner)
    {
        if (owner != null && nextSequenceModifiers.Remove(owner)) NextSequenceModifiersChanged?.Invoke(this);
    }
    public void SetNormalAttackModifiers(object owner, float damage, float speed)
    {
        if (owner == null) return;
        int previousInterval = EffectiveMoveInterval;
        damageModifiers[owner] = Mathf.Max(0f, damage);
        speedModifiers[owner] = Mathf.Max(0.1f, speed);
        RefreshMoveSpeed(previousInterval);
    }
    public void RemoveNormalAttackModifiers(object owner)
    {
        if (owner == null) return;
        damageModifiers.Remove(owner);
        speedModifiers.Remove(owner);
    }
    private static float Product(Dictionary<object, float> modifiers)
    {
        float result = 1f;
        foreach (float value in modifiers.Values) result *= value;
        return result;
    }
    private int contactInSequence;
    private int puppetSequence;
    private float ConsumeSequenceDamageMultiplier()
    {
        contactInSequence = 0;
        puppetSequence++;
        float result = Product(damageModifiers) * Product(nextSequenceModifiers) * commandDamageMultiplier;
        activeSequenceModifierOwners.Clear();
        foreach (var entry in nextSequenceModifiers) activeSequenceModifierOwners.Add(entry.Key);
        nextSequenceModifiers.Clear();
        NextSequenceModifiersChanged?.Invoke(this);
        return result;
    }
    public bool IsCommandReservedBy(object owner) => owner != null && ReferenceEquals(commandOwner, owner);

    public bool TryReserveCommand(object owner, bool makeReady = false)
    {
        if (owner == null || commandOwner != null || !CanPerformAttack(reservingCommand: true) ||
            enemyActor.HasAnimationActionInProgress) return false;
        commandOwner = owner;
        commandStrike = false;
        commandMadeReady = makeReady;
        reservedAttackTime = remainingAttackTime;
        reservedUnifiedRemaining = unifiedRemaining;
        if (makeReady) remainingAttackTime = 0f;
        if (makeReady && CombatMoveClock.Unified) unifiedRemaining = 0;
        if (attackCoroutine != null) StopCoroutine(attackCoroutine);
        attackCoroutine = null;
        return true;
    }

    public bool PerformCommandStrike(object owner, float damageMultiplier = 1f)
    {
        if (owner == null || !ReferenceEquals(commandOwner, owner) || commandStrike) return false;
        // Mark consumption before callbacks can synchronously cancel the owner.
        commandStrike = true;
        commandedAttackStarting = true;
        commandDamageMultiplier = Mathf.Max(0f, damageMultiplier);
        bool accepted = PerformAttackImmediately();
        if (accepted) CombatMoveClock.RecordCommandedBasic(enemyActor);
        commandDamageMultiplier = 1f;
        commandedAttackStarting = false;
        if (ReferenceEquals(commandOwner, owner)) commandStrike = accepted;
        return accepted;
    }

    public void ReleaseCommand(object owner)
    {
        if (owner == null || !ReferenceEquals(commandOwner, owner)) return;
        if (commandStrike)
        {
            CancelAttackSequence();
            remainingAttackTime = enemyActor != null ? (CombatMoveClock.MoveBasics ? enemyActor.Definition.AttackMoves : enemyActor.AttackInterval) : 0f;
            if (CombatMoveClock.Unified) unifiedRemaining = EffectiveMoveInterval;
        }
        else if (commandMadeReady) { remainingAttackTime = reservedAttackTime; unifiedRemaining = reservedUnifiedRemaining; }
        commandMadeReady = false;
        commandOwner = null;
        resumeCooldown = true;
        if (attackAutomatically) TryStartAttacking();
    }

    public event Action<EnemyAutoAttack>
        AttackStarted;

    public event Action<
        EnemyAutoAttack,
        int,
        bool
    > AttackResolved;

    public EnemyActor EnemyActor =>
        enemyActor;

    public PlayerActor PlayerTarget =>
        playerTarget;

    public float RemainingAttackTime =>
        CombatMoveClock.Unified ? unifiedRemaining : remainingAttackTime;

    public float RuntimeAttackSpeedMultiplier =>
        runtimeAttackSpeedMultiplier;

    public bool IsRunning =>
        isRunning;

    public bool IsWaitingForAnimationImpact =>
        isWaitingForAnimationImpact;

    public int ActiveAttackPresentationId =>
        activeAttackPresentationId;

    public bool IsAttackSequenceInProgress =>
        isAttackSequenceInProgress;

    public bool IsPausedByStagger =>
        enemyStagger != null &&
        enemyStagger.IsStaggered;

    public float CooldownNormalized
    {
        get
        {
            if (enemyActor == null ||
                enemyActor.AttackInterval <= 0f)
            {
                return 0f;
            }

            return Mathf.Clamp01(
                RemainingAttackTime /
                (CombatMoveClock.Unified ? EffectiveMoveInterval : CombatMoveClock.MoveBasics ? enemyActor.Definition.AttackMoves : enemyActor.AttackInterval)
            );
        }
    }

    private void OnEnable()
    {
        // OnDisable stops the loop; re-enabling an initialized automatic
        // attacker must restart it. Initial prefab enable is harmless because
        // CanContinueAttackLoop rejects references not assigned by Initialize.
        if (attackAutomatically)
        {
            TryStartAttacking();
        }
    }

    public void Initialize(
        EnemyActor enemy,
        PlayerActor target)
    {
        StopAttacking();
        Unsubscribe();

        enemyActor = enemy;
        playerTarget = target;
        runtimeAttackSpeedMultiplier = 1f;
        damageModifiers.Clear();
        speedModifiers.Clear();
        nextSequenceModifiers.Clear();
        activeSequenceModifierOwners.Clear();
        actionPauses.Clear();

        enemyStagger =
            GetComponent<EnemyStagger>();

        if (enemyActor == null)
        {
            Debug.LogError(
                "EnemyAutoAttack requires an EnemyActor.",
                this
            );

            return;
        }

        if (playerTarget == null)
        {
            Debug.LogError(
                $"{name} cannot attack without a " +
                "PlayerActor target.",
                this
            );

            return;
        }

        if (enemyStagger == null)
        {
            Debug.LogWarning(
                $"{name} has no EnemyStagger component. " +
                "Its attack timer cannot be paused by stagger.",
                this
            );
        }

        Subscribe();

        if (attackAutomatically)
        {
            TryStartAttacking();
        }
    }

    public void SetRuntimeAttackSpeedMultiplier(
        float multiplier)
    {
        int previousInterval = EffectiveMoveInterval;
        runtimeAttackSpeedMultiplier =
            Mathf.Clamp(
                multiplier,
                0.1f,
                5f
            );
        RefreshMoveSpeed(previousInterval);
    }

    public void ResetRuntimeAttackSpeedMultiplier()
    {
        runtimeAttackSpeedMultiplier = 1f;
    }

    public void TryStartAttacking()
    {
        // A command owns the stored cooldown until its matching release.
        if (attackCoroutine != null || commandOwner != null || isStopping)
        {
            return;
        }

        if (!CanContinueAttackLoop())
        {
            return;
        }

        if (CombatMoveClock.MoveBasics)
        {
            if (!isRunning && !resumeCooldown) remainingAttackTime = enemyActor.Definition.FirstAttackMoves;
            if (CombatMoveClock.Unified && !isRunning && !resumeCooldown)
                unifiedRemaining = CurrentMoveInterval(CombatMoveClock.RevisedEnemyPressure
                    ? enemyActor.Definition.PressureFirstAttackMoves
                    : enemyActor.Definition.UnifiedFirstAttackMoves, EffectiveMoveSpeed);
            isRunning = true;
            resumeCooldown = false;
            return;
        }
        attackCoroutine = StartCoroutine(AttackLoop());
    }

    public void StopAttacking()
    {
        if (isStopping)
        {
            return;
        }

        isStopping = true;
        try
        {
            // This is a full stop/reset, unlike ReleaseCommand, which resumes
            // a valid reservation. No old command may leak into a new life.
            commandOwner = null;
            commandStrike = false;
            commandMadeReady = false;
            reservedAttackTime = 0f;
            resumeCooldown = false;
            commandedAttackStarting = false;
            commandDamageMultiplier = 1f;

            if (attackCoroutine != null)
            {
                StopCoroutine(attackCoroutine);
                attackCoroutine = null;
            }

            isRunning = false;
            remainingAttackTime = 0f;
            unifiedRemaining = 0;
            // Releasing the actor action invokes listeners synchronously.
            // Do not allow those callbacks to start/reserve another attack
            // while this stop operation is still clearing its ownership.
            CancelAttackSequence();
        }
        finally
        {
            isStopping = false;
        }
    }

    public bool PerformAttackImmediately()
    {
        if (!CanPerformAttack())
        {
            return false;
        }

        bool timeFromAnimation =
            ShouldTimeAttackFromAnimation();

        int primaryDamage =
            Mathf.Max(
                0,
                enemyActor.Damage
            );

        int followUpDamage =
            Mathf.Max(
                0,
                enemyActor.FollowUpDamage
            );

        float followUpAttackDelay =
            followUpDamage > 0 &&
            enemyActor.Definition != null
                ? Mathf.Max(
                    0f,
                    enemyActor.Definition
                        .FollowUpAttackDelay
                )
                : 0f;

        if (!timeFromAnimation &&
            followUpDamage <= 0 && !commandedAttackStarting)
        {
            primaryDamage = Mathf.RoundToInt(primaryDamage * ConsumeSequenceDamageMultiplier());
            return PerformImmediateHit(
                primaryDamage
            );
        }

        /*
         * One gameplay-critical action owns the complete attack sequence.
         * A special ability therefore cannot replace either hit before its
         * synchronized impact and return checkpoints have completed.
         */
        if (!enemyActor
                .TryBeginAutoAttackAnimationAction())
        {
            return false;
        }

        isAttackSequenceInProgress = true;
        float sequenceMultiplier = ConsumeSequenceDamageMultiplier();
        primaryDamage = Mathf.RoundToInt(primaryDamage * sequenceMultiplier);
        followUpDamage = Mathf.RoundToInt(followUpDamage * sequenceMultiplier);

        attackSequenceCoroutine =
            StartCoroutine(
                PerformTimedAttackSequence(
                    primaryDamage,
                    followUpDamage,
                    followUpAttackDelay,
                    timeFromAnimation,
                    commandedAttackStarting || (timeFromAnimation &&
                        enemyActor.Definition != null &&
                        enemyActor.Definition.UseAuthoredAutoAttackMotion)
                )
            );

        return true;
    }

    public bool ResolveAnimationImpact()
    {
        return ResolvePendingAttackImpact(
            activeAttackPresentationId,
            fromAnimation: true
        );
    }

    public bool ResolvePresentationImpact(
        int presentationId)
    {
        return ResolvePendingAttackImpact(
            presentationId,
            fromAnimation: false
        );
    }

    public bool CompleteAttackPresentation(
        int presentationId)
    {
        if (!isAttackSequenceInProgress ||
            presentationId <= 0 ||
            presentationId !=
                activeAttackPresentationId ||
            !isWaitingForPresentationCompletion)
        {
            return false;
        }

        isWaitingForPresentationCompletion = false;
        ClearPresentationIdIfComplete();
        return true;
    }

    private bool ResolvePendingAttackImpact(
        int presentationId,
        bool fromAnimation)
    {
        bool isWaitingForExpectedImpact =
            fromAnimation
                ? isWaitingForAnimationImpact
                : isWaitingForPresentationImpact;

        if (Time.timeScale <= 0f || !isAttackSequenceInProgress ||
            presentationId <= 0 ||
            presentationId !=
                activeAttackPresentationId ||
            !isWaitingForExpectedImpact)
        {
            return false;
        }

        int attackDamage =
            pendingAttackDamage;

        bool isFinalHit =
            pendingHitFinishesSequence;

        /*
         * Clear the pending payload before applying damage. Duplicate feedback
         * callbacks or Animation Events cannot resolve the same hit twice, but
         * action ownership remains held until the complete sequence finishes.
         */
        isWaitingForAnimationImpact = false;
        isWaitingForPresentationImpact = false;
        pendingAttackDamage = 0;
        pendingHitFinishesSequence = false;

        if (!CanContinueAttackLoop())
        {
            return false;
        }

        bool damageApplied =
            ResolveAttackDamage(
                attackDamage
            );

        if (isFinalHit)
        {
            FinishAttackSequence();
        }
        else
        {
            ClearPresentationIdIfComplete();
        }

        return damageApplied;
    }

    private IEnumerator
        PerformTimedAttackSequence(
            int primaryDamage,
            int followUpDamage,
            float followUpAttackDelay,
            bool timeFromAnimation,
            bool waitForCommandReturn)
    {
        yield return
            PerformTimedHit(
                primaryDamage,
                timeFromAnimation,
                finishSequenceAtImpact:
                    followUpDamage <= 0 && !waitForCommandReturn,
                waitForPresentationCompletion:
                    followUpDamage > 0 || waitForCommandReturn
            );

        if (!isAttackSequenceInProgress)
        {
            yield break;
        }

        if (followUpDamage > 0 &&
            CanContinueAttackLoop())
        {
            if (followUpAttackDelay > 0f)
            {
                yield return
                    WaitForFollowUpAttackDelay(
                        followUpAttackDelay
                    );
            }

            if (!isAttackSequenceInProgress ||
                !CanContinueAttackLoop())
            {
                yield break;
            }

            yield return
                PerformTimedHit(
                    followUpDamage,
                    timeFromAnimation,
                    finishSequenceAtImpact: false,
                    waitForPresentationCompletion: true
                );
        }

        if (isAttackSequenceInProgress)
        {
            FinishAttackSequence();
        }
    }

    private IEnumerator WaitForFollowUpAttackDelay(
        float delay)
    {
        float remainingDelay =
            Mathf.Max(
                0f,
                delay
            );

        /*
         * The accepted auto-attack action remains owned throughout this
         * recovery beat. Specials and another cooldown-driven attack cannot
         * enter between hits, while defeat or cancellation ends the combo.
         */
        while (remainingDelay > 0f &&
               isAttackSequenceInProgress &&
               CanContinueAttackLoop())
        {
            remainingDelay =
                Mathf.Max(
                    0f,
                    remainingDelay -
                    Time.deltaTime
                );

            yield return null;
        }
    }

    private IEnumerator PerformTimedHit(
        int attackDamage,
        bool timeFromAnimation,
        bool finishSequenceAtImpact,
        bool waitForPresentationCompletion)
    {
        if (!CanContinueAttackLoop())
        {
            yield break;
        }

        int presentationId =
            BeginTimedHit(
                attackDamage,
                timeFromAnimation,
                finishSequenceAtImpact,
                waitForPresentationCompletion
            );

        AttackStarted?.Invoke(this);

        if (timeFromAnimation)
        {
            yield return
                WaitForAnimationImpactOrTimeout(
                    presentationId
                );
        }
        else
        {
            yield return
                WaitForPresentationImpactOrTimeout(
                    presentationId
                );
        }

        if (!isAttackSequenceInProgress ||
            !CanContinueAttackLoop())
        {
            yield break;
        }

        if (waitForPresentationCompletion)
        {
            yield return
                WaitForPresentationCompletionOrTimeout(
                    presentationId
                );
        }
    }

    private int BeginTimedHit(
        int attackDamage,
        bool timeFromAnimation,
        bool finishSequenceAtImpact,
        bool waitForPresentationCompletion)
    {
        nextAttackPresentationId =
            nextAttackPresentationId == int.MaxValue
                ? 1
                : nextAttackPresentationId + 1;

        activeAttackPresentationId =
            nextAttackPresentationId;

        pendingAttackDamage = attackDamage;
        pendingHitFinishesSequence =
            finishSequenceAtImpact;
        isWaitingForAnimationImpact =
            timeFromAnimation;
        isWaitingForPresentationImpact =
            !timeFromAnimation;
        isWaitingForPresentationCompletion =
            waitForPresentationCompletion;

        return activeAttackPresentationId;
    }

    private bool PerformImmediateHit(
        int attackDamage)
    {
        try
        {
            AttackStarted?.Invoke(this);
            return CanContinueAttackLoop() && ResolveAttackDamage(attackDamage);
        }
        finally { activeSequenceModifierOwners.Clear(); }
    }

    private bool ResolveAttackDamage(
        int attackDamage)
    {
        if (enemyActor.GetComponent<PuppetTether>()?.ConvertBasic(puppetSequence, attackDamage) == true)
            return true;
        bool damageApplied =
            playerTarget.TryTakeAttributedDamage(
                attackDamage,
                enemyActor, ++contactInSequence == 1 ? "basic contact" : "follow-up contact"
            );

        AttackResolved?.Invoke(
            this,
            attackDamage,
            damageApplied
        );

        return damageApplied;
    }

    private IEnumerator AttackLoop()
    {
        isRunning = true;

        if (!waitBeforeFirstAttack && !resumeCooldown)
        {
            yield return WaitUntilAttackCanStart();

            if (CanPerformAttack())
            {
                PerformAttackImmediately();
            }

            if (isAttackSequenceInProgress)
            {
                yield return
                    WaitForAttackSequenceToFinish();
            }
        }

        while (CanContinueAttackLoop())
        {
            if (!resumeCooldown) remainingAttackTime =
                Mathf.Max(
                    0.1f,
                    enemyActor.AttackInterval
                );
            resumeCooldown = false;

            while (remainingAttackTime > 0f)
            {
                if (!CanContinueAttackLoop())
                {
                    FinishCoroutine();
                    yield break;
                }

                /*
                 * Stagger and owned ability holds pause the countdown without
                 * resetting or reducing the stored time.
                 */
                if (IsPausedByStagger || IsPausedByAction || CombatMoveClock.PausesTimedBasics)
                {
                    yield return null;
                    continue;
                }

                remainingAttackTime =
                    Mathf.Max(
                        0f,
                        remainingAttackTime -
                        Time.deltaTime *
                        runtimeAttackSpeedMultiplier * Product(speedModifiers)
                    );

                yield return null;
            }

            /*
             * Once the cooldown reaches zero, retain the ready attack while a
             * stagger or gameplay-critical special action owns this enemy.
             * The cooldown does not restart until the waiting attack actually
             * gets its turn.
             */
            yield return WaitUntilAttackCanStart();

            if (!CanContinueAttackLoop())
            {
                FinishCoroutine();
                yield break;
            }

            if (CanPerformAttack())
            {
                PerformAttackImmediately();
            }

            if (isAttackSequenceInProgress)
            {
                yield return
                    WaitForAttackSequenceToFinish();
            }
        }

        FinishCoroutine();
    }

    private IEnumerator WaitUntilAttackCanStart()
    {
        while (CanContinueAttackLoop() &&
               !CanPerformAttack())
        {
            yield return null;
        }
    }

    private IEnumerator WaitForAttackSequenceToFinish()
    {
        while (CanContinueAttackLoop() &&
               isAttackSequenceInProgress)
        {
            yield return null;
        }
    }

    private IEnumerator
        WaitForAnimationImpactOrTimeout(
            int presentationId)
    {
        float timeout =
            Mathf.Max(
                0.1f,
                animationImpactTimeout
            );

        // Match the scaled Animator clock: pausing cannot spend the failsafe
        // budget and deliver an off-frame hit while the sprite is frozen.
        float waitStartedAt = Time.time;

        while (CanContinueAttackLoop() &&
               isWaitingForAnimationImpact &&
               activeAttackPresentationId ==
                   presentationId)
        {
            if (Time.time -
                waitStartedAt >= timeout)
            {
                Debug.LogWarning(
                    $"{name} waited {timeout:0.##}s for " +
                    "AutoAttackImpact. Resolving the attack through the " +
                    "failsafe so animation setup cannot stall its runtime.",
                    this
                );

                ResolveAnimationImpact();

                if (isWaitingForPresentationCompletion)
                {
                    CompleteAttackPresentation(
                        presentationId
                    );
                }

                yield break;
            }

            yield return null;
        }

        if (isWaitingForAnimationImpact &&
            activeAttackPresentationId ==
                presentationId)
        {
            CancelAttackSequence();
        }
    }

    private IEnumerator
        WaitForPresentationImpactOrTimeout(
            int presentationId)
    {
        float timeout = GetPresentationTimeout();
        float waitStartedAt = Time.time;

        while (CanContinueAttackLoop() &&
               isWaitingForPresentationImpact &&
               activeAttackPresentationId ==
                   presentationId)
        {
            if (Time.time -
                waitStartedAt >= timeout)
            {
                Debug.LogWarning(
                    $"{name} waited {timeout:0.##}s for its " +
                    "attack-lunge impact. Resolving the hit and return " +
                    "through the failsafe so feedback cannot stall its runtime.",
                    this
                );

                ResolvePresentationImpact(
                    presentationId
                );
                CompleteAttackPresentation(
                    presentationId
                );
                yield break;
            }

            yield return null;
        }

        if (isWaitingForPresentationImpact &&
            activeAttackPresentationId ==
                presentationId)
        {
            CancelAttackSequence();
        }
    }

    private IEnumerator
        WaitForPresentationCompletionOrTimeout(
            int presentationId)
    {
        float timeout = GetPresentationTimeout();
        float waitStartedAt = Time.time;

        while (CanContinueAttackLoop() &&
               isWaitingForPresentationCompletion &&
               activeAttackPresentationId ==
                   presentationId)
        {
            if (Time.time -
                waitStartedAt >= timeout)
            {
                Debug.LogWarning(
                    $"{name} waited {timeout:0.##}s for its attack " +
                    "presentation to return to rest. Advancing through the " +
                    "failsafe so feedback cannot stall its runtime.",
                    this
                );

                CompleteAttackPresentation(
                    presentationId
                );
                yield break;
            }

            yield return null;
        }

        if (isWaitingForPresentationCompletion &&
            activeAttackPresentationId ==
                presentationId)
        {
            CancelAttackSequence();
        }
    }

    private float GetPresentationTimeout()
    {
        return Mathf.Max(
            0.1f,
            animationImpactTimeout
        );
    }

    private bool ShouldTimeAttackFromAnimation()
    {
        return
            enemyActor != null &&
            enemyActor.Definition != null &&
            enemyActor.Definition
                .TimeAutoAttackFromAnimation;
    }

    private void ResetPendingAttackPresentation()
    {
        isWaitingForAnimationImpact = false;
        isWaitingForPresentationImpact = false;
        isWaitingForPresentationCompletion = false;
        pendingAttackDamage = 0;
        pendingHitFinishesSequence = false;
        activeAttackPresentationId = 0;
    }

    private void ClearPresentationIdIfComplete()
    {
        if (!isWaitingForAnimationImpact &&
            !isWaitingForPresentationImpact &&
            !isWaitingForPresentationCompletion)
        {
            activeAttackPresentationId = 0;
        }
    }

    private void CancelAttackSequence()
    {
        if (attackSequenceCoroutine != null)
        {
            StopCoroutine(attackSequenceCoroutine);
            attackSequenceCoroutine = null;
        }

        isAttackSequenceInProgress = false;
        activeSequenceModifierOwners.Clear();
        ResetPendingAttackPresentation();
        ReleaseAutoAttackAnimationAction();
    }

    private void FinishAttackSequence()
    {
        ResetPendingAttackPresentation();
        isAttackSequenceInProgress = false;
        activeSequenceModifierOwners.Clear();
        attackSequenceCoroutine = null;

        ReleaseAutoAttackAnimationAction();
    }

    private void ReleaseAutoAttackAnimationAction()
    {
        if (enemyActor != null)
        {
            enemyActor.EndAutoAttackAnimationAction();
        }
    }

    private bool CanContinueAttackLoop()
    {
        return
            !isStopping &&
            isActiveAndEnabled &&
            enemyActor != null &&
            enemyActor.IsInitialized &&
            !enemyActor.IsDefeated &&
            playerTarget != null &&
            playerTarget.IsInitialized &&
            !playerTarget.IsDefeated;
    }

    private bool CanPerformAttack(bool reservingCommand = false)
    {
        return
            Time.timeScale>0 &&
            (!CombatMoveClock.MoveBasics || CombatMoveClock.Current.IsResolving) &&
            // The move coordinator pauses autonomous timed basics while it
            // offers specials. Reserving an explicit command must still work
            // in that phase; all actor, stagger and action guards remain below.
            (!CombatMoveClock.PausesTimedBasics || commandedAttackStarting || reservingCommand) &&
            CanContinueAttackLoop() &&
            (commandOwner == null || commandedAttackStarting) &&
            !IsPausedByStagger &&
            !IsPausedByAction &&
            !isAttackSequenceInProgress &&
            !isWaitingForAnimationImpact &&
            !isWaitingForPresentationImpact &&
            !isWaitingForPresentationCompletion &&
            !enemyActor
                .IsSpecialAbilityAnimationActionActive;
    }

    private void Subscribe()
    {
        if (enemyActor != null)
        {
            enemyActor.Defeated +=
                HandleEnemyDefeated;
        }

        if (playerTarget != null)
        {
            playerTarget.Initialized +=
                HandlePlayerInitialized;

            playerTarget.Defeated +=
                HandlePlayerDefeated;

            playerTarget.Revived +=
                HandlePlayerRevived;
        }
    }

    private void Unsubscribe()
    {
        if (enemyActor != null)
        {
            enemyActor.Defeated -=
                HandleEnemyDefeated;
        }

        if (playerTarget != null)
        {
            playerTarget.Initialized -=
                HandlePlayerInitialized;

            playerTarget.Defeated -=
                HandlePlayerDefeated;

            playerTarget.Revived -=
                HandlePlayerRevived;
        }
    }

    private void HandleEnemyDefeated(
        EnemyActor enemy)
    {
        StopAttacking();
    }

    private void HandlePlayerInitialized(
        PlayerActor player)
    {
        if (attackAutomatically)
        {
            TryStartAttacking();
        }
    }

    private void HandlePlayerDefeated(
        PlayerActor player)
    {
        StopAttacking();
    }

    private void HandlePlayerRevived(
        PlayerActor player,
        int revivalCount)
    {
        if (attackAutomatically)
        {
            TryStartAttacking();
        }
    }

    private void FinishCoroutine()
    {
        CancelAttackSequence();
        attackCoroutine = null;
        isRunning = false;
        remainingAttackTime = 0f;
    }

    private void OnDisable()
    {
        StopAttacking();
    }

    private void OnDestroy()
    {
        StopAttacking();
        Unsubscribe();
    }

#if UNITY_EDITOR
    [ContextMenu("Prototype/Attack Player Now")]
    private void DebugAttackImmediately()
    {
        if (Application.isPlaying)
        {
            PerformAttackImmediately();
        }
    }
#endif
}

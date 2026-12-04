using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed partial class EnemyActor : MonoBehaviour
{
    public long PersistentId { get; internal set; }
    // Optional phase owner acts before final defeat; never revives a defeated actor.
    internal Func<bool> TryAdvanceLethalPhase { private get; set; }
    internal Func<bool> PhaseAcceptsDamage { private get; set; }
    internal void ApplyPhaseStats(EnemyRuntimeStats stats, int health)
    {
        if (!isInitialized || isDefeated) return;
        RuntimeStats = stats;
        currentHealth = Mathf.Clamp(CombatAmounts.Health(health), 1, stats.MaxHealth);
        HealthChanged?.Invoke(this, currentHealth, MaxHealth);
    }
    private const int EnemyMaximumShield = 30;
    private const float EnemyShieldDamageReduction = 0.25f;

    [Header("Runtime Debug Information")]
    [SerializeField]
    private EnemyDefinition definition;

    [SerializeField]
    private GemType assignedGemType;

    [SerializeField]
    private int currentHealth;

    [SerializeField]
    private int currentShield;

    [SerializeField]
    private int currentSpecialTurnCount;

    [SerializeField]
    private bool isSpecialReady;

    [SerializeField]
    private bool isInitialized;

    [SerializeField]
    private bool isDefeated;

    [SerializeField]
    private bool isAutoAttackAnimationActionActive;

    [SerializeField]
    private bool isSpecialAbilityAnimationActionActive;
    private int specialAbilityAnimationActionId;

    [SerializeField]
    [Tooltip(
        "Optional living enemy that intercepts normal direct/clear damage " +
        "before it reaches this actor. Damage-over-time bypasses interception."
    )]
    private EnemyActor damageRedirectTarget;

    // Evaluated at impact, so conditional defence cannot lag behind board state.
    public Func<float> IncomingDamageMultiplier { private get; set; }
    private readonly Dictionary<object,Func<float>> sharedDamageReductions=new Dictionary<object,Func<float>>();
    public void SetSharedDamageReduction(object source,Func<float> multiplier) { if(source!=null) sharedDamageReductions[source]=multiplier; }
    public void RemoveSharedDamageReduction(object source) { if(source!=null) sharedDamageReductions.Remove(source); }

    public event Action<EnemyActor> Initialized;
    public event Action<EnemyActor, int> Healed;
    public event Action<EnemyActor, int> ShieldGranted;
    // Separate from HP-only poison text and normal hit/stagger feedback.
    public event Action<EnemyActor, int> StatusDamageReceived;
    // Immediate board abilities can finish after their move counter was reset.
    public event Action<EnemyActor> SpecialAbilityEffectApplied;
    public void NotifySpecialAbilityEffectApplied()
    {
        if (isInitialized && !isDefeated && HasSpecialAbility)
            SpecialAbilityEffectApplied?.Invoke(this);
    }
    internal void NotifyStatusDamageReceived(int amount)
    {
        if (amount > 0) StatusDamageReceived?.Invoke(this, amount);
    }
    // HP before/after one surviving damage instance, including damage-over-time.
    public event Action<EnemyActor, int, int> SurvivedHealthDamage;
    private int specialTurnRequirementOverride;
    public void SetSpecialTurnRequirement(int moves)
    {
        specialTurnRequirementOverride = Mathf.Max(1, moves);
        if (currentSpecialTurnCount >= SpecialTurnRequirement) isSpecialReady = true;
        SpecialCounterChanged?.Invoke(this, currentSpecialTurnCount, SpecialTurnRequirement);
    }

    public event Action<EnemyActor, int, int>
        HealthChanged;

    public event Action<EnemyActor, int>
        DamageReceived;

    public event Action<EnemyActor, int>
        ShieldDamaged;

    public event Action<EnemyActor, int, int>
        ShieldChanged;

    public event Action<EnemyActor, GemType>
        GemTypeChanged;

    public event Action<EnemyActor, int, int>
        SpecialCounterChanged;

    public event Action<EnemyActor>
        SpecialBecameReady;

    public event Action<EnemyActor>
        SpecialAbilityUsed;

    public event Action<EnemyActor>
        SpecialAbilityImpactReached;

    public event Action<EnemyActor>
        AnimationActionReleased;

    public event Action<EnemyActor>
        Defeated;

    public EnemyDefinition Definition =>
        definition;

    public EnemyRuntimeStats RuntimeStats
    {
        get;
        private set;
    }

    public GemType AssignedGemType =>
        assignedGemType;

    public int CurrentHealth =>
        currentHealth;

    public int CurrentShield =>
        currentShield;

    public int MaximumShield =>
        EnemyMaximumShield;

    public float ShieldDamageReduction =>
        EnemyShieldDamageReduction;

    public bool HasShield =>
        currentShield > 0;

    public int MaxHealth =>
        isInitialized
            ? RuntimeStats.MaxHealth
            : 0;

    public int Damage =>
        isInitialized
            ? RuntimeStats.Damage
            : 0;

    public int FollowUpDamage =>
        isInitialized
            ? RuntimeStats.FollowUpDamage
            : 0;

    public int Level =>
        isInitialized
            ? RuntimeStats.Level
            : 0;

    public int Wave =>
        isInitialized
            ? RuntimeStats.Wave
            : 0;

    public float AttackInterval =>
        isInitialized
            ? RuntimeStats.AttackInterval
            : 0f;

    public int SpecialTurnRequirement =>
        isInitialized
            ? (specialTurnRequirementOverride > 0 ? specialTurnRequirementOverride :
                CombatMoveClock.RevisedEnemyPressure ? definition.PressureSpecialTurns : RuntimeStats.SpecialTurnRequirement)
            : 0;

    public int CurrentSpecialTurnCount =>
        currentSpecialTurnCount;

    public bool HasSpecialAbility =>
        definition != null &&
        definition.HasSpecialAbility;

    public bool IsSpecialReady =>
        isSpecialReady;

    public bool IsInitialized =>
        isInitialized;

    public bool IsDefeated =>
        isDefeated;

    public int GuildTauntMoves { get; private set; }
    private int lastGuildTauntMove;
    public void StartGuildTaunt(int move) { GuildTauntMoves = 3; lastGuildTauntMove = move; }
    public void ClearGuildTaunt() => GuildTauntMoves = 0;
    public void SettleGuildTaunt(int move)
    {
        if (GuildTauntMoves <= 0 || move <= lastGuildTauntMove) return;
        lastGuildTauntMove = move;
        GuildTauntMoves--;
    }

    public bool IsProtectedByTaunt
    {
        get
        {
            var active = RunSession.Current?.Waves?.ActiveEnemies;
            if (active == null) return false;
            foreach (var other in active)
                if (other != null && other != this && !other.IsDefeated && other.GuildTauntMoves > 0) return true;
            return false;
        }
    }

    public bool CanReceivePlayerAttack => CanReceiveDamage && !IsProtectedByTaunt;

    public bool CanReceiveDamage =>
        isInitialized &&
        !isDefeated && (PhaseAcceptsDamage == null || PhaseAcceptsDamage());

    public EnemyActor DamageRedirectTarget =>
        IsValidDamageRedirectTarget(
            damageRedirectTarget
        )
            ? damageRedirectTarget
            : null;

    public bool IsRedirectingDamage =>
        DamageRedirectTarget != null;

    public bool IsAutoAttackAnimationActionActive =>
        isAutoAttackAnimationActionActive;

    public bool IsSpecialAbilityAnimationActionActive =>
        isSpecialAbilityAnimationActionActive;

    public int ActiveSpecialAbilityAnimationActionId =>
        isSpecialAbilityAnimationActionActive ? specialAbilityAnimationActionId : 0;

    public bool HasAnimationActionInProgress =>
        isAutoAttackAnimationActionActive ||
        isSpecialAbilityAnimationActionActive;

    public float HealthNormalized
    {
        get
        {
            if (!isInitialized ||
                RuntimeStats.MaxHealth <= 0)
            {
                return 0f;
            }

            return Mathf.Clamp01(
                (float)currentHealth /
                RuntimeStats.MaxHealth
            );
        }
    }

    public float ShieldNormalized
    {
        get
        {
            if (!isInitialized ||
                EnemyMaximumShield <= 0)
            {
                return 0f;
            }

            return Mathf.Clamp01(
                (float)currentShield /
                EnemyMaximumShield
            );
        }
    }

    public void Initialize(
        EnemyDefinition enemyDefinition,
        EnemyRuntimeStats runtimeStats,
        GemType gemType)
    {
        if (enemyDefinition == null)
        {
            Debug.LogError(
                "EnemyActor cannot initialize without " +
                "an EnemyDefinition.",
                this
            );

            return;
        }

        /*
         * Gameplay state is authoritative. Establish it before touching any
         * optional animation or visual presenter so a presentation failure on
         * a device can never prevent the enemy from existing in the wave.
         */
        definition = enemyDefinition;
        RuntimeStats = runtimeStats;
        assignedGemType = gemType;

        currentHealth =
            RuntimeStats.MaxHealth;

        currentShield = 0;
        fortifiedStacks = 0;
        damageRedirectTarget = null;
        IncomingDamageMultiplier = null;
        sharedDamageReductions.Clear();
        specialTurnRequirementOverride = 0;

        currentSpecialTurnCount = 0;
        isSpecialReady = false;
        isDefeated = false;
        isInitialized = true;
        isAutoAttackAnimationActionActive = false;
        isSpecialAbilityAnimationActionActive = false;

        gameObject.name =
            $"{definition.DisplayName}_Level_{RuntimeStats.Level}";

        try
        {
            /*
             * Action animation playback is generic for every enemy. Install
             * the presenter after gameplay initialization so it remains
             * presentation-only.
             */
            EnemyActionAnimationPresenter.EnsureInstalled(
                gameObject
            );

            if (!EnemyVisualPresenter.TryApply(
                    gameObject,
                    definition))
            {
                Debug.LogWarning(
                    $"Could not fully apply the visual profile for " +
                    $"{definition.DisplayName}.",
                    this
                );
            }
        }
        catch (Exception exception)
        {
            Debug.LogError(
                $"Enemy presentation setup failed for " +
                $"{definition.DisplayName}. Gameplay initialization " +
                "will continue.",
                this
            );

            Debug.LogException(
                exception,
                this
            );
        }

        Initialized?.Invoke(this);

        HealthChanged?.Invoke(
            this,
            currentHealth,
            RuntimeStats.MaxHealth
        );

        ShieldChanged?.Invoke(
            this,
            currentShield,
            EnemyMaximumShield
        );

        GemTypeChanged?.Invoke(
            this,
            assignedGemType
        );

        SpecialCounterChanged?.Invoke(
            this,
            currentSpecialTurnCount,
            SpecialTurnRequirement
        );
    }

    public bool TryTakeDamage(int amount)
    {
        return ResolveDirectDamage(amount).Applied;
    }

    public bool TryTakeDamageWithoutFeedback(
        int amount)
    {
        return ResolveDamageWithoutFeedback(amount).Applied;
    }

    // Both APIs use the same actor damage path as the existing bool wrappers.
    // Callers that report hits need the recipient selected by interception,
    // not a before/after comparison of the originally targeted actor's HP.
    public EnemyDamageResult ResolveDirectDamage(int amount)
    {
        return ResolveDamageInternal(
            amount,
            true,
            allowDamageRedirect: true,
            fortifiedEligible: true
        );
    }

    public EnemyDamageResult ResolveDamageWithoutFeedback(int amount)
    {
        return ResolveDamageInternal(
            amount,
            false,
            allowDamageRedirect: false,
            fortifiedEligible: false
        );
    }

    public bool SetDamageRedirectTarget(
        EnemyActor target)
    {
        if (!CanReceiveDamage ||
            !IsValidDamageRedirectTarget(target))
        {
            return false;
        }

        damageRedirectTarget = target;
        return true;
    }

    public void ClearDamageRedirectTarget(
        EnemyActor expectedTarget = null)
    {
        if (expectedTarget != null &&
            damageRedirectTarget != expectedTarget)
        {
            return;
        }

        damageRedirectTarget = null;
    }

    public EnemyDamageResult ResolveAreaDamage(int amount) =>
        ResolveDamageInternal(amount, true, false, true, area: true);

    public EnemyDamageResult ResolveExecution() => ResolveDamageInternal(1,true,false,false,execute:true);

    private EnemyDamageResult ResolveDamageInternal(
        int amount,
        bool notifyDamageReceived,
        bool allowDamageRedirect,
        bool fortifiedEligible, bool execute = false, bool area = false)
    {
        if (!CanReceiveDamage || (notifyDamageReceived && !area && IsProtectedByTaunt) ||
            amount <= 0)
        {
            return default;
        }

        if (allowDamageRedirect && GuildTauntMoves == 0 &&
            damageRedirectTarget != null)
        {
            if (IsValidDamageRedirectTarget(
                    damageRedirectTarget))
            {
                /*
                 * Interception is intentionally one hop. A bodyguard may take
                 * the hit, but its own redirect rules cannot recursively bounce
                 * the same damage through an arbitrary enemy chain.
                 */
                return damageRedirectTarget
                    .ResolveDamageInternal(
                        amount,
                        notifyDamageReceived,
                        allowDamageRedirect: false,
                        fortifiedEligible: fortifiedEligible
                    );
            }

            damageRedirectTarget = null;
        }

        float incomingMultiplier = IncomingDamageMultiplier != null
            ? Mathf.Clamp01(IncomingDamageMultiplier()) : 1f;
        float sharedReduction=IsWarded?.75f:1f;
        foreach(var reduction in sharedDamageReductions.Values)
            if(reduction!=null) sharedReduction=Mathf.Min(sharedReduction,Mathf.Clamp01(reduction()));
        double resolvedDamage = amount * (double)incomingMultiplier * sharedReduction *
            (RunSession.Current?.Player?.Statuses.OutgoingMultiplier(this) ?? 1f);
        bool consumeFortified=fortifiedEligible && fortifiedStacks>0 && resolvedDamage>0;
        if(consumeFortified)resolvedDamage*=.5;

        bool shieldWasActive =
            currentShield > 0;

        if (shieldWasActive)
        {
            resolvedDamage *= 1f - EnemyShieldDamageReduction;
        }
        int finalDamage = execute ? (int)Math.Min(int.MaxValue,(long)currentHealth + currentShield) : CombatAmounts.Round(resolvedDamage);
        consumeFortified &= finalDamage>0;
        if(consumeFortified)fortifiedStacks--;

        int shieldDamage =
            Mathf.Min(
                currentShield,
                finalDamage
            );

        if (shieldDamage > 0)
        {
            currentShield -= shieldDamage;

            if (notifyDamageReceived)
            {
                ShieldDamaged?.Invoke(
                    this,
                    shieldDamage
                );
            }

            ShieldChanged?.Invoke(
                this,
                currentShield,
                EnemyMaximumShield
            );
        }

        int healthDamage = execute ? currentHealth : shieldWasActive ? 0 : finalDamage;

        int actualHealthDamage = 0;
        int healthBeforeDamage = currentHealth;

        if (healthDamage > 0)
        {
            int previousHealth =
                currentHealth;

            currentHealth =
                Mathf.Max(
                    0,
                    currentHealth - healthDamage
                );

            actualHealthDamage =
                previousHealth - currentHealth;
        }

        // Capture this hit before health/defeat listeners can heal, apply a
        // separate hit, clear redirection, or destroy the receiving object.
        EnemyDamageResult result = new EnemyDamageResult(
            this,
            actualHealthDamage,
            shieldDamage
        );
        if(consumeFortified)FortifiedConsumed?.Invoke(this);

        /*
         * Normal direct/clear damage uses DamageReceived to drive the
         * hit flash and stagger buildup. Damage-over-time sources can deliberately
         * suppress that presentation event while still sharing the same
         * authoritative health and defeat path.
         */
        if (notifyDamageReceived &&
            actualHealthDamage > 0)
        {
            DamageReceived?.Invoke(
                this,
                actualHealthDamage
            );
        }

        if (actualHealthDamage > 0)
        {
            HealthChanged?.Invoke(
                this,
                currentHealth,
                RuntimeStats.MaxHealth
            );
        }

        if (currentHealth == 0)
        {
            HandleDefeat();
        }
        else if (actualHealthDamage > 0 && !isDefeated)
        {
            SurvivedHealthDamage?.Invoke(this, healthBeforeDamage, currentHealth);
        }

        return result;
    }

    private bool IsValidDamageRedirectTarget(
        EnemyActor target)
    {
        return target != null &&
               target != this &&
               target.IsInitialized &&
               !target.IsDefeated &&
               target.CanReceiveDamage;
    }

    internal void StripShield(int amount)
    {
        if (!isInitialized || isDefeated) return;
        int lost = Mathf.Min(currentShield, CombatAmounts.Round(amount));
        if (lost == 0) return;
        currentShield -= lost;
        ShieldDamaged?.Invoke(this, lost);
        ShieldChanged?.Invoke(this, currentShield, EnemyMaximumShield);
    }

    public int GrantShield(int amount)
    {
        if (!isInitialized ||
            isDefeated ||
            amount <= 0)
        {
            return 0;
        }

        int previousShield =
            currentShield;

        currentShield =
            Mathf.Min(
                EnemyMaximumShield,
                (int)Math.Min(EnemyMaximumShield, (long)currentShield + CombatAmounts.Round(amount))
            );

        int actualShieldGranted =
            currentShield - previousShield;

        if (actualShieldGranted <= 0)
        {
            return 0;
        }

        ShieldChanged?.Invoke(
            this,
            currentShield,
            EnemyMaximumShield
        );

        ShieldGranted?.Invoke(this, actualShieldGranted);
        return actualShieldGranted;
    }

    public int RestoreHealth(int amount)
    {
        if (!isInitialized ||
            isDefeated ||
            amount <= 0)
        {
            return 0;
        }

        int previousHealth =
            currentHealth;

        currentHealth =
            Mathf.Min(
                RuntimeStats.MaxHealth,
                (int)Math.Min(RuntimeStats.MaxHealth, (long)currentHealth + CombatAmounts.Round(amount))
            );

        int restoredAmount =
            currentHealth - previousHealth;

        if (restoredAmount > 0)
        {
            HealthChanged?.Invoke(
                this,
                currentHealth,
                RuntimeStats.MaxHealth
            );
        }

        if (restoredAmount > 0) Healed?.Invoke(this, restoredAmount);
        return restoredAmount;
    }

    public void AssignGemType(
        GemType newGemType)
    {
        if (!isInitialized)
        {
            return;
        }

        if (assignedGemType ==
            newGemType)
        {
            return;
        }

        assignedGemType =
            newGemType;

        GemTypeChanged?.Invoke(
            this,
            assignedGemType
        );
    }

    public void RegisterValidPlayerTurn()
    {
        if (!isInitialized ||
            isDefeated ||
            !HasSpecialAbility ||
            isSpecialReady)
        {
            return;
        }

        currentSpecialTurnCount =
            Mathf.Min(
                currentSpecialTurnCount + 1,
                SpecialTurnRequirement
            );

        SpecialCounterChanged?.Invoke(
            this,
            currentSpecialTurnCount,
            SpecialTurnRequirement
        );

        if (currentSpecialTurnCount >=
            SpecialTurnRequirement)
        {
            isSpecialReady = true;

            SpecialBecameReady?.Invoke(this);
        }
    }

    // Advance only unstarted readiness. Never emit a ready/cast event or alter
    // a response deadline; the next accepted move retains the opportunity.
    public void AdvanceSpecialReadiness()
    {
        if (!isInitialized || isDefeated || !HasSpecialAbility || isSpecialReady ||
            HasAnimationActionInProgress || CombatMoveClock.BlocksSpecialCountdown(this)) return;
        currentSpecialTurnCount = Mathf.Min(currentSpecialTurnCount + 1, Mathf.Max(0, SpecialTurnRequirement - 1));
        SpecialCounterChanged?.Invoke(this, currentSpecialTurnCount, SpecialTurnRequirement);
    }

    public bool TryBeginAutoAttackAnimationAction()
    {
        if (!isInitialized ||
            isDefeated ||
            HasAnimationActionInProgress)
        {
            return false;
        }

        isAutoAttackAnimationActionActive = true;
        return true;
    }

    public bool TryBeginSpecialAbilityAnimationAction() => TryBeginSpecialAbilityAnimationAction(null);

    // A prepared effect supplies its normal terminal cleanup if control replaces its release.
    public bool TryBeginSpecialAbilityAnimationAction(Action onConverted)
    {
        if (!isInitialized ||
            isDefeated ||
            HasAnimationActionInProgress)
        {
            return false;
        }

        if (!CombatMoveClock.ClaimSpecial(this)) return false;
        isSpecialAbilityAnimationActionActive = true;
        specialAbilityAnimationActionId = specialAbilityAnimationActionId == int.MaxValue
            ? 1 : specialAbilityAnimationActionId + 1;
        specialMotionId = 0;
        var tether = GetComponent<PuppetTether>();
        if (tether != null && tether.Moves > 0)
        {
            tether.BeginConvertedSpecial(onConverted);
            return false;
        }
        return true;
    }

    public void EndAutoAttackAnimationAction()
    {
        if (!isAutoAttackAnimationActionActive)
        {
            return;
        }

        isAutoAttackAnimationActionActive = false;
        AnimationActionReleased?.Invoke(this);
    }

    public void EndSpecialAbilityAnimationAction()
    {
        if (!isSpecialAbilityAnimationActionActive)
        {
            return;
        }

        isSpecialAbilityAnimationActionActive = false;
        AnimationActionReleased?.Invoke(this);
    }

    public void NotifySpecialAbilityUsed()
    {
        if (!isInitialized ||
            isDefeated ||
            !HasSpecialAbility ||
            !isSpecialReady)
        {
            return;
        }

        SpecialAbilityUsed?.Invoke(this);
    }

    public void NotifySpecialAbilityImpactReached()
    {
        if (!isInitialized ||
            isDefeated ||
            !HasSpecialAbility)
        {
            return;
        }

        SpecialAbilityImpactReached?.Invoke(this);
    }

    public void ResetSpecialCounter()
    {
        if (!isInitialized ||
            !HasSpecialAbility)
        {
            return;
        }

        currentSpecialTurnCount = 0;
        isSpecialReady = false;

        SpecialCounterChanged?.Invoke(
            this,
            currentSpecialTurnCount,
            SpecialTurnRequirement
        );
    }

    private void HandleDefeat()
    {
        if (isDefeated)
        {
            return;
        }

        if (TryAdvanceLethalPhase?.Invoke() == true && currentHealth > 0) return;
        isDefeated = true;
        isSpecialReady = false;
        damageRedirectTarget = null;

        if (currentShield > 0)
        {
            currentShield = 0;

            ShieldChanged?.Invoke(
                this,
                currentShield,
                EnemyMaximumShield
            );
        }

        bool hadAnimationAction =
            HasAnimationActionInProgress;

        isAutoAttackAnimationActionActive = false;
        isSpecialAbilityAnimationActionActive = false;

        if (hadAnimationAction)
        {
            AnimationActionReleased?.Invoke(this);
        }

        Defeated?.Invoke(this);
    }
}

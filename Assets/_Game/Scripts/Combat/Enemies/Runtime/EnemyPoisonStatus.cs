using System;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(EnemyActor))]
public sealed class EnemyPoisonStatus : MonoBehaviour
{
    [Header("Runtime Debug Information")]
    [SerializeField]
    private bool isPoisoned;

    [SerializeField]
    private float remainingDuration;

    [SerializeField]
    private float remainingTimeUntilTick;

    [SerializeField]
    private int tickDamage;

    private EnemyActor enemyActor;
    private float expirationTime;
    private float nextTickTime;
    private float tickInterval = 1f;
    private int remainingMoveTicks, nextMoveTick;
    public void AdvanceAcceptedMove(int move)
    {
        if (!CombatMoveClock.MoveEffects || !IsPoisoned || move < nextMoveTick) return;
        nextMoveTick = move + 1;
        remainingMoveTicks--;
        ApplyTick();
        if (IsPoisoned && remainingMoveTicks <= 0) ClearPoison(true);
        SyncDebugState();
    }

    public event Action<EnemyPoisonStatus, bool> PoisonApplied;
    public event Action<EnemyPoisonStatus, int> TickDamageApplied;
    public event Action<EnemyPoisonStatus> PoisonExpired;

    public EnemyActor EnemyActor => enemyActor;
    public bool IsPoisoned =>
        isPoisoned &&
        enemyActor != null &&
        enemyActor.IsInitialized &&
        !enemyActor.IsDefeated;
    public float RemainingDuration =>
        IsPoisoned
            ? (CombatMoveClock.MoveEffects ? remainingMoveTicks : Mathf.Max(0f, expirationTime - Time.time))
            : 0f;

    private void Awake()
    {
        enemyActor = GetComponent<EnemyActor>();
    }

    public void CaptureContinuation(EnemyCombatSnapshot saved)
    {
        saved.poisoned=IsPoisoned; saved.poisonRemaining=RemainingDuration;
        saved.poisonNextTick=CombatMoveClock.MoveEffects ? Mathf.Max(0,nextMoveTick-CombatMoveClock.EffectAction) : Mathf.Max(0,nextTickTime-Time.time);
        saved.poisonInterval=tickInterval; saved.poisonDamage=tickDamage;
        saved.poisonMoveTicks=remainingMoveTicks; saved.poisonNextMove=nextMoveTick;
    }
    public void RestoreContinuation(EnemyCombatSnapshot saved)
    {
        remainingMoveTicks=saved.poisonMoveTicks; nextMoveTick=saved.poisonNextMove;
        isPoisoned=saved.poisoned; tickInterval=Mathf.Max(.05f,saved.poisonInterval);
        tickDamage=saved.poisonDamage; expirationTime=Time.time+saved.poisonRemaining;
        nextTickTime=Time.time+saved.poisonNextTick; SyncDebugState();
        if(isPoisoned) PoisonApplied?.Invoke(this,false);
    }

    private void OnEnable()
    {
        ResolveEnemyActor();
        Subscribe();
    }

    private void Update()
    {
        if(CombatMoveClock.MoveEffects || Time.timeScale<=0) return;
        if (!IsPoisoned)
        {
            SyncDebugState();
            return;
        }

        float currentTime = Time.time;

        while (nextTickTime <= expirationTime + 0.0001f &&
               currentTime >= nextTickTime &&
               IsPoisoned)
        {
            ApplyTick();
            nextTickTime += tickInterval;
        }

        if (IsPoisoned && currentTime >= expirationTime)
        {
            ClearPoison(true);
            return;
        }

        SyncDebugState();
    }

    public void Apply(
        float duration,
        float interval,
        int damagePerTick)
    {
        ResolveEnemyActor();

        if (enemyActor == null ||
            !enemyActor.IsInitialized ||
            enemyActor.IsDefeated ||
            enemyActor.IsProtectedByTaunt ||
            duration <= 0f ||
            interval <= 0f ||
            damagePerTick <= 0)
        {
            return;
        }

        bool wasAlreadyPoisoned = IsPoisoned;
        tickInterval = Mathf.Max(0.05f, interval);
        tickDamage = Mathf.Max(1, damagePerTick);
        expirationTime = Time.time + Mathf.Max(0.05f, duration);

        if (!wasAlreadyPoisoned)
        {
            nextTickTime = Time.time + tickInterval;
        }

        if (CombatMoveClock.MoveEffects)
        {
            remainingMoveTicks = 3 + Mathf.Min(1, RunUpgradeRuntime.Current?.GetStackCount("slow_venom") ?? 0);
            if (!wasAlreadyPoisoned) nextMoveTick = CombatMoveClock.EffectAction + 1;
        }
        isPoisoned = true;
        SyncDebugState();
        PoisonApplied?.Invoke(this, wasAlreadyPoisoned);
    }

    public void ClearPoison()
    {
        ClearPoison(true);
    }

    private void ApplyTick()
    {
        if (enemyActor == null || enemyActor.IsDefeated || tickDamage <= 0)
        {
            return;
        }

        int resolvedTickDamage =
            RunUpgradeResolver.ResolveEnemyDamage(
                tickDamage,
                enemyActor
            );

        EnemyDamageResult result =
            enemyActor.ResolveDamageWithoutFeedback(resolvedTickDamage);

        if (result.HealthDamage > 0 && result.Recipient != null && result.Recipient.IsDefeated && RunCardEffects.Live?.Has(RunUpgradeMechanic.GreenLedger) == true)
            RunCardEffects.Live.State.ledger = true;
        if (result.Applied)
            RunSession.Current?.Resonance?.Record("enemy_poison_tick", "existing poison", result.HealthDamage,
                enemyActor, result.ShieldDamage);
        enemyActor.NotifyStatusDamageReceived(result.HealthDamage + result.ShieldDamage);

        // HP-only poison feedback stays unchanged. Do not include shield loss
        // or a separate heal/hit performed by a synchronous actor listener.
        if (result.HealthDamage <= 0)
        {
            return;
        }

        TickDamageApplied?.Invoke(this, result.HealthDamage);
    }

    private void ResolveEnemyActor()
    {
        if (enemyActor == null)
        {
            enemyActor = GetComponent<EnemyActor>();
        }
    }

    private void Subscribe()
    {
        Unsubscribe();

        if (enemyActor != null)
        {
            enemyActor.Initialized += HandleEnemyInitialized;
            enemyActor.Defeated += HandleEnemyDefeated;
        }
    }

    private void Unsubscribe()
    {
        if (enemyActor != null)
        {
            enemyActor.Initialized -= HandleEnemyInitialized;
            enemyActor.Defeated -= HandleEnemyDefeated;
        }
    }

    private void HandleEnemyInitialized(EnemyActor enemy)
    {
        ClearPoison(false);
    }

    private void HandleEnemyDefeated(EnemyActor enemy)
    {
        ClearPoison(true);
    }

    private void ClearPoison(bool notify)
    {
        bool wasPoisoned = isPoisoned;
        isPoisoned = false;
        expirationTime = 0f;
        nextTickTime = 0f;
        remainingDuration = 0f;
        remainingTimeUntilTick = 0f;
        tickDamage = 0;
        remainingMoveTicks = nextMoveTick = 0;

        if (notify && wasPoisoned)
        {
            PoisonExpired?.Invoke(this);
        }
    }

    private void SyncDebugState()
    {
        if (!isPoisoned)
        {
            remainingDuration = 0f;
            remainingTimeUntilTick = 0f;
            return;
        }

        remainingDuration = RemainingDuration;
        remainingTimeUntilTick = CombatMoveClock.MoveEffects ? Mathf.Max(0,nextMoveTick-CombatMoveClock.EffectAction) : Mathf.Max(0f, nextTickTime - Time.time);
    }

    private void OnDisable()
    {
        Unsubscribe();
        ClearPoison(false);
    }
}

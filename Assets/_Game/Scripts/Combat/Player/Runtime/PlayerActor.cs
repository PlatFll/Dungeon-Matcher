using System;
using UnityEngine;

public sealed class PlayerDamageContext
{
    public int OriginalAmount { get; }
    public int Amount { get; set; }
    public UnityEngine.Object Source { get; }
    public bool IsCancelled { get; private set; }

    public PlayerDamageContext(int amount, UnityEngine.Object source)
    {
        OriginalAmount = Mathf.Max(0, amount);
        Amount = OriginalAmount;
        Source = source;
    }

    public void Cancel()
    {
        IsCancelled = true;
        Amount = 0;
    }
}

[DisallowMultipleComponent]
public sealed partial class PlayerActor : MonoBehaviour
{
    [Header("Prototype Startup")]
    [SerializeField]
    private PlayerDefinition startingDefinition;

    [SerializeField]
    private bool initializeOnStart = true;

    [Header("Shield")]
    [SerializeField, Min(1)]
    [Tooltip(
        "Maximum shield the player may hold at once. Shield Bombs top this " +
        "resource up but can never stack beyond this cap."
    )]
    private int maximumShield = 30;

    [SerializeField, Range(0f, 0.95f)]
    [Tooltip(
        "Incoming damage reduction applied to an attack when the player had " +
        "shield at the start of that attack. 0.25 means 25 percent."
    )]
    private float shieldDamageReduction = 0.25f;

    [Header("Runtime Debug Information")]
    [SerializeField]
    private PlayerDefinition definition;

    [SerializeField]
    private int maximumHealth;

    [SerializeField]
    private int currentHealth;

    [SerializeField]
    private int currentShield;
    private int potionShield;
    private int potionShieldMoves;

    [SerializeField]
    private int revivalCount;

    [SerializeField]
    private bool isInitialized;

    [SerializeField]
    private bool isDefeated;

    public event Action<PlayerActor> Initialized;
    public event Action<PlayerActor, PlayerDamageContext> BeforeDamage;
    public event Action<PlayerActor, int> DamageTaken;
    public event Action<EnemyActor, string, int, int> DamageResolved;
    public event Action<PlayerActor, int> ShieldDamaged;
    public event Action<PlayerActor, int, int> ShieldChanged;
    public event Action<PlayerActor, int> Healed;
    public event Action<PlayerActor, int> ShieldGranted;
    public event Action<PlayerActor, int, int> HealthChanged;
    public event Action<PlayerActor, int, int> MaximumHealthChanged;
    public event Action<PlayerActor> Defeated;
    public event Action<PlayerActor, int> Revived;

    public PlayerDefinition Definition => definition;
    public CharacterAbilityDefinition ActiveAbility =>
        definition != null ? definition.ActiveAbility : null;
    public CharacterPassiveDefinition PassiveAbility =>
        definition != null ? definition.PassiveAbility : null;
    public int CurrentHealth => currentHealth;
    public int MaximumHealth => maximumHealth;
    public int CurrentShield => currentShield;
    public int MaximumShield => maximumShield;
    public int PermanentLevel { get; private set; } = 1;
    public string LastDamageSummary { get; private set; } = "";
    public int BaseShieldCap { get; private set; }
    public float GemDamage => definition != null ? definition.GemDamageAtLevel(PermanentLevel) : 10f;
    public float AbilityDamageMultiplier => definition != null ? definition.AbilityMultiplierAtLevel(PermanentLevel) : 1f;
    public float ShieldDamageReduction => shieldDamageReduction;
    public bool HasShield => currentShield > 0;
    public int RevivalCount => revivalCount;
    public bool IsInitialized => isInitialized;
    public bool IsDefeated => isDefeated;
    public bool CanReceiveDamage => isInitialized && !isDefeated;

    public float HealthNormalized
    {
        get
        {
            if (!isInitialized || maximumHealth <= 0)
            {
                return 0f;
            }

            return Mathf.Clamp01((float)currentHealth / maximumHealth);
        }
    }

    public float ShieldNormalized
    {
        get
        {
            if (!isInitialized || maximumShield <= 0)
            {
                return 0f;
            }

            return Mathf.Clamp01((float)currentShield / maximumShield);
        }
    }

    private void Start()
    {
        if (!initializeOnStart)
        {
            return;
        }

        PlayerDefinition definitionToInitialize =
            PlayerDefinitionRegistry.ResolveSelectedOrFallback(
                startingDefinition
            );

        if (definitionToInitialize != null)
        {
            Initialize(definitionToInitialize);
        }
    }

    public void Initialize(
        PlayerDefinition playerDefinition,
        int maximumHealthOverride = 0)
    {
        if (playerDefinition == null)
        {
            Debug.LogError(
                "PlayerActor cannot initialize without a PlayerDefinition.",
                this
            );
            return;
        }

        definition = playerDefinition;
        Statuses.Clear();
        LastDamageSummary = "";
        PermanentLevel = AccountProgression.Current.Level(definition.PlayerId);
        var activeRun=AccountProgression.Current.ActiveRun;
        if(activeRun!=null && activeRun.playerId==definition.PlayerId) PermanentLevel=activeRun.level;
        maximumHealth = maximumHealthOverride > 0
            ? maximumHealthOverride
            : definition.HealthAtLevel(PermanentLevel);
        maximumHealth = CombatAmounts.Health(maximumHealth);
        BaseShieldCap = definition.ShieldCapAtLevel(PermanentLevel);
        maximumShield = CombatAmounts.Round(BaseShieldCap);
        currentHealth = maximumHealth;
        currentShield = potionShield = potionShieldMoves = 0;
        revivalCount = 0;
        isDefeated = false;
        isInitialized = true;

        gameObject.name = $"PlayerRuntime_{definition.DisplayName}";

        Initialized?.Invoke(this);
        MaximumHealthChanged?.Invoke(this, maximumHealth, maximumHealth);
        HealthChanged?.Invoke(this, currentHealth, maximumHealth);
        ShieldChanged?.Invoke(this, currentShield, maximumShield);

        Debug.Log(
            $"Initialized player {definition.DisplayName}. " +
            $"HP: {currentHealth}/{maximumHealth}.",
            this
        );
    }

    public bool TryTakeDamage(int amount, UnityEngine.Object source = null) =>
        TryTakeAttributedDamage(amount, source, null);

    public bool TryTakeAttributedDamage(
        int amount, UnityEngine.Object source, string damageReason)
    {
        if (!CanReceiveDamage || amount <= 0)
        {
            return false;
        }

        PlayerDamageContext context =
            new PlayerDamageContext(amount, source);

        BeforeDamage?.Invoke(this, context);

        if (context.IsCancelled)
        {
            return false;
        }

        int finalDamage = Mathf.Max(0, context.Amount);

        if (finalDamage == 0)
        {
            return false;
        }

        bool shieldWasActive = currentShield > 0;

        if (shieldWasActive)
        {
            finalDamage = CombatAmounts.Round(finalDamage * (double)Statuses.IncomingMultiplier * (1f - shieldDamageReduction));
        }
        else finalDamage = CombatAmounts.Round(finalDamage * (double)Statuses.IncomingMultiplier);

        int shieldDamage = Mathf.Min(currentShield, finalDamage);

        if (shieldDamage > 0)
        {
            currentShield -= shieldDamage;
            potionShield = Mathf.Max(0, potionShield - shieldDamage);
            ShieldDamaged?.Invoke(this, shieldDamage);
            ShieldChanged?.Invoke(this, currentShield, maximumShield);
        }

        // Capture the gate before events: a break-triggered shield grant cannot
        // make this same hit spill into HP or consume a second shield pool.
        int healthDamage = shieldWasActive ? 0 : finalDamage;
        int actualHealthDamage = 0;
        EnemyActor attacker = source as EnemyActor;
        if (attacker == null && source is Component component) attacker = component.GetComponent<EnemyActor>();
        string cause = attacker != null && attacker.Definition != null ? attacker.Definition.DisplayName : "Damage";
        if (source is SuffocationDamageSource) cause = "Suffocation";
        if (source is BurnDamageSource) cause = "Burn";
        LastDamageSummary = $"Last hit: {cause}\n{Mathf.Min(currentHealth, healthDamage)} HP lost · {shieldDamage} shield absorbed";

        if (healthDamage > 0)
        {
            int previousHealth = currentHealth;
            currentHealth = Mathf.Max(0, currentHealth - healthDamage);
            actualHealthDamage = previousHealth - currentHealth;

            if (actualHealthDamage > 0)
            {
                DamageTaken?.Invoke(this, actualHealthDamage);
                HealthChanged?.Invoke(this, currentHealth, maximumHealth);
            }
        }

        if (actualHealthDamage > 0 || shieldDamage > 0)
            DamageResolved?.Invoke(attacker, damageReason ?? (attacker?.Definition != null ? attacker.Definition.SpecialAbilityKind.ToString() : cause),
                actualHealthDamage, shieldDamage);

        if (currentHealth == 0)
        {
            HandleDefeat();
        }

        return shieldDamage > 0 || actualHealthDamage > 0;
    }

    public int GrantShield(int amount)
    {
        if (!isInitialized || isDefeated || amount <= 0)
        {
            return 0;
        }

        int previousShield = currentShield;
        currentShield = (int)Math.Min(maximumShield, (long)currentShield + CombatAmounts.Round(amount));
        int actualShieldGranted = currentShield - previousShield;

        if (actualShieldGranted <= 0)
        {
            return 0;
        }

        ShieldChanged?.Invoke(this, currentShield, maximumShield);
        ShieldGranted?.Invoke(this, actualShieldGranted);
        return actualShieldGranted;
    }

    public void GrantPotionShield(int amount, int moves)
    {
        int granted = GrantShield(amount);
        if (granted <= 0) return;
        potionShield = Mathf.Min(currentShield, potionShield + granted);
        potionShieldMoves = moves;
    }

    public void AdvancePotionShield()
    {
        if (potionShieldMoves <= 0 || --potionShieldMoves > 0 || potionShield <= 0) return;
        currentShield = Mathf.Max(0, currentShield - potionShield);
        potionShield = 0;
        ShieldChanged?.Invoke(this, currentShield, maximumShield);
    }

    public void RefreshShieldCap(RunUpgradeRuntime runtime = null)
    {
        if (!isInitialized) return;
        maximumShield = CombatAmounts.Round(RunUpgradeResolver.ResolveMaximumShield(BaseShieldCap, runtime));
        potionShield = Mathf.Max(0, potionShield - Mathf.Max(0, currentShield - maximumShield));
        currentShield = Mathf.Min(currentShield, maximumShield);
        ShieldChanged?.Invoke(this, currentShield, maximumShield);
    }

    public int Heal(int amount)
    {
        if (!isInitialized || isDefeated || amount <= 0)
        {
            return 0;
        }

        int previousHealth = currentHealth;
        currentHealth = (int)Math.Min(maximumHealth, (long)currentHealth + CombatAmounts.Round(amount * (double)Statuses.HealingMultiplier));
        int actualHealing = currentHealth - previousHealth;

        if (actualHealing <= 0)
        {
            return 0;
        }

        Healed?.Invoke(this, actualHealing);
        HealthChanged?.Invoke(this, currentHealth, maximumHealth);
        return actualHealing;
    }

    public void RestoreToFullHealth()
    {
        if (!isInitialized || isDefeated)
        {
            return;
        }

        Heal(maximumHealth - currentHealth);
    }

    public bool TryRevive(int restoredHealth)
    {
        if (!isInitialized || !isDefeated || restoredHealth <= 0)
        {
            return false;
        }

        isDefeated = false;
        currentHealth = Mathf.Min(CombatAmounts.Health(restoredHealth), maximumHealth);
        currentShield = potionShield = potionShieldMoves = 0;
        revivalCount++;

        Revived?.Invoke(this, revivalCount);
        HealthChanged?.Invoke(this, currentHealth, maximumHealth);
        ShieldChanged?.Invoke(this, currentShield, maximumShield);
        return true;
    }

    public void SetMaximumHealth(
        int newMaximumHealth,
        bool healAddedAmount = true)
    {
        if (!isInitialized)
        {
            return;
        }

        int clampedMaximum = CombatAmounts.Health(newMaximumHealth);

        if (clampedMaximum == maximumHealth)
        {
            return;
        }

        int previousMaximum = maximumHealth;
        maximumHealth = clampedMaximum;

        if (maximumHealth > previousMaximum &&
            healAddedAmount &&
            !isDefeated)
        {
            currentHealth = Mathf.Min(
                maximumHealth,
                currentHealth + (maximumHealth - previousMaximum)
            );
        }
        else
        {
            currentHealth = Mathf.Min(currentHealth, maximumHealth);
        }

        MaximumHealthChanged?.Invoke(
            this,
            previousMaximum,
            maximumHealth
        );
        HealthChanged?.Invoke(this, currentHealth, maximumHealth);
    }

    public void IncreaseMaximumHealth(
        int amount,
        bool healAddedAmount = true)
    {
        if (!isInitialized || amount <= 0)
        {
            return;
        }

        SetMaximumHealth(
            maximumHealth + amount,
            healAddedAmount
        );
    }

    private void HandleDefeat()
    {
        if (isDefeated)
        {
            return;
        }

        isDefeated = true;
        Statuses.Clear();

        if (currentShield > 0)
        {
            currentShield = potionShield = potionShieldMoves = 0;
            ShieldChanged?.Invoke(this, currentShield, maximumShield);
        }

        Defeated?.Invoke(this);
    }

    private void OnValidate()
    {
        maximumHealth = Mathf.Max(0, maximumHealth);
        currentHealth = Mathf.Clamp(currentHealth, 0, maximumHealth);
        maximumShield = Mathf.Max(1, maximumShield);
        currentShield = Mathf.Clamp(currentShield, 0, maximumShield);
        shieldDamageReduction = Mathf.Clamp(shieldDamageReduction, 0f, 0.95f);
        revivalCount = Mathf.Max(0, revivalCount);
    }

#if UNITY_EDITOR
    [ContextMenu("Prototype/Take 25 Damage")]
    private void DebugTakeDamage()
    {
        if (Application.isPlaying)
        {
            TryTakeDamage(25);
        }
    }

    [ContextMenu("Prototype/Grant 30 Shield")]
    private void DebugGrantShield()
    {
        if (Application.isPlaying)
        {
            GrantShield(30);
        }
    }

    [ContextMenu("Prototype/Heal 20 HP")]
    private void DebugHeal()
    {
        if (Application.isPlaying)
        {
            Heal(20);
        }
    }

    [ContextMenu("Prototype/Revive With 50 HP")]
    private void DebugRevive()
    {
        if (Application.isPlaying)
        {
            TryRevive(50);
        }
    }
#endif
}

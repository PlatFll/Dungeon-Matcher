using System;
using UnityEngine;

public enum RunUpgradeTheme { Board, Ability, Survival }

public enum RunUpgradeRarity
{
    Common = 0,
    Uncommon = 1,
    Rare = 2,
    Epic = 3
}

public enum RunUpgradeStat
{
    GemDamage = 0,
    MaximumHealth = 1,
    Healing = 2,
    ShieldGranted = 3,
    AbilityEnergyGain = 4,
    AbilityEnergyCost = 5,
    BarricadeDurabilityDamage = 6,
    CrackedGemsTargetCount = 7,
    AbilityDamage = 8,
    PoisonTickDamage = 9,
    PoisonDuration = 10,
    HealingBombHealing = 11,
    ShieldBombShield = 12,
    CrackedGemDamage = 13,
    RoyalDecreeDuration = 14,
    RoyalDecreeDamage = 15,
    MaximumShield = 16,
    BoardMemoryMoves = 17,
    BoardMemoryRewindShield = 18,
    RoyalDecreeMoves = 19
}

public enum RunUpgradeModifierOperation
{
    Flat = 0,
    AdditivePercent = 1,
    Multiplicative = 2
}

public enum RunUpgradeMechanic
{
    None = 0,
    CascadeCatalyst = 1,
    Bombsmith = 2,
    ChromaticConductor = 3,
    ChainReaction = 4,
    ToxicMomentum = 5,
    EmergencyPlating = 6,
    BossHunter = 7,
    Executioner = 8,
    OpeningVolley = 9,
    PreparedCasting = 10,
    ResonantCracks = 11,
    GentleLanding = 12,
    SplitDecision = 13,
    ThreeColorBraid = 14,
    Cornerstone = 15,
    CrossStitch = 16,
    QuietBell = 17,
    Counterfoil = 18,
    SpareWick = 19,
    SecondHelping = 20,
    MasonsApron = 21,
    LastLantern = 22,
    GemwrightsLoupe = 23,
    SoundingLine = 24,
    SilverThaw = 25,
    LeafThroughStone = 26,
    FaultReader = 27,
    FarFuse = 28,
    PlumbDrop = 29,
    CrossfireSeal = 30,
    SpareSocket = 31,
    TimeFuse = 32,
    Feverfew = 33,
    GreenLedger = 34,
    AntidoteSpoon = 35,
    BottleBank = 36,
    HeartRelay = 37,
    ShieldRivet = 38,
    MirrorBuckler = 39,
    PrismKey = 40,
    DarkSpectrum = 41,
    TwinFuses = 42,
    BombNursery = 43,
    WaxWarrant = 44,
    CourtColors = 45,
    RoyalPardon = 46,
    BoneGavel = 47,
    LastAudience = 48,
    HeirApparent = 49,
    IvoryStandard = 50,
    EmptyThrone = 51,
    Downbeat = 52,
    RestNote = 53,
    ChordBook = 54,
    TuningFork = 55,
    EchoChamber = 56,
    SilkMute = 57,
    CodaLantern = 58,
    DuetPin = 59,
    BrassHoof = 60,
    CorneringBell = 61,
    DustCloak = 62,
    Gatecrasher = 63,
    ShortRunway = 64,
    HornGuard = 65,
    WindingHorn = 66,
    VictoryLap = 67,
    SixthBell = 68,
    SplitPurse = 69,
    BullseyeToken = 70,
    SoftHolster = 71,
    ChalkLine = 72,
    LastCartridge = 73,
    TrickShot = 74,
    PowderDividend = 75
}

[Serializable]
public sealed class RunUpgradeModifier
{
    [SerializeField]
    private RunUpgradeStat stat;

    [SerializeField]
    private RunUpgradeModifierOperation operation;

    [SerializeField]
    [Tooltip(
        "Flat uses raw units, Additive Percent uses 0.15 for +15%, " +
        "and Multiplicative uses 1.15 for x1.15."
    )]
    private float value;

    public RunUpgradeStat Stat => stat;
    public RunUpgradeModifierOperation Operation => operation;
    public float Value => value;
}

[Serializable]
public sealed class RunUpgradeMechanicGrant
{
    [SerializeField]
    private RunUpgradeMechanic mechanic;

    public RunUpgradeMechanic Mechanic => mechanic;
}

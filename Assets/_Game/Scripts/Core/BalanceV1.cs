using System;
using UnityEngine;

/// <summary>One editable balance resource. Consumers never modify this data.</summary>
[Serializable]
public sealed class BalanceV1
{
    public int levelCap = 20;
    public int upgradeBase = 25;
    public int upgradeLinear = 15;
    public int upgradeQuadratic = 5;
    public int poisonLevel = 7;
    public int shieldLevel = 15;
    public int shieldPotionPrice = 22;
    public int megaPotionPrice = 42;
    public int colorBombPrice = 48;
    public int shieldPotionAmount = 25;
    public int shieldPotionMoves = 3;
    public int potionPrice = 18;
    public int bombPrice = 24;
    public float potionHealthFraction = 0.35f;
    public float consumableCooldown = 5f;
    public int maximumRunCharges = 3;
    public int consumableBombRadius = 1;
    public int maximumGlobalMines = 4;
    public int maximumGlobalStructures = 10;
    public int maximumGlobalChains = 6;
    public int shieldBombBase = 25;
    public int shieldBombGrowth = 2;
    public int waveGoldBase = 5;
    public int waveGoldDivisor = 3;
    public int milestoneGold = 12;
    public int kingGold = 60;
    public int bestWaveGold = 2;
    public int firstKingGold = 80;
    public int[] cardWaves = { 2, 5, 9, 13, 17, 21, 25, 28 };

    private static BalanceV1 current;
    public static BalanceV1 Current
    {
        get
        {
            if (current == null)
            {
                var data = Resources.Load<TextAsset>("Balance/BalanceV1");
                current = data != null ? JsonUtility.FromJson<BalanceV1>(data.text) : new BalanceV1();
            }
            return current;
        }
    }

    public int UpgradeCost(int level)
    {
        int n = Mathf.Clamp(level, 1, levelCap) - 1;
        return upgradeBase + upgradeLinear * n + upgradeQuadratic * n * n;
    }

    // A non-level reward is still a supported mastery type. Never display this as a level.
    public const int TutorialReward = 0;
    public int UnlockLevel(GemSpecialType type)
    {
        switch (type)
        {
            case GemSpecialType.RowBomb:
            case GemSpecialType.ColumnBomb: return 1;
            case GemSpecialType.PoisonBomb: return poisonLevel;
            case GemSpecialType.HealingBomb: return TutorialReward;
            case GemSpecialType.ShieldBomb: return shieldLevel;
            case GemSpecialType.ColorCrystal: return 1;
            default: return int.MaxValue;
        }
    }

    public bool OffersCard(int completedWave) => Array.IndexOf(cardWaves, completedWave) >= 0 ||
        (completedWave >= 32 && completedWave % 4 == 0);
    public int WaveGold(int wave) => waveGoldBase + Mathf.Max(0, wave - 1) / Mathf.Max(1, waveGoldDivisor);
}

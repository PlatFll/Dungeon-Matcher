using System;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class PlayerAbilityEnergy : MonoBehaviour
{
    [Header("Energy")]
    [SerializeField, Min(1)]
    private int maximumEnergy = 100;

    public event Action<int, int> EnergyChanged;

    public int CurrentEnergy { get; private set; }

    public int MaximumEnergy => maximumEnergy;

    public bool IsFull =>
        CurrentEnergy >= maximumEnergy;

    public void AddEnergy(int amount)
    {
        if (amount <= 0)
        {
            return;
        }

        SetEnergy(
            CurrentEnergy + amount
        );
    }

    public bool TrySpendEnergy(int amount)
    {
        if (amount <= 0 ||
            CurrentEnergy < amount)
        {
            return false;
        }

        SetEnergy(
            CurrentEnergy - amount
        );

        return true;
    }

    public void ResetEnergy()
    {
        SetEnergy(0);
    }

    private void SetEnergy(int newEnergy)
    {
        int clampedEnergy =
            Mathf.Clamp(
                newEnergy,
                0,
                maximumEnergy
            );

        if (clampedEnergy == CurrentEnergy)
        {
            return;
        }

        CurrentEnergy = clampedEnergy;

        EnergyChanged?.Invoke(
            CurrentEnergy,
            maximumEnergy
        );
    }

    private void OnValidate()
    {
        maximumEnergy =
            Mathf.Max(
                1,
                maximumEnergy
            );
    }
}

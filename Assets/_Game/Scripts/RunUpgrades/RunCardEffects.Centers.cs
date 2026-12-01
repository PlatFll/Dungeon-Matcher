using UnityEngine;
using M = RunUpgradeMechanic;

internal sealed partial class RunCardEffects
{
    int centerColors, centerIndex, totalCenters;
    bool echoUsed, duetArmed, duetUsed, centerTriggered, finalCenter, finalKill;

    internal void StartCenters(int count)
    {
        centerIndex = centerColors = 0;
        totalCenters = count;
        echoUsed = duetArmed = duetUsed = finalCenter = finalKill = false;
    }
    internal int CenterDamage(GemType color, int damage, bool triggered)
    {
        int bit = 1 << (int)color;
        int extra = 0;
        if (centerIndex == 0 && Has(M.Downbeat)) extra += 6;
        if (!echoUsed && (centerColors & bit) != 0 && Has(M.EchoChamber))
        { echoUsed = true; extra += 12; }
        if (duetArmed && !duetUsed && Has(M.DuetPin))
        { duetUsed = true; extra += Mathf.RoundToInt(damage * .5f); }
        centerTriggered = triggered;
        centerColors |= bit;
        finalCenter = ++centerIndex == totalCenters;
        return damage + extra;
    }
    internal void CenterHit(EnemyActor recipient)
    { if (finalCenter && recipient != null && recipient.IsDefeated) finalKill = true; }
    internal void EndCenter()
    { finalCenter = false; if (centerTriggered) duetArmed = true; }
    internal void EndCenters(bool anySpecial)
    {
        if (Has(M.RestNote) && totalCenters > 0 && totalCenters < 3) Shield((3-totalCenters)*5);
        if (Has(M.ChordBook) && CountColors(centerColors) >= 3) Energy(8);
        if (Has(M.SilkMute) && !anySpecial) Shield(5);
        if (Has(M.CodaLantern) && finalKill) Heal(10);
    }
}

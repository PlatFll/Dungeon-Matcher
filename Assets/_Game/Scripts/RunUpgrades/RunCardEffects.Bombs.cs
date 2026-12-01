using System.Collections.Generic;
using UnityEngine;
using M = RunUpgradeMechanic;

internal sealed partial class RunCardEffects
{
    internal void Created(Gem gem, bool deliberateFive, int born)
    {
        if (deliberateFive)
        {
            if (Has(M.SpareSocket)) Energy(4);
            if (Has(M.BombNursery) && ++State.creations == 3)
            { State.creations = 0; Shield(10); Energy(8); }
        }
        if (Has(M.TimeFuse) && (gem.SpecialType == GemSpecialType.RowBomb || gem.SpecialType == GemSpecialType.ColumnBomb))
        { ForgetBomb(gem.BoardIdentity); State.fuseIds.Add(gem.BoardIdentity); State.fuseBirth.Add(born); }
    }

    internal void ForgetBomb(int id)
    {
        int index = State.fuseIds.IndexOf(id);
        if (index < 0) return;
        State.fuseIds.RemoveAt(index);
        State.fuseBirth.RemoveAt(index);
    }
    internal bool Aged(Gem bomb, int completed)
    {
        int index = State.fuseIds.IndexOf(bomb.BoardIdentity);
        return index >= 0 && completed - State.fuseBirth[index] >= 2;
    }
    internal int LineBonus(List<Gem> bombs, Gem gem, int width, int height, int completed, out bool aged)
    {
        bool far = false, plumb = false;
        aged = false;
        foreach (var bomb in bombs)
        {
            if (bomb.SpecialType == GemSpecialType.RowBomb && bomb.Row == gem.Row)
            {
                if ((bomb.Column == 0 && 2 * gem.Column > width - 1) ||
                    (bomb.Column == width - 1 && 2 * gem.Column < width - 1)) far = true;
            }
            else if (bomb.SpecialType == GemSpecialType.ColumnBomb && bomb.Column == gem.Column)
                plumb |= bomb.Row < 2 || bomb.Row >= height - 2;
            else continue;
            if (Has(M.TimeFuse) && Aged(bomb, completed)) aged = true;
        }
        return (far && Has(M.FarFuse) ? 4 : 0) + (plumb && Has(M.PlumbDrop) ? 3 : 0);
    }

    internal void Chain(bool row, bool column)
    { if (row && column && Has(M.CrossfireSeal)) { Shield(10); Heal(5); } }
    internal void BeginFreeAction() { poisonFired = healingFired = waterPaid = feverPaid = false; }
    internal void SettleBombs()
    {
        if (poisonFired && healingFired && Has(M.AntidoteSpoon) && Player != null && !Player.IsDefeated)
            Player.Statuses.ShortenOldest();
        poisonFired = healingFired = false;
    }

    internal void Poison()
    {
        poisonFired = true;
        if (!feverPaid && Has(M.Feverfew) && Player.CurrentHealth * 2L < Player.MaximumHealth)
        { feverPaid = true; Heal(5); }
    }
    internal void HealingBomb(int actual)
    {
        healingFired = true;
        if (actual > 0 && Has(M.HeartRelay)) State.heart = true;
        if (actual >= 10 && Has(M.BottleBank)) Shield(5);
    }
    internal void ShieldBomb(int before, int actual)
    {
        if (actual <= 0) return;
        if (before == 0 && Has(M.ShieldRivet)) Shield(5);
        if (Has(M.MirrorBuckler)) State.mirror = true;
    }
    internal void Crystal(GemType color)
    {
        if (Has(M.PrismKey) && Player.Definition.AffinityGemType == color) Heal(5);
        if (!Has(M.DarkSpectrum)) return;
        var target = FirstEnemy(e => e.AssignedGemType == color);
        if (target == null) return;
        State.spectrumTarget = target.PersistentId;
        State.spectrumColor = (int)color;
    }
}

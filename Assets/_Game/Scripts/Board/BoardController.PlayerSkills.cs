using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public partial class BoardController
{
    public event Action<GemType,int> DeliberateColorCleared;
    public event Action AbilityCascadeResolved;
    public event Action AbilityBombDetonated;
    private HashSet<int> abilityBombs;
    public bool IsResolvingSkillClear => abilityBombs != null;

    public int WeakenRemovableHazards(int count, int nearColumn, bool destroy = false)
    {
        int hits = 0;
        bool needsRefill = false;
        var cells = barricadeCells.Keys.Concat(vineNodes.Select(v => new Vector2Int(v.x, v.y)))
            .Distinct().OrderBy(cell => Mathf.Abs(cell.x-nearColumn) + Height-1-cell.y)
            .ThenByDescending(cell => cell.y).ThenBy(cell => cell.x).ToArray();
        foreach (var cell in cells)
            {
                if (hits == count) break;
                if (barricadeCells.TryGetValue(cell,out var state))
                {
                    DamageBarricadeCell(cell,state,!destroy,false,destroy ? state.RemainingDurability : 0);
                    needsRefill |= !barricadeCells.ContainsKey(cell);
                    hits++;
                    continue;
                }
                var vine=vineNodes.Find(v=>v.x==cell.x && v.y==cell.y);
                if (vine!=null) { RemoveVine(vine,true); hits++; }
            }
        if (needsRefill && !isBusy)
        {
            isBusy = true;
            StartCoroutine(SettleHazardRemoval());
        }
        return hits;
    }

    private IEnumerator SettleHazardRemoval()
    {
        try
        {
            yield return CollapseAndRefillBoard();
            var matches = FindAllMatches();
            if (matches.Count > 0) yield return ResolveCascades(matches, null, null);
            else if (!HasAvailableMove()) yield return ReshuffleBoard();
        }
        finally { isBusy = false; }
    }

    public bool TryResolveSkillCells(HashSet<Gem> targets, Action completed)
    {
        if (isBusy || IsExternalInputBlocked || targets == null || targets.Count == 0 ||
            Time.timeScale <= 0 || targets.RemoveWhere(g => g == null || !IsGemStillOnBoard(g)) > 0) return false;
        isBusy = true;
        abilityBombs = new HashSet<int>();
        RunCardEffects.Live?.BeginFreeAction();
        StartCoroutine(ResolveSkillCells(targets, completed));
        return true;
    }

    private IEnumerator ResolveSkillCells(HashSet<Gem> targets, Action completed)
    {
        try
        {
            // Defer destructive work until the accepted cast has spent its charge.
            yield return null;
            var expanded = BuildBombExpandedClearSet(targets, true, out var crystals);
            ReportBombClearsToCombat(null, expanded, 0, BoardClearSource.Ability);
            yield return ClearMatchesWithBurstTargets(expanded, null, activateSpecials:true, genericBurstTargets:targets);
            yield return ResolveBombTriggeredCrystalRequests(crystals);
            yield return CollapseAndRefillBoard();
            var matches = FindAllMatches();
            if (matches.Count > 0) yield return ResolveCascades(matches, null, null);
            else if (!HasAvailableMove()) yield return ReshuffleBoard();
        }
        finally
        {
            RunCardEffects.Live?.SettleBombs();
            abilityBombs = null;
            isBusy = false;
            completed?.Invoke();
        }
    }

    private void ObserveSkillBombs(HashSet<Gem> expanded)
    {
        if (abilityBombs == null) return;
        foreach (var gem in expanded)
            if (gem != null && gem.SpecialType != GemSpecialType.None && abilityBombs.Add(gem.BoardIdentity))
                AbilityBombDetonated?.Invoke();
    }
}

using System;
using System.Collections.Generic;
using UnityEngine;

public partial class BoardController
{
    public bool IsBusy =>
        isBusy || pendingCombatEffects > 0 ||
        HasPendingBoardMutation;

    [Header("Combat")]
    [SerializeField]
    [Tooltip(
        "Receives real board matches and converts them " +
        "into damage against enemies."
    )]
    private CombatController combatController;

    public event Action<BoardClearContext>
        BoardClearResolved;

    public event Action<BoardClearOutcome>
        BoardClearOutcomeResolved;
    private readonly List<Gem> damageLines = new List<Gem>();
    private readonly Dictionary<GemType,int> lineDamage = new Dictionary<GemType,int>();
    private readonly Dictionary<GemType,int> agedCounts = new Dictionary<GemType,int>();
    public bool ReportingManualClear { get; private set; }
    public CombatController Combat => combatController;

    private void ReportMatchesToCombat(
        HashSet<Gem> matches,
        int cascadeDepth,
        List<SpecialGemCreationRequest>
            specialGemCreationRequests,
        bool deliberatePlayerClear = false)
    {
        if (matches == null || matches.Count == 0)
        {
            return;
        }

        var matchGroups = BuildConnectedMatchGroups(matches);
        if (IsResolvingSkillClear) AbilityCascadeResolved?.Invoke();
        if (deliberatePlayerClear)
            foreach (var group in matchGroups)
                if (group.Count > 0) DeliberateColorCleared?.Invoke(group[0].Type, group.Count);
        RunCardEffects.Live?.ReadGroups(matchGroups, deliberatePlayerClear, cascadeDepth);
        if (deliberatePlayerClear) MarkDeliberateClear(matches);
        RegisterAquaticClear(matches, deliberatePlayerClear);
        RegisterMinePlayerMatch(matches, deliberatePlayerClear);
        int pinsBefore = pinnedGemOwners.Count;
        BreakPinsAdjacentToMatches(matches);
        if (deliberatePlayerClear && pinnedGemOwners.Count < pinsBefore) EmitProgression(0, false, ResonanceMastery.TacticalCounter);
        DamageBarricadesForClear(matches, null, deliberatePlayerClear);

        foreach (List<Gem> group in matchGroups)
        {
            if (group == null || group.Count < 3)
            {
                continue;
            }

            Gem firstGem = group[0];

            if (firstGem == null)
            {
                continue;
            }

            GemType gemType = firstGem.Type;
            int triggerGemCount = group.Count;
            int preservedGemCount = 0;

            if (specialGemCreationRequests != null)
            {
                foreach (SpecialGemCreationRequest request
                         in specialGemCreationRequests)
                {
                    if (!request.IsValid ||
                        request.GemToPreserve == null ||
                        !group.Contains(request.GemToPreserve))
                    {
                        continue;
                    }

                    preservedGemCount++;
                }
            }

            int destroyedGemCount =
                Mathf.Max(0, triggerGemCount - preservedGemCount);

            if (destroyedGemCount <= 0)
            {
                continue;
            }

            int safeCascadeDepth = Mathf.Max(0, cascadeDepth);
            BoardMatchType matchType = DetermineMatchType(group, true);

            BoardClearContext clearContext =
                new BoardClearContext(
                    gemType,
                    destroyedGemCount,
                    safeCascadeDepth,
                    BoardClearSource.Match,
                    matchType,
                    triggerGemCount
                );

            if (deliberatePlayerClear)
            {
                RunCardEffects.Live?.BeginGroup(group, width, height);
                foreach (var gem in group)
                    if (crumbleBreakMoves.ContainsKey(new Vector2Int(gem.Column, gem.Row))) RunCardEffects.Live?.MatchedWarning();
            }
            ReportProgressionMatch(clearContext, deliberatePlayerClear);
            BoardClearResolved?.Invoke(clearContext);

            bool damagedMatchingEnemy = false;

            if (combatController != null)
            {
                ReportingManualClear = deliberatePlayerClear;
                try { damagedMatchingEnemy = combatController.ResolveGemClear(clearContext); }
                finally { ReportingManualClear = false; }
            }

            if (deliberatePlayerClear) RunCardEffects.Live?.EndGroup(damagedMatchingEnemy);
            BoardClearOutcomeResolved?.Invoke(
                new BoardClearOutcome(
                    clearContext,
                    damagedMatchingEnemy
                )
            );
        }
    }

    private void ReportBombClearsToCombat(
        HashSet<Gem> originalMatches,
        HashSet<Gem> expandedClearSet,
        int cascadeDepth,
        BoardClearSource clearSource = BoardClearSource.Bomb)
    {
        if (expandedClearSet == null || expandedClearSet.Count == 0)
        {
            return;
        }

        RegisterAquaticClear(expandedClearSet, false);
        DamageBarricadesAdjacentToClears(
            expandedClearSet,
            originalMatches
        );

        // Run-upgrade gameplay reads one deterministic description of the
        // specials participating in this authoritative expanded clear. It is
        // deliberately emitted from combat reporting rather than VFX.
        ReportProgressionSpecial(expandedClearSet, cascadeDepth == 0);
        ObserveSkillBombs(expandedClearSet);
        ReportRunUpgradeSpecialClearPrepared(expandedClearSet);

        try
        {
            ReportBombClearSetToVFX(
                expandedClearSet,
                clearSource
            );

            Dictionary<GemType, int> clearedGemCounts =
                new Dictionary<GemType, int>();

            var cards = RunCardEffects.Live;
            damageLines.Clear();
            lineDamage.Clear();
            agedCounts.Clear();
            if (cards != null && (cards.Has(RunUpgradeMechanic.TimeFuse) || cards.Has(RunUpgradeMechanic.FarFuse) || cards.Has(RunUpgradeMechanic.PlumbDrop)))
                foreach (var source in expandedClearSet)
                    if (source != null && (source.SpecialType == GemSpecialType.RowBomb || source.SpecialType == GemSpecialType.ColumnBomb)) damageLines.Add(source);
            foreach (Gem gem in expandedClearSet)
            {
                if (gem == null)
                {
                    continue;
                }

                if (originalMatches != null && originalMatches.Contains(gem))
                {
                    continue;
                }

                if (gem.SpecialType == GemSpecialType.ColorCrystal)
                {
                    continue;
                }

                if (!clearedGemCounts.ContainsKey(gem.Type))
                {
                    clearedGemCounts[gem.Type] = 0;
                }

                clearedGemCounts[gem.Type]++;
                if (damageLines.Count > 0)
                {
                    int extra = cards.LineBonus(damageLines, gem, width, height, completedValidPlayerMoves, out bool aged);
                    lineDamage.TryGetValue(gem.Type, out int prior);
                    lineDamage[gem.Type] = prior + extra;
                    if (aged) { agedCounts.TryGetValue(gem.Type, out int count); agedCounts[gem.Type] = count + 1; }
                }
            }

            int safeCascadeDepth = Mathf.Max(0, cascadeDepth);

            foreach (KeyValuePair<GemType, int> result
                     in clearedGemCounts)
            {
                BoardClearContext clearContext =
                    new BoardClearContext(
                        result.Key,
                        result.Value,
                        safeCascadeDepth,
                        clearSource,
                        BoardMatchType.Other
                    );

                EmitProgression(clearContext.GemCount, true);
                BoardClearResolved?.Invoke(clearContext);

                bool damagedMatchingEnemy = false;

                if (combatController != null)
                {
                    lineDamage.TryGetValue(result.Key, out int extra);
                    agedCounts.TryGetValue(result.Key, out int aged);
                    damagedMatchingEnemy = combatController.ResolveLineGemClear(clearContext, extra, aged);
                }

                BoardClearOutcomeResolved?.Invoke(
                    new BoardClearOutcome(
                        clearContext,
                        damagedMatchingEnemy
                    )
                );
            }
        }
        finally
        {
            damageLines.Clear();
            ReportRunUpgradeSpecialClearFinished();
        }
    }

    private List<List<Gem>> BuildConnectedMatchGroups(HashSet<Gem> matches)
    {
        List<Gem> orderedMatches = new List<Gem>();

        foreach (Gem gem in matches)
        {
            if (gem != null)
            {
                orderedMatches.Add(gem);
            }
        }

        orderedMatches.Sort(CompareGemsByGridPosition);

        HashSet<Gem> unvisited = new HashSet<Gem>(orderedMatches);
        List<List<Gem>> groups = new List<List<Gem>>();

        foreach (Gem startingGem in orderedMatches)
        {
            if (!unvisited.Remove(startingGem))
            {
                continue;
            }

            List<Gem> group = new List<Gem>();
            Queue<Gem> pending = new Queue<Gem>();
            pending.Enqueue(startingGem);

            while (pending.Count > 0)
            {
                Gem current = pending.Dequeue();
                group.Add(current);

                TryQueueMatchingNeighbour(
                    current.Column - 1,
                    current.Row,
                    current.Type,
                    unvisited,
                    pending
                );
                TryQueueMatchingNeighbour(
                    current.Column + 1,
                    current.Row,
                    current.Type,
                    unvisited,
                    pending
                );
                TryQueueMatchingNeighbour(
                    current.Column,
                    current.Row - 1,
                    current.Type,
                    unvisited,
                    pending
                );
                TryQueueMatchingNeighbour(
                    current.Column,
                    current.Row + 1,
                    current.Type,
                    unvisited,
                    pending
                );
            }

            group.Sort(CompareGemsByGridPosition);
            groups.Add(group);
        }

        return groups;
    }

    private void TryQueueMatchingNeighbour(
        int column,
        int row,
        GemType requiredType,
        HashSet<Gem> unvisited,
        Queue<Gem> pending)
    {
        Gem neighbour = GetGem(column, row);

        if (neighbour == null || neighbour.Type != requiredType)
        {
            return;
        }

        if (!unvisited.Remove(neighbour))
        {
            return;
        }

        pending.Enqueue(neighbour);
    }

    private static BoardMatchType DetermineMatchType(
        List<Gem> group,
        bool distinguishCrossShape = false)
    {
        if (group == null || group.Count < 3)
        {
            return BoardMatchType.Other;
        }

        HashSet<Vector2Int> matchedPositions =
            new HashSet<Vector2Int>();

        foreach (Gem gem in group)
        {
            if (gem == null)
            {
                return BoardMatchType.Other;
            }

            matchedPositions.Add(
                new Vector2Int(gem.Column, gem.Row)
            );
        }

        foreach (Gem intersection in group)
        {
            Vector2Int intersectionPosition =
                new Vector2Int(
                    intersection.Column,
                    intersection.Row
                );

            int leftCount = CountConnectedMatchPositions(
                matchedPositions,
                intersectionPosition,
                Vector2Int.left
            );
            int rightCount = CountConnectedMatchPositions(
                matchedPositions,
                intersectionPosition,
                Vector2Int.right
            );
            int belowCount = CountConnectedMatchPositions(
                matchedPositions,
                intersectionPosition,
                Vector2Int.down
            );
            int aboveCount = CountConnectedMatchPositions(
                matchedPositions,
                intersectionPosition,
                Vector2Int.up
            );

            int horizontalCount = 1 + leftCount + rightCount;
            int verticalCount = 1 + belowCount + aboveCount;

            if (horizontalCount < 3 || verticalCount < 3)
            {
                continue;
            }

            bool isHorizontalMiddle = leftCount > 0 && rightCount > 0;
            bool isVerticalMiddle = belowCount > 0 && aboveCount > 0;

            if (!isHorizontalMiddle && !isVerticalMiddle)
            {
                return BoardMatchType.LShape;
            }

            if (distinguishCrossShape &&
                isHorizontalMiddle &&
                isVerticalMiddle)
            {
                return BoardMatchType.CrossShape;
            }

            return BoardMatchType.TShape;
        }

        int firstRow = group[0].Row;
        int firstColumn = group[0].Column;
        bool allSameRow = true;
        bool allSameColumn = true;

        for (int index = 1; index < group.Count; index++)
        {
            Gem gem = group[index];

            if (gem.Row != firstRow)
            {
                allSameRow = false;
            }

            if (gem.Column != firstColumn)
            {
                allSameColumn = false;
            }
        }

        bool isStraight = allSameRow || allSameColumn;

        if (!isStraight)
        {
            return BoardMatchType.Other;
        }

        if (group.Count >= 5)
        {
            return BoardMatchType.StraightFive;
        }

        if (group.Count == 4)
        {
            return BoardMatchType.StraightFour;
        }

        if (group.Count == 3)
        {
            return BoardMatchType.NormalThree;
        }

        return BoardMatchType.Other;
    }

    private static int CountConnectedMatchPositions(
        HashSet<Vector2Int> matchedPositions,
        Vector2Int startingPosition,
        Vector2Int direction)
    {
        int count = 0;
        Vector2Int currentPosition = startingPosition + direction;

        while (matchedPositions.Contains(currentPosition))
        {
            count++;
            currentPosition += direction;
        }

        return count;
    }

    private static int CompareGemsByGridPosition(Gem first, Gem second)
    {
        if (ReferenceEquals(first, second))
        {
            return 0;
        }

        if (first == null)
        {
            return 1;
        }

        if (second == null)
        {
            return -1;
        }

        int rowComparison = first.Row.CompareTo(second.Row);

        if (rowComparison != 0)
        {
            return rowComparison;
        }

        return first.Column.CompareTo(second.Column);
    }
}

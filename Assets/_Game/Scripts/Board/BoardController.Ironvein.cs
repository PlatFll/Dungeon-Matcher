using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class BoardController
{
    internal bool HasMineStoneAt(Vector2Int cell) =>
        barricadeCells.TryGetValue(cell,out var barrier) && IsMineStone(barrier);

    private MineEnvironmentState mine;
    public MineEnvironmentState Mine => mine;
    public event Action MineChanged;
    private ZoneDefinition MineZone => RunSession.Current?.Zone?.Definition;
    private bool UsesMine => MineZone?.maturesStone == true;
    private int MineMove => Math.Max(completedValidPlayerMoves, CombatMoveClock.EffectAction);
    public int MineStoneCount
    {
        get { int count = 0; foreach (var s in barricadeCells.Values) if (IsMineStone(s)) count++; return count; }
    }
    private static bool IsMineStone(BarricadeCellState state) => state?.Style == EnemyBarricadeStyle.MineStone;

    public void InitializeMine()
    {
        if (!UsesMine) return;
        mine ??= new MineEnvironmentState { lastSettledMove = completedValidPlayerMoves };
        if (mine.drills == null) mine.drills = new List<MineDrillState>();
        if (mine.version == MineEnvironmentState.CurrentVersion && mine.drills.Count == MineEnvironmentState.DrillCount) return;
        // Migrate the old two-machine network without refunding or discarding fuel.
        // Its vertical lane becomes the same numbered row; IDs remain stable.
        foreach (var drill in mine.drills)
        {
            drill.horizontal = true;
            drill.fromRight = drill.id % 2 == 0;
            drill.lane = Mathf.Clamp(drill.lane, 0, height - 1);
        }
        for (int id = 1; id <= MineEnvironmentState.DrillCount; id++)
            if (!mine.drills.Exists(d => d.id == id))
            {
                bool right = id % 2 == 0; int row = MineEnvironmentState.InitialRow(id, height);
                // Legacy lanes retain priority; never stack two same-side housings.
                for (int offset = 0; offset < height; offset++)
                {
                    int candidate = (row + offset) % height;
                    if (mine.drills.Exists(d => d.fromRight == right && d.lane == candidate)) continue;
                    row = candidate; break;
                }
                mine.drills.Add(new MineDrillState { id = id, horizontal = true, fromRight = right, lane = row });
            }
        mine.drills.Sort((a, b) => a.id.CompareTo(b.id));
        mine.version = MineEnvironmentState.CurrentVersion;
    }

    public bool TryQueuePlaceMineStones(EnemyActor owner, int count, int ownerCap,
        MineStoneStage stage = MineStoneStage.Brittle, Action<bool> completed = null,
        Func<bool> cancelled = null, bool waitForImpact = false)
    {
        if (!UsesMine || !Enum.IsDefined(typeof(MineStoneStage), stage)) return false;
        InitializeMine();
        return TryQueuePlaceBarricades(owner, count, ownerCap, (int)stage + 1,
            EnemyBarricadeStyle.MineStone, false, true, completed, cancelled, waitForImpact);
    }

    private int RemainingMineCapacity => Math.Max(0, MineZone.maximumMineStones - MineStoneCount);

    public bool TryQueueMineCore(EnemyActor owner, Action<long> placed, Action<bool> completed, Func<bool> cancelled)
    {
        if (!UsesMine) return false;
        return TryQueuePlaceBarricades(owner, 1, 6, 3, EnemyBarricadeStyle.MineStone,
            false, true, completed, cancelled, false, true, placed);
    }
    public void ReleaseMineCore(long id)
    {
        foreach (var pair in barricadeCells)
            if (pair.Value.MineStone?.id == id)
            { pair.Value.MineStone.isCore = false; CreateOrRefreshBarricadeView(pair.Key,pair.Value); }
        MineChanged?.Invoke();
    }

    private MineStoneState NewMineStone(EnemyActor owner, int durability)
    {
        InitializeMine();
        return new MineStoneState { id = mine.nextStoneId++, ownerId = owner?.PersistentId ?? 0,
            stage = (MineStoneStage)Mathf.Clamp(durability - 1, 0, 2), bornMove = MineMove,
            lastAdvanceMove = MineMove };
    }

    private IEnumerator ExecuteMineEnvironment(int move)
    {
        AdvanceMineStones(move);
        var travel=RunSession.Current?.Travel;
        if(!UsesMine || mine.naturalStoneIntroduced || travel?.State.enabled!=true || travel.LocalWave<2 ||
            RunSession.Current.Player.IsDefeated)yield break;
        // The one natural lesson uses the same structural mutation/counterplay
        // checks as every placed stone, without inventing a hidden enemy owner.
        var request=new BoardMutationRequest { Kind=BoardMutationKind.PlaceBarricades,
            NaturalMineStone=true, BarricadeStyle=EnemyBarricadeStyle.MineStone,
            BarricadeCount=1,MaximumOwnedBarricades=1,BarricadeDurability=1,ProtectSpecialGems=true };
        yield return ExecutePlaceBarricadesRequest(request);
        if(request.Succeeded){mine.naturalStoneIntroduced=true;MineChanged?.Invoke();}
    }

    private void AdvanceMineStones(int move)
    {
        if (!UsesMine) return;
        InitializeMine();
        if (move <= mine.lastSettledMove) return;
        mine.lastSettledMove = move;
        foreach (var entry in barricadeCells)
        {
            var state = entry.Value;
            if (!IsMineStone(state) || state.MineStone == null) continue;
            if (state.MineStone.Advance(move, MineZone.mineMovesPerStage))
            {
                state.MaximumDurability = state.RemainingDurability = (int)state.MineStone.stage + 1;
                CreateOrRefreshBarricadeView(entry.Key, state);
                StartBarricadeMaterialization(state);
            }
        }
        MineChanged?.Invoke();
    }

    private MineEnvironmentState CaptureMine() => mine == null ? null :
        JsonUtility.FromJson<MineEnvironmentState>(JsonUtility.ToJson(mine));
    private int MineOwnerInstance(MineStoneState stone)
    {
        if (stone == null || RunSession.Current?.Waves == null) return 0;
        foreach (var actor in RunSession.Current.Waves.ActiveEnemies)
            if (actor != null && !actor.IsDefeated && actor.PersistentId == stone.ownerId) return actor.GetInstanceID();
        return 0;
    }
    private void RestoreMine(MineEnvironmentState saved)
    {
        mine = UsesMine && saved != null ? JsonUtility.FromJson<MineEnvironmentState>(JsonUtility.ToJson(saved)) : null;
        InitializeMine();
        MineChanged?.Invoke();
    }

    // Photographs may rewind ordinary gems, but never resurrect a consumed stone,
    // repair durability or reverse material age. Keep current cell occupancy too.
    private void ReconcileMineMemory(BoardCombatSnapshot saved, List<Vector2Int> openings)
    {
        foreach (var cell in saved.cells)
        {
            if (cell.barricade && cell.barricadeStyle == EnemyBarricadeStyle.MineStone)
            {
                cell.barricade = cell.hasGem = false; cell.mineStone = null;
                openings.Add(new Vector2Int(cell.x, cell.y));
            }
        }
        foreach (var pair in barricadeCells)
        {
            if (!IsMineStone(pair.Value)) continue;
            var cell = saved.cells.Find(c => c.x == pair.Key.x && c.y == pair.Key.y);
            var state = pair.Value;
            cell.hasGem = cell.mined = cell.banner = cell.pinned = cell.frozen = cell.movable = false;
            cell.crumbleRestoreMove = 0; cell.barricade = true;
            // Mine source identity is persistent, independent of the caller's
            // slot-based continuation or instance-based photograph key space.
            cell.barricadeOwner = -1;
            cell.barricadeStyle = EnemyBarricadeStyle.MineStone;
            cell.durability = state.RemainingDurability; cell.maximumDurability = state.MaximumDurability;
            cell.mineStone = state.MineStone.Copy();
            openings.RemoveAll(p => p == pair.Key);
        }
    }

    private Sprite MineStoneSprite(BarricadeCellState state)
    {
        var theme = GameplayThemeSkin.Current;
        int damage = Mathf.Max(0, state.MaximumDurability - state.RemainingDurability);
        Sprite Damaged(Sprite[] frames) => frames != null && damage > 0 && damage <= frames.Length ? frames[damage-1] : null;
        if (state.MineStone?.isCore == true && theme?.mineCore != null)
            return Damaged(theme.mineCoreDamaged) ?? theme.mineCore;
        if (state.MineStone?.stage == MineStoneStage.Hardened && damage > 0 && theme?.mineHardenedDamaged != null)
            return theme.mineHardenedDamaged;
        if (state.MineStone?.stage == MineStoneStage.Obsidian && Damaged(theme?.mineObsidianDamaged) is Sprite broken)
            return broken;
        var art = theme?.mineStoneStages;
        int stage = (int)(state.MineStone?.stage ?? MineStoneStage.Brittle);
        return art != null && stage < art.Length && art[stage] != null ? art[stage] : GetBarricadeFallbackSprite();
    }
}

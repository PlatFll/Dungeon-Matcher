using System;
using System.Collections.Generic;
using UnityEngine;
using M = RunUpgradeMechanic;

public interface ICounterableWarning
{
    bool HasWarning { get; }
}

[Serializable]
public sealed class RunCardEffectsSnapshot
{
    public int visit = -1, wave = -1, seen;
    public bool corner, counterfoil, secondHelping, lanternUsed, lantern;
    public int braidColors, lastBraidColor, previousAxis, readyMoves, creations;
    public bool wick, leaf, ledger, heart, mirror, emptyThrone, turnEnergy, lap, chalk, cartridge, powder;
    public long spectrumTarget;
    public int spectrumColor;
    public bool wax, gavel, heir;
    public int decreeColors, audienceRemainder;
    public List<int> fuseIds = new List<int>();
    public List<int> fuseBirth = new List<int>();

    public static bool Supports(RunCardEffectsSnapshot s)
    {
        if (s == null) return true;
        int count = s.fuseIds?.Count ?? 0;
        if (count != (s.fuseBirth?.Count ?? 0) || count > 1024 || (s.seen & ~15) != 0 || s.audienceRemainder < 0 || s.audienceRemainder >= CombatAmounts.Step * 100 ||
            (s.braidColors & ~63) != 0 || s.lastBraidColor < 0 || s.lastBraidColor > 5 || s.decreeColors < -1 || s.decreeColors > 63 ||
            s.previousAxis < 0 || s.previousAxis > 2 || s.readyMoves < 0 || s.readyMoves > 3 ||
            s.creations < 0 || s.creations > 2 || s.spectrumColor < 0 || s.spectrumColor > 5) return false;
        var unique = new HashSet<int>();
        for (int i = 0; i < count; i++)
            if (s.fuseIds[i] <= 0 || s.fuseBirth[i] < 0 || !unique.Add(s.fuseIds[i])) return false;
        return true;
    }
}

// Run-owned card bookkeeping. Board and combat owners supply facts after acceptance;
// transient resolution details are deliberately absent from settled checkpoints.
internal sealed partial class RunCardEffects
{
    internal static RunCardEffects Live => RunUpgradeRuntime.Current?.CardEffects;
    readonly RunUpgradeRuntime runtime;
    readonly HashSet<M> owned = new HashSet<M>();
    internal RunCardEffectsSnapshot State = new RunCardEffectsSnapshot();
    internal PlayerActor Player => runtime.Player;
    WaveController Waves => RunSession.Current?.Waves;
    internal RunCardEffects(RunUpgradeRuntime runtime) { this.runtime = runtime; }
    internal bool Has(M card) => owned.Contains(card);
    internal void Grant(M card) { if ((int)card >= (int)M.GentleLanding) owned.Add(card); }

    internal RunCardEffectsSnapshot Capture() => JsonUtility.FromJson<RunCardEffectsSnapshot>(JsonUtility.ToJson(State));
    internal void Restore(RunCardEffectsSnapshot saved)
    {
        State = saved == null ? new RunCardEffectsSnapshot() :
            JsonUtility.FromJson<RunCardEffectsSnapshot>(JsonUtility.ToJson(saved));
        State.fuseIds ??= new List<int>();
        State.fuseBirth ??= new List<int>();
        owned.Clear();
        foreach (var def in runtime.GetOwnedDefinitions()) Grant(def.WorkshopMechanic);
    }
    internal void SyncVisit()
    {
        var travel = RunSession.Current?.Travel?.State;
        if (travel == null || State.visit == travel.visit) return;
        State.visit = travel.visit;
        State.seen = 0;
        State.lantern = State.lanternUsed = false;
        State.fuseIds.Clear();
        State.fuseBirth.Clear();
        State.spectrumTarget = 0;
    }
    internal void Wave(int wave)
    {
        SyncVisit();
        if (State.wave == wave) return;
        State.wave = wave;
        State.corner = State.counterfoil = State.secondHelping = false;
        State.spectrumTarget = 0;
    }
    internal void Seen(M hazard) { SyncVisit(); State.seen |= 1 << ((int)hazard - (int)M.SoundingLine); }
    internal bool Eligible(RunUpgradeDefinition def)
    {
        SyncVisit();
        M card = def.WorkshopMechanic;
        if (RunSession.Current?.Challenge == RunChallenge.BoardOnly &&
            (def.RequiresEnergyBudget || !string.IsNullOrEmpty(def.RequiredAbilityId))) return false;
        if (card >= M.SoundingLine && card <= M.FaultReader)
            return (State.seen & (1 << ((int)card - (int)M.SoundingLine))) != 0;
        bool Available(GemSpecialType type) => GemMasterySettings.IsAvailableInRun(type);
        switch (card)
        {
            case M.CrossfireSeal: return Available(GemSpecialType.ColumnBomb);
            case M.AntidoteSpoon: return Available(GemSpecialType.HealingBomb);
            case M.TimeFuse: return Available(GemSpecialType.RowBomb) || Available(GemSpecialType.ColumnBomb);
            case M.TwinFuses:
                for (int i = 1; i <= 6; i++) if (Available((GemSpecialType)i)) return true;
                return false;
            case M.BombNursery:
            case M.SpareSocket:
                foreach (GemMasteryShape shape in Enum.GetValues(typeof(GemMasteryShape)))
                    if (GemMasteryRuntimeResolver.TryGetSpecialType(GemMasterySettings.GetReward(shape), out var type) && Available(type)) return true;
                return false;
            default: return true;
        }
    }
    internal void ObserveBoardOnContinue(BoardController board)
    {
        if (board == null) return;
        if (board.Aquatic?.bubbles?.Count > 0 || board.Aquatic?.snares?.Count > 0) Seen(M.SoundingLine);
        if (board.CrumblingTileWarnings.Count > 0) Seen(M.FaultReader);
        foreach (var target in board.CollectPlayerImpactTargets())
        {
            if (target.Vine || board.HasMineStoneAt(target.Cell)) Seen(M.LeafThroughStone);
            if (target.Gem != null && board.IceStage(target.Gem) == FrostStage.Bifrost) Seen(M.SilverThaw);
        }
    }
    internal void Heal(int amount) { if (Player != null && !Player.IsDefeated) Player.Heal(amount); }
    internal void Shield(int amount) { if (Player != null && !Player.IsDefeated) Player.GrantShield(amount); }
    internal void Energy(int amount)
    {
        if (Player != null && !Player.IsDefeated)
            Player.GetComponent<PlayerAbilityMatchEnergyGain>()?.GrantGeneratedEnergy(amount);
    }
    internal EnemyActor FirstEnemy(Predicate<EnemyActor> predicate = null)
    {
        if (Waves == null) return null;
        foreach (var enemy in Waves.ActiveEnemies)
            if (enemy != null && enemy.CanReceivePlayerAttack && (predicate == null || predicate(enemy))) return enemy;
        return null;
    }
    internal void HitFirst(int amount)
    {
        var enemy = FirstEnemy();
        if (enemy != null) enemy.ResolveDirectDamage(RunUpgradeResolver.ResolveEnemyDamage(amount, enemy));
    }
}

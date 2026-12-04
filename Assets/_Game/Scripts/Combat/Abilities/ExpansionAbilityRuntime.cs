using System;
using System.Linq;
using UnityEngine;

public abstract class ExpansionAbilityRuntime : MonoBehaviour, IPlayerAbilityRuntime
{
    protected abstract ExpansionKit Kit { get; }
    protected RunSession Run => RunSession.Current;
    protected PlayerActor Player => Run?.Player;
    protected BoardController Board => Run?.Board;
    protected ExpansionAbilityDefinition Data => Player?.ActiveAbility as ExpansionAbilityDefinition;
    protected EnemyActor[] Enemies() => Run.Waves.ActiveEnemies.Where(e => e != null && e.CanReceivePlayerAttack).ToArray();
    protected EnemyActor[] AreaTargets() => Run.Waves.ActiveEnemies.Where(e => e != null && e.CanReceiveDamage).ToArray();
    protected void AreaHit(EnemyActor enemy, int amount) =>
        enemy.ResolveAreaDamage(RunUpgradeResolver.ResolveEnemyDamage(Damage(amount), enemy));
    protected bool Card(string id) => (RunUpgradeRuntime.Current?.GetStackCount(id) ?? 0) > 0;
    protected int Damage(int amount) => RunUpgradeResolver.ResolveAbilityDamage(amount, Data);
    protected void Hit(EnemyActor enemy, int amount)
    {
        if (enemy != null && enemy.CanReceivePlayerAttack)
            enemy.ResolveDirectDamage(RunUpgradeResolver.ResolveEnemyDamage(Damage(amount), enemy));
    }
    public event Action StateChanged;
    protected void Notify() => StateChanged?.Invoke();
    public bool Supports(CharacterAbilityDefinition definition) => definition is ExpansionAbilityDefinition d && d.Kit == Kit;
    public virtual bool IsActive { get; protected set; }
    public virtual bool CanActivate(CharacterAbilityDefinition definition) => Supports(definition) && !IsActive &&
        Run?.Waves?.IsWaveActive == true && Player != null && !Player.IsDefeated && Board != null &&
        !Board.IsBusy && !Board.IsExternalInputBlocked && Enemies().Length > 0;
    public abstract bool TryActivate(CharacterAbilityDefinition definition);
    public virtual void Cancel() { IsActive = false; Notify(); }
    protected virtual void OnDisable() => Cancel();
}

public abstract class AimedExpansionRuntime : ExpansionAbilityRuntime
{
    public abstract bool UsesBoardTarget { get; }
    internal Vector2Int Aim { get; set; }
    protected EnemyActor Target => Run.Waves.ContinuationEnemy(Aim.x);
    public override bool TryActivate(CharacterAbilityDefinition definition)
    {
        if (!CanActivate(definition)) return false;
        if (UsesBoardTarget) return CastAtCell(Aim);
        var target = Target;
        if (target == null || !target.CanReceivePlayerAttack) return false;
        return CastAtEnemy(target);
    }
    protected virtual bool CastAtCell(Vector2Int cell) => false;
    protected virtual bool CastAtEnemy(EnemyActor enemy) => false;
}

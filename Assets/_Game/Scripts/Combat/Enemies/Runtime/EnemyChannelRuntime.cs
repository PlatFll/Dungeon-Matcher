using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class EnemyChannelSnapshot
{
    public int version, pendingHeal = 20;
    public bool bubbleCounter;
    public int state, sequence, triggerMove, deadlineMove, lastOutcomeSequence;
    public int recoveryUntil; // Legacy save field; never schedules new recovery moves.
    public long targetId;
    public string outcome;
    public static bool Supports(EnemyChannelSnapshot s)=>s==null ||
        (s.version>=0 && s.version<=1 && (s.version==0 ||
            (s.pendingHeal>=0 && s.pendingHeal<=20 && s.pendingHeal%10==0)));
}

/// <summary>Cancelable fixed-target heal; animation never authorizes completion.</summary>
[DisallowMultipleComponent]
public sealed class EnemyChannelRuntime : MonoBehaviour, ICounterableWarning, IEnemySpecialAbilityRuntime,
    IAcceptedMoveEnemyAbility, IEnemyContinuationOwner
{
    private EnemyActor actor;
    private IReadOnlyList<EnemyActor> roster;
    private EnemyStagger stagger;
    private EnemyAutoAttack attack;
    private EnemyActor target;
    private BoardController board;
    // Version zero denotes an older serialized channel. New live owners start in the current format.
    private static EnemyChannelSnapshot NewChannel() => new EnemyChannelSnapshot { version = 1 };
    private EnemyChannelSnapshot value = NewChannel();
    public event Action Changed;
    bool ICounterableWarning.HasWarning => IsChanneling;
    public bool IsChanneling => value.state == 1;
    public bool BlocksBasic => IsChanneling;
    public int ResponseMoves => IsChanneling ? Mathf.Max(0,value.deadlineMove-(CombatMoveClock.Current?.Tick ?? 0)) : 0;
    public EnemyActor Target => target;
    public string Outcome => value.outcome;
    public int PendingHeal => IsChanneling ? value.pendingHeal : 0;
    public bool BubblesReduceHeal => IsChanneling && value.bubbleCounter;

    public void InitializeSpecialAbility(EnemyActor owner, BoardController board, IReadOnlyList<EnemyActor> enemies)
    {
        Cleanup(); actor=owner; roster=enemies; this.board=board; value=NewChannel();
        if(board!=null) board.AquaticAnswer+=BubbleCollected;
        stagger=actor.GetComponent<EnemyStagger>(); attack=actor.GetComponent<EnemyAutoAttack>();
        actor.Defeated+=CasterDied;
        if(stagger!=null) stagger.StaggerApplied+=Staggered;
        var view=GetComponent<EnemyMoveIntentView>() ?? gameObject.AddComponent<EnemyMoveIntentView>();
        view.Initialize(actor);
    }

    public void ResolveAcceptedMove()
    {
        if(!CombatMoveClock.Active || actor==null || actor.IsDefeated) return;
        int move=CombatMoveClock.Current.Tick;
        if(IsChanneling)
        {
            if(!ValidTarget()) { Finish("Target lost",false); return; }
            if(stagger!=null && stagger.IsStaggered) { Finish("Interrupted",false); return; }
            if(move>=value.deadlineMove)
            {
                var tether=actor.GetComponent<PuppetTether>();
                if(tether!=null && tether.Moves>0)
                {
                    if (actor.TryBeginSpecialAbilityAnimationAction(() => Finish("Controlled",false)))
                        actor.EndSpecialAbilityAnimationAction();
                }
                else Finish("Healed",true);
            }
            return;
        }
        if(!actor.IsSpecialReady || (stagger!=null && stagger.IsStaggered)) return;
        EnemyActor selected=null;
        foreach(var candidate in roster)
        {
            if(candidate==null || candidate==actor || candidate.IsDefeated || !candidate.IsInitialized ||
                candidate.CurrentHealth*4L>=candidate.MaxHealth*3L) continue;
            if(selected==null || candidate.CurrentHealth*(long)selected.MaxHealth < selected.CurrentHealth*(long)candidate.MaxHealth ||
                (candidate.CurrentHealth*(long)selected.MaxHealth == selected.CurrentHealth*(long)candidate.MaxHealth && candidate.PersistentId<selected.PersistentId)) selected=candidate;
        }
        if(selected==null || !actor.TryBeginSpecialAbilityAnimationAction()) return;
        target=selected; target.Defeated+=RecipientDied;
        value.state=1; value.sequence++; value.targetId=target.PersistentId;
        value.version=1; value.pendingHeal=20;
        value.bubbleCounter=actor.Definition.bubbleCounterHeal && board?.IsFlooded==true;
        value.triggerMove=move; value.deadlineMove=move+2; value.outcome=null;
        attack?.SetActionPaused(this,true);
        actor.AnnounceCommittedCast();actor.NotifySpecialAbilityUsed(); actor.ResetSpecialCounter(); actor.EndSpecialAbilityAnimationAction();
        Changed?.Invoke();
    }

    private bool ValidTarget()
    {
        if(target==null || !target.isActiveAndEnabled || !target.IsInitialized || target.IsDefeated || target.PersistentId!=value.targetId) return false;
        foreach(var member in roster) if(member==target) return true;
        return false;
    }
    private void LateUpdate() {if(IsChanneling && !ValidTarget()) Finish("Target lost",false);}
    private void Finish(string outcome, bool heal)
    {
        if(!IsChanneling || value.lastOutcomeSequence==value.sequence) return;
        value.lastOutcomeSequence=value.sequence;
        bool canHeal=heal && actor!=null && !actor.IsDefeated && ValidTarget();
        var recipient=target;
        value.state=0; value.outcome=outcome; value.recoveryUntil=0; value.targetId=0;
        // Terminal state precedes actor events; reentrant removal cannot heal twice.
        if(target!=null) target.Defeated-=RecipientDied;
        target=null;
        actor?.ResetSpecialCounter();attack?.SetActionPaused(this,false);
        if(canHeal && value.pendingHeal>0) recipient.RestoreHealth(value.pendingHeal);
        Changed?.Invoke();
    }
    private void Staggered(EnemyStagger source,float duration,float remaining) => Finish("Interrupted",false);
    private void RecipientDied(EnemyActor source) => Finish("Target lost",false);
    private void CasterDied(EnemyActor source) { Finish("Caster defeated",false); attack?.SetActionPaused(this,false); }

    private void BubbleCollected(int identity, bool bubble, bool unused)
    {
        if(!IsChanneling || !value.bubbleCounter || !bubble || board.ResolvingEnvironmentalMutation) return;
        value.pendingHeal=Mathf.Max(0,value.pendingHeal-10);
        Changed?.Invoke();
    }

    public void CaptureContinuation(EnemyCombatSnapshot saved, Func<EnemyActor,int> slotOf)
    { saved.channel=JsonUtility.FromJson<EnemyChannelSnapshot>(JsonUtility.ToJson(value)); }
    public void RestoreContinuation(EnemyCombatSnapshot saved, Func<int,EnemyActor> enemyAt)
    {
        if(target!=null) target.Defeated-=RecipientDied;
        value=saved.channel==null ? NewChannel() :
            JsonUtility.FromJson<EnemyChannelSnapshot>(JsonUtility.ToJson(saved.channel)); target=null;
        if(value.version==0)
        {
            value.version=1; value.pendingHeal=20;
            value.bubbleCounter=actor.Definition.bubbleCounterHeal && board?.IsFlooded==true;
        }
        if(value.state==2)
        {
            value.state=0;value.recoveryUntil=0;value.targetId=0;
            value.lastOutcomeSequence=value.sequence;actor.ResetSpecialCounter();
        }
        if(IsChanneling)
        {
            foreach(var candidate in roster) if(candidate!=null && candidate.PersistentId==value.targetId && !candidate.IsDefeated) target=candidate;
            if(!ValidTarget()) Finish("Target lost",false);
            else target.Defeated+=RecipientDied;
        }
        attack?.SetActionPaused(this,BlocksBasic); Changed?.Invoke();
    }
    private void Cleanup()
    {
        if(board!=null) board.AquaticAnswer-=BubbleCollected;
        if(actor!=null) actor.Defeated-=CasterDied;
        if(stagger!=null) stagger.StaggerApplied-=Staggered;
        if(target!=null) target.Defeated-=RecipientDied;
        attack?.SetActionPaused(this,false);
    }
    private void OnDisable() { Finish("Removed",false); Cleanup(); }
}

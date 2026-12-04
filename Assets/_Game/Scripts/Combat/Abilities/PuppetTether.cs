using System;
using System.Collections;
using UnityEngine;

public sealed class PuppetTether : MonoBehaviour
{
    public int Moves {get; private set;}
    public bool Secondary {get; private set;}
    private EnemyActor actor;
    private MarionetteRuntime caster;
    private int convertedAttack=-1;
    private void Awake()
    {
        actor=GetComponent<EnemyActor>();
        actor.Defeated+=Defeated;
    }
    private void OnDestroy()
    {
        if(actor!=null) actor.Defeated-=Defeated;
    }
    internal void Attach(MarionetteRuntime owner,int moves,bool weak)
    {
        caster=owner;
        caster.ObserveClears();
        Secondary=weak && (Moves==0 || Secondary);
        Moves=Mathf.Clamp(Moves+moves,0,6);
    }
    internal void Restore(MarionetteRuntime owner, int moves, bool secondary)
    {
        Moves = 0;
        Attach(owner, moves, secondary);
    }
    internal void NextMove() { if(Moves>0) Moves--; }
    private void Defeated(EnemyActor enemy)
    {
        if(Moves==0 || caster==null) return;
        Moves=0; caster.FinalBow(enemy);
    }
    internal bool ConvertBasic(int sequence,int amount)
    {
        if(Moves<=0 || caster==null) return false;
        if(convertedAttack!=sequence)
        {
            convertedAttack=sequence;
            Convert(false,amount);
        }
        return true;
    }
    internal void BeginConvertedSpecial(Action onConverted) => StartCoroutine(PlayAndConvert(onConverted));
    private IEnumerator PlayAndConvert(Action onConverted)
    {
        try
        {
            int motion = actor.StartSpecialMotion();
            actor.AnnounceCommittedCast("Pull the Strings");
            actor.NotifySpecialAbilityUsed();
            actor.ResetSpecialCounter();
            if (motion > 0) yield return actor.WaitForSpecialMotionBeat(motion);
            else yield return new WaitForSeconds(.14f);
            if (actor.CanReceiveDamage && caster != null && actor.GetComponent<EnemyStagger>()?.IsStaggered != true &&
                (motion == 0 || actor.IsSpecialMotionCurrent(motion)))
            {
                var channel = actor.GetComponent<EnemyChannelRuntime>();
                int strength = channel != null && channel.IsChanneling ? channel.PendingHeal : Mathf.Max(1, actor.Damage);
                if (strength > 0) Convert(true, strength);
            }
        }
        finally
        {
            if (actor != null && !actor.IsDefeated) onConverted?.Invoke();
            if (actor != null) actor.EndSpecialAbilityAnimationAction();
        }
    }
    private void Convert(bool special,int value)
    {
        int amount=Secondary?Mathf.Max(1,value/2):value;
        caster.Convert(actor,special,amount);
        if(caster.Encore && actor.CanReceiveDamage) caster.Convert(actor,special,Mathf.Max(1,amount/2));
    }
    internal bool Cut()
    {
        if(Moves<1 || caster==null || !caster.CanCut) return false;
        Moves=0; caster.Cut(actor); return true;
    }
}

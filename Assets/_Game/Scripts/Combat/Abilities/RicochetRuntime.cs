using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public sealed class RicochetRuntime : SequentialBoardAbilityRuntime
{
    private readonly Dictionary<long,int> hits=new Dictionary<long,int>();
    private int colors, previousRow;
    private long previousRecipient;
    private bool changedTarget, stripped, defeated;
    protected override string StepAnimation => "Fire";
    public event Action<int,Vector2Int,EnemyActor,int> RicochetHit;
    public override bool Supports(CharacterAbilityDefinition definition) => definition is RicochetAbilityDefinition;
    protected override PlayerBoardImpactSequence CreateSequence(CharacterAbilityDefinition definition)
    {
        var ability=(RicochetAbilityDefinition)definition;hits.Clear();
        colors = 0; previousRow = -1; previousRecipient = 0;
        changedTarget = stripped = defeated = false;
        var cards = RunCardEffects.Live;
        var initialEnemies = new List<EnemyActor>(Wave.ActiveEnemies);
        initialEnemies.RemoveAll(e => e == null || e.IsDefeated);
        return new PlayerBoardImpactSequence {Count=ability.Shots,LeadSeconds=ability.SpinSeconds,
            StepSeconds=ability.ShotSeconds,RecoverySeconds=ability.RecoverySeconds,ImmediateImpact=true,Select=SelectTarget,
            BeforeImpact = (step, target) =>
            {
                if (target.Gem != null && target.Gem.SpecialType != GemSpecialType.ColorCrystal)
                    colors |= 1 << (int)target.Gem.Type;
                if (previousRow == target.Cell.y && cards?.Has(RunUpgradeMechanic.ChalkLine) == true) cards.State.chalk = true;
                previousRow = target.Cell.y;
            },
            Impacted=(step,cell,survived)=>Ricochet(step,cell,ability),
            Completed = () =>
            {
                if (cards == null) return;
                if (hits.Count > 0 && !defeated && !initialEnemies.Exists(e => e == null || e.IsDefeated) &&
                    cards.Has(RunUpgradeMechanic.SoftHolster)) cards.Heal(5);
                if (RunCardEffects.CountColors(colors) >= 3 && cards.Has(RunUpgradeMechanic.PowderDividend)) cards.State.powder = true;
            }
        };
    }
    private Vector2Int? SelectTarget(int step,IReadOnlyList<PlayerBoardImpactTarget> candidates)
    {
        var legal=new List<Vector2Int>();
        foreach(var t in candidates)if(t.Barrier || t.Gem!=null)legal.Add(t.Cell);
        return legal.Count>0?legal[GameplayRandom.Range(0,legal.Count)]:(Vector2Int?)null;
    }
    private void Ricochet(int step,Vector2Int cell,RicochetAbilityDefinition ability)
    {
        var living=new List<EnemyActor>();
        foreach(var enemy in Wave.ActiveEnemies)if(enemy!=null && enemy.IsInitialized && enemy.CanReceivePlayerAttack)living.Add(enemy);
        if(living.Count==0)return;
        var target=living[GameplayRandom.Range(0,living.Count)];
        // Central actor interception is one hop. Count the actual recipient,
        // including shield-gated hits, rather than its protected commander.
        var recipient=target.DamageRedirectTarget ?? target;
        hits.TryGetValue(recipient.PersistentId,out int priorHits);
        var passive=Player.Definition.PassiveAbility as RepeatRicochetPassiveDefinition;
        int damage=RunUpgradeResolver.ResolveAbilityDamage(ability.BaseEnemyDamage+(passive?.Bonus(priorHits)??0),ability);
        var cards = RunCardEffects.Live;
        bool switchBonus = !changedTarget && previousRecipient != 0 && recipient.PersistentId != previousRecipient &&
            cards?.Has(RunUpgradeMechanic.TrickShot) == true;
        if (switchBonus) damage = Mathf.RoundToInt(damage * 1.35f);
        if (step == 5 && cards?.Has(RunUpgradeMechanic.SixthBell) == true) damage += 6;
        bool shielded = recipient.HasShield;
        damage=RunUpgradeResolver.ResolveEnemyDamage(damage,recipient);
        var result=target.ResolveDirectDamage(damage);
        if(!result.Applied || result.Recipient==null)return;
        hits[result.Recipient.PersistentId]=priorHits+1;
        previousRecipient = result.Recipient.PersistentId;
        changedTarget |= switchBonus;
        if (priorHits == 0 && hits.Count == 2 && cards?.Has(RunUpgradeMechanic.SplitPurse) == true) cards.Shield(5);
        if (shielded && priorHits == 2 && !stripped && cards?.Has(RunUpgradeMechanic.BullseyeToken) == true)
        { stripped = true; result.Recipient.StripShield(5); }
        if (result.Recipient.IsDefeated)
        {
            defeated = true;
            if (step == 5 && cards?.Has(RunUpgradeMechanic.LastCartridge) == true) cards.State.cartridge = true;
        }
        RicochetHit?.Invoke(step,cell,result.Recipient,result.HealthDamage+result.ShieldDamage);
    }
}

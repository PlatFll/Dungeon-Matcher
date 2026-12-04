using System;
using System.Linq;
using UnityEngine;

public sealed class MarionetteRuntime : AimedExpansionRuntime
{
    protected override ExpansionKit Kit => ExpansionKit.Marionette;
    public override bool UsesBoardTarget => false;
    private int lastBonusMove = -1;
    internal bool Encore => Card("encore");
    internal bool CanCut => Card("cut_the_strings");
    public bool TryCut(int slot)
    {
        var target=Run?.Waves?.ContinuationEnemy(slot);
        var tether=target!=null?target.GetComponent<PuppetTether>():null;
        if (tether==null || tether.Moves==0 || !CanCut || !target.CanReceiveDamage ||
            Board.IsBusy || Run.IsFinished || Time.timeScale<=0 || CombatMoveClock.Current?.IsBlockingWaveProgression==true) return false;
        if (Run.Continuation!=null && !Run.Continuation.RecordAction(new RunRecordedAction{kind=RunActionKind.CutTether,x=slot})) return false;
        return tether.Cut();
    }
    internal void Yank(EnemyActor source,int strength)
    {
        var other=Enemies().FirstOrDefault(e=>e!=source);
        if(other!=null) Hit(other,strength);
        else if(source.CanReceiveDamage) Hit(source,strength);
    }
    protected override bool CastAtEnemy(EnemyActor enemy)
    {
        var other=Enemies().FirstOrDefault(e=>e!=enemy);
        Tie(enemy,2,false);
        Yank(enemy,Data.BaseDamage);
        if (other!=null && other.CanReceivePlayerAttack && Card("tangled_strings")) Tie(other,1,true);
        return true;
    }
    private void Tie(EnemyActor enemy,int moves,bool secondary)
    {
        var status=enemy.GetComponent<PuppetTether>() ?? enemy.gameObject.AddComponent<PuppetTether>();
        status.Attach(this,moves,secondary);
    }
    private CombatController observedCombat;
    internal void ObserveClears()
    {
        var combat = Board?.Combat;
        if (observedCombat == combat) return;
        if (observedCombat != null) observedCombat.EnemyDamagedByGemClear -= OnGemHit;
        observedCombat = combat;
        if (combat != null) combat.EnemyDamagedByGemClear += OnGemHit;
    }
    protected override void OnDisable()
    {
        if (observedCombat != null) observedCombat.EnemyDamagedByGemClear -= OnGemHit;
        observedCombat = null;
        base.OnDisable();
    }
    private void OnGemHit(EnemyActor enemy, GemDamageContext context, int healthDamage)
    {
        if (healthDamage > 0 && enemy != null && enemy.CanReceiveDamage &&
            context.ClearSource == BoardClearSource.Match && Board.ReportingManualClear &&
            enemy.TryGetComponent<PuppetTether>(out var tether) && tether.Moves > 0)
            BonusYank(enemy);
    }
    private void BonusYank(EnemyActor enemy)
    {
        int move=Board.CompletedValidPlayerMoves+1;
        if (RunCardEffects.Live?.ManualGroup!=true || !Card("dance_puppet_dance") || lastBonusMove==move) return;
        lastBonusMove=move; Yank(enemy,Data.BaseDamage);
    }
    private int NearestColumn(EnemyActor enemy)
    {
        int slot = Run.Waves.ContinuationSlot(enemy);
        if (slot < 0) return Board.Width/2;
        return Mathf.FloorToInt((slot+.5f)*Board.Width/Run.Waves.SlotCount);
    }
    internal void FinalBow(EnemyActor source)
    {
        if(Enemies().Any(e=>e!=source)) Yank(source,Data.BaseDamage);
        else if (Board.WeakenRemovableHazards(2,NearestColumn(source),true)==0) Player.GrantShield(5);
    }
    internal void Cut(EnemyActor enemy)
    {
        int column=NearestColumn(enemy);
        Hit(enemy,Data.BaseDamage*2); Board.WeakenRemovableHazards(2,column,true);
    }
    internal void Convert(EnemyActor source,bool special,int strength)
    {
        if (!special) { Yank(source,strength);return; }
        switch(source.Definition.SpecialAbilityKind)
        {
            case EnemySpecialAbilityKind.GuildInstantHeal:
            case EnemySpecialAbilityKind.ChannelHeal:
            case EnemySpecialAbilityKind.GroveRenewal:
            case EnemySpecialAbilityKind.RoyalArchbishop:
                Player.Heal(strength);break;
            case EnemySpecialAbilityKind.ShieldingAllies:
            case EnemySpecialAbilityKind.SpineGuard:
            case EnemySpecialAbilityKind.GuildTaunt:
            case EnemySpecialAbilityKind.WarRhythm:
            case EnemySpecialAbilityKind.RallyingConch:
            case EnemySpecialAbilityKind.RoyalStandardBearer:
            case EnemySpecialAbilityKind.ShareOre:
            case EnemySpecialAbilityKind.Bloodrage:
                Player.GrantShield(strength);break;
            case EnemySpecialAbilityKind.Barricade:
            case EnemySpecialAbilityKind.SpreadingVines:
            case EnemySpecialAbilityKind.GuardingRoots:
            case EnemySpecialAbilityKind.ThornySnare:
            case EnemySpecialAbilityKind.LayFoundation:
            case EnemySpecialAbilityKind.AvalancheFrost:
            case EnemySpecialAbilityKind.CourtMage:
            case EnemySpecialAbilityKind.PowderCharge:
            case EnemySpecialAbilityKind.Rimecarving:
            case EnemySpecialAbilityKind.Miner:
                if(Board.WeakenRemovableHazards(1,NearestColumn(source))==0) Player.GrantShield(3);break;
            default: Yank(source,strength);break;
        }
    }
}

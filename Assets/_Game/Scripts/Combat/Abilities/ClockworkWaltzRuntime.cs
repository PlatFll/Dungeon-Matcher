using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class WaltzProgress
{
    public int notesLeft, completed, note = -1;
    public bool ovation, pirouette;
}

public sealed class ClockworkWaltzRuntime : ExpansionAbilityRuntime
{
    protected override ExpansionKit Kit => ExpansionKit.MusicBox;
    public WaltzProgress Progress { get; private set; } = new WaltzProgress();
    public int PoseRevision { get; private set; }
    private BoardController observed;
    private bool validateNote, busyLastFrame, seenNote;
    private void Update()
    {
        if (Board != observed)
        {
            Detach();
            observed=Board;
            if (observed!=null)
            {
                observed.DeliberateColorCleared+=Cleared;
                observed.ValidPlayerMoveAccepted+=NewMove;
                observed.BoardStateRestored+=BoardChanged;
            }
        }
        if (observed==null || Progress.notesLeft==0) return;
        bool busy=observed.IsBusy || CombatMoveClock.Current?.IsBlockingWaveProgression==true;
        if (busyLastFrame && !busy) validateNote=true;
        busyLastFrame=busy;
        if (validateNote && !busy && Run?.Waves?.IsWaveActive==true) ChooseNote();
    }
    private void Detach()
    {
        if (observed==null) return;
        observed.DeliberateColorCleared-=Cleared; observed.ValidPlayerMoveAccepted-=NewMove; observed.BoardStateRestored-=BoardChanged;
    }
    protected override void OnDisable() { Detach(); observed=null; base.OnDisable(); }
    private void NewMove(int move) { seenNote=false; validateNote=true; }
    private void BoardChanged() => validateNote=true;
    public void Restore(WaltzProgress state)
    {
        Progress=state??new WaltzProgress();
        validateNote=true;
        Notify();
    }
    public override bool CanActivate(CharacterAbilityDefinition definition)
    {
        if (Progress.notesLeft == 0) return base.CanActivate(definition);
        return Supports(definition) && Run != null && !Run.IsFinished && !Run.IsBlockingWaveProgression &&
            Player != null && !Player.IsDefeated && Board != null && !Board.IsBusy && !Board.IsExternalInputBlocked;
    }
    public override bool TryActivate(CharacterAbilityDefinition definition)
    {
        if (!CanActivate(definition)) return false;
        if (Progress.notesLeft==0)
        {
            Progress=new WaltzProgress();
            if (!ChooseNote()) return false;
        }
        Progress.notesLeft+=3; Notify(); return true;
    }
    private bool ChooseNote()
    {
        var colors=new SortedSet<GemType>();
        foreach(var option in Board.GetImmediateResponses())
        {
            foreach(var gem in option.Clears)
                if(gem!=null && gem.SpecialType!=GemSpecialType.ColorCrystal) colors.Add(gem.Type);
            if(option.Source.SpecialType==GemSpecialType.ColorCrystal && option.Target.SpecialType==GemSpecialType.ColorCrystal)
                foreach(GemType type in Enum.GetValues(typeof(GemType))) colors.Add(type);
        }
        validateNote=false;
        if (colors.Count==0) { Progress.note=-1; return false; }
        if (!colors.Contains((GemType)Progress.note))
            Progress.note=(int)new List<GemType>(colors)[GameplayRandom.Range(0,colors.Count)];
        Notify();return true;
    }
    private void Cleared(GemType color,int size)
    {
        if (Progress.notesLeft<=0 || seenNote || (int)color!=Progress.note) return;
        seenNote=true; Progress.notesLeft--; Progress.completed++; PoseRevision++;
        Progress.note=-1; validateNote=true;
        bool killed=Sweep(4,false);
        if (size>=4 && Card("perfect_pirouette")) Progress.pirouette=true;
        if (Progress.completed%3==0)
        {
            bool first=Progress.completed==3;
            killed |= Sweep(Data.BaseDamage*(first?1:3),true);
            killed |= Sweep(Mathf.RoundToInt(Data.BaseDamage*(first?1.5f:3f)),true);
            killed |= Sweep(3*Data.BaseDamage,true);
            if (Progress.pirouette) killed |= Sweep(Data.BaseDamage,false);
            Progress.pirouette=false;
            if (Card("porcelain_grace")) Player.GrantShield(5);
            if (Card("never_ending_melody"))
                GetComponent<PlayerAbilityMatchEnergyGain>()?.GrantPerformanceRefund(4);
        }
        if (killed && !Progress.ovation && Card("standing_ovation"))
        { Progress.ovation=true; Sweep(Data.BaseDamage,false); }
        Notify();
    }
    private bool Sweep(int amount,bool spinning)
    {
        bool defeated=false;
        var enemies=AreaTargets(); EnemyActor strongest=null;
        foreach (var e in enemies)
        {
            AreaHit(e,amount); defeated|=e.IsDefeated;
            if (e.CanReceivePlayerAttack && (strongest==null || e.CurrentHealth>strongest.CurrentHealth)) strongest=e;
        }
        if (spinning && strongest!=null && Card("center_stage"))
        { Hit(strongest,Data.BaseDamage/2); defeated|=strongest.IsDefeated; }
        return defeated;
    }
}

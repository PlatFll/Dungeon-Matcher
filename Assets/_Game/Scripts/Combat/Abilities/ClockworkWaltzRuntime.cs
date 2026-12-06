using System;
using System.Collections;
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
    public int DisplayPose { get; private set; }
    public int PreviousPose { get; private set; }
    private float poseStart, poseTravel;
    public float PoseProgress => poseTravel>0 ? Mathf.Clamp01((Time.time-poseStart)/poseTravel) : 1;
    public bool WaitingForNextNote => Progress.notesLeft>0 && Progress.note<0 && validateNote;
    public const float ThirdPoseHold = 1f, ReplayBeat = .14f;
    private const float NoteTravel=.30f, ReplayTravel=.10f;
    private Coroutine finale;
    private IDisposable finaleHold;
    private PlayerActor performer;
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
        if (finale!=null) Cancel();
        Progress=state??new WaltzProgress();
        DisplayPose=Progress.notesLeft>0 && Progress.completed>0 ? 1+(Progress.completed-1)%3 : 0;
        PreviousPose=DisplayPose;
        poseTravel=0;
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
        seenNote=true; Progress.notesLeft--; Progress.completed++;
        MoveTo(1+(Progress.completed-1)%3,NoteTravel);
        Progress.note=-1; validateNote=true;
        bool killed=Sweep(4,false);
        if (size>=4 && Card("perfect_pirouette")) Progress.pirouette=true;
        if (Progress.completed%3==0)
        {
            finaleHold=Board.HoldCombatResolution();
            performer=Player;
            performer.Defeated+=StopOnDefeat;
            finale=StartCoroutine(ReplayAct(killed));
        }
        else Encore(killed);
        Notify();
    }
    private void MoveTo(int pose,float seconds)
    {
        PreviousPose=DisplayPose;
        DisplayPose=pose;
        poseStart=Time.time;
        poseTravel=seconds;
    }
    private IEnumerator ReplayAct(bool killed)
    {
        yield return new WaitForSeconds(NoteTravel+ThirdPoseHold);
        bool first=Progress.completed==3;
        for (int pose=1; pose<=3; pose++)
        {
            if (Player==null || Player.IsDefeated || Run.IsFinished) break;
            MoveTo(pose,ReplayTravel);
            yield return new WaitForSeconds(ReplayTravel);
            if (Player==null || Player.IsDefeated || Run.IsFinished) break;
            float weight=first && pose<3 ? (pose==1 ? 1f : 1.5f) : 3f;
            killed |= Sweep(Mathf.RoundToInt(Data.BaseDamage*weight),true);
            if (pose<3) yield return new WaitForSeconds(ReplayBeat-ReplayTravel);
        }
        if (Player!=null && !Player.IsDefeated && !Run.IsFinished)
        {
            if (Progress.pirouette) killed |= Sweep(Data.BaseDamage,false);
            if (Card("porcelain_grace")) Player.GrantShield(5);
            if (Card("never_ending_melody")) GetComponent<PlayerAbilityMatchEnergyGain>()?.GrantPerformanceRefund(4);
            Encore(killed);
            yield return new WaitForSeconds(ReplayBeat);
        }
        Progress.pirouette=false;
        if (Progress.notesLeft==0) MoveTo(0,NoteTravel);
        finale=null;
        ReleaseFinale();
        Notify();
    }
    private void Encore(bool killed)
    {
        if (killed && !Progress.ovation && Card("standing_ovation"))
        { Progress.ovation=true; Sweep(Data.BaseDamage,false); }
    }
    private void ReleaseFinale()
    {
        if (performer!=null) performer.Defeated-=StopOnDefeat;
        performer=null;
        finaleHold?.Dispose();
        finaleHold=null;
    }
    private void StopOnDefeat(PlayerActor _) => Cancel();
    public override void Cancel()
    {
        if (finale!=null) StopCoroutine(finale);
        finale=null;
        ReleaseFinale();
        base.Cancel();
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

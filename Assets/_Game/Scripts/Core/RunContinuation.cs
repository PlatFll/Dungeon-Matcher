using System;
using System.Collections;
using UnityEngine;

/// <summary>Coordinates value snapshots; gameplay owners capture and restore their own state.</summary>
[DefaultExecutionOrder(10000)]
public sealed class RunContinuation : MonoBehaviour
{
    private RunSession session;
    private AccountProgression account;
    private RunCombatSnapshot checkpoint;
    private IDisposable restoreInput;
    private float nextCheckpoint;
    private float nextIdleFlush;
    private string lastIdleGameplay;
    private RunReplayTape tape=new RunReplayTape();
    private int replayFrame;
    private bool replayFrameOpened;
    private bool pendingAbilityCancellation;
    public SavedRandom Random { get; private set; }
    public bool IsRestoring { get; private set; }
    public bool IsReplaying { get; private set; }
    public bool UseLegacyZoneRules => tape.zoneRulesVersion == 0 && tape.frames.Count > 0;
    public bool ExecutingReplayAction { get; private set; }
#if UNITY_EDITOR
    // Optional diagnostic observation of the already-durable native input.
    // Not compiled into players; never changes acceptance or replay ownership.
    public event Action<RunCombatSnapshot,RunReplayTape> ValidationActionRecorded;
#endif
    public string Error { get; private set; }
    public bool CanCapture => session!=null && session.InitialStateReady && !session.IsFinished && !IsRestoring &&
        session.Player!=null && session.Player.IsInitialized && !session.Player.IsDefeated &&
        (CombatMoveClock.Current==null || !CombatMoveClock.Current.IsBlockingWaveProgression) && session.Board.CanCaptureContinuation && session.Waves.CanCaptureContinuation && RunUpgradeRuntime.Current!=null;

    public void Initialize(RunSession run, AccountProgression progression, RunCombatSnapshot saved,RunReplayTape savedTape)
    {
        session=run; account=progression;
        tape = NewTape();
        Random=new SavedRandom(UnityEngine.Random.Range(1,int.MaxValue));
        session.Board.BeforePlayerSwap=(a,b)=>RecordAction(new RunRecordedAction {kind=RunActionKind.Swap,x=a.Column,y=a.Row,targetX=b.Column,targetY=b.Row});
        bool hasBoard=saved?.board?.cells!=null && saved.board.cells.Count>0;
        if((savedTape != null && (savedTape.boardFeelVersion < 0 || savedTape.boardFeelVersion > 1 || savedTape.zoneRulesVersion < 0 || savedTape.zoneRulesVersion > 1)) ||
           (hasBoard && (!SupportsSnapshot(saved) || (saved.version==2 && session.MoveClock==null))) || (!hasBoard && (progression.ActiveRun?.completedWaves>0 || savedTape?.frames?.Count>0)))
        {
            IsRestoring=true;Time.timeScale=0;session.Board.PrepareContinuation();session.Waves.PrepareContinuation();
            Error="The saved combat state is incomplete or from an unsupported version. Your run was preserved.";
            return;
        }
        if(hasBoard)
        {
            checkpoint=saved; IsRestoring=true; Time.timeScale=0;
            tape=savedTape ?? new RunReplayTape(); Random=new SavedRandom(saved.gameplayRandom);
            if (tape.frames.Count == 0) tape.zoneRulesVersion = 1;
            session.Board.ReplayLegacyBoardFeel = tape.frames.Count > 0 && tape.boardFeelVersion == 0;
            session.Board.PrepareContinuation(); session.Waves.PrepareContinuation();
            restoreInput=session.Board.AcquireExternalInputBlock();
            StartCoroutine(Restore(saved));
        }
    }
    public static bool SupportsSnapshot(RunCombatSnapshot saved)
    {
        if(saved==null || !RunCardEffectsSnapshot.Supports(saved.cardEffects) || !CrystalResonanceSnapshot.Supports(saved.resonance, saved) || saved.board?.forestRulesVersion>2 || saved.board?.dungeonRulesVersion>2 ||
            saved.board?.aquatic?.version>AquaticEnvironmentState.CurrentVersion ||
            !MineEnvironmentState.Supports(saved.board) || !FrostGemSnapshot.Supports(saved.board)) return false;
        if (saved.enemies != null) foreach (var enemy in saved.enemies)
            if (enemy != null && (!MineEnemyAbility.Supports(enemy.mineEnemy) || float.IsNaN(enemy.oreNextMultiplier) ||
                float.IsInfinity(enemy.oreNextMultiplier) || enemy.oreNextMultiplier < 0 ||
                !GlacierCleaveSnapshot.Supports(enemy.glacierCleave) ||
                !ShieldbreakerSnapshot.Supports(enemy.shieldbreaker) ||
                !HearthEmberSnapshot.Supports(enemy.hearthEmber) ||
                !EnemyChannelSnapshot.Supports(enemy.channel))) return false;
        if(saved.travel?.version>0 && (saved.travel.version!=1 || saved.travel.stage<0 || saved.travel.stage>2 ||
            !SupportedZone(saved.travel.zoneId) ||
            (saved.travel.stage==1 && !SupportedZone(saved.travel.destination)))) return false;
        // JsonUtility materializes null nested serializable classes on a
        // round trip. The schema, not the presence of a default object, owns
        // the profile. Version 1 always retains its original seconds rules.
        if(saved.version==1) return true;
        if(saved.version!=2 || saved.clock==null || !CombatClockSnapshot.IsSupported(saved.clock.profile) ||
           !SupportedZone(saved.clock.zoneId) || saved.clock.actions==null || saved.clock.actions.pending!=0 ||
           saved.clock.actions.completed<0 || saved.clock.actions.nextActorId<=0) return false;
        if(saved.board?.cells?.Count>0 && saved.board.moves!=saved.clock.actions.completed) return false;
        if(saved.enemies==null) return false;
        if(CombatClockSnapshot.IsUnified(saved.clock.profile) &&
            (!WholeMoves(saved.decreeRemaining) || !WholeMoves(saved.potionCooldown) || !WholeMoves(saved.bombCooldown))) return false;
        var identities=new System.Collections.Generic.HashSet<long>();
        foreach(var enemy in saved.enemies)
            if(enemy==null || enemy.persistentId<=0 || enemy.persistentId>=saved.clock.actions.nextActorId ||
               !identities.Add(enemy.persistentId) ||
               (CombatClockSnapshot.IsUnified(saved.clock.profile) &&
                (enemy.unifiedAttackRemaining<0 || !WholeMoves(enemy.staggerRemaining) ||
                 !WholeMoves(enemy.staggerImmunity) || !WholeMoves(enemy.rallyRemaining) || enemy.poisonMoveTicks<0))) return false;
        return true;
    }
    private static bool WholeMoves(float value) => !float.IsNaN(value) && !float.IsInfinity(value) && value>=0 && value==Mathf.Floor(value);
    private static bool SupportedZone(string id) => id == "dungeon" || id == "magical-forest" || id == "drowned-court" || id == "ironvein-excavation" || id == "frostwake-peaks";
    private void LateUpdate()
    {
        if(IsReplaying)
        {
            if(!replayFrameOpened) return;
            replayFrameOpened=false; replayFrame++;
            if(replayFrame<tape.frames.Count) SetReplayDelta(tape.frames[replayFrame].delta);
            else FinishReplay();
            return;
        }
        if(IsRestoring || Time.timeScale<=0 || Time.unscaledTime<nextCheckpoint || (!CanCapture&&checkpoint==null)) return;
        WriteProgress(automatic: true); nextCheckpoint=Time.unscaledTime+.25f;
    }
    public RunCombatSnapshot Capture()
    {
        if(!CanCapture) throw new InvalidOperationException("Combat is not at a snapshot boundary.");
        var saved=new RunCombatSnapshot { sequence=(checkpoint?.sequence ?? 0)+1,player=session.Player.CaptureContinuation() };
        if (CombatMoveClock.Current != null) { saved.version=2;saved.clock=CombatMoveClock.Current.Capture(); }
        saved.gameplayRandom=Random.State;
        session.Waves.CaptureContinuation(saved);
        saved.board=session.Board.CaptureContinuation(session.Waves.ContinuationOwnerSlot);
        RunUpgradeRuntime.Current.CaptureContinuation(saved);
        RunUpgradeGameplayHooks.Current?.CaptureContinuation(saved);
        session.CaptureContinuation(saved);
        session.Waves.GetComponent<RunUpgradeCoordinator>()?.CaptureContinuation(saved);
        var decree=session.Player.GetComponent<RoyalDecreeRuntime>();
        saved.boardMemory=session.Player.GetComponent<ChronoShutterRuntime>()?.CaptureContinuation();
        saved.appetite=session.Player.GetComponent<GrandmaBiteRuntime>()?.Appetite ?? 0;
        saved.riftHunger=session.Player.GetComponent<TentaclePortalsRuntime>()?.Hunger ?? 0;
        var dancer=session.Player.GetComponent<ClockworkWaltzRuntime>();
        if(dancer!=null) saved.waltz=JsonUtility.FromJson<WaltzProgress>(JsonUtility.ToJson(dancer.Progress));
        if(decree!=null) { saved.decreeRemaining=decree.RemainingDuration; saved.decreeAppliedMove=decree.AppliedMove; saved.decreeTarget=session.Waves.ContinuationSlot(decree.CurrentTarget); }
        return saved;
    }
    public bool SaveNow() => WriteProgress(automatic: false);

    private bool WriteProgress(bool automatic)
    {
        if(IsRestoring || session==null || session.IsFinished) return false;
        if(!CanCapture)
        {
            bool stored=checkpoint!=null && account.StoreReplayTape(session.RunId,tape,pendingAbilityCancellation);
            if(stored) { Error=null; pendingAbilityCancellation=false; }
            else if(account.LastError!=null) Error=account.LastError;
            return stored;
        }
        var saved=Capture();
        // Thinking on a settled move-based board used to rotate the account four
        // times per second. Keep the normal sampling rate for real changes. Input,
        // suspend, pending retries and in-flight frames never take this shortcut.
        if (automatic && Time.unscaledTime < nextIdleFlush && checkpoint != null &&
            CombatMoveClock.MoveBasics && tape.frames.Count == 0 && !pendingAbilityCancellation &&
            Error == null && account.LastError == null)
        {
            lastIdleGameplay ??= checkpoint.GameplayForIdleComparison();
            if (lastIdleGameplay == saved.GameplayForIdleComparison()) return true;
        }
        if(!account.StoreCheckpoint(session.RunId,saved)) { Error=account.LastError; return false; }
        pendingAbilityCancellation=false;
        session.Board.ReplayLegacyBoardFeel = false;
        lastIdleGameplay = null;
        nextIdleFlush = Time.unscaledTime + 5f;
        checkpoint=saved; tape=NewTape(); Error=null; return true;
    }
    public bool TryCommitZoneTravel(string destination)
    {
        if(!CanCapture || session.Waves.IsWaveActive || session.Travel?.State.stage!=1 ||
            session.Travel.State.destination!=destination) return false;
        if (session.Resonance?.Enabled == true && (!session.Resonance.PortalReady ||
            session.Waves.GetComponent<RunUpgradeCoordinator>()?.IsBlockingWaveProgression == true)) return false;
        var zone=Resources.Load<ZoneDefinition>("Zones/"+destination);
        if(destination == session.Travel.State.zoneId || !ZoneTravelController.DestinationReady(zone)) return false;
        var saved=Capture();
        if (saved.travel.zoneId == "drowned-court") saved.travel.completedCourtVisits++;
        saved.travel.zoneId=destination;saved.travel.stage=2;saved.travel.visit++;
        saved.travel.visitStartWave=saved.wave+1;
        saved.travel.mineEncounters=new MineEncounterProgress();
        // Reset the detached destination copy only. Failed writes leave the visible source intact.
        saved.resonance?.StartVisit(destination, saved.travel.visit, CrystalResonanceTuning.Current);
        // Keep the run's established effect units. Legacy seconds never become moves.
        if(saved.clock==null)
            saved.clock=new CombatClockSnapshot{profile=CombatClockSnapshot.LegacyEffectsProfile,
                actions=new AcceptedMoveState{completed=saved.board.moves}};
        saved.version=2;saved.clock.zoneId=destination;
        // Transform the detached destination board, so a failed write leaves
        // both the visible source and its durable checkpoint untouched.
        session.Board.PrepareZoneArrival(saved.board, zone);
        if(!SupportsSnapshot(saved)) return false;
        if(!account.StoreCheckpoint(session.RunId,saved)) {Error=account.LastError;return false;}
        pendingAbilityCancellation=false;
        session.Board.ReplayLegacyBoardFeel = false;
        lastIdleGameplay = null;
        nextIdleFlush = 0f;
        checkpoint=saved;tape=NewTape();Error=null;
        session.Resonance?.Record("travel_committed", destination);
        return true;
    }
    private RunReplayTape NewTape() => new RunReplayTape { boardFeelVersion = session.Board.BoardFeelVersion, zoneRulesVersion = 1 };
    public void BeginFrame()
    {
        if(IsReplaying)
        {
            replayFrameOpened=true;
            foreach(var action in tape.frames[replayFrame].actions)
            {
                ExecutingReplayAction=true;
                try { Execute(action); }
                catch(Exception exception) { FailReplay(exception); return; }
                finally { ExecutingReplayAction=false; }
            }
            return;
        }
        if(IsRestoring || session==null || session.IsFinished || checkpoint==null || Time.deltaTime<=0) return;
        // Stable safe-thinking frames contain no gameplay, and recording them
        // forever would grow a suspended run journal without bound.
        if(CombatMoveClock.MoveBasics && CanCapture && tape.frames.Count==0) return;
        tape.frames.Add(new RunReplayFrame { delta=Time.deltaTime });
    }
    public bool RecordAction(RunRecordedAction action)
    {
        if(ExecutingReplayAction) return true;
        if(IsRestoring || session==null || session.IsFinished) return false;
        bool newBoundary=CanCapture;
        if((newBoundary || pendingAbilityCancellation) && !SaveNow()) return false;
        if(checkpoint==null) return false;
        if(tape.frames.Count==0) tape.frames.Add(new RunReplayFrame {delta=newBoundary?0:Time.deltaTime});
        var actions=tape.frames[tape.frames.Count-1].actions; actions.Add(action);
        ConsumableKind? supply=action.kind==RunActionKind.Potion?session.PotionKind:
            action.kind==RunActionKind.Bomb?session.BombKind:(ConsumableKind?)null;
        if(account.AcceptRecordedAction(session.RunId,tape,supply))
        {
#if UNITY_EDITOR
            ValidationActionRecorded?.Invoke(checkpoint,tape);
#endif
            return true;
        }
        actions.RemoveAt(actions.Count-1); Error=account.LastError; return false;
    }
    private void Execute(RunRecordedAction action)
    {
        switch(action.kind)
        {
            case RunActionKind.Swap:
                session.Board.ReplayPlayerSwap(action.x,action.y,action.targetX,action.targetY); break;
            case RunActionKind.Ability:
                if(!session.Player.GetComponent<PlayerAbilityController>().TryActivateAt(action.x,action.y)) throw new InvalidOperationException("Saved ability was not accepted."); break;
            case RunActionKind.CutTether:
                if(session.Player.GetComponent<MarionetteRuntime>()?.TryCut(action.x)!=true) throw new InvalidOperationException("Saved tether was not accepted."); break;
            case RunActionKind.Potion:
                if(!session.TryUsePotion()) throw new InvalidOperationException("Saved Potion was not accepted."); break;
            case RunActionKind.Bomb:
                if(!session.TryUseBomb(session.Board.GetGem(action.x,action.y))) throw new InvalidOperationException("Saved Bomb was not accepted."); break;
            case RunActionKind.ChooseCard:
                if(!session.Waves.GetComponent<RunUpgradeCoordinator>().SelectRecordedCard(action.card)) throw new InvalidOperationException("Saved card choice was not accepted."); break;
            case RunActionKind.RefineDraft:
                if(!session.Waves.GetComponent<RunUpgradeCoordinator>().TryRefine(action.theme)) throw new InvalidOperationException("Saved refinement was not accepted."); break;
            default: throw new InvalidOperationException("Unsupported saved action.");
        }
    }
    public void DiscardRejectedAction(RunRecordedAction action)
    {
        if(IsReplaying || checkpoint==null) return;
        if (action?.kind != RunActionKind.Ability || tape.frames.Count == 0) return;
        var actions = tape.frames[tape.frames.Count-1].actions;
        if (actions.Count == 0 || actions[actions.Count-1] != action) return;
        actions.RemoveAt(actions.Count-1);
        pendingAbilityCancellation = !account.StoreReplayTape(session.RunId,tape,true);
        if(pendingAbilityCancellation) Error=account.LastError;
    }
    private void SetReplayDelta(float delta)
    {
        // A zero delta denotes a synchronous input boundary, not a paused user
        // action. Keep acceptance enabled while advancing only a negligible tick.
        Time.timeScale=1;
        Time.captureDeltaTime=Mathf.Max(.000001f,delta);
    }
    private IEnumerator Restore(RunCombatSnapshot saved)
    {
        while(!session.Player.IsInitialized || RunUpgradeRuntime.Current==null || RunUpgradeRuntime.Current.Catalog==null) yield return null;
        // Let all scene Start callbacks bind presentation before publishing state.
        yield return null;
        try
        {
            RunUpgradeRuntime.Current.RestoreContinuation(saved);
            session.Player.RestoreContinuation(saved.player);
            session.Waves.RestoreContinuationActors(saved);
            session.Board.RestoreContinuation(saved.board,session.Waves.ContinuationEnemy);
            session.Waves.RestoreContinuationState(saved);
            session.Player.Statuses.Restore(saved.player.statuses, id =>
            {
                foreach (var enemy in session.Waves.ActiveEnemies)
                    if (enemy != null && enemy.PersistentId == id) return enemy;
                return null;
            });
            RunUpgradeGameplayHooks.Current?.RestoreContinuation(saved);
            session.RestoreContinuation(saved);
            RunUpgradeRuntime.Current.CardEffects.ObserveBoardOnContinue(session.Board);
            session.Player.GetComponent<RoyalDecreeRuntime>()?.RestoreContinuation(saved.decreeRemaining,
                session.Waves.ContinuationEnemy(saved.decreeTarget),session.Player.ActiveAbility);
            session.Player.GetComponent<RoyalDecreeRuntime>()?.RestoreMoveExpiry(saved.decreeAppliedMove);
            session.Player.GetComponent<ChronoShutterRuntime>()?.RestoreContinuation(saved.boardMemory);
            session.Player.GetComponent<GrandmaBiteRuntime>()?.Restore(saved.appetite);
            session.Player.GetComponent<TentaclePortalsRuntime>()?.Restore(saved.riftHunger);
            session.Player.GetComponent<ClockworkWaltzRuntime>()?.Restore(saved.waltz);
            var coordinator=session.Waves.GetComponent<RunUpgradeCoordinator>();
            coordinator?.RestoreContinuation(saved);
            account.BeginContinuationReplay();
        }
        catch(Exception exception)
        {
            Error="Could not continue this run. The saved run was preserved. "+exception.Message;
            Debug.LogException(exception); yield break;
        }
        restoreInput?.Dispose(); restoreInput=null;
        IsReplaying=true; replayFrame=0; replayFrameOpened=false;
        session.Waves.ResumeContinuationProgression();
        foreach(var enemy in session.Waves.ActiveEnemies) enemy.ResumeContinuationReadiness();
        if(tape.frames.Count>0) SetReplayDelta(tape.frames[0].delta);
        else FinishReplay();
    }
    private void FinishReplay()
    {
        IsReplaying=false; Time.captureDeltaTime=0; Time.timeScale=0;
        if(!account.EndContinuationReplay(true)) { Error=account.LastError; return; }
        IsRestoring=false;
        Time.timeScale=ZoneTransitionView.Active!=null ? 0 : 1;
        var controls=session.GetComponent<RunControlsUI>();
        controls?.Close();
    }
    private void FailReplay(Exception exception)
    {
        IsReplaying=false; Time.captureDeltaTime=0; Time.timeScale=0;
        account.EndContinuationReplay(false);
        Error="Could not continue. The saved run was preserved. "+exception.Message;
        Debug.LogException(exception);
    }
    private void OnDestroy()
    {
        restoreInput?.Dispose(); restoreInput=null;
        if(IsRestoring) { account.EndContinuationReplay(false); Time.captureDeltaTime=0; Time.timeScale=1; }
    }
    private void OnApplicationPause(bool paused)
    {
        if(!paused || session==null || session.IsFinished || IsRestoring) return;
        SaveNow(); session.GetComponent<RunControlsUI>()?.OpenSettings();
    }
}

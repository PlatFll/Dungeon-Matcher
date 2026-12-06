using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

[Serializable]
public sealed class ZoneTravelSnapshot
{
    // Zero distinguishes older JSON that materializes a formerly absent object.
    public int version,visit,visitStartWave=1,stage;
    public bool enabled;
    public string zoneId="dungeon",destination;
    public uint random;
    public int completedCourtVisits;
    public List<string> recentCourtRecipes = new List<string>();
    public MineEncounterProgress mineEncounters = new MineEncounterProgress();
}

/// <summary>Owns durable travel selection/commit/reveal; Resonance owns live eligibility.</summary>
public sealed class ZoneTravelController : MonoBehaviour,IWaveProgressionGate
{
    public ZoneTravelSnapshot State { get; private set; }
    private bool openingUnderCover, departurePresented;
    public bool IsBlockingWaveProgression => State != null && State.enabled && State.stage != 0 &&
        !(openingUnderCover && IsArrivalWave(run.Waves.CurrentWave + 1));
    internal bool IsArrivalWave(int wave) => State?.stage == 2 && wave == State.visitStartWave;
    internal void AllowCoveredOpening() => openingUnderCover = true;
    public int LocalWave => Mathf.Max(1,run.Waves.CurrentWave-State.visitStartWave+1);
    private RunSession run;
    private bool processing;
    public void Initialize(RunSession owner,ZoneTravelSnapshot saved,bool enabled,string initialZone)
    {
        run=owner;
        State=saved?.version==1 ? JsonUtility.FromJson<ZoneTravelSnapshot>(JsonUtility.ToJson(saved)) :
            new ZoneTravelSnapshot{version=1,enabled=enabled,zoneId=initialZone};
        departurePresented=saved?.version==1 && saved.stage==1;
        run.Waves.RegisterProgressionGate(this);run.Waves.WaveCompleted+=WaveEnded;
    }
    public ZoneTravelSnapshot Capture() => JsonUtility.FromJson<ZoneTravelSnapshot>(JsonUtility.ToJson(State));
    public static string ChooseDestination(string current,IEnumerable<ZoneDefinition> zones,SavedRandom random)
    {
        var eligible=zones.Where(z=>DestinationReady(z) && z.zoneId!=current)
            .OrderBy(z=>z.zoneId,StringComparer.Ordinal).ToArray();
        return eligible.Length==0 ? null : eligible[random.Next(eligible.Length)].zoneId;
    }
    private void WaveEnded(int wave)
    {
        if(run.Resonance?.Enabled == true) return; // Live progression banks only after the safe settlement barrier.
        if(!State.enabled || State.stage!=0 || run.IsFinished || run.Zone?.Definition?.apexEnemy==null ||
            !run.Waves.OriginalEncounterDefinitions.Contains(run.Zone.Definition.apexEnemy)) return;
        var random=State.random==0 ? new SavedRandom(run.Waves.EncounterSeed^0x36741) : new SavedRandom(State.random);
        string next=ChooseDestination(State.zoneId,Resources.LoadAll<ZoneDefinition>("Zones"),random);
        if(next==null) return;
        State.random=random.State;State.destination=next;State.stage=1;
    }
    private void Update()
    {
        if (run?.Resonance?.PortalReady == true && State.enabled && State.stage == 0 &&
            !run.IsFinished && !run.Player.IsDefeated && !run.Waves.IsWaveActive &&
            run.Continuation?.CanCapture == true && !run.NeedsSaveRetry &&
            run.MoveClock?.IsBlockingWaveProgression != true && !run.Board.IsExternalInputBlocked &&
            run.Waves.GetComponent<RunUpgradeCoordinator>()?.IsBlockingWaveProgression != true &&
            run.GetComponent<RunControlsUI>()?.IsModalOpen != true && Time.timeScale > 0)
        {
            var random = State.random == 0 ? new SavedRandom(run.Waves.EncounterSeed ^ 0x36741) : new SavedRandom(State.random);
            string next = ChooseDestination(State.zoneId, Resources.LoadAll<ZoneDefinition>("Zones"), random);
            if (next != null) { State.random = random.State; State.destination = next; State.stage = 1; run.Resonance.Record("travel_pending", next); }
        }
        if(!State.enabled || State.stage==0 || processing || run.Continuation==null || run.Continuation.IsRestoring ||
            !run.Continuation.CanCapture || run.NeedsSaveRetry || run.GetComponent<RunControlsUI>()?.IsModalOpen==true) return;
        if(run.Waves.GetComponent<RunUpgradeCoordinator>()?.IsBlockingWaveProgression==true) return;
        if(State.stage==1 && run.Board.IsExternalInputBlocked) return;
        processing=true;StartCoroutine(Travel());
    }
    private IEnumerator Travel()
    {
        try
        {
            if(State.stage==2)
            {
                var active=ZoneTransitionView.Active;
                if(active==null)
                {
                    active=ZoneTransitionView.Create(run);
                    if (!active.TryPlay(run.Zone.Definition.displayName, null, true, State.zoneId))
                    { Destroy(active.gameObject); yield break; }
                }
                while(active!=null && active.IsPlaying) yield return null;
                if (!openingUnderCover || !run.Waves.IsWaveActive) yield break;
                string destinationId = State.destination;
                State.stage = 0; State.destination = null;
                if (!run.Continuation.SaveNow()) { State.stage = 2; State.destination = destinationId; }
                yield break;
            }
            if(!run.Continuation.SaveNow()) yield break; // Persist the choice before any smoke.
            var destination=Resources.Load<ZoneDefinition>("Zones/"+State.destination);
            if(!DestinationReady(destination)) {CancelTravel();yield break;}
            var view=ZoneTransitionView.Create(run);
            if(!view.TryPlay(destination.displayName,()=>Commit(destination), false, destination.zoneId,departurePresented)) {Destroy(view.gameObject);yield break;}
            departurePresented=true;
            while(view!=null && view.IsPlaying) yield return null;
            if(this!=null && State.stage==1 && !run.NeedsSaveRetry) CancelTravel();
        }
        finally { if(this!=null) processing=false; }
    }
    public static bool TestingReady(ZoneDefinition zone) => DestinationReady(zone) ||
        (Application.isEditor && zone != null && zone.eligibleForTesting &&
         zone.developmentEncounters?.Length > 0 && zone.enemies?.Length > 0);
    public static bool DestinationReady(ZoneDefinition zone) => zone!=null && zone.eligibleForLiveTravel &&
        zone.enemies?.Length>0 && zone.resonancePool?.Length>0 && zone.resonanceEncounters?.Length>0 &&
        zone.resonanceEncounters.Any(r => r != null && r.resonanceKind == ZoneEncounterKind.Elite &&
            r.members?.Length > 0 && r.members.All(e => e != null && e.EnemyPrefab != null && zone.enemies.Contains(e))) &&
        (zone.zoneId=="dungeon" || zone.theme?.battleEnvironment!=null);
    private bool Commit(ZoneDefinition destination)
    {
        if(!Application.CanStreamedLevelBeLoaded("Game") || !DestinationReady(destination) ||
            !run.Continuation.TryCommitZoneTravel(destination.zoneId)) return false;
        return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Single) != null;
    }
    private void CancelTravel()
    {
        departurePresented=false;
        State.stage=0;State.destination=null;run.Continuation.SaveNow();
    }
    private void OnDestroy()
    { if(run?.Waves!=null) {run.Waves.WaveCompleted-=WaveEnded;run.Waves.UnregisterProgressionGate(this);} }
}

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Mood = TutorialMerchant.Mood;

/// <summary>The Tutorial scene directs a short visit to the production Dungeon.
/// It owns the lesson and its input windows, never combat resolution.</summary>
public sealed class DungeonTutorial : MonoBehaviour
{
    public const string SceneName = "Tutorial";
    public const string LessonId = "merchant-dungeon-v1";
    public static DungeonTutorial Current { get; private set; }
    public AsyncOperation BattleLoad { get; private set; }
    [SerializeField] private EnemyDefinition farmer, builder, marshal;
    private AccountProgression owner;
    private IDisposable sandbox, selection, hold;
    private RunSession run;
    private RunControlsUI controls;
    private TutorialSpotlight shade;
    private TutorialMerchant mouse;
    private RectTransform[] focus = Array.Empty<RectTransform>();
    private readonly List<Rect> windows = new List<Rect>();
    private Camera boardCamera;
    private Button inspect;
    private Gem source, destination;
    private Gem[] match;
    private readonly Rect[] cells = new Rect[3];
    private bool advance, reading, leaving, groupControls;
    private float stepStarted;

    // Bottom to top. Three isolated threes. The second Ruby swap uses a
    // piece that fell one row during the Emerald match.
    private static readonly string[] Opening =
    {
        "50550520", "50040230", "03231014", "15304305",
        "02305040", "43121012", "00332523", "11050210"
    };

    private void Awake()
    {
        Current = this;
        owner = AccountProgression.Current;
        sandbox = AccountProgression.BeginDungeonLesson();
        selection = CharacterSelectionSettings.UseTemporarySelection(CharacterSelectionSettings.RattlebonesPlayerId);
        RunLaunchOptions.ClearDevelopmentLaunch();
        BattleLoad = SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
    }

    internal void Prepare(RunSession session)
    {
        run = session;
        controls = run.GetComponent<RunControlsUI>();
        run.Board.OpeningGem = (x, y) => (GemType)(Opening[y][x] - '0');
        run.Board.RefillGem = (x, y) => (GemType)((x + 3) % 6);
        run.Board.AllowManualSwap = (a, b) => source && destination &&
            ((a == source && b == destination) || (a == destination && b == source));
        run.Waves.ScriptedFormation = wave => new ZoneTestEncounter
        {
            label = wave == 1 ? "First visitor" : "Read the ranks",
            members = wave == 1 ? new[] {farmer} : new[] {builder, marshal}
        };
        var hints = FindFirstObjectByType<BoardHintController>();
        if (hints) hints.enabled = false;
        hold = run.Board.AcquireExternalInputBlock();
        if (!DungeonEntryTransition.HoldsFirstFormation)
        {
            run.Waves.PrepareContinuation();
            StartCoroutine(DirectEntry());
        }
    }

    private IEnumerator DirectEntry()
    {
        yield return new WaitUntil(() => run.InitialStateReady && run.Board.CanCaptureContinuation);
        Begin();
    }

    internal void Begin()
    {
        boardCamera = Camera.main;
        var layer = new GameObject("FirstDungeonLesson", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        var canvas = layer.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 30000;
        var rect = GameUi.Rect("LessonFocus", layer.transform, Vector2.zero, Vector2.zero);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        shade = rect.gameObject.AddComponent<TutorialSpotlight>();
        shade.Tapped = Tap;
        mouse = new TutorialMerchant(rect);
        StartCoroutine(Teach());
    }

    private IEnumerator Teach()
    {
        var player = (RectTransform)FindFirstObjectByType<PlayerPanelUI>().transform;
        var affinity = player.Find("PlayerAffinityGem") as RectTransform;
        var score = (RectTransform)FindFirstObjectByType<CrystalResonanceHud>().transform;
        var track = score.Find("ResonanceTrack") as RectTransform;
        var badges = score.Find("ZoneBadges");
        var ability = (RectTransform)FindFirstObjectByType<AbilityButtonUI>().transform;

        focus = new[] {player};
        yield return mouse.Appear();
        yield return Say("Psst! See that skeleton? That's you! Us monsters guard this Dungeon.", Mood.Happy, player);
        yield return Say("See that Emerald? It's your affinity gem. Match its color to heal.", Mood.Helpful, affinity);

        run.Waves.SpawnCurrentWave();
        yield return new WaitUntil(() => run.Waves.IsWaveActive);
        var visitor = run.Waves.ContinuationEnemy(0);
        var slot = visitor.GetComponentInParent<EnemySlotUI>();
        focus = new[] {player, (RectTransform)slot.transform};
        yield return new WaitForSeconds(.45f);
        int healthy = run.Player.CurrentHealth;
        yield return run.MoveClock.OpeningStrike(visitor);
        if (run.Player.CurrentHealth >= healthy)
        {
            Debug.LogError("The tutorial opening strike failed.");
            SceneManager.LoadScene("MainMenu");
            yield break;
        }
        yield return new WaitForSeconds(.25f);

        int hurt = run.Player.CurrentHealth;
        yield return Swap("Ouch! Slide that Emerald down to match all three. See for yourself!",
            player, 2, 3, 2);
        int healed = run.Player.CurrentHealth - hurt;
        yield return Say($"See? You got {healed} HP back! Now to fight that bugger who hit ya!", Mood.Playful, player);
        var weakness = slot.GetComponentInChildren<EnemyWeaknessIndicatorUI>();
        yield return Say("His weakness is the Ruby under his feet. Match red to hit him!", Mood.Helpful,
            (RectTransform)slot.transform, (RectTransform)weakness.transform);
        yield return Swap("Slide the Ruby up to finish the row. Give him a proper welcome!", (RectTransform)slot.transform, 6, 3, 4);
        focus = Array.Empty<RectTransform>();
        yield return new WaitUntil(() => run.Waves.CurrentWave == 2 && run.Waves.ActiveEnemies.Count == 2);
        yield return new WaitForSeconds(.45f);

        var special = run.Waves.ContinuationEnemy(0);
        var leader = run.Waves.ContinuationEnemy(1);
        var left = special.GetComponentInParent<EnemySlotUI>();
        var right = leader.GetComponentInParent<EnemySlotUI>();
        yield return Say("The Farmer was a normal foe. These icons and health bars tell you who's tougher.",
            Mood.Helpful, left.CombatBarRect, right.CombatBarRect);
        yield return Say("This one's a Special. He builds barricades. Clear gems beside one to break it.", Mood.Helpful,
            (RectTransform)left.transform);
        yield return Say("The Town Marshal's a miniboss. He can call a guard AND speed up his mates!", Mood.Playful,
            (RectTransform)right.transform);
        var intent = special.GetComponent<EnemyUnifiedIntentView>();
        yield return Say("The sword counts moves to a hit. Crossed swords mean two hits! The other timer is his trick.",
            Mood.Helpful, intent.ActionRoot);
        var weakGem = left.GetComponentInChildren<EnemyWeaknessIndicatorUI>();
        yield return Say("Each hit fills the gem with white. It fades if you miss. Fill it to stagger him!",
            Mood.Helpful, (RectTransform)weakGem.transform);
        yield return Swap("Slide this Ruby up. Let's stop that builder in his tracks!",
            (RectTransform)left.transform, 1, 5, 6);
        yield return Say("Staggered! He can't act on your next move. Then he's immune to stagger for five moves.",
            Mood.Playful, (RectTransform)left.transform, (RectTransform)weakGem.transform);

        run.Player.Statuses.Apply(Resources.Load<PlayerStatusDefinition>("PlayerStatuses/Wounded"), special);
        var poison = special.GetComponent<EnemyPoisonStatus>();
        if (!poison) poison = special.gameObject.AddComponent<EnemyPoisonStatus>();
        poison.Apply(3, 1, 1);
        yield return null;
        yield return null;
        var playerEffects = FindFirstObjectByType<PlayerStatusPanel>().StatusRoot;
        yield return Inspect("Buffs help. Debuffs hurt. I've put one on you. Tap your status to see what it does!",
            playerEffects.GetComponentInChildren<Button>());
        yield return Inspect("They get them too! Tap his poison drop. The little number shows moves left.",
            intent.Statuses.GetComponentInChildren<Button>());

        yield return Say("Score tallies points from matches and fights. Wins fill the pink Resonance bar.", Mood.Helpful, score);
        string marks = string.Join(", ", run.Resonance.Tuning.milestones);
        yield return Say($"Each diamond means a card! At {marks} Resonance, pick one of three after combat.", Mood.Happy, track);
        yield return Say("And when the bar reaches that crystal... well, I hope you packed a bag!", Mood.Playful,
            score.Find("ResonanceStoryCrystal") as RectTransform);
        yield return Inspect("This arrow marks the empowered gem. Tap it to see the Dungeon's damage bonus.",
            badges.Find("EmpoweredGem").GetComponent<Button>());
        yield return Inspect("This one's the local hazard. Tap it to find out why the floor shakes!",
            badges.Find("ZoneEffect").GetComponent<Button>());
        groupControls = true;
        yield return Page("Matches charge your ability. Tap the lit skull! My wares go on either side.",
            Mood.Helpful, "TAP TO CONTINUE", true, controls.SupplyRect(0), ability,
            ability.Find("AbilityEnergyBar") as RectTransform, controls.SupplyRect(1));
        groupControls = false;
        yield return Say("Earn gold on runs, pal! Use it to level up in Characters. The extra HP and gem damage stay with you every run!", Mood.Helpful, player);
        yield return Say("One last tip. Tap a foe to learn their tricks. Come see me in the shop!", Mood.Happy, player);
        focus = Array.Empty<RectTransform>();
        yield return mouse.Farewell();
        shade.gameObject.SetActive(false);
        // If the app closes at the result panel the lesson is already complete.
        // Finish can retry a failed write before starting a regular run.
        bool saved = owner.RememberLesson(LessonId);
        var end = run.Player.GetComponent<GameOverPresentationController>();
        yield return end.ShowTutorialComplete(Finish, saved);
    }

    private IEnumerator Say(string text, Mood mood, params RectTransform[] targets)
    {
        yield return Page(text, mood, "TAP TO CONTINUE", false, targets);
    }

    private IEnumerator Page(string text, Mood mood, string cue, bool top, params RectTransform[] targets)
    {
        focus = targets;
        mouse.Say(text, mood, cue, top);
        stepStarted = Time.unscaledTime;
        reading = true;
        advance = false;
        yield return new WaitUntil(() => advance);
        reading = false;
    }

    private IEnumerator Inspect(string text, Button button)
    {
        inspect = button;
        yield return Page(text, Mood.Helpful, "TAP THE ICON", false, (RectTransform)button.transform);
        inspect = null;
        shade.gameObject.SetActive(false);
        yield return new WaitUntil(() => !controls.IsModalOpen);
        shade.gameObject.SetActive(true);
    }

    private IEnumerator Swap(string text, RectTransform subject, int column, int row, int targetRow)
    {
        focus = new[] {subject};
        source = run.Board.GetGem(column,row);
        destination = run.Board.GetGem(column,targetRow);
        match = new[] {source, run.Board.GetGem(column-1,targetRow), run.Board.GetGem(column+1,targetRow)};
        int moves = run.Board.CompletedValidPlayerMoves;
        mouse.Say(text, Mood.Helpful, "SWIPE OR TAP BOTH GEMS", false);
        hold.Dispose();
        hold = null;
        yield return new WaitUntil(() => run.Board.CompletedValidPlayerMoves > moves);
        hold = run.Board.AcquireExternalInputBlock();
        source = destination = null;
        match = null;
        mouse.Reveal();
        yield return new WaitUntil(() => !run.Board.IsBusy && !run.MoveClock.IsResolving);
        yield return new WaitForSeconds(.4f);
    }

    private void Tap(Vector2 where)
    {
        if (!reading && match == null) return;
        if (mouse.Typing) { mouse.Reveal(); return; }
        if (!reading || Time.unscaledTime - stepStarted < .18f) return;
        if (inspect)
        {
            if (!Expanded(GameplayPixelLayoutController.ScreenRect((RectTransform)inspect.transform), 9*Scale).Contains(where)) return;
            inspect.onClick.Invoke();
            if (!controls.IsModalOpen) return;
        }
        advance = true;
    }

    private static Rect Safe => GlobalMenuPixelRoot.SafeArea;
    private static float Scale => Mathf.Min(Safe.width / 352f, Safe.height / 570f);
    private static Rect Expanded(Rect rect, float amount) =>
        Rect.MinMaxRect(rect.xMin-amount,rect.yMin-amount,rect.xMax+amount,rect.yMax+amount);

    private static Rect Highlight(RectTransform rect, float unit)
    {
        var bounds = GameplayPixelLayoutController.ScreenRect(rect);
        // Slot roots are layout anchors, taller than an enemy and sometimes
        // shorter than the player's health bar. Frame the visible occupants.
        if (rect.TryGetComponent<EnemySlotUI>(out var slot) && slot.CurrentEnemy)
        {
            var bar = GameplayPixelLayoutController.ScreenRect(slot.CombatBarRect);
            var intent = slot.CurrentEnemy.GetComponent<EnemyUnifiedIntentView>();
            bounds.yMin = bar.yMin;
            bounds.yMax = GameplayPixelLayoutController.ScreenRect(intent.ActionRoot).yMax;
        }
        else if (rect.TryGetComponent<PlayerPanelUI>(out var player))
        {
            var bar = GameplayPixelLayoutController.ScreenRect(player.CombatBarRect);
            bounds.yMin = Mathf.Min(bounds.yMin, bar.yMin);
            bounds.xMin = Mathf.Min(bounds.xMin, bar.xMin);
        }
        return Expanded(bounds, 4*unit);
    }

    private Rect Cell(Gem gem)
    {
        var center = boardCamera.WorldToScreenPoint(gem.transform.position);
        var offset = run.Board.transform.TransformVector(Vector3.right * run.Board.CellSize);
        float side = Mathf.Round(Vector3.Distance(center, boardCamera.WorldToScreenPoint(gem.transform.position + offset)));
        return new Rect(center.x-side/2, center.y-side/2, side,side);
    }

    private void LateUpdate()
    {
        if (!shade || !shade.gameObject.activeSelf) return;
        float unit = Scale;
        mouse.Tick(Safe, unit);
        windows.Clear();
        foreach (var rect in focus)
            if (rect) windows.Add(Highlight(rect, unit));
        if (groupControls && windows.Count > 0)
        {
            // The ability, charge and two supply controls share a single outline.
            var row = windows[0];
            for (int i = 1; i < windows.Count; i++)
                row = Rect.MinMaxRect(Mathf.Min(row.xMin,windows[i].xMin), Mathf.Min(row.yMin,windows[i].yMin),
                    Mathf.Max(row.xMax,windows[i].xMax), Mathf.Max(row.yMax,windows[i].yMax));
            windows.Clear();
            windows.Add(row);
        }
        Rect start = default, end = default;
        int outlined = 0;
        if (match != null)
        {
            outlined = windows.Count;
            if (source && destination && !run.Board.IsBusy)
            {
                start = Cell(source);
                end = Cell(destination);
                // A one-cell drag must work even when a cell is under 40 physical pixels.
                run.Board.GestureThreshold = start.width * .55f;
                for (int i=0; i<match.Length; i++) cells[i] = Expanded(Cell(match[i]), -unit);
            }
            windows.AddRange(cells);
        }
        shade.SetFocus(windows,outlined,unit,start,end);
    }

    private void Finish(bool startGame)
    {
        if (leaving) return;
        if (!owner.RememberLesson(LessonId))
        {
            GameObject.Find("TutorialSummary").GetComponent<TMPro.TMP_Text>().text = "Couldn't save. Tap again to retry.";
            return;
        }
        leaving = true;
        if (!startGame)
        {
            SceneManager.LoadScene("MainMenu");
            return;
        }

        // Release the lesson override before saving the player's real choice.
        // Otherwise the setter sees Rattlebones already selected and does nothing.
        selection.Dispose();
        selection = null;
        CharacterSelectionSettings.SetSelectedPlayerId(CharacterSelectionSettings.RattlebonesPlayerId);
        DungeonEntryTransition.Open(true);
    }

    private void OnApplicationPause(bool paused) { if (paused) mouse?.StopAudio(); }
    private void OnDestroy()
    {
        mouse?.Dispose();
        hold?.Dispose();
        selection?.Dispose();
        sandbox?.Dispose();
        if (Current == this) Current = null;
    }
}

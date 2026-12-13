using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Owns the complete presentation-only game-over sequence:
/// lethal player hit -> white silhouette -> square-pixel burst -> dimmer ->
/// descending Game Over panel -> scene retry.
///
/// The component auto-installs on the scene PlayerActor so the Game scene does
/// not need hand-authored overlay objects or extra Inspector wiring.
/// </summary>
[DisallowMultipleComponent]
public sealed class GameOverPresentationController : MonoBehaviour
{
    private const string OverlayName =
        "RuntimeGameOverOverlay";

    private const string AffinityGemName =
        "PlayerAffinityGem";

    private const int BurstParticleCount = 18;

    private const float WhiteSilhouetteHold = 0.10f;
    private const float ExplosionReadTime = 0.12f;
    private const float DimDuration = 0.24f;
    private const float MenuDropDuration = 0.48f;
    private const float DimTargetAlpha = 0.72f;

    private const float PanelTopClearance = 24f;

    private const float ParticleMinimumSpeed = 72f;
    private const float ParticleMaximumSpeed = 150f;
    private const float ParticleGravity = 170f;
    private const float ParticleMinimumLifetime = 0.34f;
    private const float ParticleMaximumLifetime = 0.54f;

    private sealed class BurstParticle
    {
        public RectTransform Rect;
        public Image Image;
        public Vector2 Velocity;
        public float Lifetime;
        public float Age;
    }

    private readonly List<BurstParticle>
        activeParticles = new();

    private PlayerActor playerActor;
    private PlayerCombatFeedback combatFeedback;
    private PlayerPanelUI playerPanel;
    private Canvas rootCanvas;

    private RectTransform overlayRect;
    private RectTransform particleLayer;
    private Image dimmerImage;
    private RectTransform gameOverPanel;
    private Button retryButton;

    private Coroutine sequenceCoroutine;
    private Coroutine particleCoroutine;

    private float previousTimeScale = 1f;
    private bool timeFrozen;
    private bool sequenceStarted;
    private bool retryRequested;
    private bool isCleaningUp;
    private Image defeatedPlayerImage;
    private bool defeatedImageWasEnabled;
    private PlayerCombatFeedback defeatedFeedback;
    private GameObject hiddenAffinityGem;
    private bool affinityWasActive;

    [RuntimeInitializeOnLoadMethod(
        RuntimeInitializeLoadType.AfterSceneLoad
    )]
    private static void InstallForGameScene()
    {
        PlayerActor player =
            Object.FindFirstObjectByType<PlayerActor>();

        if (player == null)
        {
            return;
        }

        if (!player.TryGetComponent(
                out GameOverPresentationController _
            ))
        {
            player.gameObject.AddComponent<
                GameOverPresentationController
            >();
        }
    }

    private void Awake()
    {
        ResolveReferences();
    }

    private void OnEnable()
    {
        ResolveReferences();
        Subscribe();
        if (Application.isPlaying) SynchronizePlayerState();
    }

    private void Start()
    {
        SynchronizePlayerState();
    }

    private void SynchronizePlayerState()
    {
        if (playerActor == null) return;

        // Start runs once, but defeat/revival may occur while this observer is
        // disabled. Reconcile on enable without granting health or restarting
        // any board/ability operation.
        if (playerActor.IsDefeated)
            HandlePlayerDefeated(playerActor);
        else
            CleanupGameOver();
    }

    private void OnDisable()
    {
        Unsubscribe();
        CleanupGameOver();
    }

    private void ResolveReferences()
    {
        if (playerActor == null)
        {
            playerActor =
                GetComponent<PlayerActor>();
        }

        if (playerActor == null)
        {
            playerActor =
                Object.FindFirstObjectByType<
                    PlayerActor
                >();
        }

        if (combatFeedback == null)
        {
            combatFeedback =
                Object.FindFirstObjectByType<
                    PlayerCombatFeedback
                >();
        }

        if (playerPanel == null)
        {
            playerPanel =
                Object.FindFirstObjectByType<
                    PlayerPanelUI
                >();
        }

        if (rootCanvas == null &&
            combatFeedback != null &&
            combatFeedback.PlayerImage != null)
        {
            rootCanvas =
                combatFeedback.PlayerImage.canvas;
        }

        if (rootCanvas == null &&
            playerPanel != null)
        {
            rootCanvas =
                playerPanel.GetComponentInParent<Canvas>();
        }

        if (rootCanvas == null)
        {
            rootCanvas =
                Object.FindFirstObjectByType<Canvas>();
        }
    }

    private void Subscribe()
    {
        if (playerActor == null || !isActiveAndEnabled)
        {
            return;
        }

        playerActor.Defeated -= HandlePlayerDefeated;
        playerActor.Defeated += HandlePlayerDefeated;
        playerActor.Revived -= HandlePlayerRevived;
        playerActor.Revived += HandlePlayerRevived;
        playerActor.Initialized -= HandlePlayerInitialized;
        playerActor.Initialized += HandlePlayerInitialized;
    }

    private void Unsubscribe()
    {
        if (playerActor == null)
        {
            return;
        }

        playerActor.Defeated -= HandlePlayerDefeated;
        playerActor.Revived -= HandlePlayerRevived;
        playerActor.Initialized -= HandlePlayerInitialized;
    }

    private void HandlePlayerRevived(PlayerActor player, int revivalCount)
    {
        if (player != null && player == playerActor && !player.IsDefeated) CleanupGameOver();
    }

    private void HandlePlayerInitialized(PlayerActor player)
    {
        if (player != null && player == playerActor && !player.IsDefeated) CleanupGameOver();
    }

    private void HandlePlayerDefeated(
        PlayerActor defeatedPlayer)
    {
        if (!isActiveAndEnabled || isCleaningUp ||
            defeatedPlayer == null || defeatedPlayer != playerActor ||
            !defeatedPlayer.IsDefeated || sequenceStarted)
        {
            return;
        }

        ResolveReferences();

        if (rootCanvas == null)
        {
            Debug.LogError(
                "Game Over presentation requires a UI Canvas.",
                this
            );

            return;
        }

        sequenceStarted = true;
        FreezeGameplay();
        BuildOverlay();

        sequenceCoroutine =
            StartCoroutine(
                GameOverSequence()
            );
    }

    private Image BeginPlayerDeathVisual()
    {
        Image playerImage = combatFeedback != null ? combatFeedback.PlayerImage : null;
        defeatedPlayerImage = playerImage;
        defeatedImageWasEnabled = playerImage != null && playerImage.enabled;
        defeatedFeedback = combatFeedback;

        if (combatFeedback != null)
        {
            combatFeedback.EnterDefeatedVisualState();
        }
        else
        {
            Debug.LogError(
                "Game Over presentation could not find PlayerCombatFeedback; " +
                "the menu will still appear, but the white silhouette flash " +
                "cannot be guaranteed.",
                this
            );
        }

        if (playerImage != null) playerImage.enabled = true;
        return playerImage;
    }

    private IEnumerator GameOverSequence()
    {
        Image playerImage = BeginPlayerDeathVisual();

        yield return
            new WaitForSecondsRealtime(
                Mathf.Max(WhiteSilhouetteHold,combatFeedback!=null?combatFeedback.AuthoredDeathSeconds:0)
            );

        Rect playerBounds =
            GetPlayerBoundsInOverlay(
                playerImage
            );

        SpawnBurstParticles(
            playerBounds
        );

        if (playerImage != null)
        {
            playerImage.enabled = false;
        }

        HidePlayerAffinityGem();

        if (particleCoroutine != null)
        {
            StopCoroutine(
                particleCoroutine
            );
        }

        particleCoroutine =
            StartCoroutine(
                AnimateBurstParticles()
            );

        yield return
            new WaitForSecondsRealtime(
                ExplosionReadTime
            );

        yield return
            AnimateDimmerAndMenu();

        if (retryButton != null)
        {
            retryButton.interactable = true;
        }

        sequenceCoroutine = null;
    }

    private void FreezeGameplay()
    {
        if (timeFrozen)
        {
            return;
        }

        previousTimeScale =
            Time.timeScale;

        Time.timeScale = 0f;
        timeFrozen = true;
    }

    private void RestoreGameplayTime()
    {
        if (!timeFrozen)
        {
            return;
        }

        timeFrozen = false;
        // Restore only the value we replaced, including an already-paused
        // clock. Do not overwrite a newer nonzero time-scale decision.
        if (Time.timeScale == 0f) Time.timeScale = previousTimeScale;
    }

    private void CleanupGameOver()
    {
        if (isCleaningUp) return;
        isCleaningUp = true;
        try
        {
            sequenceStarted = false;
            retryRequested = false;
            if (sequenceCoroutine != null)
            {
                StopCoroutine(sequenceCoroutine);
                sequenceCoroutine = null;
            }
            if (particleCoroutine != null)
            {
                StopCoroutine(particleCoroutine);
                particleCoroutine = null;
            }

            if (retryButton != null)
            {
                retryButton.interactable = false;
                retryButton.onClick.RemoveListener(RetryCurrentGame);
            }
            retryButton = null;
            ClearBurstParticles();

            // The overlay belongs to the Canvas, not the PlayerActor. Removing
            // just this component otherwise leaves a raycast-blocking orphan.
            if (overlayRect != null)
            {
                GameObject overlay = overlayRect.gameObject;
                overlayRect = null;
                overlay.SetActive(false);
                DestroyGeneratedObject(overlay);
            }
            particleLayer = null;
            dimmerImage = null;
            gameOverPanel = null;

            Image image = defeatedPlayerImage;
            PlayerCombatFeedback feedback = defeatedFeedback;
            GameObject affinity = hiddenAffinityGem;
            defeatedPlayerImage = null;
            defeatedFeedback = null;
            hiddenAffinityGem = null;

            if (image != null) image.enabled = defeatedImageWasEnabled;
            if (affinity != null) affinity.SetActive(affinityWasActive);
            if (feedback != null) feedback.ExitDefeatedVisualState();
        }
        finally
        {
            RestoreGameplayTime();
            isCleaningUp = false;
        }
    }

    private static void DestroyGeneratedObject(GameObject generated)
    {
        if (generated == null) return;
        // Only this controller's generated overlay/particles use this helper.
        if (Application.isPlaying) Object.Destroy(generated);
        else Object.DestroyImmediate(generated);
    }

    internal IEnumerator ShowTutorialComplete(System.Action finish, bool saved, int gift)
    {
        ResolveReferences();
        BuildOverlay(finish);
        var reward = SettingsMenuArt.Body(gameOverPanel,"TutorialGold", gift > 0 ? $"+{gift:N0} gold" : "Meet me at home!",174,42,32);
        reward.color = new Color32(255,211,98,255);
        if (!saved)
        {
            gameOverPanel.Find("HealingReward").gameObject.SetActive(false);
            reward.gameObject.SetActive(false);
            var summary = gameOverPanel.Find("TutorialSummary").GetComponent<TMP_Text>();
            summary.rectTransform.anchoredPosition = Vector2.up * 5;
            summary.text = "Couldn't save. Tap Continue to retry.";
        }
        yield return AnimateDimmerAndMenu();
    }

    private void BuildOverlay(System.Action tutorialFinish = null)
    {
        if (overlayRect != null)
        {
            overlayRect.SetAsLastSibling();
            return;
        }

        GameObject overlayObject =
            CreateUiObject(
                OverlayName,
                rootCanvas.transform,
                typeof(RectTransform)
            );

        overlayRect =
            overlayObject.GetComponent<RectTransform>();

        StretchToParent(
            overlayRect,
            0f
        );

        overlayRect.SetAsLastSibling();
        GameUi.SortCombatModal(overlayRect, rootCanvas);

        GameObject dimmerObject =
            CreateUiObject(
                "Dimmer",
                overlayRect,
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image)
            );

        RectTransform dimmerRect =
            dimmerObject.GetComponent<RectTransform>();

        StretchToParent(
            dimmerRect,
            0f
        );

        dimmerImage =
            dimmerObject.GetComponent<Image>();

        dimmerImage.color =
            new Color(
                0f,
                0f,
                0f,
                0f
            );

        /*
         * The invisible dimmer begins blocking raycasts immediately on death,
         * preventing board/ability input while the death VFX is playing.
         */
        dimmerImage.raycastTarget = true;

        GameObject particlesObject =
            CreateUiObject(
                "DeathParticleLayer",
                overlayRect,
                typeof(RectTransform)
            );

        particleLayer =
            particlesObject.GetComponent<RectTransform>();

        StretchToParent(
            particleLayer,
            0f
        );

        CreateGameOverPanel(tutorialFinish);
    }

    private void CreateGameOverPanel(System.Action tutorialFinish)
    {
        bool tutorial = tutorialFinish != null;
        float height = tutorial ? 304 : 556;
        var stage = GlobalMenuSkin.Root(overlayRect, "DefeatLayout", new Vector2(360,640));
        gameOverPanel = GameUi.Rect("GameOverPanel",stage,new Vector2(304,height),Vector2.zero);
        SettingsMenuArt.Frame(gameOverPanel,tutorial ? "Tutorial over" : "Game over",height).name = "GameOverTitle";
        gameOverPanel.gameObject.AddComponent<CanvasGroup>().interactable = false;

        if (tutorial)
        {
            var board = RunSession.Current.Board;
            var image = GameUi.Rect("HealingReward", gameOverPanel, Vector2.one * 58, Vector2.up * 51).gameObject.AddComponent<Image>();
            image.sprite = board.HealingBombSprite;
            image.preserveAspect = true;
            image.raycastTarget = false;
            if (image.sprite && board.GetSpecialBombSourceIcon(GemType.Amethyst) is Sprite gem)
            {
                var stone = GameUi.Rect("SourceAmethyst",image.transform,Vector2.zero,Vector2.zero).gameObject.AddComponent<Image>();
                stone.sprite = gem;
                stone.raycastTarget = false;
                CharacterSelectMenuController.RegisterSocket(image,stone,GemSpecialType.HealingBomb);
            }
            SettingsMenuArt.Body(gameOverPanel,"TutorialSummary","Healing Bomb unlocked!",136,40,24);
            SettingsMenuArt.Action(gameOverPanel,"TutorialContinue","Continue","Resume",230,()=>tutorialFinish());
        }
        else BuildDefeat();

        float canvasHeight = overlayRect.rect.height / Mathf.Max(.01f,stage.localScale.y);
        gameOverPanel.anchoredPosition = Vector2.up * Mathf.Ceil(canvasHeight * .5f + height * .5f + PanelTopClearance);
    }

    private void BuildDefeat()
    {
        var account = AccountProgression.Current;
        var reward = account.PreviewReward("Defeat");
        var run = RunSession.Current;
        var income = SettingsMenuArt.Body(gameOverPanel,"EarnedGold",run != null && !run.RewardFinalized ? "Save pending" : reward == null ? "No reward" :
            $"{reward.Total:N0} gold",72,36,32);
        income.color = new Color32(255,211,98,255);
        var score = run?.Resonance?.RunScore ?? 0;
        SettingsMenuArt.Body(gameOverPanel,"RunScore",$"Score {score:N0}    Wave {run?.Waves.CurrentWave}",106,25,23);
        SettingsMenuArt.Body(gameOverPanel,"FailureCause",playerActor.LastDamageSummary,132,44,20);
        SettingsMenuArt.Divider(gameOverPanel,179);
        var detail = reward == null ? "No completed waves" :
            $"Waves +{reward.progressGold}   Milestones +{reward.milestoneGold}\nNew best +{reward.bestGold}   First clear +{reward.firstClearGold}";
        SettingsMenuArt.Body(gameOverPanel,"RunReward",detail,190,48,20);
        string stock = $"{account.Owned(account.SelectedPotion)} {SupplyCatalog.Name(account.SelectedPotion)}  /  " +
                       $"{account.Owned(account.SelectedBomb)} {SupplyCatalog.Name(account.SelectedBomb)}";
        string replacement = reward?.supplyValue > 0
            ? $"Restocking would cost {reward.supplyValue} gold.\nNo charge taken."
            : "No supplies used";
        SettingsMenuArt.Body(gameOverPanel,"SupplyRecap",replacement+"\nIn stock  "+stock,240,64,20);
        SettingsMenuArt.Divider(gameOverPanel,307);

        var viewport = GameUi.Rect("BuildViewport",gameOverPanel,new Vector2(260,60),Vector2.down*69);
        viewport.gameObject.AddComponent<Image>().color = Color.clear;
        viewport.gameObject.AddComponent<RectMask2D>();
        var recap = GameUi.Label("BuildRecap",viewport,"Your build\n"+BuildNames(),new Vector2(252,60),Vector2.zero);
        recap.alignment = TextAlignmentOptions.Top;
        recap.rectTransform.anchorMin = recap.rectTransform.anchorMax = recap.rectTransform.pivot = new Vector2(.5f,1);
        recap.rectTransform.anchoredPosition = Vector2.zero;
        PixelTextFitter.ApplyNativeMenu(recap,20);
        var scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = recap.rectTransform;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        retryButton = SettingsMenuArt.Action(gameOverPanel,"RetryButton","Retry","Retry",382,RetryCurrentGame,false);
        retryButton.interactable = false;
        var build = SettingsMenuArt.Action(gameOverPanel,"ChangeBuild","Change build","Back",434,()=>LeaveDefeat(true),true);
        if (GlobalMenuSkin.Load("HomeActions/IconCharacters") is Sprite helmet)
            build.GetComponent<FramedActionContent>().SetTrimmedIcon(helmet);
        SettingsMenuArt.Action(gameOverPanel,"QuitToMenu","Return to menu","Back",486,()=>LeaveDefeat(false),true);
    }

    private void LeaveDefeat(bool changeBuild)
    {
        if (!IsRetryAvailable()) return;
        RunLaunchOptions.ChangeBuild = changeBuild;
        RestoreGameplayTime();
        if (RunSession.Current == null) SceneManager.LoadScene("MainMenu");
        else if (!RunSession.Current.ExitTo("MainMenu"))
        {
            RunLaunchOptions.ChangeBuild = false;
            ShowSaveFailure();
            FreezeGameplay();
        }
    }

    private void ShowSaveFailure()
    {
        var label = gameOverPanel.Find("EarnedGold").GetComponent<TMP_Text>();
        label.text = "Save failed. Try again.";
    }

    private string BuildNames()
    {
        var names=new List<string>();
        var runtime=RunUpgradeRuntime.Current;
        if(runtime!=null && runtime.Catalog!=null)
            foreach(var card in runtime.Catalog.Upgrades)
                {
                    int count = runtime.GetStackCount(card);
                    if (count > 0) names.Add(count == 1 ? card.DisplayTitle : $"{card.DisplayTitle} x{count}");
                }
        return names.Count>0 ? string.Join(", ",names) : "No cards selected";
    }

    private Rect GetPlayerBoundsInOverlay(
        Image playerImage)
    {
        if (playerImage == null ||
            overlayRect == null)
        {
            return Rect.MinMaxRect(
                -18f,
                -24f,
                18f,
                24f
            );
        }

        Vector3[] worldCorners =
            new Vector3[4];

        playerImage.rectTransform.GetWorldCorners(
            worldCorners
        );

        Vector3 firstLocal =
            overlayRect.InverseTransformPoint(
                worldCorners[0]
            );

        float minimumX = firstLocal.x;
        float maximumX = firstLocal.x;
        float minimumY = firstLocal.y;
        float maximumY = firstLocal.y;

        for (int index = 1;
             index < worldCorners.Length;
             index++)
        {
            Vector3 local =
                overlayRect.InverseTransformPoint(
                    worldCorners[index]
                );

            minimumX =
                Mathf.Min(
                    minimumX,
                    local.x
                );

            maximumX =
                Mathf.Max(
                    maximumX,
                    local.x
                );

            minimumY =
                Mathf.Min(
                    minimumY,
                    local.y
                );

            maximumY =
                Mathf.Max(
                    maximumY,
                    local.y
                );
        }

        return Rect.MinMaxRect(
            minimumX,
            minimumY,
            maximumX,
            maximumY
        );
    }

    private void SpawnBurstParticles(
        Rect playerBounds)
    {
        if (particleLayer == null)
        {
            return;
        }

        ClearBurstParticles();

        Vector2 center =
            playerBounds.center;

        for (int index = 0;
             index < BurstParticleCount;
             index++)
        {
            GameObject particleObject =
                CreateUiObject(
                    $"PlayerDeathPixel_{index:00}",
                    particleLayer,
                    typeof(RectTransform),
                    typeof(CanvasRenderer),
                    typeof(Image)
                );

            RectTransform rect =
                particleObject.GetComponent<RectTransform>();

            rect.anchorMin =
                new Vector2(0.5f, 0.5f);
            rect.anchorMax =
                new Vector2(0.5f, 0.5f);
            rect.pivot =
                new Vector2(0.5f, 0.5f);

            float particleSize =
                Random.Range(0, 3) switch
                {
                    0 => 3f,
                    1 => 4f,
                    _ => 5f
                };

            rect.sizeDelta =
                Vector2.one * particleSize;

            Vector2 spawnPosition =
                new Vector2(
                    Random.Range(
                        playerBounds.xMin,
                        playerBounds.xMax
                    ),
                    Random.Range(
                        playerBounds.yMin,
                        playerBounds.yMax
                    )
                );

            rect.anchoredPosition =
                RoundVector(
                    spawnPosition
                );

            Image image =
                particleObject.GetComponent<Image>();

            image.color = Color.white;
            image.raycastTarget = false;

            Vector2 direction =
                spawnPosition - center;

            if (direction.sqrMagnitude < 0.01f)
            {
                direction =
                    Random.insideUnitCircle;
            }

            direction =
                (direction.normalized +
                 Random.insideUnitCircle * 0.35f)
                .normalized;

            if (direction.sqrMagnitude < 0.01f)
            {
                direction = Vector2.up;
            }

            float speed =
                Random.Range(
                    ParticleMinimumSpeed,
                    ParticleMaximumSpeed
                );

            activeParticles.Add(
                new BurstParticle
                {
                    Rect = rect,
                    Image = image,
                    Velocity = direction * speed,
                    Lifetime = Random.Range(
                        ParticleMinimumLifetime,
                        ParticleMaximumLifetime
                    ),
                    Age = 0f
                }
            );
        }
    }

    private IEnumerator AnimateBurstParticles()
    {
        while (activeParticles.Count > 0)
        {
            float deltaTime =
                Time.unscaledDeltaTime;

            for (int index =
                     activeParticles.Count - 1;
                 index >= 0;
                 index--)
            {
                BurstParticle particle =
                    activeParticles[index];

                if (particle == null ||
                    particle.Rect == null ||
                    particle.Image == null)
                {
                    activeParticles.RemoveAt(index);
                    continue;
                }

                particle.Age += deltaTime;

                if (particle.Age >=
                    particle.Lifetime)
                {
                    Destroy(
                        particle.Rect.gameObject
                    );

                    activeParticles.RemoveAt(index);
                    continue;
                }

                particle.Velocity +=
                    Vector2.down *
                    ParticleGravity *
                    deltaTime;

                Vector2 position =
                    particle.Rect.anchoredPosition +
                    particle.Velocity *
                    deltaTime;

                particle.Rect.anchoredPosition =
                    RoundVector(
                        position
                    );

                float normalizedAge =
                    Mathf.Clamp01(
                        particle.Age /
                        particle.Lifetime
                    );

                float alpha =
                    normalizedAge < 0.40f
                        ? 1f
                        : 1f -
                          Mathf.InverseLerp(
                              0.40f,
                              1f,
                              normalizedAge
                          );

                Color color =
                    particle.Image.color;

                color.a = alpha;
                particle.Image.color = color;
            }

            yield return null;
        }

        particleCoroutine = null;
    }

    private IEnumerator AnimateDimmerAndMenu()
    {
        if (dimmerImage == null ||
            gameOverPanel == null)
        {
            yield break;
        }

        float startY =
            PresentationPreferences.ReducedMotion ? 0 : gameOverPanel.anchoredPosition.y;

        float elapsed = 0f;
        float duration =
            Mathf.Max(
                DimDuration,
                MenuDropDuration
            );

        while (elapsed < duration)
        {
            elapsed +=
                Time.unscaledDeltaTime;

            float dimProgress =
                Mathf.Clamp01(
                    elapsed /
                    DimDuration
                );

            float dimEase =
                dimProgress *
                dimProgress *
                (3f - 2f * dimProgress);

            dimmerImage.color =
                new Color(
                    0f,
                    0f,
                    0f,
                    DimTargetAlpha *
                    dimEase
                );

            float menuProgress =
                Mathf.Clamp01(
                    elapsed /
                    MenuDropDuration
                );

            float menuEase =
                EaseOutBack(
                    menuProgress
                );

            float y =
                Mathf.LerpUnclamped(
                    startY,
                    0f,
                    menuEase
                );

            gameOverPanel.anchoredPosition =
                new Vector2(
                    0f,
                    Mathf.Round(y)
                );

            yield return null;
        }

        dimmerImage.color =
            new Color(
                0f,
                0f,
                0f,
                DimTargetAlpha
            );

        gameOverPanel.anchoredPosition =
            Vector2.zero;
        gameOverPanel.GetComponent<CanvasGroup>().interactable = true;
    }

    private void HidePlayerAffinityGem()
    {
        if (playerPanel == null || hiddenAffinityGem != null)
        {
            return;
        }

        Transform affinityGem =
            playerPanel.transform.Find(
                AffinityGemName
            );

        if (affinityGem != null)
        {
            hiddenAffinityGem = affinityGem.gameObject;
            affinityWasActive = hiddenAffinityGem.activeSelf;
            hiddenAffinityGem.SetActive(false);
        }
    }

    private bool IsRetryAvailable()
    {
        return isActiveAndEnabled && sequenceStarted && !retryRequested &&
               playerActor != null && playerActor.IsDefeated &&
               retryButton != null && retryButton.interactable;
    }

    private void RetryCurrentGame()
    {
        if (!IsRetryAvailable()) return;

        Scene activeScene = SceneManager.GetActiveScene();
        if (!activeScene.IsValid() ||
            string.IsNullOrWhiteSpace(activeScene.name) ||
            !Application.CanStreamedLevelBeLoaded(activeScene.name))
        {
            // Keep the death freeze and retry button usable on a failed
            // preflight; never unlock the old board before a valid retry.
            Debug.LogError(
                "Cannot retry because the active scene is invalid or unavailable.",
                this
            );
            return;
        }

        retryRequested = true;
        retryButton.interactable = false;
        try
        {
            RestoreGameplayTime();
            if(RunSession.Current!=null)
            {
                if(!RunSession.Current.ExitTo(activeScene.name))
                {
                    retryRequested=false;
                    FreezeGameplay();
                    retryButton.interactable=true;
                    ShowSaveFailure();
                }
            }
            else SceneManager.LoadScene(activeScene.name, LoadSceneMode.Single);
        }
        catch (System.Exception exception)
        {
            retryRequested = false;
            FreezeGameplay();
            if (retryButton != null) retryButton.interactable = true;
            Debug.LogException(exception, this);
        }
    }

    private static float EaseOutBack(
        float progress)
    {
        progress =
            Mathf.Clamp01(progress);

        const float overshoot = 1.70158f;
        const float overshootPlusOne =
            overshoot + 1f;

        float shifted =
            progress - 1f;

        return 1f +
               overshootPlusOne *
               shifted *
               shifted *
               shifted +
               overshoot *
               shifted *
               shifted;
    }

    private GameObject CreateUiObject(
        string objectName,
        Transform parent,
        params System.Type[] componentTypes)
    {
        GameObject uiObject =
            new GameObject(
                objectName,
                componentTypes
            );

        uiObject.layer =
            rootCanvas != null
                ? rootCanvas.gameObject.layer
                : gameObject.layer;

        uiObject.transform.SetParent(
            parent,
            false
        );

        return uiObject;
    }

    private static void StretchToParent(
        RectTransform rect,
        float inset)
    {
        if (rect == null)
        {
            return;
        }

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot =
            new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.offsetMin =
            new Vector2(inset, inset);
        rect.offsetMax =
            new Vector2(-inset, -inset);
        rect.localScale = Vector3.one;
    }

    private static Vector2 RoundVector(
        Vector2 value)
    {
        return new Vector2(
            Mathf.Round(value.x),
            Mathf.Round(value.y)
        );
    }

    private void ClearBurstParticles()
    {
        for (int index =
                 activeParticles.Count - 1;
             index >= 0;
             index--)
        {
            BurstParticle particle =
                activeParticles[index];

            if (particle != null &&
                particle.Rect != null)
            {
                DestroyGeneratedObject(particle.Rect.gameObject);
            }
        }

        activeParticles.Clear();
    }

    private void OnDestroy()
    {
        Unsubscribe();
        CleanupGameOver();
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public partial class BoardController : MonoBehaviour
{
    // Optional observers follow the existing animation. Timing is seconds,
    // including the per-gem delay; observers never own motion or resolution.
    public event System.Action<Gem, float, float, bool> GemMotionPresented;
    [Header("Board Size")]
    [SerializeField, Min(1)]
    private int width = 7;

    [SerializeField, Min(1)]
    private int height = 8;

    [Header("Gem Layout")]
    [SerializeField, Min(0.1f)]
    private float cellSize = 1f;

    [SerializeField, Range(0.1f, 1f)]
    private float gemScale = 0.86f;

    /*
     * These properties allow other scripts, such as
     * BoardVisuals and BoardLayoutController, to read
     * the total board size without directly accessing
     * the private width, height, and cellSize fields.
     */
    public float LocalBoardWidth =>
        width * cellSize;

    public float LocalBoardHeight =>
        height * cellSize;

    public int Width =>
    width;

    public int Height =>
        height;

    public float CellSize =>
        cellSize;

    public Vector3 GetCellLocalPosition(
        int column,
        int row)
    {
        return GetLocalPosition(
            column,
            row
        );
    }

    [Header("Gem Assets")]
    [SerializeField]
    private Gem gemPrefab;

    [SerializeField]
    private Sprite[] gemSprites = new Sprite[6];

    [Header("Input")]
    [SerializeField, Min(1f)]
    private float swipeMinDistance = 40f;

    [Header("Swap Animation")]
    [SerializeField, Min(0.01f)]
    private float swapDuration = 0.15f;

    [SerializeField, Min(0f)]
    private float invalidSwapPause = 0.08f;

    [Header("Board Entrance")]
    [SerializeField, Min(0f)]
    private float initialDropExtraRows = 2f;

    [SerializeField, Min(0.01f)]
    private float initialDropDuration = 0.6f;

    [SerializeField, Min(0f)]
    private float initialRowStagger = 0.025f;

    [SerializeField, Min(0f)]
    private float initialColumnStagger = 0.015f;

    [Header("Match Animation")]
    [SerializeField, Min(0.01f)]
    private float matchFlashDuration =
        0.05f;

    [SerializeField, Min(0f)]
    private float matchWhiteHoldDuration =
        0.03f;

    [SerializeField, Min(0f)]
    private float matchPostBurstDelay =
        0.04f;

    [SerializeField, Range(1f, 1.15f)]
    private float matchBurstScale =
        1.04f;

    [SerializeField, Min(0f)]
    private float cascadePause =
        0.06f;

    [Header("Color Crystal")]
    [SerializeField, Min(0f)]
    [Tooltip(
        "Delay between each gem or converted bomb " +
        "activated by a color crystal."
    )]
    private float crystalActivationStagger =
        0.10f;

    [SerializeField, Min(0f)]
    [Tooltip(
        "Brief pause after a crystal swap creates an " +
        "earned special gem, allowing it to appear before " +
        "the crystal interaction begins."
    )]
    private float crystalSwapSpecialRevealPause =
        0.10f;

    [Header("Falling Animation")]
    [SerializeField, Min(0.01f)]
    private float fallDurationPerCell = 0.075f;

    [SerializeField, Min(0.01f)]
    private float minimumFallDuration = 0.14f;

    [SerializeField, Min(0.01f)]
    private float maximumFallDuration = 0.45f;

    [Header("Reshuffle")]
    [SerializeField, Min(0f)]
    private float reshufflePause = 0.25f;

    [SerializeField, Min(0.01f)]
    private float reshuffleDuration = 0.45f;

    [SerializeField, Min(0f)]
    private float reshuffleStagger = 0.04f;

    [SerializeField, Min(1)]
    private int maximumReshuffleAttempts = 250;

    private Gem[,] gems;
    private Gem selectedGem;

    private Gem pointerStartGem;
    private Vector2 pointerStartPosition;

    private bool isBusy;

    private class GemMove
    {
        public Gem Gem;
        public Vector3 StartPosition;
        public Vector3 TargetPosition;
        public float Delay;
        public float Duration;

        /*
         * Only true gravity/refill moves receive the landing overshoot.
         * Entrance and reshuffle animations keep their existing motion.
         */
        public bool UseGravityMotion;
        public Vector3 RestingScale;
    }

    private class ClearVisual
    {
        public Gem Gem;

        public SpriteRenderer
            SpriteRenderer;

        public Vector3 StartScale;
    }

    private void Start()
    {
        if (restoreInsteadOfGenerate) return;
        if (!ValidateGemAssets())
        {
            enabled = false;
            return;
        }

        StartCoroutine(InitializeBoard());
    }

    private bool ValidateGemAssets()
    {
        int requiredSpriteCount =
            System.Enum.GetValues(typeof(GemType)).Length;

        if (gemPrefab == null)
        {
            Debug.LogError(
                "BoardController requires a Gem prefab.",
                this
            );

            return false;
        }

        if (gemSprites == null ||
            gemSprites.Length != requiredSpriteCount)
        {
            Debug.LogError(
                $"Gem Sprites must contain exactly " +
                $"{requiredSpriteCount} sprites.",
                this
            );

            return false;
        }

        for (int index = 0;
             index < gemSprites.Length;
             index++)
        {
            if (gemSprites[index] != null)
            {
                continue;
            }

            Debug.LogError(
                $"Gem sprite element {index} is empty.",
                this
            );

            return false;
        }

        return true;
    }

    private IEnumerator InitializeBoard()
    {
        isBusy = true;

        List<GemMove> entranceMoves =
            GenerateStartingBoard();

        yield return AnimateGemMoves(entranceMoves);

        if (!HasAvailableMove())
        {
            yield return ReshuffleBoard();
        }

        isBusy = false;

        Debug.Log("Board entrance complete.");
    }

    private List<GemMove> GenerateStartingBoard()
    {
        gems = new Gem[width, height];

        List<GemMove> entranceMoves =
            new List<GemMove>();

        float dropDistance =
            (height + initialDropExtraRows) *
            cellSize;

        for (int row = 0;
             row < height;
             row++)
        {
            for (int column = 0;
                 column < width;
                 column++)
            {
                GemType gemType =
                    GetStartingGemType(
                        column,
                        row
                    );

                Vector3 targetPosition =
                    GetLocalPosition(
                        column,
                        row
                    );

                Vector3 startingPosition =
                    targetPosition +
                    Vector3.up * dropDistance;

                Gem gem = CreateGem(
                    column,
                    row,
                    gemType,
                    startingPosition
                );

                entranceMoves.Add(
                    new GemMove
                    {
                        Gem = gem,

                        StartPosition =
                            startingPosition,

                        TargetPosition =
                            targetPosition,

                        Delay =
                            row * initialRowStagger +
                            column * initialColumnStagger,

                        Duration =
                            initialDropDuration
                    }
                );
            }
        }

        return entranceMoves;
    }

    private Gem CreateGem(
        int column,
        int row,
        GemType gemType,
        Vector3 localPosition)
    {
        Gem gem = Instantiate(
            gemPrefab,
            transform
        );

        gem.gameObject.layer =
            LayerMask.NameToLayer("Default");

        gem.transform.localPosition =
            localPosition;

        SpriteRenderer spriteRenderer;

        if (!gem.TryGetComponent(out spriteRenderer))
        {
            spriteRenderer =
                gem.gameObject.AddComponent<SpriteRenderer>();
        }

        spriteRenderer.sortingLayerName =
            "Gems";

        spriteRenderer.sortingOrder = 0;

        /*
         * This causes the gem to render only while it is
         * inside the SpriteMask created for the board.
         */
        spriteRenderer.maskInteraction =
            SpriteMaskInteraction.VisibleInsideMask;

        BoxCollider2D boxCollider;

        if (!gem.TryGetComponent(out boxCollider))
        {
            boxCollider =
                gem.gameObject.AddComponent<BoxCollider2D>();
        }

        boxCollider.enabled = true;
        boxCollider.isTrigger = false;
        boxCollider.offset = Vector2.zero;
        boxCollider.size = Vector2.one;

        gem.Initialize(
            this,
            column,
            row,
            gemType,
            gemSprites[(int)gemType],
            gemScale
        );

        gems[column, row] = gem;
        gem.BoardIdentity = ++nextGemIdentity;

        return gem;
    }

    private Vector3 GetLocalPosition(
        int column,
        int row)
    {
        float startX =
            -(width - 1) *
            cellSize *
            0.5f;

        float startY =
            -(height - 1) *
            cellSize *
            0.5f;

        return new Vector3(
            startX + column * cellSize,
            startY + row * cellSize,
            0f
        );
    }

    internal System.Func<int, int, GemType> OpeningGem { get; set; }
    internal System.Func<int, int, GemType> RefillGem { get; set; }
    internal System.Func<Gem, Gem, bool> AllowManualSwap { get; set; }
    internal float GestureThreshold { get; set; } = float.PositiveInfinity;
    private float SwipeDistance => Mathf.Min(swipeMinDistance, GestureThreshold);

    private GemType GetStartingGemType(
        int column,
        int row)
    {
        if (OpeningGem != null) return OpeningGem(column, row);
        List<GemType> allowedTypes =
            new List<GemType>();

        for (int typeIndex = 0;
             typeIndex < gemSprites.Length;
             typeIndex++)
        {
            GemType candidateType =
                (GemType)typeIndex;

            bool horizontalMatch =
                column >= 2 &&
                gems[column - 1, row].Type ==
                candidateType &&
                gems[column - 2, row].Type ==
                candidateType;

            bool verticalMatch =
                row >= 2 &&
                gems[column, row - 1].Type ==
                candidateType &&
                gems[column, row - 2].Type ==
                candidateType;

            if (!horizontalMatch &&
                !verticalMatch)
            {
                allowedTypes.Add(
                    candidateType
                );
            }
        }

        int randomIndex =
            BoardRandomRange(
                0,
                allowedTypes.Count
            );

        return allowedTypes[randomIndex];
    }

    private GemType GetRandomGemType()
    {
        int typeIndex =
            BoardRandomRange(
                0,
                gemSprites.Length
            );

        return (GemType)typeIndex;
    }

    public void BeginPointer(
        Gem gem,
        Vector2 screenPosition)
    {
        if (Time.timeScale <= 0 || IsExternalInputBlocked ||
            isBusy ||
            HasPendingBoardMutation ||
            gem == null ||
            IsGemPinned(gem))
        {
            return;
        }

        NotifyBoardActivity();

        ClearPointerFeedback();
        pointerStartGem = gem;
        gem.SetPointerPressed(true);
        BoardFeelMetrics.Mark(this, BoardFeelPhase.PointerAcknowledged);
        pointerStartPosition =
            screenPosition;
    }

    public void EndPointer(
        Gem gem,
        Vector2 screenPosition)
    {
        ClearPointerFeedback();
        if (IsExternalInputBlocked ||
            isBusy ||
            HasPendingBoardMutation ||
            gem == null ||
            IsGemPinned(gem) ||
            pointerStartGem != gem)
        {
            pointerStartGem = null;
            return;
        }

        Vector2 pointerDelta =
            screenPosition -
            pointerStartPosition;

        pointerStartGem = null;

        if (pointerDelta.magnitude >=
            SwipeDistance)
        {
            if (StageUnpreviewedSwipe(gem,pointerDelta)) return;
            TrySwapFromSwipe(
                gem,
                pointerDelta
            );
        }
        else
        {
            SelectGem(gem);
        }
    }

    private void ClearPointerFeedback()
    {
        if (pointerStartGem != null) pointerStartGem.SetPointerPressed(false);
    }

    public void SelectGem(Gem gem)
    {
        if (IsExternalInputBlocked ||
            isBusy ||
            HasPendingBoardMutation ||
            gem == null ||
            IsGemPinned(gem))
        {
            return;
        }

        if (selectedGem == gem)
        {
            ClearSelection();
            return;
        }

        if (selectedGem == null)
        {
            selectedGem = gem;
            selectedGem.SetSelected(true);
            return;
        }

        if (AreAdjacent(
            selectedGem,
            gem))
        {
            if (PreviewSelectedSwap(selectedGem,gem)) return;
            Gem firstGem =
                selectedGem;

            ClearSelection();

            StartCoroutine(
                TrySwap(
                    firstGem,
                    gem
                )
            );

            return;
        }

        selectedGem.SetSelected(false);

        selectedGem = gem;
        ClearManualSwapPreview();
        selectedGem.SetSelected(true);
    }

    private void TrySwapFromSwipe(
        Gem startingGem,
        Vector2 swipeDelta)
    {
        if (IsExternalInputBlocked ||
            startingGem == null ||
            IsGemPinned(startingGem))
        {
            return;
        }

        int columnDirection = 0;
        int rowDirection = 0;

        if (Mathf.Abs(swipeDelta.x) >
            Mathf.Abs(swipeDelta.y))
        {
            columnDirection =
                swipeDelta.x > 0f
                    ? 1
                    : -1;
        }
        else
        {
            rowDirection =
                swipeDelta.y > 0f
                    ? 1
                    : -1;
        }

        int targetColumn =
            startingGem.Column +
            columnDirection;

        int targetRow =
            startingGem.Row +
            rowDirection;

        Gem targetGem =
            GetGem(
                targetColumn,
                targetRow
            );

        if (targetGem == null ||
            IsGemPinned(targetGem))
        {
            return;
        }

        ClearSelection();

        StartCoroutine(
            TrySwap(
                startingGem,
                targetGem
            )
        );
    }

    private IEnumerator TrySwap(
        Gem first,
        Gem second)
    {
        if (IsBusy || IsExternalInputBlocked || Time.timeScale <= 0 ||
            first == null ||
            second == null ||
            GetGem(first.Column, first.Row) != first || GetGem(second.Column, second.Row) != second ||
            Mathf.Abs(first.Column - second.Column) + Mathf.Abs(first.Row - second.Row) != 1 ||
            IsGemPinned(first) ||
            IsGemPinned(second))
        {
            pointerStartGem = null;
            ClearManualSwapPreview();
            yield break;
        }

        if (AllowManualSwap != null && !AllowManualSwap(first, second)) yield break;
        if(BeforePlayerSwap!=null && !BeforePlayerSwap(first,second)) yield break;

        var plan = PreviewManualSwap(first,second);
        if(plan==null) yield break;
        Gem third=plan.IsExtended?plan.Gems[2]:null;
        Gem interactionSecond=third!=null?third:second;
        ClearManualSwapPreview();

        isBusy = true;
        pointerStartGem = null;

        PresentFeedback(BoardFeedbackKind.Swap);
        BoardFeelMetrics.Mark(this, BoardFeelPhase.SwapStarted);
        yield return AnimateManualSwap(first,second,third);
        BoardFeelMetrics.Mark(this, BoardFeelPhase.SwapArrived);

        /*
         * Existing crystal + crystal swaps still immediately
         * use the full-board double-crystal interaction.
         */
        if (IsDoubleColorCrystalSwap(
                first,
                interactionSecond))
        {
            NotifyValidPlayerMoveAccepted(first, interactionSecond);
            yield return
                ResolveDoubleColorCrystalActivation(
                    first,
                    interactionSecond
                );

            isBusy = false;
            NotifyValidPlayerMoveCompleted();
            yield break;
        }

        Gem crystalGem;
        Gem crystalTargetGem;

        GemSpecialType createdSpecialType;

        bool createdSpecial =
            TryCreateEarnedSpecialBeforeCrystalActivation(
                first,
                interactionSecond,
                out crystalGem,
                out crystalTargetGem,
                out createdSpecialType,
                out int creationGroupSize
            );

        if (createdSpecial)
        {
            NotifyValidPlayerMoveAccepted(first, interactionSecond, newlyFormed: true);
            RunCardEffects.Live?.Created(crystalTargetGem, creationGroupSize >= 5, completedValidPlayerMoves + 1);
            EmitProgression(0, false, ResonanceMastery.DeliberateMatch);
            /*
             * A straight five, L, or T creates a new crystal.
             * Materialize it before beginning the resulting
             * crystal + crystal interaction.
             */
            if (createdSpecialType ==
                GemSpecialType.ColorCrystal)
            {
                yield return
                    crystalTargetGem
                        .PlayColorCrystalMaterialization();
                PresentFeedback(BoardFeedbackKind.SpecialCreated);

                yield return
                    ResolveDoubleColorCrystalActivation(
                        crystalGem,
                        crystalTargetGem
                    );

                isBusy = false;
                NotifyValidPlayerMoveCompleted();
                yield break;
            }

            /*
             * Row and column bombs use the existing brief reveal
             * pause before their crystal interaction starts.
             */
            yield return null;

            if (crystalSwapSpecialRevealPause > 0f)
            {
                yield return new WaitForSeconds(
                    crystalSwapSpecialRevealPause
                );
            }
            crystalTargetGem.PlayCreationFeedback();
            PresentFeedback(BoardFeedbackKind.SpecialCreated);

            /*
             * The target gem is now marked as its earned row or
             * column bomb. The normal crystal-clear setup below
             * will select the corresponding bomb interaction.
             */
        }

        HashSet<Gem> crystalClearSet;

        GemType crystalTargetType;

        GemSpecialType crystalTargetSpecialType;

        bool activatedColorCrystal =
            TryBuildColorCrystalClearSet(
                first,
                interactionSecond,
                out crystalClearSet,
                out crystalTargetType,
                out crystalTargetSpecialType
            );

        if (activatedColorCrystal)
        {
            if (!createdSpecial) NotifyValidPlayerMoveAccepted(first, interactionSecond);
            yield return ResolveColorCrystalActivation(
                crystalClearSet,
                crystalTargetType,
                crystalTargetSpecialType
            );

            isBusy = false;
            NotifyValidPlayerMoveCompleted();
            yield break;
        }

        if (IsSpecialPairSwap(first, interactionSecond))
        {
            NotifyValidPlayerMoveAccepted(first, interactionSecond);
            yield return ResolveSpecialPairActivation(first, interactionSecond);
            isBusy = false;
            NotifyValidPlayerMoveCompleted();
            yield break;
        }

        /*
         * No special interaction occurred. Resolve an ordinary
         * swap using the existing match and cascade logic.
         */
        HashSet<Gem> matches =
            FindMatchesFrom(
                first,
                interactionSecond
            );
        if(third!=null) AddMatchesAt(second,matches);

        bool completedValidPlayerMove =
            false;

        if (matches.Count == 0)
        {
            PresentFeedback(BoardFeedbackKind.InvalidSwap);
            float responsiveInvalidPause =
                GetResponsiveInvalidSwapPause();

            if (responsiveInvalidPause > 0f)
            {
                yield return new WaitForSeconds(
                    responsiveInvalidPause
                );
            }

            yield return AnimateManualSwap(first,second,third,true);

            Debug.Log(
                "No match created. Swap reversed."
            );
        }
        else
        {
            NotifyValidPlayerMoveAccepted(first, interactionSecond);
            yield return ResolveCascades(
                matches,
                first,
                interactionSecond
            );

            completedValidPlayerMove = true;
        }

        isBusy = false;

        if (completedValidPlayerMove)
        {
            NotifyValidPlayerMoveCompleted();
        }
    }

    private IEnumerator ResolveCascades(HashSet<Gem> matches, Gem preferredGem, Gem fallbackGem)
    {
        return ResolveCascadesWithActivations(matches, preferredGem, fallbackGem, null);
    }

    private IEnumerator ResolveCascadesWithActivations(
        HashSet<Gem> matches,
        Gem preferredGem,
        Gem fallbackGem,
        HashSet<Gem> activationSeeds)
    {
        int cascadeNumber = 1;

        while (matches.Count > 0 || activationSeeds?.Count > 0)
        {
            Debug.Log(
                $"Cascade {cascadeNumber}: " +
                $"clearing {matches.Count} gems."
            );

            int cascadeDepth =
                cascadeNumber - 1;

            List<SpecialGemCreationRequest>
                specialGemCreationRequests =
                    resolvingUnrewardedEnvironment ? null : BuildSpecialGemCreationRequests(
                        matches,
                        preferredGem,
                        fallbackGem
                    );

            List<BombTriggeredCrystalRequest>
                triggeredCrystalRequests = new List<BombTriggeredCrystalRequest>();

            var seeds = new HashSet<Gem>(matches);
            if (activationSeeds != null) seeds.UnionWith(activationSeeds);
            activationSeeds = null;
            HashSet<Gem> expandedClearSet =
                resolvingUnrewardedEnvironment ? seeds : BuildBombExpandedClearSet(
                    seeds,
                    true,
                    out triggeredCrystalRequests
                );

            if (!resolvingUnrewardedEnvironment) ReportMatchesToCombat(
                matches,
                cascadeDepth,
                specialGemCreationRequests,
                cascadeNumber == 1 && preferredGem != null && fallbackGem != null
            );

            if (!resolvingUnrewardedEnvironment) ReportBombClearsToCombat(
                matches,
                expandedClearSet,
                cascadeDepth
            );

            GemMatchVFXContext[] matchImpacts = BuildMatchVFXContexts(
                matches,
                cascadeDepth,
                specialGemCreationRequests
            );

            yield return ClearMatchesWithOrderedBursts(
                expandedClearSet,
                specialGemCreationRequests,
                !resolvingUnrewardedEnvironment, null, null,
                matchImpacts, !resolvingUnrewardedEnvironment
            );

            /*
             * Crystals crossed by the explosion remain protected.
             * They charge while the board refills, then activate
             * against the newly populated board.
             */
            yield return
                ResolveBombTriggeredCrystalRequests(
                    triggeredCrystalRequests
                );

            /*
             * Start gravity immediately after the clear. The old cascadePause
             * ran both before and after every refill, creating a noticeable
             * dead beat. Candy-style cascades feel better when the empty space
             * is answered by motion right away.
             */
            yield return
                CollapseAndRefillBoard();

            /*
             * Settle-first rule: AnimateGemMoves includes every landing
             * rebound, then this tiny pause lets the finished board register
             * visually before scanning for the next cascade.
             */
            float settlePause =
                GetPostFallSettlePause();

            if (settlePause > 0f)
            {
                yield return new WaitForSeconds(
                    settlePause
                );
            }

            matches = FindAllMatches();

            preferredGem = null;
            fallbackGem = null;

            cascadeNumber++;
        }

        if (!HasAvailableMove())
        {
            yield return ReshuffleBoard();
        }

        Debug.Log("Board settled.");
    }

    private IEnumerator ClearMatches(
        HashSet<Gem> matches,
        List<SpecialGemCreationRequest>
            specialGemCreationRequests,
        bool activateSpecials = false)
    {
        return ClearMatchesWithBurstTargets(matches, specialGemCreationRequests, activateSpecials, null);
    }

    private IEnumerator ClearMatchesWithBurstTargets(
        HashSet<Gem> matches,
        List<SpecialGemCreationRequest> specialGemCreationRequests,
        bool activateSpecials,
        HashSet<Gem> genericBurstTargets)
    {
        return ClearMatchesWithOrderedBursts(matches, specialGemCreationRequests,
            activateSpecials, genericBurstTargets, null);
    }

    private IEnumerator ClearMatchesWithOrderedBursts(
        HashSet<Gem> matches,
        List<SpecialGemCreationRequest> specialGemCreationRequests,
        bool activateSpecials,
        HashSet<Gem> genericBurstTargets,
        IReadOnlyList<Gem> primaryBurstOrder,
        GemMatchVFXContext[] matchImpacts = null,
        bool rewardableMatch = false,
        BoardFeedbackKind? impactKind = null,
        bool immediateImpact = false,
        bool waitForBurst = true)
    {
        List<ClearVisual> visuals =
            new List<ClearVisual>();

        Dictionary<Gem, GemSpecialType>
            specialGemsToCreate =
                new Dictionary<
                    Gem,
                    GemSpecialType
                >();

        if (specialGemCreationRequests != null)
        {
            foreach (
                SpecialGemCreationRequest request
                in specialGemCreationRequests)
            {
                if (!request.IsValid ||
                    !matches.Contains(
                        request.GemToPreserve
                    ))
                {
                    continue;
                }

                specialGemsToCreate[
                    request.GemToPreserve
                ] = request.SpecialType;
                SpecialGemForming?.Invoke(request.GemToPreserve);
            }
        }

        var preserved = new HashSet<Gem>(specialGemsToCreate.Keys);
        ClearVinesForDestruction(matches, preserved);
        ResolveAquaticDestruction(matches, preserved);
        TileBurstVFXContext[] tileBursts = activateSpecials
            ? BuildTileBurstContexts(matches, specialGemsToCreate, genericBurstTargets)
            : null;

        foreach (Gem gem in matches)
        {
            if (gem == null)
            {
                continue;
            }

            if (specialGemsToCreate.ContainsKey(
                    gem))
            {
                continue;
            }

            int column =
                gem.Column;

            int row =
                gem.Row;

            if (GetGem(column, row) ==
                gem)
            {
                gems[column, row] =
                    null;
            }

            BoxCollider2D collider =
                gem.GetComponent<
                    BoxCollider2D
                >();

            if (collider != null)
            {
                collider.enabled =
                    false;
            }

            SpriteRenderer spriteRenderer =
                gem.GetComponent<
                    SpriteRenderer
                >();

            RunCardEffects.Live?.ForgetBomb(gem.BoardIdentity);
            gem.CancelCreationFeedback();
            gem.SetFlashAmount(0f);

            if (spriteRenderer != null)
            {
                spriteRenderer.enabled =
                    true;
            }

            visuals.Add(
                new ClearVisual
                {
                    Gem =
                        gem,

                    SpriteRenderer =
                        spriteRenderer,

                    StartScale =
                        gem.transform.localScale
                }
            );
        }

        /*
         * Quickly turn each matched gem into a white
         * silhouette while applying a very small pop.
         */
        float elapsedTime = 0f;

        while (!immediateImpact && elapsedTime <
               matchFlashDuration)
        {
            float progress =
                Mathf.Clamp01(
                    elapsedTime /
                    matchFlashDuration
                );

            float easedProgress =
                SmoothStep(progress);

            foreach (
                ClearVisual visual
                in visuals)
            {
                if (visual.Gem == null)
                {
                    continue;
                }

                visual.Gem.SetFlashAmount(
                    easedProgress
                );

                visual.Gem.transform.localScale =
                    Vector3.Lerp(
                        visual.StartScale,
                        visual.StartScale *
                        matchBurstScale,
                        easedProgress
                    );
            }

            elapsedTime +=
                Time.deltaTime;

            yield return null;
        }

        /*
         * Force the exact peak state in case the final
         * animation frame did not land on progress 1.
         */
        foreach (
            ClearVisual visual
            in visuals)
        {
            if (visual.Gem == null)
            {
                continue;
            }

            visual.Gem.SetFlashAmount(
                1f
            );

            visual.Gem.transform.localScale =
                visual.StartScale *
                matchBurstScale;
        }

        if (!immediateImpact && matchWhiteHoldDuration > 0f)
        {
            yield return new WaitForSeconds(
                matchWhiteHoldDuration
            );
        }

        /*
         * The gem does not shrink or fade. Its white
         * silhouette disappears instantly, making the
         * particle burst read as a shattering impact.
         */
        if (primaryBurstOrder != null && primaryBurstOrder.Count > 0)
            yield return PresentOrderedShatter(visuals, primaryBurstOrder, tileBursts);
        else
            foreach (ClearVisual visual in visuals) HideShatteredGem(visual.Gem);

        BoardFeelMetrics.Mark(this, BoardFeelPhase.ClearImpact);
        if (impactKind.HasValue) PresentFeedback(impactKind.Value);
        if (matchImpacts != null)
        {
            int count = 0, depth = 0;
            foreach (var impact in matchImpacts)
            {
                GemMatchVFXRequested?.Invoke(impact);
                count += impact.GemCount;
                depth = Mathf.Max(depth, impact.CascadeDepth);
            }
            if (rewardableMatch && count > 0)
                PresentFeedback(BoardFeedbackKind.MatchImpact, count, depth);
        }

        // Commit only at the board-owned shatter moment, after the preparation
        // flash. Environmental removal and double-crystal sweeps do not activate.
        if (activateSpecials)
        {
            if (primaryBurstOrder == null || primaryBurstOrder.Count == 0)
                ReportTileBursts(tileBursts);
            // A bomb may occupy the cell preserved for a newly earned special.
            // Its footprint was already expanded, so consume its OLD effect
            // once as well. The replacement is assigned only after this loop;
            // it must survive and must not activate as part of its own creation.
            List<Gem> activationSeeds = new List<Gem>(matches);
            activationSeeds.Sort(CompareGemsByGridPosition);
            foreach (Gem gem in activationSeeds)
                CommitSpecialBombEffect(gem);
        }

        float responsivePostBurstDelay =
            GetResponsiveMatchPostBurstDelay();

        if (waitForBurst && responsivePostBurstDelay > 0f)
        {
            yield return new WaitForSeconds(
                responsivePostBurstDelay
            );
        }

        foreach (
            ClearVisual visual
            in visuals)
        {
            if (visual.Gem != null)
            {
                Destroy(
                    visual.Gem.gameObject
                );
            }
        }

        foreach (
            KeyValuePair<
                Gem,
                GemSpecialType
            > specialGem
            in specialGemsToCreate)
        {
            Gem gem =
                specialGem.Key;

            if (gem == null)
            {
                continue;
            }

            gem.SetFlashAmount(0f);

            SpriteRenderer spriteRenderer =
                gem.GetComponent<
                    SpriteRenderer
                >();

            if (spriteRenderer != null)
            {
                spriteRenderer.enabled =
                    true;
            }

            BoxCollider2D collider =
                gem.GetComponent<
                    BoxCollider2D
                >();

            if (collider != null)
            {
                collider.enabled =
                    true;
            }

            gem.SetSpecialType(
                specialGem.Value
            );
            var creation = specialGemCreationRequests.Find(r => r.GemToPreserve == gem);
            RunCardEffects.Live?.Created(gem, creation.GroupSize >= 5 && RunCardEffects.Live.OpeningGem(gem),
                completedValidPlayerMoves + (progressionManualAction ? 1 : 0));
            if (specialGem.Value != GemSpecialType.ColorCrystal)
                gem.PlayCreationFeedback();

            if (specialGem.Value ==
                GemSpecialType.ColorCrystal)
            {
                /*
                 * The match and any refill movement have already
                 * settled, so the crystal materializes inside its
                 * final visible board cell.
                 */
                yield return
                    gem.PlayColorCrystalMaterialization();
            }
            PresentFeedback(BoardFeedbackKind.SpecialCreated);
        }

        yield return ResolvePendingCofferSlide();
        yield return null;
    }

    private IEnumerator CollapseAndRefillBoard()
    {
        BoardFeelMetrics.Mark(this, BoardFeelPhase.FallStarted);
        List<GemMove> fallingMoves =
            new List<GemMove>();

        for (int column = 0;
             column < width;
             column++)
        {
            List<int> gravityTargetRows =
                new List<int>();

            List<Gem> movableExistingGems =
                new List<Gem>();

            for (int row = 0;
                 row < height;
                 row++)
            {
                if (!IsCellPlayable(
                        column,
                        row))
                {
                    /*
                     * Miner holes are not real board cells and can never hold
                     * a Gem or receive gravity.
                     */
                    gems[column, row] = null;
                    continue;
                }

                Gem gem =
                    gems[column, row];

                if (gem != null &&
                    IsGemFixedByPin(gem))
                {
                    /*
                     * The bolt fixes this Gem at its exact coordinate. Its row
                     * is excluded as a destination, but movable gems above it
                     * may still travel visually through this height to lower
                     * target rows.
                     */
                    continue;
                }

                gravityTargetRows.Add(row);

                if (gem != null)
                {
                    movableExistingGems.Add(gem);
                }

                /*
                 * Rebuild every non-pinned position from the ordered movable
                 * Gem list. Pinned Gems are deliberately left in the grid.
                 */
                gems[column, row] = null;
            }

            int existingGemCount =
                Mathf.Min(
                    movableExistingGems.Count,
                    gravityTargetRows.Count
                );

            for (int index = 0;
                 index < existingGemCount;
                 index++)
            {
                Gem gem =
                    movableExistingGems[index];

                if (gem == null)
                {
                    continue;
                }

                int targetRow =
                    gravityTargetRows[index];

                Vector3 startPosition =
                    gem.transform.localPosition;

                Vector3 targetPosition =
                    GetLocalPosition(
                        column,
                        targetRow
                    );

                gems[column, targetRow] =
                    gem;

                bool changedCell =
                    gem.Column != column ||
                    gem.Row != targetRow;

                gem.SetGridPosition(
                    column,
                    targetRow
                );

                if (!changedCell)
                {
                    continue;
                }

                fallingMoves.Add(
                    new GemMove
                    {
                        Gem = gem,

                        StartPosition =
                            startPosition,

                        TargetPosition =
                            targetPosition,

                        Delay = 0f,

                        Duration =
                            CalculateFallDuration(
                                startPosition,
                                targetPosition
                            ),

                        UseGravityMotion =
                            true
                    }
                );
            }

            int newGemIndex = 0;

            for (int index = existingGemCount;
                 index < gravityTargetRows.Count;
                 index++)
            {
                int targetRow =
                    gravityTargetRows[index];

                Vector3 targetPosition =
                    GetLocalPosition(
                        column,
                        targetRow
                    );

                Vector3 topPosition =
                    GetLocalPosition(
                        column,
                        height - 1
                    );

                Vector3 startPosition =
                    topPosition +
                    Vector3.up *
                    (
                        (newGemIndex + 1) *
                        cellSize
                    );

                Gem gem = CreateGem(
                    column,
                    targetRow,
                    RefillGem != null ? RefillGem(column, targetRow) : GetRandomGemType(),
                    startPosition
                );

                fallingMoves.Add(
                    new GemMove
                    {
                        Gem = gem,

                        StartPosition =
                            startPosition,

                        TargetPosition =
                            targetPosition,

                        /*
                         * Newly spawned replacement gems enter as a short
                         * stream instead of one rigid column. Existing gems
                         * already on the board still start falling together.
                         */
                        Delay =
                            GetRefillSpawnDelay(
                                newGemIndex
                            ),

                        Duration =
                            CalculateFallDuration(
                                startPosition,
                                targetPosition
                            ),

                        UseGravityMotion =
                            true
                    }
                );

                newGemIndex++;
            }
        }

        yield return AnimateGemMoves(
            fallingMoves
        );
    }

    private float CalculateFallDuration(
        Vector3 startPosition,
        Vector3 targetPosition)
    {
        float distanceInCells =
            Mathf.Abs(
                startPosition.y -
                targetPosition.y
            ) / cellSize;

        return CalculateResponsiveFallDuration(
            distanceInCells
        );
    }

    private IEnumerator AnimateGemMoves(
        List<GemMove> moves)
    {
        if (moves.Count == 0)
        {
            yield break;
        }

        var landedMoves = new HashSet<GemMove>();
        float totalDuration = 0f;
        float landingDuration =
            GetLandingSettleDuration();

        foreach (GemMove move in moves)
        {
            if (move.Gem == null)
            {
                continue;
            }

            move.RestingScale =
                move.Gem.transform.localScale;

            float moveTotalDuration =
                move.Duration +
                (
                    move.UseGravityMotion
                        ? landingDuration
                        : 0f
                );

            totalDuration = Mathf.Max(
                totalDuration,
                move.Delay +
                moveTotalDuration
            );

            move.Gem.transform.localPosition =
                move.StartPosition;
            GemMotionPresented?.Invoke(move.Gem, move.Duration, move.Delay, move.UseGravityMotion);
        }

        float elapsedTime = 0f;

        while (elapsedTime <
               totalDuration)
        {
            int landedThisFrame = 0;
            foreach (GemMove move in moves)
            {
                if (move.Gem == null)
                {
                    continue;
                }

                float moveElapsed =
                    elapsedTime -
                    move.Delay;

                if (moveElapsed < 0f)
                {
                    move.Gem.transform.localPosition =
                        move.StartPosition;

                    continue;
                }

                if (!move.UseGravityMotion)
                {
                    float progress =
                        Mathf.Clamp01(
                            moveElapsed /
                            move.Duration
                        );

                    float easedProgress =
                        SmoothStep(progress);

                    move.Gem.transform.localPosition =
                        Vector3.Lerp(
                            move.StartPosition,
                            move.TargetPosition,
                            easedProgress
                        );

                    continue;
                }

                Vector3 overshootPosition =
                    GetLandingOvershootPosition(
                        move.TargetPosition
                    );

                if (moveElapsed <
                    move.Duration)
                {
                    float fallProgress =
                        Mathf.Clamp01(
                            moveElapsed /
                            move.Duration
                        );

                    move.Gem.transform.localPosition =
                        Vector3.Lerp(
                            move.StartPosition,
                            overshootPosition,
                            EaseInGravity(
                                fallProgress
                            )
                        );

                    continue;
                }

                if (landedMoves.Add(move)) landedThisFrame++;
                float landingProgress =
                    Mathf.Clamp01(
                        (
                            moveElapsed -
                            move.Duration
                        ) /
                        landingDuration
                    );

                float landingEase =
                    EaseOutCubic(
                        landingProgress
                    );

                move.Gem.transform.localPosition =
                    Vector3.Lerp(
                        overshootPosition,
                        move.TargetPosition,
                        landingEase
                    );

                /*
                 * Color crystals may be running an independent charging
                 * scale coroutine while they move. Never fight that effect;
                 * they still receive the positional bounce, while ordinary
                 * gems and row/column bombs receive the tiny impact squash.
                 */
                if (move.Gem.SpecialType !=
                    GemSpecialType.ColorCrystal)
                {
                    move.Gem.transform.localScale =
                        Vector3.Lerp(
                            GetLandingSquashScale(
                                move.RestingScale
                            ),
                            move.RestingScale,
                            SmoothStep(
                                landingProgress
                            )
                        );
                }
            }

            if (landedThisFrame > 0) GemsLanded?.Invoke(landedThisFrame);
            elapsedTime +=
                Time.deltaTime;

            yield return null;
        }

        int finalLandings = 0;
        foreach (GemMove move in moves)
        {
            if (move.Gem == null)
            {
                continue;
            }

            move.Gem.transform.localPosition =
                move.TargetPosition;

            if (move.UseGravityMotion && landedMoves.Add(move)) finalLandings++;

            if (move.Gem.SpecialType !=
                GemSpecialType.ColorCrystal)
            {
                move.Gem.transform.localScale =
                    move.RestingScale;
            }
        }
        if (finalLandings > 0) GemsLanded?.Invoke(finalLandings);
    }

    private float SmoothStep(
        float progress)
    {
        return progress *
               progress *
               (3f - 2f * progress);
    }

    private IEnumerator AnimateSwap(
        Gem first,
        Gem second)
    {
        int firstColumn =
            first.Column;

        int firstRow =
            first.Row;

        int secondColumn =
            second.Column;

        int secondRow =
            second.Row;

        Vector3 firstStartPosition =
            first.transform.localPosition;

        Vector3 secondStartPosition =
            second.transform.localPosition;

        gems[firstColumn, firstRow] =
            second;

        gems[secondColumn, secondRow] =
            first;

        first.SetGridPosition(
            secondColumn,
            secondRow
        );

        second.SetGridPosition(
            firstColumn,
            firstRow
        );

        float effectiveSwapDuration =
            GetResponsiveSwapDuration();

        GemMotionPresented?.Invoke(first, effectiveSwapDuration, 0, false);
        GemMotionPresented?.Invoke(second, effectiveSwapDuration, 0, false);

        float elapsedTime = 0f;

        while (elapsedTime <
               effectiveSwapDuration)
        {
            float progress =
                Mathf.Clamp01(
                    elapsedTime /
                    effectiveSwapDuration
                );

            /*
             * Ease-out gives immediate response to the swipe, then softly
             * settles into the neighboring cell instead of spending the
             * first half of the swap accelerating from almost zero.
             */
            float easedProgress =
                EaseOutCubic(progress);

            first.transform.localPosition =
                Vector3.Lerp(
                    firstStartPosition,
                    secondStartPosition,
                    easedProgress
                );

            second.transform.localPosition =
                Vector3.Lerp(
                    secondStartPosition,
                    firstStartPosition,
                    easedProgress
                );

            elapsedTime +=
                Time.deltaTime;

            yield return null;
        }

        first.transform.localPosition =
            secondStartPosition;

        second.transform.localPosition =
            firstStartPosition;
    }

    private IEnumerator ReshuffleBoard()
    {
        ClearSelection();

        /*
         * An emergency reshuffle is the only non-combat condition that breaks
         * bolts. Keeping them while relocating every Gem would visibly move a
         * supposedly pinned piece and can preserve an unwinnable layout.
         */
        ReleaseAllPinsForEmergencyReshuffle();

        Debug.Log(
            "No valid moves remain. " +
            "Reshuffling board."
        );

        if (reshufflePause > 0f)
        {
            yield return new WaitForSeconds(
                reshufflePause
            );
        }

        List<Gem> shuffledLayout;

        GemType[,] replacementTypes =
            null;

        bool foundExistingLayout =
            TryCreateShuffledLayout(
                out shuffledLayout
            );

        if (!foundExistingLayout)
        {
            Debug.LogWarning(
                "Could not find a valid arrangement " +
                "using the existing gem counts. " +
                "Generating new gem types."
            );

            shuffledLayout =
                GetAllGems();

            ShuffleList(shuffledLayout);

            replacementTypes =
                GeneratePlayableTypeGridInSnapshot(
                    BuildCrystalGrid(shuffledLayout)
                );
        }

        Gem[,] newGrid =
            new Gem[width, height];

        List<GemMove> reshuffleMoves =
            new List<GemMove>();

        int index = 0;

        for (int row = 0;
             row < height;
             row++)
        {
            for (int column = 0;
                 column < width;
                 column++)
            {
                if (!IsCellPlayable(
                        column,
                        row))
                {
                    continue;
                }

                if (index >=
                    shuffledLayout.Count)
                {
                    Debug.LogError(
                        "Reshuffle layout contains fewer gems than " +
                        "the number of playable board cells.",
                        this
                    );

                    yield break;
                }

                Gem gem =
                    shuffledLayout[index];

                if (replacementTypes != null)
                {
                    GemType newType =
                        replacementTypes[
                            column,
                            row
                        ];

                    gem.SetType(
                        newType,
                        gemSprites[(int)newType]
                    );
                }

                Vector3 startPosition =
                    gem.transform.localPosition;

                Vector3 targetPosition =
                    GetLocalPosition(
                        column,
                        row
                    );

                gem.SetGridPosition(
                    column,
                    row
                );

                newGrid[column, row] =
                    gem;

                reshuffleMoves.Add(
                    new GemMove
                    {
                        Gem = gem,

                        StartPosition =
                            startPosition,

                        TargetPosition =
                            targetPosition,

                        Delay =
                            BoardRandomRange(
                                0f,
                                reshuffleStagger
                            ),

                        Duration =
                            reshuffleDuration
                    }
                );

                index++;
            }
        }

        if (index !=
            shuffledLayout.Count)
        {
            Debug.LogError(
                "Reshuffle layout contains more gems than " +
                "the number of playable board cells.",
                this
            );

            yield break;
        }

        gems = newGrid;

        yield return AnimateGemMoves(
            reshuffleMoves
        );

        Debug.Log(
            "Reshuffle complete. " +
            "A valid move is available."
        );
    }

    private bool TryCreateShuffledLayout(
        out List<Gem> validLayout)
    {
        List<Gem> allGems =
            GetAllGems();

        for (int attempt = 0;
             attempt < maximumReshuffleAttempts;
             attempt++)
        {
            List<Gem> candidate =
                new List<Gem>(allGems);

            ShuffleList(candidate);

            GemType[,] candidateGrid =
                BuildTypeGrid(candidate);
            bool[,] candidateCrystals =
                BuildCrystalGrid(candidate);

            if (HasAnyMatchesInSnapshot(
                    candidateGrid,
                    candidateCrystals))
            {
                continue;
            }

            if (!HasAvailableMoveWithSpecials(
                    candidateGrid,
                    candidateCrystals,
                    BuildSpecialSwapGrid(candidate)))
            {
                continue;
            }

            validLayout = candidate;
            return true;
        }

        validLayout = null;
        return false;
    }

    private List<Gem> GetAllGems()
    {
        List<Gem> allGems =
            new List<Gem>(
                width * height
            );

        for (int row = 0;
             row < height;
             row++)
        {
            for (int column = 0;
                 column < width;
                 column++)
            {
                Gem gem =
                    gems[column, row];

                if (gem != null)
                {
                    allGems.Add(gem);
                }
            }
        }

        return allGems;
    }

    private void ShuffleList<T>(
        List<T> list)
    {
        for (int index = list.Count - 1;
             index > 0;
             index--)
        {
            int randomIndex =
                BoardRandomRange(
                    0,
                    index + 1
                );

            T temporary =
                list[index];

            list[index] =
                list[randomIndex];

            list[randomIndex] =
                temporary;
        }
    }

    private GemType[,] BuildCurrentTypeGrid()
    {
        GemType[,] typeGrid =
            new GemType[
                width,
                height
            ];

        for (int row = 0;
             row < height;
             row++)
        {
            for (int column = 0;
                 column < width;
                 column++)
            {
                if (!IsCellPlayable(
                        column,
                        row))
                {
                    continue;
                }

                Gem gem =
                    gems[column, row];

                if (gem != null)
                {
                    typeGrid[column, row] =
                        gem.Type;
                }
            }
        }

        return typeGrid;
    }

    private GemType[,] BuildTypeGrid(
        List<Gem> layout)
    {
        GemType[,] typeGrid =
            new GemType[
                width,
                height
            ];

        int index = 0;

        for (int row = 0;
             row < height;
             row++)
        {
            for (int column = 0;
                 column < width;
                 column++)
            {
                if (!IsCellPlayable(
                        column,
                        row))
                {
                    continue;
                }

                if (index >= layout.Count)
                {
                    return typeGrid;
                }

                typeGrid[column, row] =
                    layout[index].Type;

                index++;
            }
        }

        return typeGrid;
    }

    private bool[,] BuildCrystalGrid(List<Gem> layout)
    {
        // Match BuildTypeGrid's candidate ordering, not the gems' old live
        // coordinates. Reshuffling preserves special identities while moving
        // them, so the candidate needs its own colorless-crystal mask.
        bool[,] crystalGrid = new bool[width, height];
        int index = 0;
        for (int row = 0; row < height; row++)
        {
            for (int column = 0; column < width; column++)
            {
                if (!IsCellPlayable(column, row)) continue;
                if (index >= layout.Count) return crystalGrid;
                Gem gem = layout[index++];
                crystalGrid[column, row] = gem != null &&
                    gem.SpecialType == GemSpecialType.ColorCrystal;
            }
        }
        return crystalGrid;
    }

    private GemType[,] GeneratePlayableTypeGrid()
    {
        return GeneratePlayableTypeGridInSnapshot(null);
    }

    private GemType[,] GeneratePlayableTypeGridInSnapshot(bool[,] crystalGrid)
    {
        for (int attempt = 0;
             attempt < 500;
             attempt++)
        {
            GemType[,] typeGrid =
                new GemType[
                    width,
                    height
                ];

            for (int row = 0;
                 row < height;
                 row++)
            {
                for (int column = 0;
                     column < width;
                     column++)
                {
                    if (!IsCellPlayable(
                            column,
                            row))
                    {
                        continue;
                    }

                    List<GemType> allowedTypes =
                        new List<GemType>();

                    for (int typeIndex = 0;
                         typeIndex < gemSprites.Length;
                         typeIndex++)
                    {
                        GemType candidate =
                            (GemType)typeIndex;

                        bool horizontalMatch =
                            column >= 2 &&
                            IsCellPlayable(
                                column - 1,
                                row
                            ) &&
                            IsCellPlayable(
                                column - 2,
                                row
                            ) &&
                            typeGrid[
                                column - 1,
                                row
                            ] == candidate &&
                            typeGrid[
                                column - 2,
                                row
                            ] == candidate;

                        bool verticalMatch =
                            row >= 2 &&
                            IsCellPlayable(
                                column,
                                row - 1
                            ) &&
                            IsCellPlayable(
                                column,
                                row - 2
                            ) &&
                            typeGrid[
                                column,
                                row - 1
                            ] == candidate &&
                            typeGrid[
                                column,
                                row - 2
                            ] == candidate;

                        if (!horizontalMatch &&
                            !verticalMatch)
                        {
                            allowedTypes.Add(
                                candidate
                            );
                        }
                    }

                    typeGrid[column, row] =
                        allowedTypes[
                            BoardRandomRange(
                                0,
                                allowedTypes.Count
                            )
                        ];
                }
            }

            if (HasAvailableMoveInSnapshot(typeGrid, crystalGrid))
            {
                return typeGrid;
            }
        }

        Debug.LogError(
            "Failed to generate a playable board."
        );

        return BuildCurrentTypeGrid();
    }

    private bool HasAvailableMove()
    {
        if (gems == null) return false;

        // Reuse the crystal-aware matching predicate already used by hints.
        // A pinned/inaccessible crystal is not an ordinary gem of its hidden
        // color and must not manufacture a move for dead-board or pin safety.
        return HasAvailableMoveWithSpecials(
            BuildCurrentTypeGrid(),
            BuildCurrentCrystalGrid(),
            BuildSpecialSwapGrid()
        );
    }

    private bool IsValidCrystalSwapTarget(
        Gem gem)
    {
        /*
         * Crystals can activate with ordinary gems, bombs,
         * and other crystals, but a pinned target cannot move.
         */
        return gem != null &&
               !IsGemPinned(gem);
    }

    private bool HasAvailableMove(
        GemType[,] typeGrid)
    {
        return HasAvailableMoveInSnapshot(typeGrid, null);
    }

    private bool HasAvailableMoveInSnapshot(
        GemType[,] typeGrid,
        bool[,] crystalGrid)
    {
        if (UsesExtraManualSwapStep) return HasExtendedManualMove(typeGrid,crystalGrid);
        for (int row = 0;
             row < height;
             row++)
        {
            for (int column = 0;
                 column < width;
                 column++)
            {
                if (!IsCellPlayable(
                        column,
                        row) ||
                    IsCellPinned(
                        column,
                        row))
                {
                    continue;
                }

                if (column + 1 < width &&
                    IsCellPlayable(
                        column + 1,
                        row
                    ) &&
                    !IsCellPinned(
                        column + 1,
                        row
                    ) &&
                    SwapCreatesMoveInSnapshot(
                        typeGrid,
                        crystalGrid,
                        column,
                        row,
                        column + 1,
                        row
                    ))
                {
                    return true;
                }

                if (row + 1 < height &&
                    IsCellPlayable(
                        column,
                        row + 1
                    ) &&
                    !IsCellPinned(
                        column,
                        row + 1
                    ) &&
                    SwapCreatesMoveInSnapshot(
                        typeGrid,
                        crystalGrid,
                        column,
                        row,
                        column,
                        row + 1
                    ))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool SwapCreatesMatch(
        GemType[,] typeGrid,
        int firstColumn,
        int firstRow,
        int secondColumn,
        int secondRow)
    {
        return SwapCreatesMoveInSnapshot(
            typeGrid, null, firstColumn, firstRow, secondColumn, secondRow
        );
    }

    private bool SwapCreatesMoveInSnapshot(
        GemType[,] typeGrid,
        bool[,] crystalGrid,
        int firstColumn,
        int firstRow,
        int secondColumn,
        int secondRow)
    {
        if (UsesExtraManualSwapStep) return ManualSwapCreatesMove(typeGrid,crystalGrid,
            ManualSwapCells(firstColumn,firstRow,secondColumn,secondRow));
        if (!IsCellPlayable(
                firstColumn,
                firstRow) ||
            !IsCellPlayable(
                secondColumn,
                secondRow) ||
            IsSwapBlockedByPin(
                firstColumn,
                firstRow,
                secondColumn,
                secondRow))
        {
            return false;
        }

        // Any movable adjacent crystal swap activates a special, even if the
        // two hidden colors are equal. Check this before ordinary color equality.
        if (crystalGrid != null &&
            (crystalGrid[firstColumn, firstRow] ||
             crystalGrid[secondColumn, secondRow]))
        {
            return true;
        }

        GemType firstType =
            typeGrid[
                firstColumn,
                firstRow
            ];

        GemType secondType =
            typeGrid[
                secondColumn,
                secondRow
            ];

        if (firstType == secondType)
        {
            return false;
        }

        typeGrid[
            firstColumn,
            firstRow
        ] = secondType;

        typeGrid[
            secondColumn,
            secondRow
        ] = firstType;

        bool createsMatch =
            HasMatchAtInSnapshot(
                typeGrid,
                crystalGrid,
                firstColumn,
                firstRow
            ) ||
            HasMatchAtInSnapshot(
                typeGrid,
                crystalGrid,
                secondColumn,
                secondRow
            );

        typeGrid[
            firstColumn,
            firstRow
        ] = firstType;

        typeGrid[
            secondColumn,
            secondRow
        ] = secondType;

        return createsMatch;
    }

    private bool HasAnyMatches(
        GemType[,] typeGrid)
    {
        return HasAnyMatchesInSnapshot(typeGrid, null);
    }

    private bool HasMatchAtInSnapshot(
        GemType[,] typeGrid,
        bool[,] crystalGrid,
        int column,
        int row)
    {
        return crystalGrid == null
            ? HasMatchAt(typeGrid, column, row)
            : HasHintMatchAt(typeGrid, crystalGrid, column, row);
    }

    private bool HasAnyMatchesInSnapshot(
        GemType[,] typeGrid,
        bool[,] crystalGrid)
    {
        for (int row = 0;
             row < height;
             row++)
        {
            for (int column = 0;
                 column < width;
                 column++)
            {
                if (HasMatchAtInSnapshot(
                        typeGrid,
                        crystalGrid,
                        column,
                        row))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool HasMatchAt(
        GemType[,] typeGrid,
        int column,
        int row)
    {
        if (!IsCellPlayable(
                column,
                row))
        {
            return false;
        }

        GemType type =
            typeGrid[column, row];

        int horizontalCount =
            1 +
            CountMatchingTypes(
                typeGrid,
                column,
                row,
                -1,
                0,
                type
            ) +
            CountMatchingTypes(
                typeGrid,
                column,
                row,
                1,
                0,
                type
            );

        if (horizontalCount >= 3)
        {
            return true;
        }

        int verticalCount =
            1 +
            CountMatchingTypes(
                typeGrid,
                column,
                row,
                0,
                -1,
                type
            ) +
            CountMatchingTypes(
                typeGrid,
                column,
                row,
                0,
                1,
                type
            );

        return verticalCount >= 3;
    }

    private int CountMatchingTypes(
        GemType[,] typeGrid,
        int startingColumn,
        int startingRow,
        int columnDirection,
        int rowDirection,
        GemType type)
    {
        int count = 0;

        int column =
            startingColumn +
            columnDirection;

        int row =
            startingRow +
            rowDirection;

        while (column >= 0 &&
               column < width &&
               row >= 0 &&
               row < height &&
               IsCellPlayable(
                   column,
                   row
               ) &&
               typeGrid[column, row] == type)
        {
            count++;

            column +=
                columnDirection;

            row +=
                rowDirection;
        }

        return count;
    }

    private HashSet<Gem> FindMatchesFrom(
        Gem first,
        Gem second)
    {
        HashSet<Gem> matchedGems =
            new HashSet<Gem>();

        AddMatchesAt(
            first,
            matchedGems
        );

        AddMatchesAt(
            second,
            matchedGems
        );

        return matchedGems;
    }

    private HashSet<Gem> FindAllMatches()
    {
        HashSet<Gem> matchedGems =
            new HashSet<Gem>();

        for (int row = 0;
             row < height;
             row++)
        {
            for (int column = 0;
                 column < width;
                 column++)
            {
                Gem gem =
                    gems[column, row];

                if (gem != null)
                {
                    AddMatchesAt(
                        gem,
                        matchedGems
                    );
                }
            }
        }

        return matchedGems;
    }

    private void AddMatchesAt(
        Gem origin,
        HashSet<Gem> matchedGems)
    {
        if (origin == null ||
            origin.SpecialType ==
                GemSpecialType.ColorCrystal)
        {
            return;
        }

        List<Gem> horizontalMatch =
            CollectLine(
                origin,
                1,
                0
            );

        if (horizontalMatch.Count >= 3)
        {
            foreach (Gem gem
                     in horizontalMatch)
            {
                matchedGems.Add(gem);
            }
        }

        List<Gem> verticalMatch =
            CollectLine(
                origin,
                0,
                1
            );

        if (verticalMatch.Count >= 3)
        {
            foreach (Gem gem
                     in verticalMatch)
            {
                matchedGems.Add(gem);
            }
        }
    }

    private List<Gem> CollectLine(
        Gem origin,
        int columnDirection,
        int rowDirection)
    {
        List<Gem> line =
            new List<Gem>
            {
                origin
            };

        int column =
            origin.Column -
            columnDirection;

        int row =
            origin.Row -
            rowDirection;

        while (true)
        {
            Gem nextGem =
                GetGem(
                    column,
                    row
                );

            if (nextGem == null ||
                nextGem.SpecialType ==
                    GemSpecialType.ColorCrystal ||
                nextGem.Type != origin.Type)
            {
                break;
            }

            line.Add(nextGem);

            column -=
                columnDirection;

            row -=
                rowDirection;
        }

        column =
            origin.Column +
            columnDirection;

        row =
            origin.Row +
            rowDirection;

        while (true)
        {
            Gem nextGem =
                GetGem(
                    column,
                    row
                );

            if (nextGem == null ||
                nextGem.SpecialType ==
                    GemSpecialType.ColorCrystal ||
                nextGem.Type != origin.Type)
            {
                break;
            }

            line.Add(nextGem);

            column +=
                columnDirection;

            row +=
                rowDirection;
        }

        return line;
    }

    public Gem GetGem(
        int column,
        int row)
    {
        if (gems == null || column < 0 ||
            column >= width ||
            row < 0 ||
            row >= height)
        {
            return null;
        }

        return gems[column, row];
    }

    private bool AreAdjacent(
        Gem first,
        Gem second)
    {
        int columnDistance =
            Mathf.Abs(
                first.Column -
                second.Column
            );

        int rowDistance =
            Mathf.Abs(
                first.Row -
                second.Row
            );

        return columnDistance +
               rowDistance == 1;
    }

    private void ClearSelection()
    {
        ClearManualSwapPreview();
        if (selectedGem == null)
        {
            return;
        }

        selectedGem.SetSelected(false);
        selectedGem = null;
    }

#if UNITY_EDITOR
    [ContextMenu("Force Reshuffle")]
    private void ForceReshuffle()
    {
        if (!Application.isPlaying ||
            isBusy ||
            HasPendingBoardMutation ||
            gems == null)
        {
            return;
        }

        StartCoroutine(
            ForceReshuffleRoutine()
        );
    }
#endif

    private IEnumerator ForceReshuffleRoutine()
    {
        isBusy = true;

        yield return ReshuffleBoard();

        isBusy = false;
    }
}
